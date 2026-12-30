using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Orchard
{
    internal sealed partial class GardenCanvas
    {
        internal bool Rulers=true,Tape;
        internal Point A,B;
        internal int Endpoint;
        internal readonly Dictionary<string,Rect> Targets=new Dictionary<string,Rect>();
        static readonly Brush amber=Ink("FFD08A"),chip=Ink("F21A2426");
        internal Point Screen(Point p){return Origin+new Vector(p.X*Scale,p.Y*Scale);}
        internal string AtLabel(Point p){
            foreach(var pair in Targets)if(pair.Value.Contains(p))return pair.Key;
            return null;
        }
        internal string Distance {get{return ((A-B).Length/100).ToString("0.00",Lang.Code=="en"?CultureInfo.InvariantCulture:CultureInfo.GetCultureInfo("sl-SI"))+" m";}}
        internal void Across(GardenBed b){
            if(b==null){
                A=new Point(Plan.Width*.25,Plan.Height*.5);B=new Point(Plan.Width*.75,Plan.Height*.5);
            }else{
                var axis=GardenBed.Turn(new Vector(b.Width*.5,0),b.Angle);
                A=b.Centre-axis;B=b.Centre+axis;
            }
            Endpoint=0;InvalidateVisual();
        }
        internal void SetEnd(int index,Point screen){
            var p=World(screen);
            int step=Math.Max(1,Step);
            var point=new Point(Math.Max(0,Math.Min(Plan.Width,Math.Round(p.X/step)*step)),
                Math.Max(0,Math.Min(Plan.Height,Math.Round(p.Y/step)*step)));
            if(index==0)A=point;else B=point;
            InvalidateVisual();
        }
        void Chip(DrawingContext dc,string key,string text,Point at,Brush ink){
            var t=new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),12,ink,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            double w=t.Width+14;
            if(key=="H"&&at.X>=0)at.X=Math.Max(w/2+1,at.X);
            var box=new Rect(at.X-w/2,at.Y-11,w,22);
            if(!new Rect(RenderSize).Contains(box)||Targets.Values.Any(r=>r.IntersectsWith(box)))return;
            dc.DrawRoundedRectangle(chip,key==null?null:new Pen(ink,.85),box,6,6);
            dc.DrawText(t,new Point(box.X+7,at.Y-t.Height/2));
            if(key!=null)Targets[key]=box;
        }
        void Dimension(DrawingContext dc,Point a,Point b,string key,string text,Brush brush){
            var d=b-a;
            if(d.Length<32)return;
            var tick=new Vector(-d.Y,d.X);tick.Normalize();tick*=4;
            var pen=new Pen(brush,1);
            dc.DrawLine(pen,a,b);dc.DrawLine(pen,a-tick,a+tick);dc.DrawLine(pen,b-tick,b+tick);
            Chip(dc,key,text,a+d*.5,brush);
        }
        void DrawScale(DrawingContext dc,GardenBed b){
            if(Rulers){
                var o=Origin;double s=Scale,w=Plan.Width*s,h=Plan.Height*s;
                double stride=100;
                while(stride*s<48)stride*=2;
                while(stride*s>145)stride/=2;
                var pen=new Pen(Theme["Muted"],1);
                for(double n=0;n<=Plan.Width;n+=stride){
                    double x=o.X+n*s,y=o.Y+h;
                    if(x<0||x>ActualWidth||y>ActualHeight)continue;
                    dc.DrawLine(pen,new Point(x,y+3),new Point(x,y+7));
                    Label(dc,(n/100).ToString("0.###"),new Point(x,y+20),62);
                }
                for(double n=0;n<=Plan.Height;n+=stride){
                    double x=o.X+w,y=o.Y+n*s;
                    if(y<0||y>ActualHeight||x>ActualWidth)continue;
                    dc.DrawLine(pen,new Point(x+3,y),new Point(x+7,y));
                    Label(dc,(n/100).ToString("0.###"),new Point(x+25,y),53);
                }
                Dimension(dc,o-new Vector(0,27),o+new Vector(w,-27),"W",GardenWorkspace.M(Plan.Width)+" m",Brushes.White);
                Dimension(dc,o-new Vector(22,0),o+new Vector(-22,h),"H",GardenWorkspace.M(Plan.Height)+" m",Brushes.White);
                if(b!=null && b.Width>0 && b.Height>0){
                    var c=Screen(b.Centre);double x=b.Width*s/2,y=b.Height*s/2;
                    Func<double,double,Point> local=(u,v)=>c+GardenBed.Turn(new Vector(u,v),b.Angle);
                    bool edit=!b.Locked&&Ghost==null;
                    double gap=b.Vertices==null?21:30;
                    Dimension(dc,local(-x,y+gap),local(x,y+gap),edit?"w":null,b.Width+" cm",selected);
                    Dimension(dc,local(x+gap,-y),local(x+gap,y),edit?"h":null,b.Height+" cm",selected);
                    var r=b.Footprint().Bounds;
                    // Keep the offset guides near the top and left of the bed
                    // so their badges clear the names in neighboring rows.
                    Point left=Screen(r.TopLeft)+new Vector(0,Math.Min(12,r.Height*s*.15));
                    Point top=Screen(r.TopLeft)+new Vector(Math.Min(14,r.Width*s*.12),0);
                    if(ActualWidth>500&&ActualHeight>300){
                        if(left.X-o.X>74)Dimension(dc,new Point(o.X,left.Y),left,edit?"x":null,Math.Round(r.Left)+" cm",amber);
                        if(top.Y-o.Y>52)Dimension(dc,new Point(top.X,o.Y),top,edit?"y":null,Math.Round(r.Top)+" cm",amber);
                    }
                }
            }
            if(!Tape)return;
            Point a=Screen(A),end=Screen(B);
            dc.DrawLine(new Pen(chip,6),a,end);dc.DrawLine(new Pen(amber,2.5),a,end);
            for(int i=0;i<2;i++){
                var p=i==0?a:end;
                dc.DrawEllipse(chip,new Pen(amber,Endpoint==i?3:1),p,12,12);
                Label(dc,i==0?"A":"B",p,32);
            }
            var mid=a+(end-a)*.5;
            Chip(dc,null,Distance,mid+new Vector(0,mid.Y<50?32:-32),amber);
        }
    }

    internal sealed partial class GardenWorkspace
    {
        int tapeDrag=-1;
        Point oldA,oldB;
        void ScaleTools(){
            ButtonIn(top,L("Arrange","Razporedi","Anordnen"),ArrangeGarden);
            ButtonIn(tools,L("Sizes","Mere","Maße"),()=>{view.Rulers=!view.Rulers;view.InvalidateVisual();Toolbar();},null,false,view.Rulers);
            ButtonIn(tools,L("Measure","Izmeri","Messen"),()=>{
                add=-1;move=false;view.Tape=!view.Tape;
                if(view.Tape)view.Across(bed);
                Refresh();
            },null,false,view.Tape);
        }
        void TapeControls(){
            for(int i=0;i<2;i++){
                int index=i;
                ButtonIn(bottom,i==0?"A":"B",()=>{view.Endpoint=index;view.InvalidateVisual();Footer();},null,false,view.Endpoint==i);
            }
            ButtonIn(bottom,L("Bed width","Širina grede","Beetbreite"),()=>{view.Across(bed);Footer();}).IsEnabled=bed!=null;
            measurement=Text(view.Distance,15);measurement.Foreground=theme["Green"];bottom.Children.Add(measurement);
        }
        void TapeDown(Point pt){
            double da=(pt-view.Screen(view.A)).Length,dbb=(pt-view.Screen(view.B)).Length;
            oldA=view.A;oldB=view.B;
            tapeDrag=Math.Min(da,dbb)>14||da==dbb?view.Endpoint:da<dbb?0:1;
            start=pt;view.CaptureMouse();
            if(Math.Min(da,dbb)>14)view.SetEnd(tapeDrag,pt);
            measurement.Text=view.Distance;
        }
        static void SetOffset(GardenBed b,int x,int y){
            var r=b.Footprint().Bounds;
            b.X+=x-(int)Math.Round(r.Left);b.Y+=y-(int)Math.Round(r.Top);
            if(x==0&&b.Footprint().Bounds.Left<-.00001)b.X++;
            if(y==0&&b.Footprint().Bounds.Top<-.00001)b.Y++;
        }
        void Nudge(int x,int y){
            if(bed==null||bed.Locked)return;
            var b=bed.Copy();
            if(x==0&&y==0){
                Rect r=b.Footprint().Bounds;
                b.X+=(int)Math.Round((plan.Width-r.Left-r.Right)/2);
                b.Y+=(int)Math.Round((plan.Height-r.Top-r.Bottom)/2);
            }else{
                b.X+=x*Math.Max(1,view.Step);b.Y+=y*Math.Max(1,view.Step);
            }
            b.Clamp(plan);
            if(b.Bounds!=bed.Bounds)SaveBed(b);
        }
        void EditMeasure(string key){
            if(key=="W"||key=="H"){
                var gardenFields=new StackPanel();
                var width=Field(gardenFields,L("Width (m)","Širina (m)","Breite (m)"),M(plan.Width));
                var height=Field(gardenFields,L("Length (m)","Dolžina (m)","Länge (m)"),M(plan.Height));
                var focus=key=="W"?width:height;
                focus.Loaded+=(s,e)=>{focus.Focus();focus.SelectAll();};
                gardenFields.Children.Add(Text(L("All beds must remain inside the garden.","Vse grede morajo ostati znotraj vrta.","Alle Beete müssen im Garten bleiben."),13,true));
                Form(L("Garden dimensions","Mere vrta","Gartenmaße"),gardenFields,()=>{
                    var p=plan.Copy();
                    if(!Metres(width.Text,out p.Width)||!Metres(height.Text,out p.Height)||
                       p.Width<100||p.Height<100||p.Beds.Any(bedItem=>!bedItem.Fits(p)))return false;
                    if(!Commit(p,bed==null?Guid.Empty:bed.Id))return false;
                    view.Fit();return true;
                });
                return;
            }
            if(bed==null||bed.Locked)return;
            var body=new StackPanel();
            var bounds=bed.Footprint().Bounds;
            int x=(int)Math.Round(bounds.Left),y=(int)Math.Round(bounds.Top);
            int value=key=="w"?bed.Width:key=="h"?bed.Height:key=="x"?x:y;
            string title=key=="x"?L("From left","Od leve","Von links"):key=="y"?L("From top","Od zgoraj","Von oben"):
                key=="w"?L("Horizontal size","Vodoravna mera","Horizontales Maß"):L("Vertical size","Navpična mera","Vertikales Maß");
            var input=Field(body,title+" (cm)",value.ToString());
            input.Loaded+=(s,e)=>{input.Focus();input.SelectAll();};
            Form(title,body,()=>{
                int n;
                if(!int.TryParse(input.Text,out n)||n<0||n>50000)return false;
                var b=bed.Copy();
                if(key=="x"||key=="y")SetOffset(b,key=="x"?n:x,key=="y"?n:y);
                else{
                    if(n<10)return false;
                    if(key=="w"||b.EqualSides)b.Width=n;
                    if(key=="h"||b.EqualSides)b.Height=n;
                    SetOffset(b,x,y);
                }
                return b.Fits(plan)&&SaveBed(b);
            });
        }
    }
}
