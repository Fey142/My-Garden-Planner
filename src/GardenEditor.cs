using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Orchard
{
    internal sealed partial class GardenWorkspace
    {
        int shape,grip=-1;
        bool magnet=true;
        TextBlock measurement;
        TextBlock modeText;
        System.Windows.Controls.Primitives.UniformGrid palette;
        void SizePalette(){
            if(palette==null)return;
            bool small=dock.ActualHeight<640;
            palette.Columns=small?4:1;
            foreach(Button button in palette.Children){
                var cell=(StackPanel)button.Content;
                cell.Children[1].Visibility=small?Visibility.Collapsed:Visibility.Visible;
                button.Padding=new Thickness(small?1:7,1,small?1:7,1);
            }
        }
        static string ShapeName(int i){
            return L("Rectangle|Square|Circle|Oval|L-shaped bed|Polygon|Path",
                "Pravokotnik|Kvadrat|Krog|Oval|L-greda|Poligon|Pot",
                "Rechteck|Quadrat|Kreis|Oval|L-Beet|Polygon|Weg").Split('|')[i];
        }
        void ShapeMenu(){
            right.Children.Add(Text(L("Add","Dodaj","Hinzufügen"),15,true));
            palette=new System.Windows.Controls.Primitives.UniformGrid();right.Children.Add(palette);
            string[] outlines={"M1,4 H21 V18 H1 Z","M3,3 H19 V19 H3 Z",
                "M2,11 A9,9 0 1 1 20,11 A9,9 0 1 1 2,11 Z","M1,11 A10,6 0 1 1 21,11 A10,6 0 1 1 1,11 Z",
                "M2,2 H9 V12 H20 V20 H2 Z","M1,7 L9,1 21,5 18,17 10,21 1,17 Z","M2,7 H20 M2,15 H20"};
            for(int j=0;j<7;j++){
                int i=j;
                bool selected=i==6?add==7:add==6&&shape==i;
                var button=ButtonIn(palette,ShapeName(i),()=>{
                    move=false;add=selected?-1:i==6?7:6;
                    shape=i==6?0:i;Refresh();
                },null,false,selected);
                button.HorizontalContentAlignment=HorizontalAlignment.Left;
                button.Padding=new Thickness(7,1,7,1);
                var cell=new StackPanel{Orientation=Orientation.Horizontal};
                cell.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(outlines[i]),Width=23,Height=23,
                    Stroke=theme["Green"],StrokeThickness=1.6,StrokeLineJoin=PenLineJoin.Round});
                cell.Children.Add(Text(ShapeName(i),13));button.Content=cell;
            }
            SizePalette();
        }
        static int Degrees(int n){return (n%360+360)%360;}
        void Compass(){
            var box=new TextBox{Text=plan.North.ToString(),Width=52,Margin=new Thickness(2),MaxLength=4,Padding=new Thickness(5,4,5,4)};
            string title=L("North °","Sever °","Norden °");
            SetName(box,title);
            Action set=()=>{
                int n;
                if(!int.TryParse(box.Text,out n)||n< -360||n>360){box.Text=plan.North.ToString();return;}
                if(Degrees(n)!=plan.North){
                    var p=plan.Copy();p.North=Degrees(n);Commit(p,bed==null?Guid.Empty:bed.Id);
                }else box.Text=plan.North.ToString();
            };
            box.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;set();}};
            var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(Text(title,13,true));row.Children.Add(box);
            ButtonIn(row,"✓",set,L("Set north","Nastavi sever","Norden festlegen"));tools.Children.Add(row);
        }
        void Dimensions(){
            bool path=bed.Kind=="path",vertical=path&&bed.Height>bed.Width;
            var panel=new StackPanel();
            var fields=new System.Windows.Controls.Primitives.UniformGrid{Rows=1};panel.Children.Add(fields);
            Func<string,int,TextBox> entry=(label,value)=>{
                var column=new StackPanel();fields.Children.Add(column);
                var f=Field(column,label,value.ToString());f.MaxLength=5;f.Padding=new Thickness(3);
                ((TextBlock)column.Children[0]).MinHeight=34;
                f.FontSize=13;return f;
            };
            string length=L("Length","Dolžina","Länge"),width=L("Width","Širina","Breite");
            var w=entry((bed.EqualSides?L("Size","Mera","Maß"):path?length:width)+" cm",vertical?bed.Height:bed.Width);
            var h=bed.EqualSides?null:entry((path?width:length)+" cm",vertical?bed.Width:bed.Height);
            var angle=entry(L("Angle °","Kot °","Winkel °"),bed.Angle);
            var bounds=bed.Footprint().Bounds;
            fields=new System.Windows.Controls.Primitives.UniformGrid{Rows=1};panel.Children.Add(fields);
            var fromLeft=entry(L("From left","Od leve","Von links")+" cm",(int)Math.Round(bounds.Left));
            var fromTop=entry(L("From top","Od zgoraj","Von oben")+" cm",(int)Math.Round(bounds.Top));
            Action apply=()=>{
                int x,y=0,a,leftCm,topCm;
                if(!int.TryParse(w.Text,out x)||x<10||x>50000||
                    (h!=null&&(!int.TryParse(h.Text,out y)||y<10||y>50000))||
                    !int.TryParse(angle.Text,out a)||a< -360||a>360||
                    !int.TryParse(fromLeft.Text,out leftCm)||leftCm<0||leftCm>plan.Width||
                    !int.TryParse(fromTop.Text,out topCm)||topCm<0||topCm>plan.Height){
                    Dialogs.Message(win,L("Check dimensions, offsets and angle.","Preveri mere, odmike in kot.","Maße, Abstände und Winkel prüfen."));return;
                }
                var b=bed.Copy();
                b.Width=vertical?y:x;b.Height=b.EqualSides?x:vertical?x:y;b.Angle=Degrees(a);
                SetOffset(b,leftCm,topCm);SaveBed(b);
            };
            panel.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;apply();}};
            ButtonIn(panel,L("Apply dimensions","Uporabi mere","Maße übernehmen"),apply);
            var arrows=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center};panel.Children.Add(arrows);
            ButtonIn(arrows,"←",()=>Nudge(-1,0),L("Left","Levo","Links"));
            ButtonIn(arrows,"↑",()=>Nudge(0,-1),L("Up","Gor","Oben"));
            ButtonIn(arrows,"⊙",()=>Nudge(0,0),L("Center","Na sredino","Zentrieren"));
            ButtonIn(arrows,"↓",()=>Nudge(0,1),L("Down","Dol","Unten"));
            ButtonIn(arrows,"→",()=>Nudge(1,0),L("Right","Desno","Rechts"));
            foreach(Button arrow in arrows.Children)arrow.Padding=new Thickness(4,1,4,1);
            panel.IsEnabled=!bed.Locked;right.Children.Add(panel);
            right.Children.Add(Text(L("Area","Površina","Fläche")+"   "+(bed.Area/10000).ToString("0.####")+" m²",13,true));
            var actions=new WrapPanel();right.Children.Add(actions);
            ButtonIn(actions,bed.Locked?L("Unlock","Odkleni","Entsperren"):L("Lock","Zakleni","Sperren"),()=>{
                var b=bed.Copy();b.Locked=!b.Locked;SaveBed(b);
            },null,false,bed.Locked);
            ButtonIn(actions,"↻ 90°",Rotate,L("Rotate 90°","Zavrti za 90°","Um 90° drehen")).IsEnabled=!bed.Locked;
            ButtonIn(actions,L("Duplicate","Podvoji","Duplizieren"),Duplicate);
        }
        void Measure(GardenBed b){
            if(view.Tape)return;
            view.Invalid=b!=null&&!b.Fits(plan);
            view.Overlap=b!=null&&!view.Invalid&&plan.Beds.Any(b.Overlaps);
            if(measurement==null)return;
            modeText.Visibility=view.Invalid||view.Overlap?Visibility.Collapsed:Visibility.Visible;
            measurement.Foreground=theme[view.Invalid||view.Overlap?"Danger":"Green"];
            measurement.Text=b==null?"":SizeText(b.Width,b.Height)+" · "+b.Angle+"°"+
                (view.Invalid?L(" · Invalid shape or outside garden"," · Neveljavna oblika ali zunaj vrta"," · Ungültige Form oder außerhalb des Gartens"):
                view.Overlap?L(" · Overlap"," · Prekrivanje"," · Überschneidung"):"");
        }
        internal static void Resize(GardenBed b,int handle,Vector delta,int step){
            var dir=GardenCanvas.Handles[handle];
            var v=GardenBed.Turn(delta,-b.Angle);
            int dx=(int)Math.Round(dir.X*v.X/step)*step,dy=(int)Math.Round(dir.Y*v.Y/step)*step;
            if(b.EqualSides)dx=dy=Math.Abs(dx)>Math.Abs(dy)?dx:dy;
            dx=Math.Max(10-b.Width,Math.Min(50000-b.Width,dx));
            dy=Math.Max(10-b.Height,Math.Min(50000-b.Height,dy));
            var shift=GardenBed.Turn(new Vector(dir.X*dx*.5,dir.Y*dy*.5),b.Angle);
            b.X+=(int)Math.Round(shift.X-dx*.5);b.Y+=(int)Math.Round(shift.Y-dy*.5);
            b.Width+=dx;b.Height+=dy;
        }
        GardenBed TransformBed(Point from,Point to){
            var b=bed.Copy();
            if(b.Locked)return b;
            if(grip==8){
                b.Angle=Degrees(b.Angle+(int)Math.Round(Vector.AngleBetween(from-b.Centre,to-b.Centre)));
            }else if(grip>=9){
                int j=(grip-9)*2;
                var v=GardenBed.Turn(to-b.Centre,-b.Angle);
                double x=Math.Min(1,Math.Max(0,Snap(v.X+b.Width*.5)/(double)b.Width));
                double y=Math.Min(1,Math.Max(0,Snap(v.Y+b.Height*.5)/(double)b.Height));
                if(b.Shape==4){
                    // Keep the outside corners fixed and both arms orthogonal.
                    if(j==2||j==4)b.Vertices[2]=b.Vertices[4]=Math.Max(.03,Math.Min(.97,x));
                    if(j==4||j==6)b.Vertices[5]=b.Vertices[7]=Math.Max(.03,Math.Min(.97,y));
                }else{b.Vertices[j]=x;b.Vertices[j+1]=y;}
            }else if(grip>=0)Resize(b,grip,to-from,Math.Max(1,view.Step));
            else{
                b.X+=Snap(to.X-from.X);b.Y+=Snap(to.Y-from.Y);
                if(magnet) b.Align(plan,Math.Min(25,7/view.Scale));
                b.Clamp(plan);
            }
            return b;
        }
    }
}
