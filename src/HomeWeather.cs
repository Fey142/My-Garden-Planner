using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Globalization;
using System.Runtime.Serialization.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Orchard
{
    // Open-Meteo forecast response. Day 0 is yesterday, day 1 today.
    public sealed class HomeForecast
    {
        internal const int ForecastDays=7; // Today and the next six days. Index 0 is yesterday.
        public sealed class Current {
            public string time;
            public double? temperature_2m,wind_speed_10m,wind_direction_10m,weather_code,is_day;
        }
        public sealed class Days {
            public string[] time,sunrise,sunset;
            public double?[] temperature_2m_max,temperature_2m_min,precipitation_probability_max,precipitation_sum,
                weather_code,wind_speed_10m_max,wind_direction_10m_dominant,relative_humidity_2m_mean,uv_index_max,daylight_duration;
        }
        public Current current;
        public Days daily;
        public int utc_offset_seconds;
        public string timezone;
        internal static HomeForecast Read(Stream stream){
            var f=(HomeForecast)new DataContractJsonSerializer(typeof(HomeForecast)).ReadObject(stream);
            if(f==null||f.current==null||f.daily==null||String.IsNullOrEmpty(f.current.time))throw new InvalidDataException();
            var d=f.daily;
            if(new Array[]{d.time,d.sunrise,d.sunset,d.temperature_2m_max,d.temperature_2m_min,d.precipitation_probability_max,
                d.precipitation_sum,d.weather_code,d.wind_speed_10m_max,d.relative_humidity_2m_mean,d.uv_index_max,d.daylight_duration}
                .Any(a=>a==null||a.Length!=ForecastDays+1))throw new InvalidDataException();
            for(int i=0;i<d.time.Length;i++)if(d.time[i]!=f.Date.AddDays(i-1).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture))throw new InvalidDataException();
            return f;
        }
        internal DateTime Date {get{return DateTime.ParseExact(current.time,"yyyy-MM-dd'T'HH:mm",CultureInfo.InvariantCulture).Date;}}
        internal static HomeForecast Download(string key){
            var pair=key.Split('|');
            string url="https://api.open-meteo.com/v1/forecast?latitude="+pair[0]+"&longitude="+pair[1]+
                "&timezone=auto&past_days=1&forecast_days="+ForecastDays+"&current=temperature_2m,weather_code,wind_speed_10m,wind_direction_10m,is_day"+
                "&daily=weather_code,temperature_2m_max,temperature_2m_min,sunrise,sunset,daylight_duration,"+
                "precipitation_sum,precipitation_probability_max,wind_speed_10m_max,wind_direction_10m_dominant,relative_humidity_2m_mean,uv_index_max";
            var req=(HttpWebRequest)WebRequest.Create(url);
            req.Timeout=req.ReadWriteTimeout=12000;
            req.Headers[HttpRequestHeader.AcceptEncoding]="identity";
            using(var response=req.GetResponse())
            using(var stream=response.GetResponseStream())return Read(stream);
        }
        static double Sin(double angle){return Math.Sin(angle*Math.PI/180);}
        // Principal lunar phases, truncated Meeus series (approximate local dates).
        internal static int Phase(DateTime date,int offset){
            var epoch=new DateTime(2000,1,6,18,14,0);
            int q=(int)Math.Round((date.AddHours(12).AddSeconds(-offset)-epoch).TotalDays*4/29.530588853);
            double k=q/4.0,m=2.5534+29.1053567*k,p=201.5643+385.81693528*k,f=160.7108+390.67050284*k;
            int phase=(q%4+4)%4;
            double shift;
            if(phase%2==0){
                shift=-(phase==0?.40720:.40614)*Sin(p)+.17241*Sin(m)+.01608*Sin(2*p)+.01039*Sin(2*f)+
                    .00739*Sin(p-m)-.00514*Sin(p+m)+.00208*Sin(2*m)-.00111*Sin(p-2*f)-.00057*Sin(p+2*f);
            }else{
                shift=-.62801*Sin(p)+.17172*Sin(m)-.01183*Sin(p+m)+.00862*Sin(2*p)+.00804*Sin(2*f)+
                    .00454*Sin(p-m)+.00204*Sin(2*m)-.00180*Sin(p-2*f)-.00070*Sin(p+2*f)-.00040*Sin(3*p)+
                    (phase==1?1:-1)*(.00306-.00038*Sin(m+90)+.00026*Sin(p+90));
            }
            return epoch.AddDays(29.530588853*k+shift).AddSeconds(offset).Date==date.Date?phase:-1;
        }
    }

    sealed partial class App
    {
        StackPanel forecastHost;
        HomeForecast forecast;
        int weatherSerial;
        string weatherKey;
        bool fetching,weatherFailed;
        DateTime weatherDue;
        static bool WeatherCoord(string raw,out Point point){
            point=new Point();
            var pair=(raw??"").Split('|');
            double lat,lon;
            if(pair.Length!=2||!Double.TryParse(pair[0].Replace(',','.'),NumberStyles.Float,Inv,out lat)||
                !Double.TryParse(pair[1].Replace(',','.'),NumberStyles.Float,Inv,out lon)||
                !(Math.Abs(lat)<=90&&Math.Abs(lon)<=180))return false;
            point=new Point(lon,lat);
            return true;
        }
        static string CoordKey(Point p){return p.Y.ToString("F2",Inv)+"|"+p.X.ToString("F2",Inv);}
        // Use the locally selected point for border checks. Only the two-decimal
        // CoordKey goes to Open-Meteo or appears in the forecast attribution.
        static string LocalWeatherKey(Point p){
            return p.Y.ToString("0.00###",Inv)+"|"+p.X.ToString("0.00###",Inv);
        }
        static bool RadarAvailable(string key){
            Point p;
            return WeatherCoord(key,out p) && Regions.Contains("SVN-RADAR",p);
        }
        static Canvas SunIcon(){
            var icon=new Canvas{Name="SunIcon",Width=20,Height=20,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,6,0)};
            System.Windows.Automation.AutomationProperties.SetName(icon,H("Sunrise and sunset","Sončni vzhod in zahod","Sonnenaufgang und Sonnenuntergang"));
            var gold=new SolidColorBrush(Color.FromRgb(242,157,24));
            var disk=new System.Windows.Shapes.Ellipse{Width=11,Height=11,Fill=gold};
            Canvas.SetLeft(disk,4.5);Canvas.SetTop(disk,4.5);icon.Children.Add(disk);
            for(int i=0;i<8;i++){
                double x=Math.Cos(i*Math.PI/4),y=Math.Sin(i*Math.PI/4);
                icon.Children.Add(new System.Windows.Shapes.Line{X1=10+7*x,Y1=10+7*y,X2=10+10*x,Y2=10+10*y,Stroke=gold,StrokeThickness=2});
            }
            return icon;
        }
        static UIElement SunTime(string text,TextBlock label){
            var line=new StackPanel{Orientation=Orientation.Horizontal};
            line.Children.Add(SunIcon());label.Text=text;line.Children.Add(label);return line;
        }
        Action<Point?> weatherPick;
        void ReturnWeatherLocation(Point? point,string latitude=null,string longitude=null){
            weatherPick=null;
            OpenHome();
            var location=weatherLocationButton;
            activeWeatherButton=location;
            location.Tag="WeatherDialogOpen";
            try { WeatherLocation(point,latitude,longitude); }
            finally { ClearWeatherSelection(); }
        }
        Button weatherLocationButton;
        void WeatherLocation(Point? mapPoint=null,string latitude=null,string longitude=null){
            var panel=new StackPanel();
            var dialog=Dialogs.Frame(win,H("Weather location","Vremenska lokacija","Wetterstandort"),panel,460,win.Resources);
            var lat=new TextBox{Name="ForecastLatitude",MaxLength=16};
            var lon=new TextBox{Name="ForecastLongitude",MaxLength=16};
            Action<Point> set=p=>{lat.Text=p.Y.ToString("0.00###",Lang.Culture);lon.Text=p.X.ToString("0.00###",Lang.Culture);};
            Point location;
            if(mapPoint.HasValue)set(mapPoint.Value);
            else if(latitude!=null){lat.Text=latitude;lon.Text=longitude;}
            else if(WeatherCoord(weatherKey,out location))set(location);
            else if(db.Bookmarks.Count>0)set(new Point(db.Bookmarks[0].Longitude,db.Bookmarks[0].Latitude));

            else{
                var first=db.ActivePlants.Select(TreePoint).FirstOrDefault(p=>p.HasValue);
                if(first.HasValue)set(first.Value.Geo);
            }
            panel.Children.Add(HT(H("Enter coordinates, select a bookmark or choose a point on the map.",
                "Vpiši koordinate, izberi zaznamek ali označi točko na zemljevidu.",
                "Koordinaten eingeben, Lesezeichen auswählen oder einen Punkt auf der Karte wählen.")));
            var choose=HB(H("Choose on map","Izberi na zemljevidu","Auf Karte auswählen"),()=>{
                string y=lat.Text,x=lon.Text;
                dialog.Close();
                weatherPick=p=>ReturnWeatherLocation(p,y,x);
                SelectMap(true);
                Btn("CancelWeatherPick").Focus();
            });
            choose.Name="ChooseWeatherPoint";
            panel.Children.Add(choose);
            if(db.Bookmarks.Count>0){
                panel.Children.Add(HT(Lang.T("Bookmarks")));
                var places=db.Bookmarks.OrderBy(b=>b.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
                var bookmarks=new ComboBox{Name="ForecastBookmarks",Style=(Style)win.FindResource("VarietyFilter"),
                    Foreground=theme["Text"],Height=34,HorizontalContentAlignment=HorizontalAlignment.Stretch,
                    ItemsSource=places.Select(b=>b.Name).ToList(),Margin=new Thickness(3)};
                new SortMenuMotion(bookmarks);
                var hint=HT(H("Select a bookmark","Izberi zaznamek","Lesezeichen auswählen"),14,"Muted");
                hint.Margin=new Thickness(12,0,28,0);
                hint.IsHitTestVisible=false;
                bool syncing=false;
                Action match=()=>{
                    if(syncing)return;
                    Point point;
                    string key=WeatherCoord(lat.Text+"|"+lon.Text,out point)?LocalWeatherKey(point):null;
                    syncing=true;
                    bookmarks.SelectedIndex=places.FindIndex(b=>LocalWeatherKey(new Point(b.Longitude,b.Latitude))==key);
                    syncing=false;
                };
                bookmarks.SelectionChanged+=(s,e)=>{
                    hint.Visibility=bookmarks.SelectedIndex<0?Visibility.Visible:Visibility.Collapsed;
                    if(syncing || bookmarks.SelectedIndex<0)return;
                    var b=places[bookmarks.SelectedIndex];
                    syncing=true;
                    set(new Point(b.Longitude,b.Latitude));
                    syncing=false;
                };
                lat.TextChanged+=(s,e)=>match();
                lon.TextChanged+=(s,e)=>match();
                match();
                panel.Children.Add(new Grid{Children={bookmarks,hint}});
            }
            panel.Children.Add(HT(H("Latitude","Zemljepisna širina","Breitengrad")));panel.Children.Add(lat);
            panel.Children.Add(HT(H("Longitude","Zemljepisna dolžina","Längengrad")));panel.Children.Add(lon);
            var status=HT("",13,"Danger");
            status.Visibility=Visibility.Collapsed;
            panel.Children.Add(status);
            Action<string> save=key=>{
                if(!db.SaveWeatherPoint(key)){status.Visibility=Visibility.Visible;status.Text=H("Save failed","Shranjevanje ni uspelo","Speichern fehlgeschlagen");return;}
                weatherKey=key;forecast=null;weatherSerial++;fetching=weatherFailed=false;weatherDue=DateTime.MinValue;
                dialog.Close();RenderHome();
            };
            var enable=HB(mapPoint.HasValue?H("Confirm location","Potrdi izbiro","Standort bestätigen"):
                H("Enable weather","Vklopi vreme","Wetter aktivieren"),()=>{
                Point selected;
                if(WeatherCoord(lat.Text+"|"+lon.Text,out selected))save(LocalWeatherKey(selected));
                else {
                    status.Visibility=Visibility.Visible;
                    status.Text=H("Check coordinates","Preveri koordinate","Koordinaten prüfen");
                }
            });
            enable.Name="EnableWeather";
            string notice=H("Enable weather to save coordinates locally and send them rounded to two decimals to Open-Meteo for updates.",
                "Ob vklopu se koordinate shranijo lokalno in za osvežitev pošljejo storitvi Open-Meteo, zaokrožene na dve decimalki.",
                "Beim Aktivieren werden Koordinaten lokal gespeichert und auf zwei Dezimalstellen gerundet an Open-Meteo gesendet.");
            var tip=new ToolTip{Content=HT(notice,13),MaxWidth=340,Background=theme["Paper"],BorderBrush=theme["PopupEdge"]};
            var circle=new Border{Name="WeatherLocationInfo",Width=10,Height=10,CornerRadius=new CornerRadius(5),
                BorderThickness=new Thickness(1),BorderBrush=theme["AccentText"],UseLayoutRounding=false,
                Child=new TextBlock{Text="i",FontSize=7,FontWeight=FontWeights.Bold,Foreground=theme["AccentText"],
                    HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
            var info=new Border{Child=circle,Padding=new Thickness(5),Background=Brushes.Transparent,
                VerticalAlignment=VerticalAlignment.Center,ToolTip=tip,Cursor=System.Windows.Input.Cursors.Help};
            ToolTipService.SetInitialShowDelay(info,150);
            ToolTipService.SetShowDuration(info,60000);
            info.PreviewMouseLeftButtonDown+=(s,e)=>e.Handled=true;
            var caption=(string)enable.Content;
            System.Windows.Automation.AutomationProperties.SetName(enable,caption);
            System.Windows.Automation.AutomationProperties.SetHelpText(enable,notice);
            enable.Content=new StackPanel{Orientation=Orientation.Horizontal,Children={
                new TextBlock{Text=caption,VerticalAlignment=VerticalAlignment.Center},info}};
            enable.Margin=new Thickness(3,9,3,7);
            panel.Children.Add(enable);
            if(!String.IsNullOrEmpty(weatherKey)){
                var reset=HB(H("Reset selected location","Ponastavi izbrano lokacijo","Ausgewählten Standort zurücksetzen"),()=>save(""));
                reset.Name="ResetWeatherLocation";
                panel.Children.Add(reset);
            }
            dialog.ShowDialog();
        }
        void UpdateForecast(){
            Point p;
            if(!WeatherCoord(weatherKey,out p)||fetching||DateTime.UtcNow<weatherDue){
                if(forecastHost.Children.Count==0)PaintForecast();
                return;
            }
            fetching=true;
            PaintForecast();
            int ticket=++weatherSerial;
            string key=CoordKey(p);
            Task.Run(()=>HomeForecast.Download(key)).ContinueWith(t=>{
                bool failed=t.IsFaulted||t.IsCanceled;
                if(t.IsFaulted)System.Diagnostics.Trace.WriteLine(t.Exception.GetBaseException().Message);
                if(win.Dispatcher.HasShutdownStarted)return;
                win.Dispatcher.BeginInvoke(new Action(()=>{
                    if(ticket!=weatherSerial)return;
                    fetching=false;weatherFailed=failed;
                    if(!failed)forecast=t.Result;
                    weatherDue=DateTime.UtcNow.AddMinutes(failed?5:30);
                    if(OnHome)PaintForecast();
                }));
            });
        }
        static string WN(double? value,string unit){return value.HasValue?value.Value.ToString("0.#",Lang.Culture)+unit:"—";}
        static string WTime(string s){return s!=null&&s.Length==16?s.Substring(11):"—";}
        static double? DailyWind(HomeForecast.Days d,int j){
            var directions=d.wind_direction_10m_dominant;
            return directions!=null&&j<directions.Length?directions[j]:null;
        }
        static string PhaseLabel(int n){
            if(n<0)return "";
            return new[]{"○ ","◑ ","● ","◐ "}[n]+H("New moon|First quarter|Full moon|Last quarter",
                "Mlaj|Prvi krajec|Polna luna|Zadnji krajec","Neumond|Erstes Viertel|Vollmond|Letztes Viertel").Split('|')[n];
        }
        static string DayChange(double? delta){
            if(!delta.HasValue)return "";
            int seconds=(int)Math.Round(Math.Abs(delta.Value));
            string duration=(seconds>=60?seconds/60+" min ":"")+(seconds%60)+" s";
            if(seconds==0)return H("Same day length","Enaka dolžina dneva","Gleiche Tageslänge");
            return H("Day "+duration+(delta>0?" longer":" shorter"),"Dan je "+duration+(delta>0?" daljši":" krajši")+" kot včeraj",
                "Tag "+duration+(delta>0?" länger":" kürzer"));
        }
        Button ForecastCard(int day,DateTime date,UIElement content){
            var tile=WeatherDialogButton("WeatherDay"+day,()=>WeatherDetails(day));
            tile.Content=content;
            tile.Padding=new Thickness(0);
            tile.Margin=new Thickness(1);
            tile.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            tile.Cursor=System.Windows.Input.Cursors.Hand;
            tile.ToolTip=H("Weather details","Podrobnosti vremena","Wetterdetails")+" · "+date.ToString("D",Lang.Culture);
            System.Windows.Automation.AutomationProperties.SetName(tile,(string)tile.ToolTip);
            return tile;
        }

        void WeatherDetails(int day){
            var f=forecast;
            var d=f.daily;
            var panel=new StackPanel();
            var date=HT(f.Date.AddDays(day-1).ToString("D",Lang.Culture),14,"Green",true);
            date.Name="ForecastDate";
            date.Margin=new Thickness(0,2,0,4);
            var dialog=Dialogs.Frame(win,H("Weather","Vreme","Wetter"),panel,440,win.Resources,date);
            var rows=new StackPanel();
            panel.Children.Add(new ScrollViewer{Content=rows,MaxHeight=Math.Min(330,Math.Max(120,win.ActualHeight-200)),VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            HomeRow(rows,H("Temperature","Temperatura","Temperatur"),WN(d.temperature_2m_min[day]," °C")+" / "+WN(d.temperature_2m_max[day]," °C"));
            HomeRow(rows,H("Precipitation chance","Verjetnost padavin","Niederschlagsrisiko"),WN(d.precipitation_probability_max[day]," %"));
            HomeRow(rows,H("Precipitation","Padavine","Niederschlag"),WN(d.precipitation_sum[day]," mm"));
            HomeRow(rows,HT(H("Max. wind","Največja hitrost vetra","Max. Wind")),WindRow(d.wind_speed_10m_max[day],DailyWind(d,day),false,true));
            HomeRow(rows,H("Mean humidity","Povprečna vlažnost","Mittlere Luftfeuchte"),WN(d.relative_humidity_2m_mean[day]," %"));
            HomeRow(rows,H("UV index","UV-indeks","UV-Index"),WN(d.uv_index_max[day],""));
            HomeRow(rows,SunIcon(),WTime(d.sunrise[day])+" – "+WTime(d.sunset[day]));
            panel.Children.Add(HT("Open-Meteo · CC BY 4.0 · "+f.timezone+" · "+f.current.time.Replace('T',' '),12,"Muted"));
            dialog.ShowDialog();
        }
        Button activeWeatherButton;
        void ClearWeatherSelection(){
            if(activeWeatherButton==null)return;
            activeWeatherButton.Tag="WeatherDialogClosed";
            activeWeatherButton=null;
        }
        Button WeatherDialogButton(string name,Action show){
            Button button=null;
            button=HB("",()=>{
                if(activeWeatherButton!=null)return;
                activeWeatherButton=button;
                button.Tag="WeatherDialogOpen";
                try{show();}
                finally{ClearWeatherSelection();}
            });
            button.Name=name;
            // Keep the open dialog highlighted if a forecast update rebuilds the strip.
            if(activeWeatherButton!=null && activeWeatherButton.Name==name)activeWeatherButton=button;
            button.Tag=activeWeatherButton==button?"WeatherDialogOpen":"WeatherDialogClosed";
            return button;
        }
        void PaintForecast(){
            forecastHost.Children.Clear();
            var row=new DockPanel();
            forecastHost.Children.Add(row);
            // Match the day cards' vertical margins and share spare height between buttons.
            var tools=new Grid{Margin=new Thickness(0,1,5,1)};
            Action<Button> addTool=button=>{
                if(tools.Children.Count>0)tools.RowDefinitions.Add(new RowDefinition{MinHeight=6});
                Grid.SetRow(button,tools.RowDefinitions.Count);
                tools.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                button.Margin=new Thickness(3,0,3,0);
                tools.Children.Add(button);
            };
            DockPanel.SetDock(tools,Dock.Left);
            row.Children.Add(tools);
            var location=weatherLocationButton=WeatherDialogButton("WeatherLocation",()=>WeatherLocation());
            location.ToolTip=H("Weather location","Vremenska lokacija","Wetterstandort");
            System.Windows.Automation.AutomationProperties.SetName(location,(string)location.ToolTip);
            location.Content=new System.Windows.Shapes.Path{
                Width=20,Height=23,Stretch=Stretch.Uniform,Stroke=theme["Green"],StrokeThickness=1.7,
                StrokeLineJoin=PenLineJoin.Round,
                Data=Geometry.Parse("M12 23 C10 20 3.5 14 3.5 9.5 A8.5 8.5 0 1 1 20.5 9.5 C20.5 14 14 20 12 23 Z "+
                    "M15.2 9.5 A3.2 3.2 0 1 1 8.8 9.5 A3.2 3.2 0 1 1 15.2 9.5 Z")
            };
            addTool(location);
            if(EuropeanForecast(weatherKey))addTool(ChartButton());
            if(RadarAvailable(weatherKey)){
                var radar=WeatherDialogButton("WeatherRadar",ShowRadar);
                radar.ToolTip=H("Precipitation radar","Radar padavin","Niederschlagsradar");
                System.Windows.Automation.AutomationProperties.SetName(radar,(string)radar.ToolTip);
                radar.Content=new System.Windows.Shapes.Path{
                    Width=21,Height=23,Stretch=Stretch.Uniform,Stroke=theme["Green"],StrokeThickness=1.6,
                    StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,
                    Data=Geometry.Parse("M217 51 A63 63 0 0 1 280 114 M217 78 A36 36 0 0 1 253 114 "+
                        "M187 105 C110 44 82 92 164 170 C228 238 285 232 235 156 "+
                        "M118 83 C50 153 162 288 248 212 M147 154 Q167 138 178 156 Q188 166 176 182 "+
                        "M178 153 L209 122 M206 114 A11 11 0 1 0 228 114 A11 11 0 1 0 206 114 "+
                        "M140 216 L124 267 M163 228 L163 267 M78 297 Q80 267 108 267 L183 267 Q211 267 214 297 Z")
                };
                addTool(radar);
            }
            if(tools.Children.Count==1)tools.VerticalAlignment=VerticalAlignment.Center;
            if(forecast==null){
                row.Children.Add(HT(homeDate.ToString(Lang.Code=="en"?"dddd, d MMMM yyyy":"dddd, d. MMMM yyyy",Lang.Culture)+"    ·    "+
                    (fetching?H("Loading weather…","Nalagam vreme…","Wetter wird geladen…"):
                     weatherFailed?H("Weather unavailable","Vreme ni dosegljivo","Wetter nicht verfügbar"):
                     H("Set a location for weather","Izberi lokacijo za vreme","Wetterstandort wählen")),16,"Green",true));
                return;
            }
            var f=forecast;var d=f.daily;

            var now=new StackPanel{MinWidth=204,MaxWidth=240,Margin=new Thickness(7,0,9,0)};
            now.Children.Add(HT(f.Date.ToString(Lang.Code=="en"?"dddd, d MMMM yyyy":"dddd, d. MMMM yyyy",Lang.Culture),15,"Green",true));
            var temperature=new StackPanel{Orientation=Orientation.Horizontal};
            temperature.Children.Add(WeatherIcon(f.current.weather_code,d.precipitation_sum[1],40,f.current.is_day==0));
            temperature.Children.Add(HT(" "+WN(f.current.temperature_2m," °C"),25,"Text",true));
            now.Children.Add(temperature);
            now.Children.Add(WindRow(f.current.wind_speed_10m,f.current.wind_direction_10m,true));
            now.Children.Add(SunTime("↑ "+WTime(d.sunrise[1])+"   ↓ "+WTime(d.sunset[1]),HT("")));
            var daylight=HT(DayChange(d.daylight_duration[1]-d.daylight_duration[0]),12,"Green");
            daylight.Margin=new Thickness(2,2,20,2);
            now.Children.Add(daylight);
            var todayCard=new Grid();
            todayCard.Children.Add(ForecastCard(1,f.Date,now));
            Point weatherPoint;
            WeatherCoord(weatherKey,out weatherPoint);
            string credit=H("Weather data source","Vir vremenskih podatkov","Quelle der Wetterdaten")+"\n"+
                "Open-Meteo · CC BY 4.0 · "+CoordKey(weatherPoint).Replace("|",", ")+" · "+WTime(f.current.time)+" "+f.timezone;
            var info=new Border{Name="WeatherSourceInfo",Width=14.4,Height=14.4,CornerRadius=new CornerRadius(7.2),
                BorderThickness=new Thickness(.8),BorderBrush=theme["AccentText"],Background=Brushes.Transparent,
                HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,
                Margin=new Thickness(0,0,6,6),Cursor=System.Windows.Input.Cursors.Hand,Focusable=true,ToolTip=credit,
                Child=new TextBlock{Text="i",FontSize=9.6,FontWeight=FontWeights.SemiBold,Foreground=theme["AccentText"],
                    HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
            ToolTipService.SetInitialShowDelay(info,150);
            ToolTipService.SetShowDuration(info,60000);
            System.Windows.Automation.AutomationProperties.SetName(info,credit);
            Action openSource=()=>{try{System.Diagnostics.Process.Start("https://open-meteo.com/");}catch(Exception ex){Message(ex.Message,true);}};
            info.MouseLeftButtonUp+=(s,e)=>{e.Handled=true;openSource();};
            info.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter||e.Key==System.Windows.Input.Key.Space){e.Handled=true;openSource();}};
            todayCard.Children.Add(info);
            row.Children.Add(todayCard);
            var week=new UniformGrid{Columns=HomeForecast.ForecastDays-1};
            row.Children.Add(week);
            for(int j=2;j<=HomeForecast.ForecastDays;j++){
                int day=j;
                var date=f.Date.AddDays(j-1);
                var col=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                Action<string,int,string> add=(txt,size,ink)=>{
                    var label=HT(txt,size,ink);label.TextAlignment=TextAlignment.Center;col.Children.Add(label);
                };
                add(date.ToString("ddd d.M.",Lang.Culture),13,"Text");
                col.Children.Add(WeatherIcon(d.weather_code[j],d.precipitation_sum[j],35));
                var range=HT(WN(d.temperature_2m_max[j],"\u202f°C")+" / "+WN(d.temperature_2m_min[j],"\u202f°C"),12);
                range.TextWrapping=TextWrapping.NoWrap;
                col.Children.Add(new Viewbox{Child=range,Height=20,StretchDirection=StretchDirection.DownOnly});
                add(WN(d.precipitation_sum[j]," mm"),13,"Green");
                col.Children.Add(WindRow(d.wind_speed_10m_max[j],DailyWind(d,j)));
                add(PhaseLabel(HomeForecast.Phase(date,f.utc_offset_seconds)),12,"Text");
                week.Children.Add(ForecastCard(day,date,col));
            }
            if(weatherFailed)forecastHost.Children.Add(HT(H("Last available forecast","Zadnja dosegljiva napoved","Letzte verfügbare Vorhersage"),12,"Muted"));
        }
    }
}
