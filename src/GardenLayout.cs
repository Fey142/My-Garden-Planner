using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Orchard
{
    internal sealed partial class GardenWorkspace
    {
        static bool Fixed(GardenBed b){return b.Locked||b.Kind=="path"||b.Kind=="house";}
        static double Score(Rect r){return Math.Min(r.Width,r.Height)<10?0:r.Width*r.Height;}

        // Carve an unobstructed rectangle inside a grid cell. Never move a fixed object.
        static Rect FreeSpace(Rect cell,List<Rect> obstacles){
            foreach(Rect o in obstacles){
                var r=Rect.Intersect(cell,o);
                if(r.Width<=0||r.Height<=0)continue;
                double x=cell.X,y=cell.Y,w=cell.Width,h=cell.Height;
                double right=Math.Ceiling(r.Right),bottom=Math.Ceiling(r.Bottom);
                var choices=new[]{
                    new Rect(x,y,Math.Max(0,Math.Floor(r.Left)-x),h),
                    new Rect(right,y,Math.Max(0,cell.Right-right),h),
                    new Rect(x,y,w,Math.Max(0,Math.Floor(r.Top)-y)),
                    new Rect(x,bottom,w,Math.Max(0,cell.Bottom-bottom))};
                cell=choices.OrderByDescending(Score).First();
                if(Score(cell)==0)break;
            }
            return cell;
        }

        // All edits are on the copy, including the initial beds on an empty plan.
        internal static GardenPlan Arrange(GardenPlan source,int count,int cols,int border,int gap,int aisle){
            if(count<1||count>500||cols<1||cols>count||border<0||gap<0||aisle<0||
               border>50000||gap>50000||aisle>50000)return null;
            var p=source.Copy();
            var beds=p.Beds.Where(b=>!Fixed(b)).ToList();
            if(beds.Count==0){
                if(count+p.Beds.Count>500)return null;
                for(int i=0;i<count;i++){
                    var b=new GardenBed{Kind="empty",Width=100,Height=100};
                    beds.Add(b);p.Beds.Add(b);
                }
            }
            if(count!=beds.Count)return null;
            int rows=(count+cols-1)/cols;
            var obstacles=p.Beds.Where(Fixed).Select(b=>b.Footprint().Bounds).ToList();
            // Compare a full grid with one beside a large obstacle. Prefer the
            // layout with the largest smallest cell so no bed becomes a sliver.
            var whole=new Rect(0,0,p.Width,p.Height);
            var zones=new List<Rect>{whole};
            foreach(var fixedBed in p.Beds.Where(b=>Fixed(b)&&b.Kind!="path").OrderByDescending(b=>b.Area).Take(3))
                zones.Add(FreeSpace(whole,new List<Rect>{fixedBed.Footprint().Bounds}));
            Rect[] slots=null;
            double best=0;
            foreach(var zone in zones){
                int width=((int)zone.Width-2*border-(cols-1)*gap)/cols;
                int height=((int)zone.Height-2*border-(rows-1)*aisle)/rows;
                if(width<10||height<10)continue;
                var cells=new Rect[count];
                double score=double.MaxValue;
                for(int i=0;i<count;i++){
                    cells[i]=FreeSpace(new Rect(zone.X+border+i%cols*(width+gap),zone.Y+border+i/cols*(height+aisle),width,height),obstacles);
                    score=Math.Min(score,Score(cells[i]));
                    if(score<=best)break;
                }
                if(score>best){slots=cells;best=score;}
            }
            if(slots==null)return null;
            beds=beds.OrderBy(b=>b.Y).ThenBy(b=>b.X).ToList();
            for(int i=0;i<count;i++){
                var b=beds[i];
                var slot=slots[i];
                if(Score(slot)==0)return null;
                int w=(int)slot.Width,h=(int)slot.Height;
                if(b.Angle%180==90){w=(int)slot.Height;h=(int)slot.Width;}
                if(b.EqualSides)w=h=Math.Min(w,h);
                if(b.Angle%90!=0){
                    var dim=b.Footprint().Bounds;
                    double factor=Math.Min((slot.Width-1)/dim.Width,(slot.Height-1)/dim.Height);
                    w=(int)Math.Min(50000,Math.Floor(b.Width*factor));
                    h=(int)Math.Min(50000,Math.Floor(b.Height*factor));
                }
                if(w<10||h<10)return null;
                b.X=b.Y=0;b.Width=w;b.Height=h;
                var r=b.Footprint().Bounds;
                b.X=(int)Math.Round(slot.Left+(slot.Width-r.Width)/2-r.Left);
                b.Y=(int)Math.Round(slot.Top+(slot.Height-r.Height)/2-r.Top);
                r=b.Footprint().Bounds;
                slot.Inflate(.00001,.00001);
                if(!slot.Contains(r)||!b.Fits(p))return null;
            }
            return p;
        }

        void ArrangeGarden(){
            var candidates=plan.Beds.Where(b=>!Fixed(b)).ToList();
            int fixedCount=plan.Beds.Count-candidates.Count;
            if(fixedCount>=500){Dialogs.Message(win,L("No space for more beds.","Ni prostora za dodatne grede.","Kein Platz für weitere Beete."));return;}
            bool create=candidates.Count==0;
            int count=create?Math.Min(6,500-fixedCount):candidates.Count;
            string title=L("Arrange beds","Razporedi grede","Beete anordnen");
            var shell=new StackPanel();
            var head=new DockPanel();
            var close=ButtonIn(head,"×",()=>Window.GetWindow(shell).DialogResult=false,Lang.T("Close"));
            DockPanel.SetDock(close,Dock.Right);head.Children.Add(Text(title,20));shell.Children.Add(head);
            var body=new StackPanel();
            shell.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                MaxHeight=Math.Min(570,Math.Max(180,win.ActualHeight-180))});
            body.Children.Add(Text(create?L("Create empty beds","Ustvari prazne grede","Leere Beete erstellen"):
                L("Resize and reposition unlocked beds","Spremeni mere in položaj odklenjenih gred","Größe und Position entsperrter Beete ändern"),14));
            if(fixedCount>0)body.Children.Add(Text(L("Fixed objects may increase gaps.","Ob nepremičnih ovirah so razmiki lahko večji.","Feste Objekte können Abstände vergrößern."),12,true));
            var map=new GardenCanvas{Theme=theme,Step=0,Rulers=false,ClipToBounds=true,Height=Math.Min(260,Math.Max(155,win.ActualHeight*.27)),Plan=plan};
            body.Children.Add(map);
            var summary=Text("",13);body.Children.Add(summary);
            var inputs=new System.Windows.Controls.Primitives.UniformGrid{Rows=1};body.Children.Add(inputs);
            Func<string,int,TextBox> entry=(caption,value)=>{
                var panel=new StackPanel();inputs.Children.Add(panel);
                var f=Field(panel,caption,value.ToString());f.MaxLength=5;f.Padding=new Thickness(5,3,5,3);return f;
            };
            var number=entry(L("Beds","Grede","Beete"),count);number.IsReadOnly=!create;
            int columns=Math.Min(count,Math.Max(1,(int)Math.Round(Math.Sqrt(count*(double)plan.Width/plan.Height))));
            if(!create){
                int existing=candidates.Select(b=>b.X).Distinct().Count();
                if(existing<count&&existing*candidates.Select(b=>b.Y).Distinct().Count()==count)columns=existing;
            }
            var across=entry(L("Columns","Stolpci","Spalten"),columns);
            var margin=entry(L("Border","Rob","Rand")+" (cm)",Math.Min(30,Math.Min(plan.Width,plan.Height)/16));
            var horizontal=entry(L("Column gap","Med stolpci","Spaltenabstand")+" (cm)",Math.Min(60,plan.Width/(columns*5)));
            var vertical=entry(L("Row gap","Med vrstami","Reihenabstand")+" (cm)",Math.Min(60,plan.Height/(5*((count+columns-1)/columns))));
            var sliders=new System.Windows.Controls.Primitives.UniformGrid{Rows=1};body.Children.Add(sliders);
            foreach(var input in new[]{margin,horizontal,vertical}){
                var f=input;
                var slider=new Slider{Minimum=0,Maximum=200,TickFrequency=5,IsSnapToTickEnabled=true,
                    Value=int.Parse(f.Text),Margin=new Thickness(7,8,7,8)};
                SetName(slider,System.Windows.Automation.AutomationProperties.GetName(f));sliders.Children.Add(slider);
                bool syncing=false;
                slider.ValueChanged+=(s,e)=>{if(!syncing)f.Text=((int)slider.Value).ToString();};
                f.TextChanged+=(s,e)=>{int n;if(int.TryParse(f.Text,out n)){syncing=true;slider.Value=n;syncing=false;}};
            }
            var actions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};shell.Children.Add(actions);
            var dialog=Dialogs.Create(win,Card(shell,16),title,680);dialog.Owner=win;
            GardenPlan draft=null;
            ButtonIn(actions,Lang.T("Cancel"),()=>dialog.DialogResult=false).IsCancel=true;
            var apply=ButtonIn(actions,L("Apply layout","Uporabi razporeditev","Anordnung übernehmen"),()=>{
                if(draft!=null&&Commit(draft,create||bed==null?draft.Beds.First(b=>!Fixed(b)).Id:bed.Id)){
                    view.Fit();dialog.DialogResult=true;
                }
            },null,true);
            Action redraw=()=>{
                int n,c,m,g,a;
                draft=int.TryParse(number.Text,out n)&&int.TryParse(across.Text,out c)&&int.TryParse(margin.Text,out m)&&
                      int.TryParse(horizontal.Text,out g)&&int.TryParse(vertical.Text,out a)?Arrange(plan,n,c,m,g,a):null;
                map.Plan=draft??plan;map.InvalidateVisual();apply.IsEnabled=draft!=null;
                summary.Foreground=theme[draft==null?"Danger":"Green"];
                if(draft==null)summary.Text=L("Cannot fit. Adjust columns, margins or gaps.","Ni dovolj prostora. Preveri število stolpcev, rob in razmike.","Nicht genug Platz. Spalten, Rand und Abstände prüfen.");
                else{
                    var beds=draft.Beds.Where(b=>!Fixed(b)).ToList();
                    string sizes=beds.Select(b=>SizeText(b.Width,b.Height)).Distinct().Count()==1?SizeText(beds[0].Width,beds[0].Height):
                        L("Variable sizes","Različne mere","Verschiedene Maße");
                    summary.Text=beds.Count+"   ·   "+sizes+"   ·   "+(beds.Sum(b=>b.Area)/10000).ToString("0.##")+" m²";
                }
            };
            foreach(var box in new[]{number,across,margin,horizontal,vertical})box.TextChanged+=(s,e)=>redraw();
            redraw();dialog.ShowDialog();
        }
    }
}
