using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Orchard
{
    sealed partial class App
    {
        static void MapWait(Func<bool> done,string name) {
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(10)};
            var watch=System.Diagnostics.Stopwatch.StartNew();
            timer.Tick+=(s,e)=>{if(done() || watch.ElapsedMilliseconds>8000) frame.Continue=false;};
            timer.Start();
            Dispatcher.PushFrame(frame);
            timer.Stop();
            if(!done()) throw new Exception("Map wait failed: "+name);
        }
        static void CheckHdGlow(App ui) {
            var template=(ControlTemplate)ui.win.FindResource("HdReady");
            var button=new Button{Width=44,Height=42,Padding=new Thickness(0),Template=template};
            var surface=new Canvas{Width=64,Height=64};
            Canvas.SetLeft(button,10);Canvas.SetTop(button,11);surface.Children.Add(button);
            surface.Measure(new Size(64,64));surface.Arrange(new Rect(0,0,64,64));
            button.ApplyTemplate();surface.UpdateLayout();
            var rainbow=(Border)template.FindName("Rainbow",button);
            var expected=new[]{"HdGlowOuter","HdGlowMiddle","HdGlowInner"};
            for(int i=0;i<expected.Length;i++) {
                var outline=(Border)template.FindName(expected[i],button);
                int distance=3-i;
                Check(outline!=null && outline.Margin==new Thickness(-distance) &&
                      outline.CornerRadius==new CornerRadius(10+distance) &&
                      outline.Effect==null && !outline.IsHitTestVisible &&
                      Object.ReferenceEquals(outline.Background,rainbow.Background),
                      "HD glow rounded layer "+distance+" follows the animated border");
            }
            var bitmap=new RenderTargetBitmap(64,64,96,96,PixelFormats.Pbgra32);
            bitmap.Render(surface);
            var bytes=new byte[64*64*4];bitmap.CopyPixels(bytes,64*4,0);
            Func<int,int,byte> alpha=(x,y)=>bytes[(y*64+x)*4+3];
            Check(alpha(32,7)==0 && alpha(32,56)==0 && alpha(6,32)==0 && alpha(58,32)==0 &&
                    alpha(7,8)==0 && alpha(56,55)==0,
                    "HD glow does not spill beyond three pixels or form square corners");
            Check(alpha(32,8)>0 && alpha(32,55)>0 &&
                    Math.Abs((int)alpha(32,8)-(int)alpha(32,55))<=2,
                    "HD glow is visible and symmetric above and below");
        }
        static void CheckMapLoading(App ui,string root) {
            CheckHdGlow(ui);
            var layerImages=Enum.GetValues(typeof(Layer)).Cast<Layer>().Select(l=>((Image)((Border)((Grid)ui.Btn("Layer"+l).Content).Children[0]).Child).Source).Cast<BitmapSource>().ToArray();
            var previewCredits=((TextBlock)((ToolTip)ui.UI<Border>("LayerPreviewInfo").ToolTip).Content).Text;
            Check(ui.win.FindName("LayerPreviewCredit")==null && ui.UI<Border>("LayerPreviewInfo").Focusable,"Preview credits are accessible from the info icon but occupy no menu row");
            Check(layerImages.Length==4 && layerImages.All(img=>img.PixelWidth==216 && img.PixelHeight==152 && img.IsFrozen) &&
                   layerImages.Distinct().Count()==4 && previewCredits.Contains("OpenStreetMap contributors") &&
                   previewCredits.Contains("EOX IT Services GmbH") &&
                   previewCredits.Contains("Geodetska uprava Republike Slovenije") &&
                   previewCredits.Contains("CLSS POF RGB"),
                   "Four real raster map previews are embedded with provider attribution");
            var menu=ui.UI<System.Windows.Controls.Primitives.Popup>("LayerPopup");
            var panel=ui.UI<Border>("LayerPanel");
            var positions=LayerMenuPlacement(new Size(306,460),new Size(306,49),new Point());
            Check(menu.PlacementTarget==ui.UI<StackPanel>("MapTopRight") && menu.Placement==System.Windows.Controls.Primitives.PlacementMode.Custom &&
                  panel.RenderTransform is ScaleTransform && positions[0].Point.X==0 && positions[0].Point.Y==54 &&
                  positions[1].Point.X==0,"Layer menu shares origin animation and aligns to both toolbar edges");
            Check(Enum.GetValues(typeof(Layer)).Cast<Layer>().All(l=>{var frame=(Border)((Grid)ui.Btn("Layer"+l).Content).Children[0];var thumbnail=(Image)frame.Child;var content=(Grid)ui.Btn("Layer"+l).Content;var lines=(StackPanel)content.Children[1];return frame.Height==90 && thumbnail.Stretch==Stretch.UniformToFill && frame.ClipToBounds && content.ColumnDefinitions[0].Width.Value==59 && content.ColumnDefinitions[1].Width.Value==41 && lines.Children.OfType<TextBlock>().All(t=>t.TextAlignment==TextAlignment.Right && t.TextWrapping==TextWrapping.Wrap);}),"Layer thumbnails fill the left column, all labels wrap in the right column");
            Check(ui.win.FindName("ZoomIn")==null && ui.win.FindName("ZoomOut")==null && ui.win.FindName("FitMap")==null && ui.Btn("OpenImagery").Parent==ui.UI<StackPanel>("MapTopRight"),"HD sits next to bookmarks with obsolete zoom toolbar removed");
            Check(ui.Btn("GoCenter").Content is System.Windows.Shapes.Path && ui.UI<System.Windows.Shapes.Path>("GoCenterArrow").HorizontalAlignment==HorizontalAlignment.Center && ui.UI<System.Windows.Shapes.Path>("GoCenterArrow").VerticalAlignment==VerticalAlignment.Center,"Coordinate search uses a centered vector arrow");
            var oldContext=SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            MapTiles.root=Path.Combine(root,"map-load-tests-"+Guid.NewGuid().ToString("N"));
            var encoded=new PngBitmapEncoder();
            encoded.Frames.Add(BitmapFrame.Create(BitmapSource.Create(256,256,96,96,PixelFormats.Bgr32,null,new int[256*256],1024)));
            byte[] image;
            using(var output=new MemoryStream()) { encoded.Save(output);image=output.ToArray(); }
            int sent=0,active=0,peak=0,cancelled=0;
            bool offline=false,down=false;
            TaskCompletionSource<bool> pause=null;
            MapTiles.TestSend=async (request,token)=>{
                Interlocked.Increment(ref sent);
                int running=Interlocked.Increment(ref active);
                lock(image) peak=Math.Max(peak,running);
                try {
                    var gate=pause;
                    if(gate!=null) {
                        // An uncooperative provider may return after cancellation.
                        using(token.Register(()=>Interlocked.Increment(ref cancelled))) await gate.Task.ConfigureAwait(false);
                    }
                    if(offline) throw new HttpRequestException("Offline test");
                    if(down) return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                    return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(image)};
                } finally { Interlocked.Decrement(ref active); }
            };
            try {
                var point=new Point(14.51,46.05);
                var bar=ui.UI<ProgressBar>("MapProgress");
                var retry=ui.Btn("RetryTiles");
                ui.DisplayMap(true);
                ui.mapView.Measure(new Size(560,320));ui.mapView.Arrange(new Rect(0,0,560,320));ui.mapView.UpdateLayout();
                Action finish=()=>{
                    MapWait(()=>!ui.settle.IsEnabled && ui.tileJobs.Count==0 && !ui.pofBusy,"finish");
                };
                down=true;
                ui.SetView(point,0);
                ui.RequestTiles();
                ui.RequestTiles();
                finish();
                Check(sent==1 && retry.Visibility==Visibility.Visible && bar.Visibility!=Visibility.Visible,
                    "one error and no duplicate request at minimum zoom");
                for(int i=0;i<6;i++) {ui.RenderTiles();ui.ZoomMap(ui.Mid,-120);}
                Check(!ui.settle.IsEnabled && sent==1 && retry.Visibility==Visibility.Visible,"resize and wheel cannot restart failed minimum zoom");
                down=false;
                pause=new TaskCompletionSource<bool>();
                ui.RetryMap();ui.RequestTiles();
                MapWait(()=>sent==2,"retry");
                Check(bar.Visibility==Visibility.Visible && !bar.IsIndeterminate && bar.Maximum==1 && bar.Value==0,
                    "retry progress counts one requested tile before response");
                pause.SetResult(true);pause=null;finish();
                Check(sent==2 && retry.Visibility!=Visibility.Visible && ui.visibleTiles.Values.Single().Source!=null &&
                    ui.Text("TileStatus").Text.Contains("Map ready"),"manual Retry succeeds");
                var cache=Path.Combine(MapTiles.root,"EOX2016","EOX2016-0-0-0.jpg");
                File.WriteAllText(cache+".info","0\n");
                offline=true;
                ui.SetView(point,1);ui.RequestTiles();finish();
                Check(ui.UI<Canvas>("PriorMap").Children.Count==1 && ui.UI<Canvas>("PriorMap").Visibility==Visibility.Visible &&
                    sent<=5,"offline keeps previous georeferenced layer and bounds failed requests");
                ui.SetView(point,0);ui.RequestTiles();finish();
                Check(ui.visibleTiles.Values.Single().Source!=null && retry.Visibility==Visibility.Visible,
                    "offline expired tile usable after failed refresh");
                offline=false;
                ui.RetryMap();ui.RequestTiles();finish();
                int before=sent;
                offline=true;
                ui.SetView(point,1);ui.SetView(point,0);ui.RequestTiles();finish();
                Check(sent==before && ui.visibleTiles.Values.Single().Source!=null,"offline fresh tile needs no request");
                offline=false;

                pause=new TaskCompletionSource<bool>();
                ui.SetView(point,5);ui.RequestTiles();
                MapWait(()=>active==2,"first concurrent batch");
                ui.PanMap(new Vector(1,1));ui.RequestTiles();
                for(int z=6;z<13;z++) {ui.ZoomMap(ui.Mid,120);ui.PanMap(new Vector(27,-15));}
                ui.SetView(point,0);ui.RequestTiles();
                MapWait(()=>cancelled>0,"aborted transfers");
                MapWait(()=>ui.visibleTiles.Values.Single().Source!=null,"cached view before old providers respond");
                var status=ui.Text("TileStatus").Text;
                pause.SetResult(true);pause=null;finish();
                Check(peak==2 && cancelled>0 && ui.visibleTiles.Count==1 && ui.visibleTiles.Keys.Single().Contains("/0/0/0.") &&
                    status==ui.Text("TileStatus").Text && ui.failedTiles.Count==0,"rapid pan and zoom cancel old work and ignore late answers");

                for(int zoom=0;zoom<=22;zoom++) {
                    ui.SetView(point,zoom);
                    Check(ui.level==zoom && ui.visibleTiles.Count>0 && ui.wanted.Count==0 &&
                       (zoom<16?ui.missing.Count==0:ui.missing.Count>0 && ui.missing.Count<=10)
                       && ui.visibleTiles.Keys.All(k=>k.StartsWith("EOX2016/")== (zoom<13)),
                       "automatic Slovenian overview and POF plan at zoom "+zoom);
                }
                ui.DownloadArea(false);
                Check(ui.wanted.Count==1 && ui.wanted[0]==ui.missing[0],"manual POF starts with one nearest missing sheet");
                ui.sheetRequest=new CancellationTokenSource();
                ui.pofBusy=true;
                ui.ShowLoading();
                Check(bar.IsIndeterminate,"unknown sheet size has indeterminate progress");
                ui.sheetDone=135;ui.sheetTotal=400;
                ui.ShowLoading();
                Check(!bar.IsIndeterminate && bar.Value==135 && bar.Maximum==400,"download progress uses actual bytes");
                var hd=ui.Btn("OpenImagery");
                Check(object.Equals(hd.Tag,"busy") && Math.Abs(((System.Windows.Media.RotateTransform)((System.Windows.Controls.Grid)hd.Template.FindName("HdDot",hd)).RenderTransform).Angle-121.5)<.01,
                    "HD orange progress follows received bytes");
                ui.sheetPreparing=true;ui.sheetDone=500;ui.sheetTotal=6250;
                ui.ShowLoading();
                Check(ui.Text("TileStatus").Text.Contains("Preparing") && bar.Value==500 && bar.Maximum==6250,"preparation uses actual raster rows");
                ui.SetView(new Point(16.37,48.20),19);
                Check(ui.sheetRequest.IsCancellationRequested && ui.wanted.Count==0 && ui.detail==Detail.Austria,
                    "leaving coverage cancels pending POF and selects Austria");
                ui.sheetRequest.Dispose();ui.sheetRequest=null;ui.pofBusy=false;
                ui.pof=new Pof(Path.Combine(root,"test-clss"));
                offline=true;
                int start=sent;
                ui.SetView(MapProjection.Geographic(new Point(461500,101500)),20);
                ui.RequestTiles();finish();
                Check(ui.visibleTiles.Values.All(t=>t.Source!=null) && ui.hasPof && sent==start && retry.Visibility!=Visibility.Visible,
                    "offline cached POF renders at native detail with no external requests");
                offline=false;
                ui.pof=new Pof(Path.Combine(root,"empty-map-tests"));
                for(int z=0;z<=22;z++) {
                    ui.SetView(point,z);
                    ui.RequestTiles();finish();
                    Check(ui.level==z && ui.visibleTiles.Values.All(t=>t.Source!=null) && ui.failedTiles.Count==0,
                        "simulated imagery complete at zoom "+z);
                }
                var seam=MapProjection.Geographic(new Point(462010,101010));
                ui.SetView(seam,19);
                ui.RequestTiles();finish();
                ui.Btn("OpenImagery").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                MapWait(()=>ui.cacheBytes>=0,"map cache size");
                Check(ui.UI<Grid>("ImageryPanel").Visibility==Visibility.Visible && ui.cacheBytes>0 &&
                      ui.Text("PofQuota").Text=="20 / 20" && ui.Btn("PofArea").IsEnabled &&
                      ui.missing.Count==4 && !Directory.Exists(ui.pof.Root),"opening imagery reads the budget without spending or creating files");
                int selected=0;
                string requested=null;
                ui.testSheet=async (id,ct)=>{
                    selected++; requested=id;
                    await Task.Delay(5000,ct);
                };
                ui.Btn("PofNearest").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                ui.RequestTiles();ui.RequestTiles();
                Check(ui.wanted.Single()=="462_101" && ui.pofBusy,"only the square containing the center is armed");
                ui.PanMap(new Vector(2,1));ui.RequestTiles();finish();
                Check(selected==0 && ui.wanted.Count==0 && !Directory.Exists(ui.pof.Root),"pan during settling cancels even with identical visible squares");
                ui.SetView(seam,19);ui.DownloadArea(true);ui.RequestTiles();ui.RequestTiles();
                MapWait(()=>selected==1,"one CLSS lookup");
                Check(requested=="462_101" && ui.wanted.Count==4 && ui.visibleTiles.Values.All(t=>t.Source!=null),
                    "center-first, after preview, one lookup for repeated viewport requests");
                Check(ui.Btn("StopPof").Visibility==Visibility.Visible,"cancel available directly beside progress");
                ui.Btn("StopPof").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                finish();
                Check(selected==1 && ui.wanted.Count==0 && !ui.sheetUnavailable && !Directory.EnumerateFiles(ui.pof.Root).Any(),
                    "Stop releases the lock, keeps the map and never starts the next square");
                ui.testSheet=(id,ct)=>{selected++;throw new IOException("fixture viewer failed");};
                ui.DownloadArea(true);ui.RequestTiles();finish();
                Check(selected==2 && ui.sheetUnavailable && ui.wanted.Count==0 && ui.missing.Count==3 &&
                    ui.visibleTiles.Values.All(t=>t.Source!=null),"one failed lookup stops the batch and retains the preview");
                ui.RenderTiles();ui.RequestTiles();finish();
                Check(selected==2 && !ui.missing.Contains("462_101"),"no automatic retries during CLSS backoff");
                ui.unavailable.Clear();
                ui.testSheet=null;
                ui.RenderTiles();
                var now=DateTime.UtcNow;
                for(int i=1;i<Pof.Limit;i++) ui.pof.Reserve(now,true);
                ui.DownloadArea(true);
                Check(ui.wanted.Single()=="462_101" && ui.pof.Remaining(now)==1,"visible-area budget is capped before scheduling");
                ui.CancelPofPlan();
                ui.pof.Reserve(now,true);
                ui.DownloadArea(true);
                Check(ui.wanted.Count==0 && !ui.Btn("PofNearest").IsEnabled && ui.Text("PofQuota").Text=="0 / 20",
                    "exhausted local quota disables high resolution");
                Check(!hd.IsEnabled && hd.Template==ui.win.FindResource("HdQuota"),"HD clock disables clicks at zero quota");
                ui.Btn("OpenCache").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(ui.UI<WrapPanel>("HDCommands").Visibility==Visibility.Collapsed &&
                      ui.UI<StackPanel>("CacheSection").Visibility==Visibility.Visible &&
                      ui.win.FindName("AutoPof")==null,"layers offer import and cache without download controls at zero quota");
                MapWait(()=>ui.cacheBytes>=0,"limited cache size");
                Check(ui.Text("PofHint").Text.Contains("Next attempt from") && ui.Btn("ImportPof").IsEnabled &&
                      ui.Text("PofImportName").Text.EndsWith("POF_462_101.tif"),
                    "local limit gives a retry time without disabling offline import");
                ui.pof=new Pof(Path.Combine(root,"legacy-pause"));
                ui.pof.Reserve(DateTime.UtcNow,true);
                var marker=Path.Combine(ui.pof.Root,"pause");
                File.WriteAllText(marker,"");
                ui.UpdateImagery();
                Check(ui.Text("PofQuota").Text=="19 / 20" && !ui.Btn("PofNearest").IsEnabled &&
                      ui.Text("PofHint").Text.Contains("Reason unknown") && ui.AutoStatus(false,false).Contains("Next attempt from"),
                    "legacy pause displays an unknown reason and time instead of local quota exhaustion");
                File.WriteAllText(marker,"403");
                ui.RefreshPofStatus();
                Check(ui.Text("PofHint").Text.Contains("HTTP 403") && ui.AutoStatus(false,false).Contains("denied access"),
                    "access denial is distinct from a CLSS rate limit");
                File.SetLastWriteTimeUtc(marker,DateTime.UtcNow.AddDays(-2));
                ui.RefreshPofStatus();
                Check(ui.Btn("PofNearest").IsEnabled && ui.wanted.Count==0 && !ui.pofLimited,
                    "expired pause enables manual download without starting any request");
                ui.CloseImagery();
                ui.pof=new Pof(Path.Combine(root,"map-access-denied"));
                ui.pof.Reserve(now,true);
                marker=Path.Combine(ui.pof.Root,"pause");
                File.WriteAllText(marker,"403");
                ui.RequestTiles();finish();
                ui.RefreshPofStatus();
                ui.DownloadArea(false);
                Check(ui.Text("TileStatus").Text.Contains("403") && ui.Text("PofHint").Text.Contains("403") &&
                      ui.Text("PofQuota").Text=="19 / 20" && !ui.Btn("PofNearest").IsEnabled &&
                      ui.wanted.Count==0,"Location shows the access denial and preserves local attempts "+ui.Text("TileStatus").Text+" / "+ui.Text("PofHint").Text);
                File.SetLastWriteTimeUtc(marker,now.AddHours(-25));
                ui.RefreshPofStatus();
                ui.UpdateImagery();
                Check(!ui.Text("TileStatus").Text.Contains("403") && ui.Btn("PofNearest").IsEnabled &&
                      ui.wanted.Count==0 && ui.remainingSheets==19,"expired CLSS hold clears without automatic retry");
                ui.pof=new Pof(Path.Combine(root,"map-fallback"));
                ui.UpdateImagery();
                ui.SetView(MapProjection.Geographic(new Point(461500,101500)),20);
                ui.RequestTiles();finish();
                var previousCache=ui.pof;
                ui.pof=new Pof(Path.Combine(root,"import-offline"));
                ui.pof.Reserve(DateTime.UtcNow,true);
                File.WriteAllText(Path.Combine(ui.pof.Root,"pause"),"429");
                var original=Path.Combine(root,"test-clss","461_101","POF_461_101.tif");
                int beforeImport=sent;
                offline=true;
                var job=ui.ImportPofFiles(new[]{Path.Combine(root,"POFI_461_101.tif"),original,original});
                Check(!ui.Btn("PofNearest").IsEnabled && !ui.Btn("ClearMapCache").IsEnabled &&
                      ui.Btn("StopImportPof").Visibility==Visibility.Visible,"import excludes cache clearing and downloads");
                MapWait(()=>job.IsCompleted,"offline import");
                job.GetAwaiter().GetResult();
                ui.RequestTiles();finish();
                Check(ui.hasPof && ui.gaps.Count==0 && ui.visibleTiles.All(kv=>kv.Key.StartsWith("POF/461_101/") && kv.Value.Source!=null)
                      && ui.Text("PofImportResult").Text.Contains("Imported: 1 · Already saved: 1 · Failed: 1")
                      && ui.Text("PofImportName").Text=="" && ui.Text("PofImportResult").Text.Contains("original POF name")
                      && ui.pof.Remaining(DateTime.UtcNow)==19 && ui.pof.Paused && sent==beforeImport && File.Exists(original)
                      && new Pof(ui.pof.Root).Available("461_101") && ui.Btn("ImportPof").IsEnabled,
                    "mixed offline batch replaces the preview once during CLSS pause, preserves originals and spends nothing");
                offline=false;
                ui.pof=previousCache;ui.UpdateImagery();ui.RenderTiles();ui.RequestTiles();finish();
                int realPath=0;
                var synthetic=ui.pof;
                ui.testSheet=(id,ct)=>synthetic.Download(id,new Uri("https://assets.flycom.si/clss/raw/test/af/pof/POF_"+id+".tif"),ct,
                    (part,token,progress)=>{
                        realPath++;
                        File.Copy(Path.Combine(root,"test-clss","461_101","POF_461_101.tif"),part);
                        return Task.CompletedTask;
                    });
                ui.DownloadArea(false);ui.RequestTiles();finish();
                Check(realPath==1 && ui.hasPof && ui.gaps.Count==0 && ui.wanted.Count==0 &&
                    ui.visibleTiles.All(kv=>kv.Key.StartsWith("POF/461_101/") && kv.Value.Source!=null) &&
                    synthetic.Remaining(DateTime.UtcNow)==19,"approved square replaces DOF preview only after a validated native sheet");
                ui.testSheet=null;
                ui.pof=new Pof(synthetic.Root);
                ui.DisplayMap(true);
                ui.SetView(MapProjection.Geographic(new Point(461500,101500)),20);
                int afterDownload=sent;
                ui.RequestTiles();finish();
                Check(sent==afterDownload && ui.hasPof && ui.pof.Remaining(DateTime.UtcNow)==19 && ui.wanted.Count==0,
                    "reopening the approved area uses only local imagery");
                ui.UpdateLayer();ui.RenderTiles();
                Check(ui.UI<TextBlock>("AirCredit").Visibility==Visibility.Visible,"refreshing language retains GURS credit");
                var ordinarySend=MapTiles.TestSend;
                var alpha=new PngBitmapEncoder();
                var pixels=Enumerable.Repeat(unchecked((int)0xff336622),256*256).ToArray();
                pixels[12000]=0;
                alpha.Frames.Add(BitmapFrame.Create(BitmapSource.Create(256,256,96,96,PixelFormats.Bgra32,null,pixels,1024)));
                byte[] partial;
                using(var output=new MemoryStream()) {alpha.Save(output);partial=output.ToArray();}
                int regional=0,world=0;
                MapTiles.TestSend=(req,token)=>{
                    bool global=req.RequestUri.Host=="tiles.maps.eox.at";
                    bool first=global?false:Interlocked.Increment(ref regional)==1;
                    if(global) Interlocked.Increment(ref world);
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(first?partial:image)});
                };
                ui.SetView(new Point(16.37,48.20),16);
                ui.RequestTiles();finish();
                Check(regional>1 && world>0 && ui.uncovered.Count==1 && ui.visibleTiles.Values.All(t=>t.Source!=null) &&
                    ui.visibleTiles.Where(kv=>kv.Key.StartsWith("EOX2016/")).All(kv=>
                        TileBounds(kv.Value).IntersectsWith(TileBounds(ui.visibleTiles[ui.uncovered.Single()]))),
                    "only real gaps in the regional imagery trigger a satellite fallback");
                ui.SetView(new Point(7.4474,46.9480),19);
                int limited=0;
                MapTiles.TestSend=(req,token)=>{
                    if(req.RequestUri.Host!="wmts.geo.admin.ch") return ordinarySend(req,token);
                    Interlocked.Increment(ref limited);
                    var reply=new HttpResponseMessage((HttpStatusCode)429);
                    reply.Headers.RetryAfter=new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMinutes(5));
                    return Task.FromResult(reply);
                };
                ui.RequestTiles();finish();
                int firstWave=limited;
                ui.RetryMap();ui.RequestTiles();finish();
                ui.PanMap(new Vector(400,0));ui.RequestTiles();finish();
                Check(firstWave>=1 && firstWave<=2 && limited==firstWave && ui.failedTiles.Count>0 &&
                    ui.visibleTiles.Any(kv=>kv.Key.StartsWith("EOX2016/") && kv.Value.Source!=null),
                    "regional 429 blocks Retry and pan while independent fallback still renders");
                MapTiles.TestSend=ordinarySend;
                ui.SelectMap(true);
                ui.SetView(seam,19,true);ui.RequestTiles();finish();
                int beforeReturn=sent;
                ui.DownloadArea(false);ui.RequestTiles();
                Check(ui.pofBusy,"explicit transfer is settling before leaving Location");
                ui.SelectMap(false);
                ui.SelectMap(true);
                ui.RequestTiles();finish();
                Check(sent==beforeReturn && !ui.pofBusy && ui.wanted.Count==0 && ui.approvedSheets.Count==0 &&
                      ui.level==19 && (ui.ViewCenter()-seam).Length<1e-7 && !ui.fitted,
                      "Location returns to cached view without reauthorizing POF or fetching other layers");
                int budgetBeforeTabs=ui.remainingSheets;
                offline=true;
                for(int pass=0;pass<10;pass++) {
                    ui.SelectMap(false);
                    ui.SelectMap(true);
                    ui.RequestTiles();
                    finish();
                    Check(sent==beforeReturn && !ui.pofBusy && ui.wanted.Count==0 &&
                          ui.remainingSheets==budgetBeforeTabs && ui.level==19 &&
                          (ui.ViewCenter()-seam).Length<1e-7 && ui.visibleTiles.Values.Any(tile=>tile.Source!=null),
                          "offline Location round trip retains cached tiles, center, zoom and quota "+pass);
                }
                offline=false;
                ui.Btn("OpenCache").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                MapWait(()=>ui.cacheBytes>=0,"size before clearing");
                Check(ui.Btn("ClearMapCache").IsEnabled && !ui.Btn("TrimCache").IsEnabled,
                      "clear is available below the smallest reduction target");
                int allowance=ui.remainingSheets, sends=sent;
                ui.CheckCache(true,true);
                MapWait(()=>!ui.trimming,"clear all downloaded images");
                ui.RequestTiles();
                Check(ui.cacheBytes==0 && !ui.Btn("ClearMapCache").IsEnabled && sent==sends &&
                      !ui.hasPof && ui.missing.Count>0 && ui.remainingSheets==allowance && ui.wanted.Count==0 &&
                      ui.level==19 && (ui.ViewCenter()-seam).Length<1e-7,
                      "clear includes current view without refilling, resetting allowance or moving the map");
                ui.CloseImagery();
                Check(!ui.holdMapDownloads,"map downloads resume after closing imagery");
                var manualCache=new Pof(Path.Combine(root,"manual-only"));
                ui.pof=manualCache;
                int manualTransfers=0;
                ui.testSheet=(id,ct)=>manualCache.Download(id,new Uri("https://assets.flycom.si/clss/raw/test/af/pof/POF_"+id+".tif"),ct,
                    (part,token,progress)=>{manualTransfers++;File.Copy(original,part);return Task.CompletedTask;});
                Directory.CreateDirectory(manualCache.Root);
                var waitFile=Path.Combine(manualCache.Root,"pause");
                File.WriteAllText(waitFile,"429");
                ui.SetView(seam,19,true);ui.RequestTiles();finish();
                Check(ui.pofLimited && ui.wanted.Count==0,"provider pause leaves manual HD idle");
                File.SetLastWriteTimeUtc(waitFile,DateTime.UtcNow.AddDays(-2));
                ui.RefreshPofStatus();
                ui.SelectMap(false);ui.SelectMap(true);
                ui.SetView(MapProjection.Geographic(new Point(461500,101500)),20,true);
                ui.RequestTiles();finish();
                // Pump messages beyond the previous automatic download delay.
                var idle=Task.Delay(1900);
                MapWait(()=>idle.IsCompleted,"manual-only HD after old opt-in and pause expiry");
                Check(manualTransfers==0 && manualCache.Remaining(DateTime.UtcNow)==20 && ui.wanted.Count==0 &&
                      ui.approvedSheets.Count==0 && object.Equals(hd.Tag,"ready"),"no POF request after pause, zoom, tab switch or idle with legacy opt-in");
                hd.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(ui.UI<WrapPanel>("HDCommands").Visibility==Visibility.Visible && ui.Btn("PofNearest").IsEnabled &&
                      ui.wanted.Count==0 && manualTransfers==0,"HD asks which squares to download before making a request");
                ui.Btn("PofNearest").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                ui.RequestTiles();finish();
                Check(manualTransfers==1 && manualCache.Remaining(DateTime.UtcNow)==19 && ui.gaps.Count==0 &&
                      object.Equals(hd.Tag,"saved") && ((FrameworkElement)hd.Template.FindName("DownloadArrow",hd)).Visibility==Visibility.Collapsed &&
                      ui.visibleTiles.All(t=>t.Key.StartsWith("POF/461_101/") && t.Value.Source!=null),
                      "manual HD downloads exactly one validated square and shows the saved indicator");
                ui.SelectMap(false);ui.SelectMap(true);ui.RequestTiles();finish();
                Check(ui.hasPof && manualTransfers==1 && ui.wanted.Count==0 && object.Equals(hd.Tag,"saved"),
                      "returning to Location reuses the saved HD square without another transfer");
                ui.testSheet=null;
                ui.SelectMap(false);
                CheckMapCache(root);
                foreach(var language in new[]{"sl","de"}) {
                    Lang.Code=language;
                    ui.UpdateImagery();
                    Check(new[]{"Preparing POF RGB…","Map ready","Preparing map…","POF unavailable. Showing fallback imagery.","Retry",
                          "Download nearest square","Download visible squares","Map imagery","Map cache","Stop download","Measuring cache…",
                          "Nearest missing file: {0}","Import POF16 files","Stop import","CLSS denied access (HTTP 403).","Next attempt from {0}.",
                          "Clear cache","Clearing map cache…","Map cache cleared."}
                        .All(k=>Lang.T(k)!=k),"localized loading messages "+language);
                }
            } finally {
                Lang.Code="en";
                if(pause!=null) pause.TrySetResult(true);
                ui.StopTiles();ui.online=false;ui.testSheet=null;
                MapTiles.TestSend=null;
                SynchronizationContext.SetSynchronizationContext(oldContext);
            }
        }
        static void CheckMapCache(string root) {
            var home=Path.Combine(root,"map-cache-fixture");
            string sheets=Directory.CreateDirectory(Path.Combine(home,"CLSS-2023-2025")).FullName;
            string tiles=Directory.CreateDirectory(Path.Combine(home,"GURS")).FullName;
            string dir=Directory.CreateDirectory(Path.Combine(sheets,"462_101")).FullName;
            string journal=Path.Combine(home,"plants.db"),budget=Path.Combine(sheets,"requests.txt");
            string tile=Path.Combine(tiles,"DOF025-10-13-25.png");
            foreach(string path in new[]{journal,budget,Path.Combine(sheets,"pause"),Path.Combine(sheets,"active.part"),
                    Path.Combine(tiles,"unknown.png"),tile,tile+".info",Path.Combine(dir,"POF_462_101.tif"),
                    Path.Combine(dir,"1250.png"),Path.Combine(dir,"250.png")}) File.WriteAllBytes(path,new byte[100]);
            File.SetLastWriteTimeUtc(tile,DateTime.UtcNow.AddDays(-1));
            var keep=new HashSet<string>{"462_101"};
            using(File.Open(tile+".info",FileMode.Open,FileAccess.Read,FileShare.None))
                Check(MapCache.Measure(home,sheets,keep,0)==500 && File.Exists(tile),
                      "a busy metadata file protects the entire cache entry");
            Check(MapCache.Measure(home,sheets,keep,-1)==500 && File.Exists(tile) &&
                  MapCache.Measure(home,sheets,keep,0)==300 && !File.Exists(tile) && Directory.Exists(dir),
                  "cache measures complete imagery only and protects visible sheets");
            File.WriteAllBytes(tile,new byte[100]);
            File.WriteAllBytes(Path.Combine(tiles,"DOF025-10-14-25.png.info"),new byte[100]);
            File.WriteAllBytes(Path.Combine(sheets,"462_101.lock"),new byte[1]);
            Check(MapCache.Measure(home,sheets,keep,0,true)==300 && !File.Exists(tile) && Directory.Exists(dir),
                  "clear removes orphaned tiles and metadata but honors CLSS locks");
            File.Delete(Path.Combine(sheets,"462_101.lock"));
            File.Delete(Path.Combine(dir,"250.png"));
            Check(MapCache.Measure(home,sheets,keep,0,true)==0 && !Directory.Exists(dir) &&
                  File.Exists(journal) && File.Exists(budget) && File.Exists(Path.Combine(sheets,"pause")) &&
                  File.Exists(Path.Combine(sheets,"active.part")) && File.Exists(Path.Combine(tiles,"unknown.png")),
                  "cache cleanup excludes journal, quota, pause, active download and unknown files");
        }
    }
}
