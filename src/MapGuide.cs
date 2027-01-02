using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Orchard
{
    sealed partial class App
    {
        MapGuide guide;

        // A visual between the imagery and the plant pins. No hit testing or tile requests.
        sealed class MapGuide : FrameworkElement
        {
            readonly App app;
            public MapGuide(App owner){
                app=owner;
                IsHitTestVisible=false;
                Name="MapGuide";
            }
            sealed class BorderPart {
                public Point[] Points;
                public Rect Bounds;
            }
            sealed class Label {
                public Point Point;
                public string Name;
                public string[] Country;
                public int Zoom,Population;
                public bool InSlovenia;
            }
            sealed class Atlas {
                public readonly List<BorderPart> Borders=new List<BorderPart>();
                public readonly List<Label> Countries=new List<Label>();
                public readonly Dictionary<int,List<Label>> Towns=new Dictionary<int,List<Label>>();

                // Cull short runs against the viewport before projecting individual vertices.
                void Path(Point[] points){
                    for(int i=0;i<points.Length-1;i+=64){
                        var run=new Point[Math.Min(65,points.Length-i)];
                        Array.Copy(points,i,run,0,run.Length);
                        Rect bounds=Rect.Empty;
                        foreach(var p in run)bounds.Union(p);
                        Borders.Add(new BorderPart{Points=run,Bounds=bounds});
                    }
                }
                static Point ParsePoint(string pair){
                    var xy=pair.Split(',');
                    return new Point(double.Parse(xy[0],Inv),double.Parse(xy[1],Inv));
                }
                public void ReadBorders(){
                    using(var file=typeof(App).Assembly.GetManifestResourceStream("MapGuide.txt.gz"))
                    using(var zip=new GZipStream(file,CompressionMode.Decompress))
                    using(var reader=new StreamReader(zip)){
                        string line;
                        while((line=reader.ReadLine())!=null){
                            if(line.IndexOf('\t')<0){Path(line.Split(' ').Select(ParsePoint).ToArray());continue;}
                            var f=line.Split('\t');
                            Countries.Add(new Label{Zoom=int.Parse(f[0],Inv),Point=new Point(double.Parse(f[1],Inv),double.Parse(f[2],Inv)),
                                Country=new[]{f[3],f[4],f[5]},InSlovenia=f[3]=="Slovenia"});
                        }
                    }
                    Countries.Sort((a,b)=>a.Zoom.CompareTo(b.Zoom));
                    var slovenia=Regions.SloveniaOutline;
                    Path(slovenia.Concat(new[]{slovenia[0]}).ToArray());
                }
                public void ReadTowns(string[] lines){
                    foreach(string line in lines){
                        var f=line.Split('\t');
                        if(f[1]!="0")continue; // Alias rows are for search only.
                        int population=int.Parse(f[2],Inv);
                        var p=new Point(double.Parse(f[6],Inv),double.Parse(f[5],Inv));
                        int key=Cell(p.Y)*360+Cell(p.X);
                        List<Label> towns;
                        if(!Towns.TryGetValue(key,out towns))Towns.Add(key,towns=new List<Label>());
                        towns.Add(new Label{Point=p,Name=f[3],Population=population,InSlovenia=f[4].EndsWith("Slovenia",StringComparison.Ordinal)});
                    }
                    foreach(var towns in Towns.Values)towns.Sort(BySize);
                }
                static int Cell(double degrees){return (int)Math.Floor(degrees/2);}
                static int BySize(Label a,Label b){
                    int result=b.Population.CompareTo(a.Population);
                    return result==0?String.CompareOrdinal(a.Name,b.Name):result;
                }
                static readonly int[] minimum={0,0,0,0,4000000,1000000,200000,55000,20000,5000,1400,450};
                public List<Label> VisibleTowns(Rect view,int zoom){
                    int limit=zoom<minimum.Length?minimum[zoom]:0;
                    var visible=new List<Label>();
                    for(int y=Cell(view.Top);y<=Cell(view.Bottom);y++)
                        for(int x=Cell(view.Left);x<=Cell(view.Right);x++){
                            List<Label> towns;
                            if(!Towns.TryGetValue(y*360+x,out towns))continue;
                            foreach(var t in towns){
                                if(t.Population<limit)break;
                                if(view.Contains(t.Point))visible.Add(t);
                            }
                        }
                    visible.Sort(BySize);
                    return visible;
                }
            }

            static readonly Lazy<Task<Atlas>> data=new Lazy<Task<Atlas>>(()=>Task.Run(async ()=>{
                var atlas=new Atlas();
                atlas.ReadBorders();
                atlas.ReadTowns(await Place.Rows.ConfigureAwait(false));
                return atlas;
            }));
            Atlas atlas;
            bool started;
            async void LoadAtlas(){
                started=true;
                try{atlas=await data.Value;InvalidateVisual();}
                catch(Exception ex){System.Diagnostics.Trace.WriteLine(ex);}
            }

            static Pen Outline(Color color,double thickness){
                var pen=new Pen(new SolidColorBrush(color),thickness){LineJoin=PenLineJoin.Round};
                pen.Freeze();
                return pen;
            }
            static readonly Pen edge=Outline(Color.FromArgb(205,19,25,30),3.5);
            static readonly Pen line=Outline(Color.FromRgb(255,221,142),1.55);
            static readonly Pen halo=Outline(Color.FromArgb(225,14,24,31),3);
            static readonly Brush countryInk=new SolidColorBrush(Color.FromRgb(255,239,197));
            static readonly Typeface type=new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal);
            readonly Dictionary<string,Geometry> lettering=new Dictionary<string,Geometry>();
            readonly List<Rect> occupied=new List<Rect>();
            double pixelsPerDip;
            void WriteLabel(DrawingContext dc,Label item,Point pin){
                bool country=item.Country!=null;
                string name=country?item.Country[Lang.Code=="sl"?1:Lang.Code=="de"?2:0].ToUpper(Lang.Culture):item.Name;
                double size=country?15:item.Population>=50000?13:12;
                string key=size.ToString(Inv)+name;
                Geometry glyphs;
                if(!lettering.TryGetValue(key,out glyphs)){
                    var text=new FormattedText(name,Lang.Culture,FlowDirection.LeftToRight,type,size,Brushes.White,pixelsPerDip);
                    glyphs=text.BuildGeometry(new Point());
                    glyphs.Freeze();
                    if(lettering.Count>=500)lettering.Clear();
                    lettering[key]=glyphs;
                }
                Rect ink=glyphs.Bounds;
                if(ink.IsEmpty)return;
                double x=country?pin.X-ink.Width/2:pin.X+6;
                double y=pin.Y-ink.Height/2;
                Rect box=new Rect(x,y,ink.Width,ink.Height);
                box.Union(pin);box.Inflate(5,country?3:5);
                // Nearby country anchors can conflict even when both names fit on the map.
                if(country && occupied.Any(other=>other.IntersectsWith(box))){
                    double shift=occupied.First(other=>other.IntersectsWith(box)).Top<box.Top?9:-9;
                    box.Offset(0,shift);y+=shift;
                }
                if(box.Left<0||box.Top<0||box.Right>ActualWidth||box.Bottom>ActualHeight)return;
                foreach(var other in occupied)if(other.IntersectsWith(box))return;
                occupied.Add(box);
                if(!country)dc.DrawEllipse(Brushes.White,edge,pin,3.2,3.2);
                dc.PushTransform(new TranslateTransform(x-ink.X,y-ink.Y));
                dc.DrawGeometry(null,halo,glyphs);
                dc.DrawGeometry(country?countryInk:Brushes.White,null,glyphs);
                dc.Pop();
            }

            protected override void OnRender(DrawingContext dc){
                if(!app.online||app.layer==Layer.Streets||ActualWidth<1||ActualHeight<1)return;
                if(!started)LoadAtlas();
                if(atlas==null)return;
                var frame=new Rect(RenderSize);
                var view=new Rect(app.FromScreen(frame.TopLeft),app.FromScreen(frame.BottomRight));
                if(app.aerial){
                    view.Union(app.FromScreen(frame.TopRight));view.Union(app.FromScreen(frame.BottomLeft));
                    view.Inflate(.02,.02);
                    view.Intersect(new Rect(11,43,8,6));
                }else view.Intersect(new Rect(-180,-85.052,360,170.104));
                if(view.IsEmpty)return;
                var geometry=new StreamGeometry();
                using(var path=geometry.Open()){
                    foreach(var run in atlas.Borders){
                        if(!run.Bounds.IntersectsWith(view))continue;
                        var last=app.ToScreen(run.Points[0]);
                        path.BeginFigure(last,false,false);
                        for(int i=1;i<run.Points.Length;i++){
                            var at=app.ToScreen(run.Points[i]);
                            if(i+1<run.Points.Length && (at-last).LengthSquared<.65)continue;
                            path.LineTo(at,true,true);
                            last=at;
                        }
                    }
                }
                geometry.Freeze();
                dc.DrawGeometry(null,edge,geometry);
                dc.DrawGeometry(null,line,geometry);

                double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
                if(pixelsPerDip!=dpi){pixelsPerDip=dpi;lettering.Clear();}
                occupied.Clear();
                foreach(Canvas marker in app.markers.Children){
                    var rect=new Rect(Canvas.GetLeft(marker),Canvas.GetTop(marker),marker.Width,marker.Height);
                    if(frame.IntersectsWith(rect))occupied.Add(rect);
                }
                if(app.level<=7)foreach(var c in atlas.Countries)
                    if(c.Zoom<=app.level && view.Contains(c.Point) && (!app.aerial || c.InSlovenia))WriteLabel(dc,c,app.ToScreen(c.Point));
                if(app.level>=4)foreach(var town in atlas.VisibleTowns(view,app.level))
                    if(!app.aerial || town.InSlovenia)WriteLabel(dc,town,app.ToScreen(town.Point));
            }
        }
    }
}
