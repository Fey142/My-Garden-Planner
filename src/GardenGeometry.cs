using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Orchard
{
    public sealed partial class GardenBed
    {
        // Stable file values. Old plans used only Round, so zero also supports legacy ovals.
        public int Shape, Angle;
        public bool Locked;
        public double[] Vertices;
        internal bool EqualSides { get { return Shape==1 || Shape==2; } }
        internal bool Oval { get { return Shape==2 || Shape==3 || (Shape==0 && Round); } }
        internal Point Centre { get { return new Point(X+Width*.5,Y+Height*.5); } }
        internal GardenBed Copy(){
            var b=(GardenBed)MemberwiseClone();
            if(Vertices!=null)b.Vertices=(double[])Vertices.Clone();
            return b;
        }
        internal void SetShape(int shape){
            Shape=shape;Round=shape==2||shape==3;
            Vertices=shape==4?new double[]{0,0,.4,0,.4,.55,1,.55,1,1,0,1}:
                shape==5?new double[]{0,.25,.35,0,1,.1,.92,.75,.6,1,0,.85}:null;
            if(EqualSides)Width=Height=Math.Min(Width,Height);
        }
        internal static Vector Turn(Vector v,int angle){
            double a=angle*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
            return new Vector(c*v.X-s*v.Y,s*v.X+c*v.Y);
        }
        internal Point Vertex(int i,Rect r){
            return new Point(r.X+Vertices[i*2]*r.Width,r.Y+Vertices[i*2+1]*r.Height);
        }
        internal Geometry Outline(Rect r){
            if(Oval)return new EllipseGeometry(r);
            if(Vertices==null)return new RectangleGeometry(r);
            var g=new StreamGeometry();
            using(var ctx=g.Open()){
                ctx.BeginFigure(Vertex(0,r),true,true);
                for(int i=1;i<Vertices.Length/2;i++)ctx.LineTo(Vertex(i,r),true,false);
            }
            return g;
        }
        internal Geometry Footprint(){
            var g=Outline(Bounds);
            if(Angle!=0)g.Transform=new RotateTransform(Angle,Centre.X,Centre.Y);
            return g;
        }
        // Fit whole crop symbols inside curved or concave beds in local coordinates.
        // Cap the sampling grid even for a long narrow bed at high magnification.
        internal List<Rect> CropSlots(Rect r,int count){
            var slots=new List<Rect>();
            double fraction=Math.Max(.15,Area/(Width*(double)Height));
            double pitch=Math.Sqrt(r.Width*r.Height*fraction/count);
            for(int attempt=0;attempt<5;attempt++,pitch*=.8){
                int cols=(int)Math.Max(1,Math.Min(6*count,Math.Round(r.Width/pitch)));
                int rows=(int)Math.Max(1,Math.Min(6*count,Math.Round(r.Height/pitch)));
                if(cols*rows>Math.Max(128,count*24))break;
                slots.Clear();
                double dx=r.Width/cols,dy=r.Height/rows,radius=Math.Min(dx,dy)*.44;
                for(int row=0;row<rows;row++)for(int col=0;col<cols;col++){
                    var p=new Point(r.Left+(col+.5)*dx,r.Top+(row+.5)*dy);
                    if(Oval){
                        double x=(Math.Abs(p.X-r.Left-r.Width/2)+radius)*2/r.Width;
                        double y=(Math.Abs(p.Y-r.Top-r.Height/2)+radius)*2/r.Height;
                        if(x*x+y*y>1)continue;
                    }else{
                        bool inside=false,near=false;
                        int n=Vertices.Length/2;
                        for(int i=0;i<n;i++){
                            var a=Vertex(i,r);var b=Vertex((i+1)%n,r);
                            var v=b-a;
                            if((a.Y>p.Y)!=(b.Y>p.Y)&&p.X<a.X+v.X*(p.Y-a.Y)/v.Y)inside=!inside;
                            double u=Math.Max(0,Math.Min(1,Vector.Multiply(p-a,v)/v.LengthSquared));
                            if((p-a-u*v).LengthSquared<radius*radius){near=true;break;}
                        }
                        if(!inside||near)continue;
                    }
                    slots.Add(new Rect(p.X-radius,p.Y-radius,2*radius,2*radius));
                }
                if(slots.Count>=count)break;
            }
            if(slots.Count<=count)return slots;
            return Enumerable.Range(0,count).Select(i=>slots[(int)((i+.5)*slots.Count/count)]).ToList();
        }
        internal double Area {
            get {
                if(Vertices==null)return Width*(double)Height*(Oval?Math.PI/4:1);
                double sum=0;
                for(int i=0;i<Vertices.Length;i+=2){
                    int j=(i+2)%Vertices.Length;
                    sum+=Vertices[i]*Vertices[j+1]-Vertices[i+1]*Vertices[j];
                }
                return Math.Abs(sum)*Width*Height*.5;
            }
        }
        static bool Apart(Point a,Point b,Point c,Point d){
            double u=Vector.CrossProduct(b-a,c-a),v=Vector.CrossProduct(b-a,d-a);
            return u*v>0;
        }
        internal bool ValidShape(){
            if(Shape<0||Shape>5||Angle<0||Angle>=360||(EqualSides&&Width!=Height))return false;
            if(Shape<4)return Vertices==null;
            if(Vertices==null||Vertices.Length<6||Vertices.Length>64||Vertices.Length%2!=0||
               (Shape==4&&Vertices.Length!=12)||
               Vertices.Any(n=>Double.IsNaN(n)||n<0||n>1)||Area<1)return false;
            int count=Vertices.Length/2;
            for(int i=0;i<count;i++){
                Point a=Vertex(i,Bounds),b=Vertex((i+1)%count,Bounds);
                if((a-b).Length<1)return false;
                for(int j=i+2;j<count;j++){
                    if(i==0 && j==count-1)continue;
                    Point c=Vertex(j,Bounds),d=Vertex((j+1)%count,Bounds);
                    if(new Rect(a,b).IntersectsWith(new Rect(c,d))&&!Apart(a,b,c,d)&&!Apart(c,d,a,b))return false;
                }
            }
            return true;
        }
        internal bool Fits(GardenPlan p){
            if(X< -50000||Y< -50000||X>p.Width||Y>p.Height||Width<10||Height<10||Width>50000||Height>50000||!ValidShape())return false;
            var r=Footprint().Bounds;
            return r.Left>=-.00001&&r.Top>=-.00001&&r.Right<=p.Width+.00001&&r.Bottom<=p.Height+.00001;
        }
        internal void Clamp(GardenPlan p){
            var r=Footprint().Bounds;
            X+=(int)(r.Left<0?Math.Ceiling(-r.Left-1e-6):Math.Min(0,Math.Floor(p.Width-r.Right+1e-6)));
            Y+=(int)(r.Top<0?Math.Ceiling(-r.Top-1e-6):Math.Min(0,Math.Floor(p.Height-r.Bottom+1e-6)));
        }
        internal bool Overlaps(GardenBed other){
            if(other.Id==Id || (Kind=="path"&&other.Kind=="path"))return false;
            if(Angle==0&&other.Angle==0&&!Bounds.IntersectsWith(other.Bounds))return false;
            var a=Footprint();var b=other.Footprint();
            var common=Rect.Intersect(a.Bounds,b.Bounds);
            return common.Width>0 && common.Height>0 &&
                Geometry.Combine(a,b,GeometryCombineMode.Intersect,null,.01,ToleranceType.Absolute).GetArea()>.001;
        }
        internal void Align(GardenPlan plan,double distance){
            Rect r=Footprint().Bounds;
            double dx=distance,dy=distance;
            foreach(var other in plan.Beds){
                if(other.Id==Id)continue;
                Rect q=other.Footprint().Bounds;
                if(q.Bottom+distance>=r.Top&&q.Top-distance<=r.Bottom)
                    foreach(double x in new[]{q.Left-r.Right,q.Right-r.Left,q.Left-r.Left,q.Right-r.Right})
                        if(Math.Abs(x)<Math.Abs(dx))dx=x;
                if(q.Right+distance>=r.Left&&q.Left-distance<=r.Right)
                    foreach(double y in new[]{q.Top-r.Bottom,q.Bottom-r.Top,q.Top-r.Top,q.Bottom-r.Bottom})
                        if(Math.Abs(y)<Math.Abs(dy))dy=y;
            }
            if(dx!=distance)X+=(int)Math.Round(dx);
            if(dy!=distance)Y+=(int)Math.Round(dy);
        }
    }
}
