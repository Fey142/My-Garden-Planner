using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Globalization;

namespace Orchard
{
    // Dimensions and positions are centimetres. Never store localized captions or screen coordinates.
    public sealed partial class GardenBed
    {
        public Guid Id=Guid.NewGuid();
        public string Kind, Name="";
        public string CropId,VarietyId,CropLabel,VarietyLabel;
        public int X,Y,Width,Height,Count,HarvestFrom,HarvestTo;
        public bool Round,Planted;
        internal Rect Bounds {get{return new Rect(X,Y,Width,Height);}}
    }

    public sealed class GardenPlan
    {
        public Guid Id=Guid.NewGuid();
        public string Name;
        public int North,Width=950,Height=525;
        public List<GardenBed> Beds=new List<GardenBed>();
        internal GardenPlan Copy() {
            var p=(GardenPlan)MemberwiseClone();
            p.Beds=Beds.Select(b=>b.Copy()).ToList();
            return p;
        }
        internal static readonly string[] Kinds={"tomato","lettuce","carrot","onion","cabbage","pepper","empty","path","house"};
        internal static readonly int[] Counts={8,18,30,30,8,8,0,0,0};
        internal static void Validate(List<GardenPlan> plans) {
            var ids=new HashSet<Guid>();
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if(plans.Count>100 || plans.Any(p=>p==null || p.Id==Guid.Empty || !ids.Add(p.Id) ||
                String.IsNullOrWhiteSpace(p.Name) || p.Name.Length>60 || !names.Add(p.Name.Trim()) ||
                p.North<0 || p.North>=360 || p.Width<100 || p.Height<100 || p.Width>50000 || p.Height>50000 ||
                p.Beds==null || p.Beds.Count>500 || p.Beds.Any(b=>b==null || b.Id==Guid.Empty ||
                !ids.Add(b.Id) || !Kinds.Contains(b.Kind) || b.Name==null || b.Name.Length>60 ||
                !b.Fits(p) || b.Count<0 || b.Count>10000 || b.HarvestFrom<0 || b.HarvestFrom>12 ||
                b.HarvestTo<0 || b.HarvestTo>12 || (b.HarvestFrom==0)!=(b.HarvestTo==0))))
                throw new InvalidDataException(GardenWorkspace.L("Invalid garden layout.","Neveljaven načrt vrta.","Ungültiger Gartenplan."));
        }
        internal static GardenPlan Example() {
            var p=new GardenPlan{Name="Demo"};
            for(int i=0;i<6;i++) p.Beds.Add(new GardenBed{Kind=Kinds[i],X=25+i/3*335,Y=30+i%3*165,
                Width=300,Height=125,Count=Counts[i],Planted=true,
                HarvestFrom=new[]{7,5,7,7,9,7}[i],HarvestTo=new[]{10,6,9,8,10,9}[i]});
            p.Beds.Add(new GardenBed{Kind="house",X=725,Y=30,Width=200,Height=280});
            foreach(int x in new[]{330,665}) p.Beds.Add(new GardenBed{Kind="path",X=x,Y=0,Width=25,Height=525});
            foreach(int y in new[]{162,327}) p.Beds.Add(new GardenBed{Kind="path",X=0,Y=y,Width=y==162?680:950,Height=25});
            return p;
        }
    }

    // One retained drawing for each crop, reused at all zoom levels.
    internal sealed partial class GardenCanvas : FrameworkElement
    {
        internal GardenPlan Plan;
        internal GardenBed Active;
        internal Palette Theme;
        internal bool Labels=true;
        internal int Step=25;
        internal double Zoom=1;
        internal Vector Pan;
        internal GardenBed Ghost;
        internal bool Invalid,Overlap;
        internal static readonly Vector[] Handles={
            new Vector(-1,-1),new Vector(0,-1),new Vector(1,-1),new Vector(1,0),
            new Vector(1,1),new Vector(0,1),new Vector(-1,1),new Vector(-1,0)};
        static Point Handle(GardenBed b,Rect r,int i){
            if(i>=9)return b.Vertex(i-9,r);
            if(i==8)return new Point(r.X+r.Width/2,r.Top-32);
            double off=b.Vertices==null?4:12;
            return new Point(r.X+r.Width/2+Handles[i].X*(r.Width/2+off),r.Y+r.Height/2+Handles[i].Y*(r.Height/2+off));
        }
        internal int Grip(Point pt){
            var b=Active;
            if(b==null||b.Locked)return -1;
            var centre=Origin+new Vector(b.Centre.X*Scale,b.Centre.Y*Scale);
            var p=centre+GardenBed.Turn(pt-centre,-b.Angle);
            Rect r=new Rect(Origin+new Vector(b.X*Scale,b.Y*Scale),new Size(b.Width*Scale,b.Height*Scale));
            double best=9;int grip=-1;
            for(int i=0;i<9+(b.Vertices==null?0:b.Vertices.Length/2);i++){
                if(b.Shape==4&&i>=9&&(i<10||i>12))continue;
                double distance=(p-Handle(b,r,i)).Length;
                if(distance<best){best=distance;grip=i;}
            }
            return grip;
        }
        internal static readonly DrawingImage[] Art=GardenPlan.Kinds.Select(MakeIcon).ToArray();
        static SolidColorBrush Ink(string hex) {
            var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));brush.Freeze();return brush;
        }
        static readonly Brush soil=Ink("533B2C"),grass=Ink("314633"),path=Ink("93826C"),glass=Ink("30584F"),
            frame=Ink("B88959"),metal=Ink("B7DFD1"),selected=Ink("ABD1FF"),grid=Ink("505F45"),caption=Ink("EA182019");
        static readonly DrawingImage neutralCrop=MakeIcon("generic");
        static DrawingImage MakeIcon(string kind) {
            var drawing=new DrawingGroup();
            int i=Array.IndexOf(GardenPlan.Kinds,kind);
            using(var d=drawing.Open()){
                d.DrawRectangle(Brushes.Transparent,null,new Rect(-16,-16,32,32));
                if(i>=6) {
                    var outline=new Pen(Ink(i==8?"B7DFD1":"CBA177"),2);
                    d.DrawRoundedRectangle(Ink(i==8?"386658":i==7?"93826C":"533B2C"),outline,new Rect(-13,-10,26,20),2,2);
                    if(i==8) {d.DrawLine(outline,new Point(0,-10),new Point(0,10));d.DrawLine(outline,new Point(-13,0),new Point(13,0));}
                } else {
                    var fruit=Ink(i<0?"96BD4F":new[]{"EB5239","B6DC58","FF9126","D394CA","97D5B2","FFD24A"}[i]);
                    var edge=new Pen(Ink("29482D"),.6);
                    var shade=Ink(i==4?"4C956B":"538539");
                    var light=Ink(i==4?"86CDA2":"96BD4F");
                    for(int j=0;j<10;j++) {
                        d.PushTransform(new RotateTransform(j*137));
                        d.DrawEllipse(j%2==0?shade:light,edge,new Point(0,j<6?-6:-3),i==3?1.5:i==2?2.3:j<6?5:3.5,j<6?8:5);
                        d.Pop();
                    }
                    for(int j=0;j<(i==0||i==5?3:1);j++){
                        d.PushTransform(new RotateTransform(j*120));
                        int y=i==0||i==5?6:0;
                        d.DrawEllipse(fruit,edge,new Point(0,y),4.8,4.8);
                        d.DrawEllipse(Ink("80FFFFFF"),null,new Point(-1,y-1),1.6,1.6);
                        d.Pop();
                    }
                }
            }
            drawing.Freeze();var icon=new DrawingImage(drawing);icon.Freeze();return icon;
        }
        internal double Scale {get{return Math.Max(.0001,Math.Min((ActualWidth-(Rulers?90:48))/Plan.Width,(ActualHeight-(Rulers?124:78))/Plan.Height))*Zoom;}}
        Point Origin {get{return new Point((ActualWidth-Plan.Width*Scale)/2,(ActualHeight-Plan.Height*Scale)/2)+Pan;}}
        internal Point World(Point p){var v=(p-Origin)/Scale;return new Point(v.X,v.Y);}
        internal GardenBed Hit(Point p){
            var w=World(p);
            return Plan.Beds.LastOrDefault(b=>b.Kind!="path" && b.Footprint().FillContains(w))??
                Plan.Beds.LastOrDefault(b=>b.Kind=="path" && b.Footprint().FillContains(w));
        }
        internal void Magnify(double factor,Point p) {
            var w=World(p);
            Zoom=Math.Min(16,Math.Max(.5,Zoom*factor));
            Pan+=p-(Origin+new Vector(w.X*Scale,w.Y*Scale));
            InvalidateVisual();
        }
        internal void Fit(){Zoom=1;Pan=new Vector();InvalidateVisual();}
        void Label(DrawingContext dc,string text,Point at,double max){
            if(max<30)return;
            var t=new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),13,Brushes.White,VisualTreeHelper.GetDpi(this).PixelsPerDip){MaxTextWidth=max-12,MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis};
            double width=t.Width;
            var pos=new Point(at.X-width/2,at.Y-t.Height/2);
            dc.DrawRoundedRectangle(caption,null,new Rect(pos.X-6,pos.Y-3,width+12,t.Height+6),6,6);
            dc.DrawText(t,pos);
        }
        protected override void OnRender(DrawingContext dc){
            Targets.Clear();
            if(Plan==null || ActualWidth<60 || ActualHeight<90)return;
            double s=Scale;
            var o=Origin;
            var viewport=new Rect(RenderSize);
            dc.DrawRectangle(Theme["Field"],null,viewport);
            dc.DrawRoundedRectangle(grass,new Pen(grid,1),new Rect(o,new Size(Plan.Width*s,Plan.Height*s)),6,6);
            double pitch=Step*s;
            if(pitch>0){
                while(pitch<6)pitch*=2;
                var hair=new Pen(grid,.65);
                for(double x=o.X+pitch;x<Math.Min(ActualWidth,o.X+Plan.Width*s);x+=pitch)
                    dc.DrawLine(hair,new Point(x,o.Y),new Point(x,o.Y+Plan.Height*s));
                for(double y=o.Y+pitch;y<Math.Min(ActualHeight,o.Y+Plan.Height*s);y+=pitch)
                    dc.DrawLine(hair,new Point(o.X,y),new Point(o.X+Plan.Width*s,y));
            }
            foreach(var b in Plan.Beds.Where(x=>Ghost==null||x.Id!=Ghost.Id).OrderBy(x=>x.Kind=="path"?0:1)
                .Concat(Ghost==null?new GardenBed[0]:new[]{Ghost})) {
                var r=new Rect(o.X+b.X*s,o.Y+b.Y*s,b.Width*s,b.Height*s);
                if(b.Angle==0&&!viewport.IntersectsWith(r))continue;
                var centre=new Point(r.X+r.Width/2,r.Y+r.Height/2);
                bool house=b.Kind=="house",walk=b.Kind=="path";
                int kind=Array.IndexOf(GardenPlan.Kinds,b.Kind);
                bool generic=b.CropId!=null&&b.CropId!=b.Kind;
                dc.PushTransform(new RotateTransform(b.Angle,centre.X,centre.Y));
                Geometry shape=b.Outline(r);
                dc.DrawGeometry(walk?path:house?glass:soil,walk?null:new Pen(house?metal:frame,2.5),shape);
                if(kind<6 || house) {
                    int n=house?18:Math.Min(120,b.Count);
                    if(n>0 && !house && (b.Oval||b.Vertices!=null)){
                        if(Math.Min(r.Width,r.Height)>=3)
                            foreach(var slot in b.CropSlots(r,n))if(slot.Width>=3)dc.DrawImage(generic?neutralCrop:Art[kind],slot);
                    }else if(n>0){
                        int cols=house?3:Math.Max(1,Math.Min(n,(int)Math.Round(Math.Sqrt(n*r.Width/r.Height))));
                        int rows=(n+cols-1)/cols;
                        double dx=r.Width/cols,dy=r.Height/rows,size=Math.Min(dx,dy)*.94;
                        dc.PushClip(shape);
                        if(size>=3)for(int j=0;j<n;j++){
                            var rect=new Rect(r.X+(j%cols+.5)*dx-size/2,r.Y+(j/cols+.5)*dy-size/2,size,size);
                            if(b.Angle!=0||rect.IntersectsWith(viewport))dc.DrawImage(generic?neutralCrop:Art[house?j%2:kind],rect);
                        }
                        dc.Pop();
                    }
                }
                if(house){
                    dc.PushClip(shape);
                    dc.DrawRectangle(Ink("506DCBCA"),null,r);
                    var bar=new Pen(metal,1.7);
                    dc.DrawLine(bar,new Point(centre.X,r.Top),new Point(centre.X,r.Bottom));
                    for(int j=1;j<4;j++)dc.DrawLine(bar,new Point(r.Left,r.Top+j*r.Height/4),new Point(r.Right,r.Top+j*r.Height/4));
                    dc.Pop();
                }
                if((b==Ghost||Ghost==null&&b==Active)&&(Invalid||Overlap))dc.DrawGeometry(null,new Pen(Brushes.Salmon,3),shape);
                dc.Pop();
                if(Labels && !Tape && !walk && r.Height>27 && (!Rulers||Active==null||b==Active||ActualWidth>500&&ActualHeight>300)){
                    var at=b.Shape==4?centre+GardenBed.Turn(new Vector(0,.27*r.Height),b.Angle):centre;
                    Label(dc,(b.Locked?"🔒 ":"")+GardenWorkspace.Caption(Plan,b),at,r.Width-4);
                }
            }
            var focus=Tape?null:Ghost??Active;
            if(focus!=null){
                var r=new Rect(o.X+focus.X*s,o.Y+focus.Y*s,focus.Width*s,focus.Height*s);
                dc.PushTransform(new RotateTransform(focus.Angle,r.X+r.Width/2,r.Y+r.Height/2));
                var box=r;box.Inflate(4,4);
                dc.DrawRoundedRectangle(null,new Pen(selected,1.5){DashStyle=DashStyles.Dash},box,3,3);
                if(!focus.Locked){
                    dc.DrawLine(new Pen(selected,1.5),Handle(focus,r,1),Handle(focus,r,8));
                    var border=new Pen(caption,1);
                    for(int i=0;i<9+(focus.Vertices==null?0:focus.Vertices.Length/2);i++){
                        if(focus.Shape==4&&i>=9&&(i<10||i>12))continue;
                        var pt=Handle(focus,r,i);
                        if(i<8)dc.DrawRoundedRectangle(selected,border,new Rect(pt.X-4,pt.Y-4,8,8),1,1);
                        else dc.DrawEllipse(i==8?selected:Brushes.Orange,border,pt,5,5);
                    }
                }
                dc.Pop();
            }
            DrawScale(dc,focus);
            double unit=100;while(unit*s<38)unit*=2;while(unit*s>130)unit/=2;
            double h=ActualHeight-17;
            var pen=new Pen(Theme["Text"],1.5);
            dc.DrawLine(pen,new Point(16,h),new Point(16+unit*s,h));
            foreach(double x in new[]{16,16+unit*s})dc.DrawLine(pen,new Point(x,h-4),new Point(x,h+4));
            Label(dc,(unit/100).ToString("0.####")+" m",new Point(56+unit*s,h),82);
            var north=new Point(ActualWidth-27,24);
            dc.PushTransform(new RotateTransform(Plan.North,north.X,north.Y));
            Label(dc,"↑",north,32);dc.Pop();
            Label(dc,Lang.Code=="sl"?"S":"N",new Point(ActualWidth-53,24),32);
        }
    }
}
