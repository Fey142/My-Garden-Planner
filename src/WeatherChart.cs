using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace Orchard
{
    sealed partial class App
    {
        sealed class EuropeRing
        {
            public string Country;
            public int[] XY;
            public Rect Box;
            public bool Covers(Point p){
                if(!Box.Contains(p))return false;
                double x=p.X*10000,y=p.Y*10000;
                bool inside=false;
                for(int i=0,j=XY.Length-2;i<XY.Length;j=i,i+=2){
                    if((XY[i+1]>y)!=(XY[j+1]>y) &&
                       x<(XY[j]-XY[i])*(y-XY[i+1])/(XY[j+1]-XY[i+1])+XY[i])inside=!inside;
                }
                return inside;
            }
        }
        static readonly Lazy<List<EuropeRing>> europe=new Lazy<List<EuropeRing>>(()=>{
            var result=new List<EuropeRing>();
            using(var file=typeof(App).Assembly.GetManifestResourceStream("WeatherEurope.txt.gz"))
            using(var zip=new GZipStream(file,CompressionMode.Decompress))
            using(var reader=new StreamReader(zip)){
                string line;
                while((line=reader.ReadLine())!=null){
                    var parts=line.Split(' ');
                    var xy=parts.Skip(1).Select(n=>int.Parse(n,Inv)).ToArray();
                    Rect box=Rect.Empty;
                    for(int i=0;i<xy.Length;i+=2)box.Union(new Point(xy[i]/10000.0,xy[i+1]/10000.0));
                    result.Add(new EuropeRing{Country=parts[0],XY=xy,Box=box});
                }
            }
            return result;
        });
        static bool EuropeanForecast(string key){
            Point p;
            if(!WeatherCoord(key,out p)||p.X< -32||p.X>70||p.Y<34||p.Y>82)return false;
            if(RadarAvailable(key))return true;
            foreach(var ring in europe.Value){
                if(!ring.Covers(p))continue;
                // Approximate Europe/Asia divide along the Ural Mountains and river.
                if(ring.Country=="RUS"||ring.Country=="KAZ"){
                    if(p.Y<43)return false;
                    double east=p.Y<51?51.8+(p.Y-47)*.6:p.Y<56?54.2+(p.Y-51):p.Y<62?59.2:59.2+(p.Y-62)*.85;
                    if(p.X>east)return false;
                }
                return true;
            }
            return false;
        }
        static string AnomalyUrl(Point point){
            // Omit run and dtg. WXCharts resolves the most recent available run.
            return "https://www.wxcharts.com/?dataset=ecmwf_op&region=europe&element=2mtemp_anom&meteoModel=ecop&ensModel=eceps&chartRun=0"+
                "&lat="+point.Y.ToString("F2",Inv)+"&lon="+point.X.ToString("F2",Inv);
        }
        static string ChartTitle(){
            return H("2 m temperature anomaly","Temperaturni odklon na višini 2 m","Temperaturabweichung in 2 m Höhe");
        }
        static Size WeatherMapSize(Size available){
            // Header, insets, dates and the localized legend surround the visible 1125 x 740 map.
            double chrome=70+37+4+(Lang.Code=="en"?47:29);
            double width=Math.Min(available.Width-24,18+(Math.Min(1020,available.Height-24)-chrome)*1125/740);
            width=Math.Max(Math.Min(720,available.Width-24),width);
            double height=chrome+(width-18)*740/1125;
            return new Size(width,Math.Min(available.Height-24,Math.Max(510,height)));
        }
        Button ChartButton(){
            var btn=WeatherDialogButton("WeatherChart",ShowWeatherChart);
            btn.ToolTip=ChartTitle()+" · WXCharts";
            System.Windows.Automation.AutomationProperties.SetName(btn,(string)btn.ToolTip);
            var icon=new Canvas{Width=32,Height=32};
            Action<string,Brush,double> line=(data,ink,width)=>icon.Children.Add(new System.Windows.Shapes.Path{
                Data=Geometry.Parse(data),Stroke=ink,StrokeThickness=width,StrokeStartLineCap=PenLineCap.Round,
                StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round});
            line("M7 18 V6 a3.7 3.7 0 0 1 7.4 0 V18 a6.4 6.4 0 1 1 -7.4 0 Z",theme["Green"],2.15);
            line("M10.7 13 V23",theme["Green"],2.5);
            icon.Children.Add(new System.Windows.Shapes.Ellipse{Width=6,Height=6,Margin=new Thickness(7.7,20,0,0),Fill=theme["Green"]});
            line("M22.5 5.5 h6 M25.5 2.5 v6",new SolidColorBrush(Color.FromRgb(255,117,99)),2.1);
            line("M22.5 13 h6",theme["RainBlue"],2.1);
            btn.Content=new Viewbox{Width=25,Height=25,Child=icon};
            return btn;
        }

        void ShowWeatherChart(){
            Point point;
            if(!WeatherCoord(weatherKey,out point)||!EuropeanForecast(weatherKey))return;
            string url=AnomalyUrl(point);
            var available=Dialogs.AvailableSize(win);
            var surface=new Grid{Name="ChartSurface",ClipToBounds=true};
            var status=HT("",12,"Muted");status.Name="ChartStatus";status.Margin=new Thickness(0);
            var open=HB("",()=>OpenLink(url));
            open.Name="ChartOpenBrowser";
            open.ToolTip=H("Open in browser","Odpri v brskalniku","Im Browser öffnen");
            System.Windows.Automation.AutomationProperties.SetName(open,(string)open.ToolTip);
            open.Width=open.Height=open.MinHeight=32;
            open.Padding=new Thickness(0);
            open.Margin=new Thickness(10,0,0,0);
            open.Content=new System.Windows.Shapes.Path{
                Width=17,Height=17,Stretch=Stretch.Uniform,Fill=theme["Green"],
                Data=Geometry.Parse("M0 1 H8 V3 H2 V16 H16 V10 H18 V18 H0 Z "+
                    "M11 0 H19 V8 H17 V3.4 L9.7 10.7 L8.3 9.3 L15.6 2 H11 Z")
            };
            var titleRow=new StackPanel{Orientation=Orientation.Horizontal};
            var size=WeatherMapSize(available);
            var dialog=Dialogs.Frame(win,ChartTitle(),surface,size.Width,win.Resources,status,caption=>{
                titleRow.Children.Add(caption);
                titleRow.Children.Add(open);
                return titleRow;
            });
            // Keep the radar frame and header, but WebView2 needs an opaque native host.
            dialog.AllowsTransparency=false;
            dialog.Background=theme["Paper"];
            dialog.SizeToContent=SizeToContent.Manual;
            var chartPanel=(DockPanel)surface.Parent;
            chartPanel.Margin=new Thickness(8,6,8,4);
            ((DockPanel)chartPanel.Children[0]).Margin=new Thickness(0,0,0,3);
            dialog.Height=size.Height;
            dialog.MinWidth=Math.Min(720,available.Width-24);
            dialog.MinHeight=Math.Min(510,available.Height-32);
            dialog.ResizeMode=ResizeMode.CanResize;
            WindowChrome.SetWindowChrome(dialog,new WindowChrome{
                CaptionHeight=0,GlassFrameThickness=new Thickness(0),
                ResizeBorderThickness=new Thickness(6),UseAeroCaptionButtons=false});
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMinutes(30)};
            CoreWebView2Controller controller=null;
            bool closed=false,loading=false;
            var paper=theme["Paper"].Color;
            Func<Color,string> css=c=>String.Format(Inv,"#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B);
            string palette="--garden-paper:"+css(paper)+";--garden-text:"+css(theme["Text"].Color)+
                ";--garden-tick:"+css(theme["Muted"].Color)+";";
            string script;
            using(var reader=new StreamReader(typeof(App).Assembly.GetManifestResourceStream("WeatherChart.js")))
                script=reader.ReadToEnd().Replace("/* garden palette */",palette)
                    .Replace("/* garden fahrenheit */false",Lang.Code=="en"?"true":"false");
            var unavailable=H("Chart unavailable. Try opening it in your browser.","Karta ni dosegljiva. Poskusi jo odpreti v brskalniku.",
                "Karte nicht verfügbar. Im Browser öffnen.");
            Action layout=()=>{
                if(controller==null || closed || !surface.IsLoaded)return;
                var origin=surface.TranslatePoint(new Point(),dialog);
                var dpi=VisualTreeHelper.GetDpi(surface);
                controller.Bounds=new System.Drawing.Rectangle((int)Math.Round(origin.X*dpi.DpiScaleX),
                    (int)Math.Round(origin.Y*dpi.DpiScaleY),Math.Max(1,(int)Math.Round(surface.ActualWidth*dpi.DpiScaleX)),
                    Math.Max(1,(int)Math.Round(surface.ActualHeight*dpi.DpiScaleY)));
            };
            Action navigate=()=>{
                if(controller==null||closed||loading)return;
                try{controller.CoreWebView2.Navigate(url);}
                catch(Exception){status.Text=unavailable;}
            };
            timer.Tick+=(s,e)=>navigate();
            surface.SizeChanged+=(s,e)=>layout();
            dialog.DpiChanged+=(s,e)=>dialog.Dispatcher.BeginInvoke(layout);
            dialog.LocationChanged+=(s,e)=>{if(controller!=null&&!closed)controller.NotifyParentWindowPositionChanged();};
            dialog.Closed+=(s,e)=>{
                closed=true;timer.Stop();
                if(controller!=null){controller.Close();controller=null;}
            };
            dialog.Loaded+=async (s,e)=>{
                status.Text=H("Loading WXCharts…","Nalagam WXCharts…","WXCharts wird geladen…");
                try{
                    var env=await ClssViewer.CreateEnvironment(Path.Combine(MapTiles.CacheRoot,"WXCharts"));
                    if(closed)return;
                    var host=await env.CreateCoreWebView2ControllerAsync(new WindowInteropHelper(dialog).Handle);
                    if(closed){host.Close();return;}
                    controller=host;
                    host.DefaultBackgroundColor=System.Drawing.Color.FromArgb(paper.R,paper.G,paper.B);
                    layout();host.IsVisible=true;
                    var web=host.CoreWebView2;
                    web.Settings.IsZoomControlEnabled=false;
                    web.Settings.IsPinchZoomEnabled=false;
                    web.Settings.AreHostObjectsAllowed=false;
                    // Accept only a bounded horizontal inset, relative to the WebView viewport.
                    web.Settings.IsWebMessageEnabled=true;
                    web.WebMessageReceived+=(x,y)=>{
                        if(closed||!y.Source.StartsWith("https://www.wxcharts.com/",StringComparison.Ordinal))return;
                        double fraction;
                        if(!double.TryParse(y.WebMessageAsJson,System.Globalization.NumberStyles.Float,Inv,out fraction)
                            ||!(fraction>=0 && fraction<0.5))return;
                        titleRow.Margin=status.Margin=new Thickness(surface.ActualWidth*fraction,0,0,0);
                    };
                    web.Settings.AreDefaultScriptDialogsEnabled=false;
                    web.PermissionRequested+=(x,y)=>y.State=CoreWebView2PermissionState.Deny;
                    web.NewWindowRequested+=(x,y)=>y.Handled=true;
                    web.DownloadStarting+=(x,y)=>y.Cancel=true;
                    web.NavigationStarting+=(x,y)=>{
                        if(!y.Uri.StartsWith("https://www.wxcharts.com/",StringComparison.Ordinal)){y.Cancel=true;return;}
                        loading=true;
                    };
                    web.NavigationCompleted+=async (x,y)=>{
                        if(closed)return;
                        loading=false;
                        if(!y.IsSuccess||y.HttpStatusCode>=400){status.Text=unavailable;return;}
                        try{
                            var ready=await web.ExecuteScriptAsync("!!document.getElementById('garden-map-style')");
                            if(ready!="true"){if(!closed)status.Text=unavailable;return;}
                            if(closed)return;
                            status.Text=H("Updated","Posodobljeno","Aktualisiert")+" "+DateTime.Now.ToString("HH:mm");
                        }catch(Exception){if(!closed)status.Text=unavailable;}
                    };
                    await web.AddScriptToExecuteOnDocumentCreatedAsync(script);
                    if(closed)return;
                    navigate();timer.Start();
                }catch(Exception){if(!closed)status.Text=unavailable;}
            };
            dialog.ShowDialog();
        }
    }
}
