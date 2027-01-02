using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Orchard
{
    sealed partial class App
    {
        // Keep this projection independent of the selected orchard layer (GURS or XYZ).
        static Point RadarWorld(double lon,double lat){
            return new Point((lon+180)/360,(1-Math.Log(Math.Tan(Math.PI/4+lat*Math.PI/360))/Math.PI)/2);
        }

        sealed class RadarMap
        {
            // INCA uses these corrected OpenLayers bounds for the si0zm overlay.
            static readonly Point nw=RadarWorld(12.1,47.407),se=RadarWorld(17.44,44.657);
            // The ARSO raster includes a curved red outline just inside its georeferenced edges.
            // Keep the viewport inside that outline while retaining the original overlay registration.
            static readonly Point innerNw=new Point(nw.X+(se.X-nw.X)*.035,nw.Y+(se.Y-nw.Y)*.02);
            static readonly Point innerSe=new Point(se.X-(se.X-nw.X)*.035,se.Y-(se.Y-nw.Y)*.02);
            static readonly Point start=new Point((nw.X+se.X)/2,(nw.Y+se.Y)/2);
            readonly Canvas view=new Canvas{Name="RadarMap",Background=Brushes.Gainsboro,ClipToBounds=true,Cursor=Cursors.Hand};
            readonly Canvas tiles=new Canvas();
            readonly Canvas previous=new Canvas{IsHitTestVisible=false};
            int tileZoom=-1;
            double priorScale,lastDrawScale;
            Point priorOrigin,tileOrigin;
            public readonly Image Layer=new Image{Name="RadarImage",Stretch=Stretch.Fill,Opacity=.73,IsHitTestVisible=false};
            readonly Dictionary<string,Image> visible=new Dictionary<string,Image>();
            readonly DispatcherTimer settle=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(220)};
            readonly TextBlock warning;
            readonly App app;
            readonly FrameworkElement pin;
            readonly Point location;
            CancellationTokenSource batch;
            Point center=start,drag;
            double magnification=1;
            double Scale {get{return FitScale(view.ActualWidth,view.ActualHeight)*magnification;}}
            static double FitScale(double width,double height){
                return Math.Max(width/(innerSe.X-innerNw.X),height/(innerSe.Y-innerNw.Y));
            }
            static double ClampAxis(double center,double low,double high,double half){
                if(2*half>=high-low)return (low+high)/2;
                return Math.Max(low+half,Math.Min(high-half,center));
            }
            static Point ClampCenter(Point value,double width,double height,double scale){
                return new Point(ClampAxis(value.X,innerNw.X,innerSe.X,width/(2*scale)),
                                 ClampAxis(value.Y,innerNw.Y,innerSe.Y,height/(2*scale)));
            }
            static double StepMagnification(double current,int step,double fit){
                return Math.Max(1,Math.Min(Math.Max(1,256.0*(1<<12)/fit),current*Math.Pow(1.5,step)));
            }
            public static void CheckExtent(Action<bool,string> check){
                foreach(var size in new[]{new Size(1338,888),new Size(900,600),new Size(600,900),new Size(1600,700)}){
                    double fit=FitScale(size.Width,size.Height);
                    var center=ClampCenter(start,size.Width,size.Height,fit);
                    double w=(innerSe.X-innerNw.X)*fit,h=(innerSe.Y-innerNw.Y)*fit;
                    check(w>=size.Width-1e-6&&h>=size.Height-1e-6&&
                          (Math.Abs(w-size.Width)<1e-6||Math.Abs(h-size.Height)<1e-6)&&
                          (center-start).Length<1e-9,"Radar initial view fills viewport inside the red outline");
                    check(StepMagnification(1,-1,fit)==1&&StepMagnification(1,1,fit)>1&&
                          StepMagnification(1.5,-1,fit)==1,"Radar cannot zoom out below coverage");
                    double zoomed=fit*8;
                    var edge=ClampCenter(se,size.Width,size.Height,zoomed);
                    check(edge.X+size.Width/(2*zoomed)<=innerSe.X+1e-8&&
                          edge.Y+size.Height/(2*zoomed)<=innerSe.Y+1e-8,"Radar pan remains within coverage when zoomed");
                }
            }
            Point Mid {get{return new Point(view.ActualWidth/2,view.ActualHeight/2);}}
            Point Screen(Point p){return Mid+(p-center)*Scale;}

            public RadarMap(App owner,DockPanel body){
                app=owner;
                var area=new Grid{Margin=new Thickness(0,6,0,4)};
                body.Children.Add(area);
                area.Children.Add(view);
                view.Children.Add(previous);
                view.Children.Add(tiles);
                view.Children.Add(Layer);
                Point pos;
                if(WeatherCoord(app.weatherKey,out pos)){
                    location=RadarWorld(pos.X,pos.Y);
                    pin=new System.Windows.Shapes.Ellipse{Width=15,Height=15,Fill=Brushes.Crimson,Stroke=Brushes.White,
                        StrokeThickness=3,ToolTip=H("Weather location","Vremenska lokacija","Wetterstandort")};
                    view.Children.Add(pin);
                }
                var credit=new TextBlock{Background=Brushes.White,Padding=new Thickness(5,2,5,2),FontSize=11,
                    VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Right};
                var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("© OpenStreetMap contributors")){Foreground=Brushes.DarkSlateGray};
                link.Click+=(s,e)=>app.OpenLink("https://www.openstreetmap.org/copyright");
                credit.Inlines.Add(link);area.Children.Add(credit);
                warning=app.HT("",12);
                warning.Background=app.theme["Paper"];
                warning.VerticalAlignment=VerticalAlignment.Bottom;warning.HorizontalAlignment=HorizontalAlignment.Left;
                area.Children.Add(warning);
                view.SizeChanged+=(s,e)=>Draw();
                view.MouseWheel+=(s,e)=>{Zoom(Math.Sign(e.Delta),e.GetPosition(view));e.Handled=true;};
                view.MouseLeftButtonDown+=(s,e)=>{drag=e.GetPosition(view);view.CaptureMouse();e.Handled=true;};
                view.MouseMove+=(s,e)=>{
                    if(!view.IsMouseCaptured)return;
                    Point p=e.GetPosition(view);
                    center-=(p-drag)/Scale;drag=p;Draw();
                };
                view.MouseLeftButtonUp+=(s,e)=>view.ReleaseMouseCapture();
                settle.Tick+=(s,e)=>{settle.Stop();RequestTiles();};
            }

            void Zoom(int step,Point anchor){
                if(view.ActualWidth<=0||view.ActualHeight<=0)return;
                double next=StepMagnification(magnification,step,FitScale(view.ActualWidth,view.ActualHeight));
                if(next==magnification)return;
                Point focus=center+(anchor-Mid)/Scale;
                magnification=next;
                center=focus-(anchor-Mid)/Scale;
                Draw();
            }
            static void At(UIElement el,Point p){
                Canvas.SetLeft(el,p.X);Canvas.SetTop(el,p.Y);
            }
            void Draw(){
                if(view.ActualWidth<=0 || view.ActualHeight<=0)return;
                magnification=StepMagnification(magnification,0,FitScale(view.ActualWidth,view.ActualHeight));
                center=ClampCenter(center,view.ActualWidth,view.ActualHeight,Scale);
                int zoom=Math.Max(0,Math.Min(12,(int)Math.Round(Math.Log(Scale/256.0,2))));
                double tileSize=Scale/(1<<zoom);
                Point corner=Screen(nw);
                At(Layer,corner);
                Layer.Width=(se.X-nw.X)*Scale;Layer.Height=(se.Y-nw.Y)*Scale;
                if(pin!=null)At(pin,Screen(location)-new Vector(7.5,7.5));
                // Keep the last map beneath the tiles of the new zoom level until they arrive.
                if(tileZoom!=zoom){
                    if(visible.Values.Any(img=>img.Source!=null)){
                        previous.Children.Clear();
                        priorScale=lastDrawScale;
                        priorOrigin=tileOrigin;
                        foreach(var img in visible.Values.Where(img=>img.Source!=null)){
                            var copy=new Image{Source=img.Source,Width=img.Width,Height=img.Height,Stretch=Stretch.Fill};
                            At(copy,new Point(Canvas.GetLeft(img),Canvas.GetTop(img)));
                            previous.Children.Add(copy);
                        }
                    }
                    tileZoom=zoom;
                }
                if(previous.Children.Count!=0){
                    double ratio=Scale/priorScale;
                    previous.RenderTransform=new ScaleTransform(ratio,ratio);
                    At(previous,Screen(priorOrigin));
                }
                tileOrigin=new Point(center.X-Mid.X/Scale,center.Y-Mid.Y/Scale);
                var required=new HashSet<string>();
                Point origin=Screen(new Point());
                int x0=(int)Math.Floor(-origin.X/tileSize),y0=(int)Math.Floor(-origin.Y/tileSize);
                for(int y=y0;origin.Y+tileSize*y<view.ActualHeight;y++)
                    for(int x=x0;origin.X+tileSize*x<view.ActualWidth;x++){
                        string path=String.Format(Inv,"{0}/{1}/{2}.png",zoom,x,y);
                        required.Add(path);
                        Image image;
                        if(!visible.TryGetValue(path,out image)){
                            image=new Image{Width=256,Height=256,Stretch=Stretch.Fill};
                            visible.Add(path,image);tiles.Children.Add(image);
                        }
                        image.Width=tileSize;image.Height=tileSize;
                        At(image,new Point(origin.X+tileSize*x,origin.Y+tileSize*y));
                    }
                foreach(var path in visible.Keys.Where(k=>!required.Contains(k)).ToArray()){
                    tiles.Children.Remove(visible[path]);visible.Remove(path);
                }
                lastDrawScale=Scale;
                settle.Stop();settle.Start();
            }
            public void Stop(){
                settle.Stop();
                if(batch!=null){batch.Cancel();batch=null;}
            }
            public async void RequestTiles(){
                Stop();
                batch=new CancellationTokenSource();
                var token=batch.Token;
                var services=new MapTiles.Batch();
                var pending=visible.Where(k=>k.Value.Source==null).ToArray();
                await Task.WhenAll(pending.Select(async item=>{
                    try{
                        var src=await Task.Run(()=>MapTiles.Load(item.Key,token,null,services),token);
                        if(!token.IsCancellationRequested)item.Value.Source=src;
                    }catch(Exception){ /* Retry missing tiles on the next minute tick. */ }
                }));
                if(!token.IsCancellationRequested){
                    bool missing=visible.Values.Any(x=>x.Source==null);
                    if(!missing)previous.Children.Clear();
                    warning.Text=missing?Lang.T("Map incomplete. Check your connection."):"";
                }
            }
        }
        [DataContract]
        sealed class RadarFrame{
            [DataMember] public string mode{get;set;}
            [DataMember] public string path{get;set;}
            [DataMember] public string date{get;set;}
            [DataMember] public string bbox{get;set;}
            internal DateTime Time;
            internal ImageSource Picture;
        }
        static HttpWebResponse RadarGet(string path){
            var req=(HttpWebRequest)WebRequest.Create("https://meteo.arso.gov.si"+path);
            req.Timeout=req.ReadWriteTimeout=12000;
            req.Headers[HttpRequestHeader.AcceptEncoding]="identity";
            req.AllowAutoRedirect=false;
            req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            return (HttpWebResponse)req.GetResponse();
        }
        static RadarFrame[] RadarTimes(){
            RadarFrame[] frames;
            using(var res=RadarGet("/uploads/probase/www/nowcast/inca/inca_si0zm_data.json"))
            using(var stream=res.GetResponseStream())
                frames=(RadarFrame[])new DataContractJsonSerializer(typeof(RadarFrame[])).ReadObject(stream);
            var available=frames.Where(x=>x!=null && x.mode=="ANL" && x.bbox=="44.67,12.1,47.42,17.44"
                && System.Text.RegularExpressions.Regex.IsMatch(x.path??"",@"^/uploads/probase/www/nowcast/inca/inca_si0zm_[0-9+_-]+\.png$"))
                .OrderBy(x=>x.date,StringComparer.Ordinal).ToArray();
            if(available.Length==0)throw new InvalidDataException();
            foreach(var frame in available)
                frame.Time=DateTime.ParseExact(frame.date,"yyyyMMddHHmm",Inv,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal);
            return available;
        }
        static BitmapImage ReadRadar(RadarFrame f){
            using(var res=RadarGet(f.path))
            using(var input=res.GetResponseStream())
            using(var stream=new MemoryStream()){
                input.CopyTo(stream);stream.Position=0;
                var image=new System.Windows.Media.Imaging.BitmapImage();
                image.BeginInit();image.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                image.StreamSource=stream;image.EndInit();image.Freeze();return image;
            }
        }

        static int RadarIndex(DateTime[] times,DateTime? selected){
            if(!selected.HasValue)return times.Length-1;
            int index=Array.BinarySearch(times,selected.Value);
            return index>=0?index:Math.Max(0,~index-1);
        }

        void ShowRadar(){
            if(!RadarAvailable(weatherKey))return;
            var panel=new DockPanel();
            var size=WeatherMapSize(Dialogs.AvailableSize(win));
            var source=HT(H("Source","Vir","Quelle")+": ARSO meteo.si",12,"SummaryFooterText");
            source.Margin=new Thickness(0);
            var dialog=Dialogs.Frame(win,H("Precipitation radar","Radarska slika padavin","Niederschlagsradar"),
                panel,size.Width,win.Resources,source);
            dialog.SizeToContent=SizeToContent.Manual;
            dialog.Height=size.Height;
            var radarPanel=(DockPanel)panel.Parent;
            radarPanel.Margin=new Thickness(8,6,8,4);
            ((DockPanel)radarPanel.Children[0]).Margin=new Thickness(0,0,0,3);
            var header=new DockPanel();
            var stamp=HT(H("Observation","Posnetek","Aufnahme"),15,"Green",true);
            var status=HT("",12);
            var cycle=new RadarProgress{Name="RadarRefreshProgress",Margin=new Thickness(5,0,0,0)};
            var observation=new StackPanel{Orientation=Orientation.Horizontal};
            observation.Children.Add(stamp);observation.Children.Add(cycle);
            DockPanel.SetDock(status,Dock.Right);header.Children.Add(status);header.Children.Add(observation);
            DockPanel.SetDock(header,Dock.Top);panel.Children.Add(header);

            var row=new Grid{Height=42};
            var ticks=new Canvas{IsHitTestVisible=false};
            var line=new Slider{Name="RadarTime",Minimum=0,Maximum=0,IsEnabled=false,SmallChange=1,LargeChange=1,
                TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=false,
                Template=(ControlTemplate)win.FindResource("RadarTimeline"),VerticalAlignment=VerticalAlignment.Top};
            System.Windows.Automation.AutomationProperties.SetName(line,H("Observation time","Čas meritve","Messzeit"));
            row.Children.Add(ticks);
            row.Children.Add(line);
            DockPanel.SetDock(row,Dock.Bottom);panel.Children.Add(row);
            var map=new RadarMap(this,panel);

            var timer=new DispatcherTimer{Interval=RadarProgress.Period};
            RadarFrame[] frames=new RadarFrame[0];
            Action drawTimes=()=>{
                ticks.Children.Clear();
                double width=ticks.ActualWidth;
                if(width<60 || frames.Length==0)return;
                int end=frames.Length-1;
                double previous=-60;
                for(int i=0;i<=end;i++){
                    var time=frames[i].Time.ToLocalTime();
                    double x=8+(width-16)*i/Math.Max(1,end);
                    bool major=i==0 || i==end || time.Minute%30==0;
                    var mark=new Border{Width=1,Height=major?11:5,Background=theme[major?"Text":"Muted"]};
                    Canvas.SetLeft(mark,x);Canvas.SetTop(mark,15);
                    ticks.Children.Add(mark);
                    if(!major)continue;
                    var label=new TextBlock{Text=time.ToString("HH:mm",Inv),FontSize=13,Foreground=theme["Text"],
                        Width=48,TextAlignment=TextAlignment.Center};
                    double left=Math.Max(0,Math.Min(width-48,x-24));
                    if(left<previous+52 || (i>0 && i<end && left>width-100))continue;
                    Canvas.SetLeft(label,left);Canvas.SetTop(label,24);
                    ticks.Children.Add(label);
                    previous=left;
                }
            };
            ticks.SizeChanged+=(s,e)=>drawTimes();
            RadarFrame selected=null,displayed=null;
            bool updating=false,checking=false,closed=false;
            var pending=new HashSet<RadarFrame>();
            var failed=new HashSet<RadarFrame>();
            var progress=HT("",12);
            DockPanel.SetDock(progress,Dock.Right);
            header.Children.Insert(1,progress);

            Action present=()=>{
                if(selected.Picture!=null && selected!=displayed){
                    // Swap complete, frozen images in one UI turn. Keep the last good
                    // frame and its own timestamp visible during slow or failed loads.
                    displayed=selected;
                    map.Layer.Source=displayed.Picture;
                    stamp.Text=H("Observation","Posnetek","Aufnahme")+"   "+displayed.Time.ToLocalTime().ToString("dd.MM.yyyy HH:mm zzz");
                }
                int loaded=frames.Count(x=>x.Picture!=null);
                progress.Text=loaded==frames.Length?"":H("Loaded","Naloženo","Geladen")+" "+loaded+"/"+frames.Length+"   ";
                if(failed.Contains(selected))
                    progress.Text=selected.Time.ToLocalTime().ToString("HH:mm")+" · "+H("Unavailable","Ni na voljo","Nicht verfügbar")+"   ";
            };

            // Two bounded workers share the current time window on the dispatcher.
            // A scrub to a missing frame takes priority over background preloading.
            int workers=0;
            Action preload=async ()=>{
                if(workers>=2)return;
                workers++;
                try{
                    Func<RadarFrame,bool> needed=x=>x.Picture==null && !pending.Contains(x) && !failed.Contains(x);
                    while(!closed){
                        var frame=needed(selected)?selected:frames.LastOrDefault(needed);
                        if(frame==null)return;
                        pending.Add(frame);
                        try{frame.Picture=await Task.Run(()=>ReadRadar(frame));}
                        catch(Exception){failed.Add(frame);}
                        finally{pending.Remove(frame);}
                        if(!closed)present();
                    }
                }finally{workers--;}
            };
            Action select=()=>{
                selected=frames[(int)line.Value];
                present();
            };
            line.ValueChanged+=(s,e)=>{if(!updating)select();};
            Action refresh=async ()=>{
                if(closed || checking)return;
                checking=true;
                try{
                    var next=await Task.Run(()=>RadarTimes());
                    if(closed)return;
                    // Retain already decoded frames, and follow new arrivals only at the live end.
                    DateTime? keep=selected!=null && selected!=frames.Last()?(DateTime?)selected.Time:null;
                    for(int i=0;i<next.Length;i++){
                        var entry=next[i];
                        next[i]=frames.FirstOrDefault(x=>x.path==entry.path)??entry;
                    }
                    frames=next;
                    updating=true;
                    line.Maximum=frames.Length-1;
                    line.Value=RadarIndex(frames.Select(x=>x.Time).ToArray(),keep);
                    line.IsEnabled=frames.Length>1;
                    updating=false;
                    drawTimes();
                    status.Text=DateTime.UtcNow-frames.Last().Time>TimeSpan.FromMinutes(20)
                        ?H("Older image","Starejša slika","Älteres Bild"):"";
                    failed.Clear();
                    select();
                    preload();
                    preload();
                }catch(Exception){
                    status.Text=H("Radar update failed","Osvežitev radarja ni uspela","Radaraktualisierung fehlgeschlagen");
                }finally{checking=false;updating=false;}
            };
            // The refresh timer owns each revolution, even if ARSO has no new frame.
            Action checkRadar=()=>{cycle.StartCycle();refresh();};
            timer.Tick+=(s,e)=>{checkRadar();map.RequestTiles();};
            dialog.Loaded+=(s,e)=>{timer.Start();checkRadar();};
            dialog.Closed+=(s,e)=>{closed=true;timer.Stop();cycle.StopCycle();map.Stop();};
            dialog.ShowDialog();
        }
    }
}
