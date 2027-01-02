using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace Orchard
{
    // Only completed imagery belongs to this cache. In particular, never
    // recurse through a WebView profile, a junction or a journal directory.
    internal static class MapCache
    {
        static readonly string[] services={"OpenStreetMap","EOX2016","GURS","OpenAerialMap","basemap.at","swisstopo"};
        static readonly Regex tileName=new Regex(@"^(?:[0-9]+-[0-9]+-[0-9]+\.png|EOX2016-[0-9]+-[0-9]+-[0-9]+\.jpg|(?:DOF025|OAM)-[0-9]+-[0-9]+-[0-9]+\.png|(?:AT|CH)-[0-9]+-[0-9]+-[0-9]+\.jpeg)$");
        static readonly Regex sheetName=new Regex(@"^[0-9]{3}_[0-9]{1,3}$");
        sealed class Entry {
            public FileInfo[] Files;
            public string Key;
            public long Bytes;
            public DateTime Written;
            public bool Sheet;
        }
        static bool Safe(FileSystemInfo item) {
            return item.Exists && (item.Attributes&FileAttributes.ReparsePoint)==0;
        }
        static IEnumerable<Entry> Entries(string tiles,string sheets,bool includePartial) {
            if(Safe(new DirectoryInfo(tiles))) foreach(string service in services) {
                var folder=new DirectoryInfo(Path.Combine(tiles,service));
                if(!Safe(folder)) continue;
                foreach(var file in folder.EnumerateFiles()) {
                    if(!Safe(file)) continue;
                    bool metadata=file.Name.EndsWith(".info",StringComparison.Ordinal);
                    var tile=metadata?new FileInfo(file.FullName.Substring(0,file.FullName.Length-5)):file;
                    if(!tileName.IsMatch(tile.Name) || (metadata && (!includePartial || tile.Exists))) continue;
                    var info=new FileInfo(tile.FullName+".info");
                    var pair=new[]{tile,info}.Where(Safe).ToArray();
                    if(pair.Length==0 || (!includePartial && pair.Length!=2)) continue;
                    yield return new Entry{Files=pair,Key=tile.Name,Bytes=pair.Sum(f=>f.Length),
                        Written=pair.Max(f=>f.LastWriteTimeUtc)};
                }
            }
            var root=new DirectoryInfo(sheets);
            if(!Safe(root) || !Safe(root.Parent)) yield break;
            foreach(var dir in root.EnumerateDirectories()) {
                if(!sheetName.IsMatch(dir.Name) || !Safe(dir)) continue;
                var files=new[]{"POF_"+dir.Name+".tif","1250.png","250.png"}.Select(n=>new FileInfo(Path.Combine(dir.FullName,n))).ToArray();
                files=files.Where(Safe).ToArray();
                if(files.Length==3 || (includePartial && files.Length>0)) yield return new Entry{Files=files,Key=dir.Name,Sheet=true,
                    Bytes=files.Sum(f=>f.Length),Written=files.Max(f=>f.LastWriteTimeUtc)};
            }
        }
        internal static long Measure(string tiles,string sheets,HashSet<string> keep,long target,bool clear=false) {
            var entries=Entries(tiles,sheets,clear || target<0).ToList();
            long total=entries.Sum(e=>e.Bytes);
            if(target<0 || (!clear && total<=target)) return total;
            foreach(var item in entries.OrderBy(e=>e.Written)) {
                if(!clear && total<=target) break;
                if(!clear && keep.Contains(item.Key)) continue;
                try {
                    var dir=item.Files[0].Directory;
                    if(!Safe(dir) || !Safe(dir.Parent)) continue;
                    if(item.Sheet && File.Exists(Path.Combine(sheets,item.Key+".lock"))) continue;
                    if(item.Files.Any(ChangedOrBusy)) continue;
                    foreach(var f in item.Files) {
                        long length=f.Length;
                        f.Delete();
                        total-=length;
                    }
                    if(item.Sheet) dir.Delete(false);
                } catch(IOException) {} catch(UnauthorizedAccessException) {}
            }
            return clear?Entries(tiles,sheets,true).Sum(e=>e.Bytes):total;
        }
        static bool ChangedOrBusy(FileInfo file) {
            long bytes=file.Length;
            var stamp=file.LastWriteTimeUtc;
            file.Refresh();
            if(!Safe(file) || file.IsReadOnly || file.Length!=bytes || file.LastWriteTimeUtc!=stamp) return true;
            // Check every companion file before removing any member of a set.
            using(file.Open(FileMode.Open,FileAccess.Read,FileShare.None)) return false;
        }
    }

    sealed partial class App
    {
        int remainingSheets,cacheTarget=2000;
        long cacheBytes=-1;
        bool trimming,clearingMapCache,holdMapDownloads;
        int cacheScan;
        readonly DispatcherTimer quotaTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(30)};

        bool ThreePointActions {
            get {Point p;return weatherPick==null && !WeatherCoord(weatherKey,out p);}
        }
        void PositionMapTools() {
            bool add=!picking && clickedPoint.HasValue && OnLayer(clickedPoint.Value);
            bool three=add && ThreePointActions;
            if(add){
                bool choosingWeather=weatherPick!=null;
                Show("WeatherHere",choosingWeather || three);
                Btn("WeatherHere").HorizontalAlignment=choosingWeather?HorizontalAlignment.Left:HorizontalAlignment.Right;
                Btn("BookmarkHere").HorizontalAlignment=choosingWeather?HorizontalAlignment.Right:HorizontalAlignment.Left;
                Btn("WeatherHere").TabIndex=choosingWeather?Int32.MaxValue-1:Int32.MaxValue;
                Show("AddHere",weatherPick==null);
                Show("PointMiddleDisc",three);
                Btn("AddHere").HorizontalAlignment=three?HorizontalAlignment.Center:HorizontalAlignment.Right;
            }
            Show("PointActions",add);
            var card=UI<Border>("PinCard");
            card.VerticalAlignment=VerticalAlignment.Bottom;
            card.HorizontalAlignment=HorizontalAlignment.Center;
            card.Margin=new Thickness(0,0,0,118);
            if(!online)return;
            var center=LonLat(mapCenter);
            double resolution=aerial?Span/Scale:40075016.69*Math.Cos(center.Y*Math.PI/180)/Scale;
            double unit=Math.Pow(10,Math.Floor(Math.Log10(120*resolution)));
            double m=unit*(5*unit<=120*resolution?5:2*unit<=120*resolution?2:1);
            UI<Border>("ScaleLine").Width=m/resolution;
            Text("ScaleDistance").Text=m>=1000?(m/1000).ToString("G3",Lang.Culture)+" km":m.ToString("G3",Lang.Culture)+" m";
            Text("PointerGeo").Text=String.Format(Inv,"{0:F5}, {1:F5}",center.Y,center.X);
            if(!add)return;
            var tip=ToScreen(clickedPoint.Value.Geo);
            card.VerticalAlignment=VerticalAlignment.Top;
            card.HorizontalAlignment=HorizontalAlignment.Left;
            card.Margin=new Thickness(Math.Max(8,Math.Min(tip.X-143,mapView.ActualWidth-(three?435:395))),
                Math.Max(76,Math.Min(tip.Y>150?tip.Y-75:tip.Y+18,mapView.ActualHeight-176)),0,0);
        }
        bool cacheOnly;
        OriginMenuMotion layerMotion;
        static CustomPopupPlacement[] LayerMenuPlacement(Size popup,Size target,Point offset) {
            // Match the whole HD / bookmarks / layers toolbar; flip above if necessary.
            double x=target.Width-popup.Width;
            return new[]{new CustomPopupPlacement(new Point(x,target.Height+5),PopupPrimaryAxis.Horizontal),
                         new CustomPopupPlacement(new Point(x,-popup.Height-5),PopupPrimaryAxis.Horizontal)};
        }
        void LayerMenu(bool open,bool immediate=false) {
            if(layerMotion==null)return;
            var button=Btn("MapLayers");
            if(open && !button.IsVisible)return;
            button.Tag=open?"MapMenuOpen":"MapMenuClosed";
            button.BorderBrush=theme[open?"ActiveEdge":"ButtonEdge"];
            if(!open){layerMotion.Close(immediate);return;}
            ClosePlaces(true);
            HideBookmarkList(true);
            var p=online?LonLat(mapCenter):MapProjection.Geographic(OrchardCenter);
            foreach(Layer l in Enum.GetValues(typeof(Layer))) {
                var b=Btn("Layer"+l);
                b.IsEnabled=l!=Layer.Slovenia || Regions.Contains("SVN-RADAR",p);
                b.BorderBrush=online && layer==l?Art.Ink("EF973D"):theme["ButtonEdge"];
            }
            var toolbar=UI<StackPanel>("MapTopRight");
            toolbar.UpdateLayout();
            UI<Border>("LayerPanel").Width=toolbar.ActualWidth;
            layerMotion.Show(button,310);
        }
        bool AlternateHD {
            get {return online && (satellite || aerial) && level>=16 && Mid.X>0 && Mid.Y>0 &&
                DetailAt(LonLat(mapCenter),level)==Detail.Slovenia;}
        }
        void OpenHD() {
            if(!Btn("OpenImagery").IsEnabled) return;
            if(AlternateHD) {
                LayerMenu(false);
                SwitchLayer(Layer.Auto);
                if(hasPof && gaps.Count==0)return;
            }
            OpenSheetPanel(false);
        }
        void HDProgress(bool preparing,long done,long? total) {
            var b=Btn("OpenImagery");
            if(!object.Equals(b.Tag,"busy")) return;
            var ring=(Grid)b.Template.FindName("HdRing",b);
            if(ring==null) return;
            var spin=(RotateTransform)ring.RenderTransform;
            bool waiting=!preparing && !(total>0);
            if(waiting && spin.HasAnimatedProperties) return;
            if(waiting) spin.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(0,360,TimeSpan.FromSeconds(2)){RepeatBehavior=RepeatBehavior.Forever});
            else if(spin.HasAnimatedProperties) spin.BeginAnimation(RotateTransform.AngleProperty,null);
            double fraction=preparing?1:waiting?.22:Math.Min(1,Math.Max(0,(double)done/total.Value));
            var arc=(System.Windows.Shapes.Ellipse)b.Template.FindName("HdArc",b);
            // Dash lengths are in stroke widths. Diameter 36 minus the 2-pixel stroke.
            arc.StrokeDashArray=new DoubleCollection{17*Math.PI*fraction,60};
            ((RotateTransform)((Grid)b.Template.FindName("HdDot",b)).RenderTransform).Angle=360*fraction;
        }
        void HDState() {
            bool alternate=AlternateHD;
            bool visible=alternate || (online && automatic && detail==Detail.Slovenia && LocalView(level,viewCount));
            Show("OpenImagery",visible);
            var b=Btn("OpenImagery");
            if(!visible){b.Tag=null;b.ClearValue(Control.TemplateProperty);return;}
            bool active=wanted.Count>0;
            bool saved=hasPof && gaps.Count==0;
            bool available=missing.Count>0;
            if(alternate) {
                var ids=Pof.Sheets(SheetFootprint()).Keys;
                saved=ids.Count>0 && ids.All(pof.Cached);
                available=ids.Any(id=>!pof.Cached(id) && (!unavailable.ContainsKey(id) || unavailable[id]<=DateTime.UtcNow));
            }
            bool quota=!active && !saved && available && remainingSheets==0;
            b.IsEnabled=!quota;
            if(quota) {
                b.Tag="quota";
                b.Template=(ControlTemplate)win.FindResource("HdQuota");
                b.ToolTip=pofBlock;
                return;
            }
            if(active || saved || (!pofLimited && available && !trimming))
            {
                var ready=(ControlTemplate)win.FindResource("HdReady");
                string state=active?"busy":saved?"saved":"ready";
                if(b.Template!=ready || !object.Equals(b.Tag,state)) {
                    b.Tag=state;
                    b.ClearValue(Control.TemplateProperty);
                    b.Template=ready;
                    b.ApplyTemplate();
                    var edge=(Border)ready.FindName("Rainbow",b);
                    var brush=((System.Windows.Media.LinearGradientBrush)edge.Background).Clone();
                    ((FrameworkElement)ready.FindName("DownloadArrow",b)).Visibility=state=="ready"?Visibility.Visible:Visibility.Collapsed;
                    ((Grid)ready.FindName("HdRing",b)).Visibility=active?Visibility.Visible:Visibility.Collapsed;
                    if(active || saved) {
                        var colors=active?new[]{"ff953e","ffb565","ffdaab","ffa34e","ffbe7b"}
                                         :new[]{"16b65e","70ff86","009f50","42ff77","0cbe57"};
                        for(int i=0;i<brush.GradientStops.Count;i++)
                            brush.GradientStops[i].Color=Art.Ink(colors[i%colors.Length]).Color;
                    }
                    if(active) {
                        ((Grid)ready.FindName("HdRing",b)).RenderTransform=new RotateTransform();
                        ((Grid)ready.FindName("HdDot",b)).RenderTransform=new RotateTransform();
                        HDProgress(sheetPreparing,sheetDone,sheetTotal);
                    }
                    var group=(System.Windows.Media.TransformGroup)brush.RelativeTransform;
                    var motion=(System.Windows.Media.TranslateTransform)group.Children[1];
                    edge.Background=brush;
                    motion.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty,
                        new System.Windows.Media.Animation.DoubleAnimation(0,-12,TimeSpan.FromSeconds(10)){
                            AutoReverse=true,RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever});
                }
            }
            else {b.Tag=null;b.ClearValue(Control.TemplateProperty);}
            b.Foreground=b.BorderBrush=active?Art.Ink("EC902F"):saved?Art.Ink("38B878"):theme["AccentText"];
            b.ToolTip=active?Lang.T("Loading CLSS POF RGB…"):saved?Lang.T("All visible squares are available offline."):"GURS · POF16 · 16 cm";
        }
        static readonly Dictionary<Layer,BitmapSource> layerPreviews=new Dictionary<Layer,BitmapSource>();
        static BitmapSource MapLayerPreview(Layer type) {
            BitmapSource image;
            if(layerPreviews.TryGetValue(type,out image))return image;
            using(var src=typeof(App).Assembly.GetManifestResourceStream("MapPreview"+type+".png")){
                if(src==null)throw new FileNotFoundException("Missing map layer preview: "+type);
                image=BitmapFrame.Create(src,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                image.Freeze();
            }
            layerPreviews[type]=image;
            return image;
        }
        void RefreshLayerMenuLabels() {
            Func<string,string,string,string> tr=GardenWorkspace.L;
            Text("LayerTitle").Text=tr("Layers","Podlage","Karten");
            string credits=tr("Preview images","Predogledi","Vorschaubilder")+": Geodetska uprava Republike Slovenije, DOF025 / CLSS POF RGB (16 cm, 2023–2025) · 01.01.2027 ("+
                tr("accessed","dostop","Abruf")+") · CC BY 4.0\nEOxCloudless https://cloudless.eox.at by EOX IT Services GmbH (Contains modified Copernicus Sentinel data 2016 & 2017) · CC BY 4.0\n© OpenStreetMap contributors · ODbL";
            var info=UI<Border>("LayerPreviewInfo");
            var creditText=new TextBlock{Text=credits,TextWrapping=TextWrapping.Wrap,Width=330,FontSize=12};
            creditText.SetResourceReference(TextBlock.ForegroundProperty,"AccentText");
            var creditTip=new ToolTip{Content=creditText,Placement=PlacementMode.Left,Padding=new Thickness(10)};
            creditTip.SetResourceReference(Control.BackgroundProperty,"Paper");
            creditTip.SetResourceReference(Control.BorderBrushProperty,"PopupEdge");
            info.ToolTip=creditTip;
            System.Windows.Automation.AutomationProperties.SetName(info,tr("Preview image sources","Viri predogledov","Quellen der Vorschaubilder"));
            var labels=new Dictionary<Layer,string[]> {
                {Layer.Auto,new[]{tr("Automatic","Samodejno","Automatisch"),tr("Best available imagery","Najboljši razpoložljivi posnetek","Beste verfügbare Aufnahme")+"\nGURS"}},
                {Layer.Slovenia,new[]{"DOF25",tr("Slovenia only","Samo Slovenija","Nur Slowenien")+"\nGURS"}},
                {Layer.Satellite,new[]{tr("Satellite imagery","Satelitski posnetek","Satellitenbild"),"Sentinel-2\nEOX"}},
                {Layer.Streets,new[]{tr("Street map","Ulični zemljevid","Straßenkarte"),"© OpenStreetMap contributors"}}
            };
            foreach(var pair in labels) {
                var button=Btn("Layer"+pair.Key);
                var row=button.Content as Grid;
                if(row==null) continue;
                var text=(StackPanel)row.Children[1];
                ((TextBlock)text.Children[0]).Text=pair.Value[0];
                ((TextBlock)text.Children[1]).Text=pair.Value[1];
                System.Windows.Automation.AutomationProperties.SetName(button,String.Join(" ",pair.Value).Replace('\n',' '));
            }
        }
        void SetupLayerMenu() {
            foreach(Layer l in Enum.GetValues(typeof(Layer))) {
                Layer choice=l;
                var button=Btn("Layer"+choice);
                var row=new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(59,GridUnitType.Star),MinWidth=0});
                row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(41,GridUnitType.Star),MinWidth=0});
                var preview=new Image{Source=MapLayerPreview(l),Stretch=Stretch.UniformToFill};
                var pictureFrame=new Border{Child=preview,Height=90,ClipToBounds=true,Margin=new Thickness(0,0,8,0)};
                row.Children.Add(pictureFrame);
                var lines=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                lines.Children.Add(new TextBlock{FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Right,TextWrapping=TextWrapping.Wrap});
                lines.Children.Add(new TextBlock{FontSize=12,Foreground=theme["Muted"],TextAlignment=TextAlignment.Right,TextWrapping=TextWrapping.Wrap});
                Grid.SetColumn(lines,1);
                row.Children.Add(lines);
                button.SizeChanged+=(sender,args)=>{
                    row.Width=Math.Max(0,args.NewSize.Width-button.Padding.Left-button.Padding.Right-button.BorderThickness.Left-button.BorderThickness.Right);
                    // Explicit image width prevents UniformToFill from measuring wider than its cell.
                    pictureFrame.Width=Math.Max(0,row.Width*.59-8);
                    pictureFrame.MaxWidth=pictureFrame.Width;
                    lines.Width=Math.Max(0,row.Width*.41);
                    lines.MaxWidth=lines.Width;
                };
                button.Content=row;
                Click("Layer"+choice,()=>{ LayerMenu(false);SwitchLayer(choice); });
            }
            RefreshLayerMenuLabels();
            var layerButton=Btn("MapLayers");
            var layerPopup=UI<Popup>("LayerPopup");
            var layerSurface=UI<Border>("LayerPanel");
            var toolbar=UI<StackPanel>("MapTopRight");
            layerPopup.PlacementTarget=toolbar;
            toolbar.SizeChanged+=(sender,args)=>{if(layerMotion!=null && layerMotion.IsOpen)LayerMenu(false,true);};
            layerPopup.CustomPopupPlacementCallback=LayerMenuPlacement;
            layerMotion=new OriginMenuMotion(layerPopup,layerSurface,185);
            Click("MapLayers",()=>LayerMenu(!layerMotion.IsOpen));
            Click("CloseLayers",()=>{LayerMenu(false);layerButton.Focus();});
            layerButton.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Down){e.Handled=true;LayerMenu(true);Btn("Layer"+layer).Focus();}};
            layerSurface.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;LayerMenu(false);layerButton.Focus();}};
            win.PreviewMouseDown+=(s,e)=>{if(!layerButton.IsMouseOver && !layerSurface.IsMouseOver)LayerMenu(false);};
            win.Deactivated+=(s,e)=>LayerMenu(false,true);
            win.SizeChanged+=(s,e)=>LayerMenu(false,true);
            win.LocationChanged+=(s,e)=>LayerMenu(false,true);
            win.Closed+=(s,e)=>LayerMenu(false,true);
            Click("OpenCache",()=>OpenSheetPanel(true));
            mapView.MouseMove+=(sender,e)=>{
                if(!online)return;
                var geo=FromScreen(e.GetPosition(mapView));
                Text("PointerGeo").Text=String.Format(Inv,"{0:F5}, {1:F5}",geo.Y,geo.X);
            };
            mapView.PreviewMouseDown+=(s,e)=>LayerMenu(false);
            mapView.PreviewMouseWheel+=(s,e)=>LayerMenu(false);
            UI<Border>("MapPage").IsVisibleChanged+=(s,e)=>{if(!(bool)e.NewValue)LayerMenu(false,true);};
        }
        void OpenSheetPanel(bool cache) {
            LayerMenu(false,true);
            cacheOnly=cache;
            Show("CacheSection",cache);
            Show("HDCommands",!cache);
            Text("ImageryTitle").Text=cache?Btn("OpenCache").Content.ToString():GardenWorkspace.L("High resolution","Visoka ločljivost","Hohe Auflösung");
            ClosePlaces(true);
            Show("ImageryPanel",true);
            UI<ScrollViewer>("ImageryScroll").ScrollToHome();
            Btn("CloseImagery").Focus();
            if(sheetUnavailable) RenderTiles();
            if(!trimming) CheckCache(false);
            else UpdateImagery();
        }

        string pofBlock="";
        void ReadPofStatus() {ReadPofLimit();HDState();}
        void ReadPofLimit() {
            DateTime next;
            var now=DateTime.UtcNow;
            int status;
            remainingSheets=pof.Remaining(now,out next);
            var pause=pof.PauseUntil(now,out status);
            pofLimited=remainingSheets<=0 || pause>now;
            pofBlock="";
            if(!pofLimited) return;
            if(remainingSheets<0 || status<0) {
                pofBlock=Lang.T("Cannot read the download allowance. Check folder permissions.");
                return;
            }
            string reason=pause<=now?"No local POF16 attempts left.":
                status==429?"CLSS rate limit (HTTP 429).":
                status==403?"CLSS denied access (HTTP 403).":
                status==503?"CLSS temporarily unavailable (HTTP 503).":
                status==0?"POF16 paused by a previous version. Reason unknown.":
                "CLSS asked to wait before retrying.";
            var until=pause>next?pause:next;
            // Do not display a time earlier than the actual deadline.
            if(until.Ticks%TimeSpan.TicksPerSecond!=0 && until<DateTime.MaxValue.AddSeconds(-1))
                until=until.AddTicks(TimeSpan.TicksPerSecond-until.Ticks%TimeSpan.TicksPerSecond);
            pofBlock=Lang.T(reason)+" "+String.Format(Lang.Culture,Lang.T("Next attempt from {0}."),
                until.ToLocalTime().ToString("G",Lang.Culture));
        }
        void RefreshPofStatus() {
            if(!online || requests==null || importing!=null || pofBusy || trimming) return;
            string previous=pofBlock;
            if(sheetUnavailable) {
                var now=DateTime.UtcNow;
                var expired=unavailable.Where(p=>p.Value<=now).Select(p=>p.Key).ToArray();
                foreach(string id in expired) unavailable.Remove(id);
                if(expired.Length>0) RenderTiles();
            }
            if(UI<Grid>("ImageryPanel").Visibility==Visibility.Visible) UpdateImagery();
            else if(pofLimited || AlternateHD || detail==Detail.Slovenia) ReadPofStatus();
            if(previous!=pofBlock && detail==Detail.Slovenia && !settle.IsEnabled && !NeedsLoad()) FinishTiles();
        }
        CancellationTokenSource importing;
        async void ChoosePofFiles() {
            if(!CanStartTransfer) return;
            var picker=new Microsoft.Win32.OpenFileDialog{
                Title=Lang.T("Import POF16 files"),Multiselect=true,CheckFileExists=true,
                Filter="POF16 RGB GeoTIFF (*.tif, *.tiff)|*.tif;*.tiff"
            };
            try {
                if(picker.ShowDialog(win)==true) await ImportPofFiles(picker.FileNames);
            } catch(Exception ex) {
                System.Diagnostics.Trace.WriteLine(ex);
                Text("PofImportResult").Text=Lang.T("Import failed. Check the files and folder permissions.");
            }
        }
        bool CanStartTransfer { get {return importing==null && !pofBusy && wanted.Count==0 && !trimming;} }
        async Task ImportPofFiles(string[] files) {
            if(!CanStartTransfer || files.Length==0) return;
            int added=0,existing=0,failed=0;
            string firstError=null;
            importing=new CancellationTokenSource();
            var token=importing.Token;
            var result=Text("PofImportResult");
            try {
                UpdateImagery();
                for(int i=0;i<files.Length && !token.IsCancellationRequested;i++) {
                    string path=files[i];
                    result.Text=String.Format(Lang.Culture,Lang.T("Importing POF16 file {0} of {1}…"),i+1,files.Length);
                    try {
                        if(await Task.Run(()=>pof.Import(path,token),token)) added++;
                        else existing++;
                    } catch(OperationCanceledException) {break;}
                    catch(Exception ex) {
                        System.Diagnostics.Trace.WriteLine(ex);
                        if(firstError==null) firstError=Path.GetFileName(path)+" — "+Lang.T(
                            ex is InvalidDataException || ex is FileFormatException || ex is NotSupportedException?
                            "Check the original POF name, RGB format and square coordinates.":
                            "Import failed. Check the files and folder permissions.");
                        failed++;
                    }
                }
            } finally {
                importing.Dispose();importing=null;
                result.Text=(token.IsCancellationRequested?Lang.T("Import stopped.")+" ":"")+
                    String.Format(Lang.Culture,Lang.T("Imported: {0} · Already saved: {1} · Failed: {2}"),added,existing,failed);
                if(failed>0) result.Text+="\n"+firstError;
                if(added>0 || existing>0) {
                    pof.Invalidate();
                    if(online && requests!=null && detail==Detail.Slovenia) RenderTiles();
                    CheckCache(false);
                }
                UpdateImagery();
            }
        }
        void SetupImagery() {
            quotaTimer.Tick+=(s,e)=>RefreshPofStatus();
            win.Closed+=(s,e)=>{quotaTimer.Stop();if(importing!=null) importing.Cancel();};
            UI<Border>("MapPage").IsVisibleChanged+=(s,e)=>{
                if((bool)e.NewValue) quotaTimer.Start();
                else quotaTimer.Stop();
            };
            UI<Grid>("ImageryPanel").IsVisibleChanged+=(s,e)=>{
                if(!(bool)e.NewValue) ResumeMapDownloads();
            };
            Click("ImportPof",ChoosePofFiles);
            Click("StopImportPof",()=>{if(importing!=null) importing.Cancel();});
            SetupLayerMenu();
            Click("OpenImagery",OpenHD);
            Click("CloseImagery",CloseImagery);
            Click("PofNearest",()=>DownloadArea(false));
            Click("PofArea",()=>DownloadArea(true));
            Click("PofStop",()=>{CancelPofPlan();CloseImagery();RenderTiles();});
            Click("StopPof",()=>{CancelPofPlan();RenderTiles();});
            foreach(int mb in new[]{500,2000,5000}) {
                int size=mb;
                Click("Target"+size,()=>{cacheTarget=size;UpdateCacheControls();});
            }
            Click("TrimCache",()=>{
                if(!trimming && importing==null && Ask(Lang.T("Remove older map images to reach the selected size? Downloading them again may use your allowance."))) CheckCache(true);
            });
            Click("ClearMapCache",()=>{
                if(Btn("ClearMapCache").IsEnabled && Ask(Lang.T("Delete all cached map images, including visible images and imported POF16 copies? Original files and download limits will be kept.")))
                    CheckCache(true,true);
            });
        }
        void ResumeMapDownloads() {
            if(!holdMapDownloads) return;
            holdMapDownloads=false;
            if(online && requests!=null && NeedsLoad()) settle.Start();
        }
        void CloseImagery() {
            Show("ImageryPanel",false);
            ResumeMapDownloads();
            Btn(cacheOnly?"MapLayers":"OpenImagery").Focus();
        }
        void UpdateImagery() {
            ReadPofStatus();
            bool running=wanted.Count>0;
            int count=Math.Max(0,Math.Min(remainingSheets,missing.Count));
            Text("PofQuota").Text=(remainingSheets<0?"—":remainingSheets.ToString())+" / "+Pof.Limit;
            string hint=running?"Downloading the selected area. Moving the map cancels the request.":
                detail!=Detail.Slovenia || !LocalView(level,viewCount)?"Zoom in on Slovenia to level 16 or closer.":
                missing.Count==0 && !sheetUnavailable?"All visible squares are available offline.":
                pofLimited?pofBlock:
                sheetUnavailable?"Some squares are unavailable. Wait 15 minutes before trying those again.":
                "Each square covers 1 km² and may exceed 80 MB. Start with the missing square nearest the center.";
            if(viewCount>10 && LocalView(level,viewCount) && !pofLimited && !running && missing.Count>0)
                hint=GardenWorkspace.L("Zoom in to download up to ten squares at once.","Za prenos več kvadratov hkrati približajte pogled na največ deset kvadratov.","Für den gemeinsamen Download auf höchstens zehn Quadrate zoomen.");
            Text("PofHint").Text=String.Format(Lang.Culture,Lang.T("Zoom level {0}"),level)+" · "+Lang.T(hint);
            Btn("PofNearest").Content=Lang.T("Download nearest square");
            Btn("PofArea").Content=Lang.T("Download visible squares")+" ("+count+")";
            bool showName=detail==Detail.Slovenia && nearestUncached!=null;
            Text("PofImportName").Text=showName?String.Format(Lang.Culture,Lang.T("Nearest missing file: {0}"),"POF_"+nearestUncached+".tif"):"";
            Show("PofImportName",showName);
            Btn("ImportPof").IsEnabled=CanStartTransfer;
            Show("ImportPof",importing==null);
            Show("StopImportPof",importing!=null);
            bool ready=detail==Detail.Slovenia && CanStartTransfer && count>0 && !pofLimited && LocalView(level,viewCount);
            Show("PofNearest",!running && detail==Detail.Slovenia && LocalView(level,viewCount));
            Show("PofArea",!running && detail==Detail.Slovenia && viewCount<=10 && count>1);
            Show("PofStop",running);
            Btn("PofNearest").IsEnabled=Btn("PofArea").IsEnabled=ready;
            UpdateCacheControls();
        }
        void UpdateCacheControls() {
            foreach(int mb in new[]{500,2000,5000}) {
                var button=Btn("Target"+mb);
                button.Tag=mb==cacheTarget?"active":null;
                button.IsEnabled=!trimming;
            }
            Btn("TrimCache").IsEnabled=CanStartTransfer && cacheBytes>cacheTarget*1000000L;
            Btn("ClearMapCache").IsEnabled=CanStartTransfer && cacheBytes>0;
        }
        async void CheckCache(bool shrink,bool clear=false) {
            if(trimming || (shrink && importing!=null) || (clear && (pofBusy || wanted.Count!=0))) return;
            int scan=++cacheScan;
            if(clear) CancelPofPlan();
            trimming=shrink;
            clearingMapCache=clear;
            cacheBytes=-1;
            Text("CacheSize").Text=Lang.T(clear?"Clearing map cache…":shrink?"Reducing cache…":"Measuring cache…");
            UpdateImagery();
            var keep=new HashSet<string>(visibleTiles.Keys.Select(k=>k.StartsWith("POF/")?k.Split('/')[1]:k.Replace('/','-')));
            string root=pof.Root;
            long target=clear?0:shrink?cacheTarget*1000000L:-1;
            try {
                if(clear) await Task.WhenAll(tileJobs.Values.ToArray());
                long bytes=await Task.Run(()=>MapCache.Measure(MapTiles.CacheRoot,root,keep,target,clear));
                if(scan!=cacheScan) return;
                cacheBytes=bytes;
                Text("CacheSize").Text=String.Format(Lang.Culture,"{0:0.0} MB",bytes/1000000.0)+
                    (clear?" · "+Lang.T(bytes==0?"Map cache cleared.":"Some images could not be deleted. Check permissions or try again later."):
                     shrink && bytes>target?" · "+Lang.T("Visible or busy images were kept."):"");
            } catch(Exception e) {
                System.Diagnostics.Trace.WriteLine(e);
                if(scan==cacheScan) Text("CacheSize").Text=Lang.T("Map cache unavailable. Check folder permissions.");
            } finally {
                if(scan==cacheScan) {
                    trimming=false;
                    clearingMapCache=false;
                    if(shrink) pof.Invalidate();
                    if(clear && online && requests!=null) {
                        holdMapDownloads=UI<Grid>("ImageryPanel").Visibility==Visibility.Visible;
                        RenderTiles();
                    }
                    UpdateImagery();
                }
            }
        }
    }
}
