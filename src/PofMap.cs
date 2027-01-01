using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Orchard
{
    sealed partial class App
    {
#if TEST
        Pof pof=new Pof(Path.Combine(Path.GetTempPath(),"test-pof-"+Guid.NewGuid().ToString("N")));
#else
        Pof pof=new Pof(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "My Orchard Public","CLSS-2023-2025"));
#endif
        readonly Dictionary<string,DateTime> unavailable=new Dictionary<string,DateTime>();
        readonly List<string> wanted=new List<string>();
        readonly List<Rect> gaps=new List<Rect>();
        bool hasPof,pofBusy,pofLimited,sheetUnavailable;
        readonly List<string> missing=new List<string>();
        readonly HashSet<string> approvedSheets=new HashSet<string>();
        int viewCount;
        string currentSheet,nearestUncached;
        CancellationTokenSource sheetRequest;
        Point[] footprint;
        Rect viewBounds;

        readonly System.Windows.Threading.DispatcherTimer autoPofTimer=new System.Windows.Threading.DispatcherTimer {
            Interval=TimeSpan.FromMilliseconds(1200)
        };
        bool autoPof,autoBatch,autoStopped;
        DateTime autoRetry;
        void SetupAutoPof() {
            var toggle=UI<CheckBox>("AutoPof");
            toggle.IsChecked=autoPof=db.LoadAutoPof();
            toggle.Click+=(s,e)=>{
                bool on=toggle.IsChecked==true;
                if(!db.SaveAutoPof(on)) {
                    toggle.IsChecked=autoPof;
                    Message(Lang.T("Could not save the POF16 setting."),true);
                    return;
                }
                AnimatePlannedSwitch(toggle);
                autoPof=on;
                if(!on) {
                    autoStopped=false;
                    autoPofTimer.Stop();
                    if(autoBatch) {CancelPofPlan();RenderTiles();}
                } else QueueAutoPof();
            };
            autoPofTimer.Tick+=(s,e)=>StartAutoPof();
            mapView.LostMouseCapture+=(s,e)=>QueueAutoPof();
            win.Closed+=(s,e)=>autoPofTimer.Stop();
        }
        bool CanAutoPof() {
            return autoPof && !autoStopped && mainMap && online && automatic && requests!=null &&
                detail==Detail.Slovenia && LocalView(level,viewCount) && missing.Count>0 &&
                CanStartTransfer && !holdMapDownloads && !mapView.IsMouseCaptured && !settle.IsEnabled &&
                !NeedsLoad() && DateTime.UtcNow>=autoRetry && win.WindowState!=WindowState.Minimized &&
                UI<Grid>("ImageryPanel").Visibility!=Visibility.Visible &&
                UI<Grid>("SettingsPanel").Visibility!=Visibility.Visible;
        }
        void QueueAutoPof() {
            if(CanAutoPof() && !autoPofTimer.IsEnabled) autoPofTimer.Start();
        }
        void StartAutoPof() {
            autoPofTimer.Stop();
            if(!CanAutoPof()) return;
            // Re-evaluate the current viewport after settling, never a stored list of coordinates.
            ReadPofLimit();
            if(pofLimited) { FinishTiles();return; }
            autoBatch=true;
            approvedSheets.UnionWith(missing.Take(remainingSheets));
            RenderTiles();
        }
        void StopPofForView() {
            CancelPofPlan();
            autoStopped=true;
        }
        void ClearSheets() {
            CancelPofPlan();
            missing.Clear();gaps.Clear();viewCount=0;nearestUncached=null;
            hasPof=pofLimited=sheetUnavailable=false;
        }
        void CancelPofPlan() {
            autoPofTimer.Stop();autoBatch=autoStopped=false;
            approvedSheets.Clear();
            wanted.Clear();
            if(sheetRequest!=null) sheetRequest.Cancel();
        }

        // A wide overview can show cached sheets, but must never trigger a
        // bulk download. Retrieve only a settled orchard-scale viewport.
        static bool LocalView(int zoom,int count) {return zoom>=17 && count>0 && count<=10;}
        bool LimitApplies {get{return pofLimited && detail==Detail.Slovenia && LocalView(level,viewCount) && gaps.Count>0;}}
        void PlanSheets(HashSet<string> active) {
            footprint=new[]{new Point(),new Point(2*Mid.X,0),new Point(2*Mid.X,2*Mid.Y),new Point(0,2*Mid.Y)}
                .Select(p=>MapProjection.Ground(FromScreen(p))).ToArray();
            viewBounds=Pof.Bounds(footprint);
            var view=Pof.Sheets(footprint);
            var center=MapProjection.Ground(FromScreen(Mid));
            wanted.Clear();missing.Clear();gaps.Clear();hasPof=sheetUnavailable=false;
            viewCount=view.Count;nearestUncached=null;
            bool fetch=LocalView(level,viewCount);
            var now=DateTime.UtcNow;
            IEnumerable<KeyValuePair<string,Rect>> ordered=view;
            if(fetch) ordered=view.OrderBy(pair=>(pair.Value.TopLeft+new Vector(500,500)-center).LengthSquared);
            foreach(var pair in ordered) {
                if(pof.Cached(pair.Key)) {
                    hasPof=true;
                    DrawSheet(pair.Key,pair.Value,active);
                } else {
                    // Keep the ordinary map visible until the GeoTIFF is validated.
                    gaps.Add(pair.Value);
                    DateTime retry;
                    if(!fetch) continue;
                    if(nearestUncached==null) nearestUncached=pair.Key;
                    if(unavailable.TryGetValue(pair.Key,out retry)) {
                        if(now<retry) {sheetUnavailable=true;continue;}
                        unavailable.Remove(pair.Key);
                    }
                    missing.Add(pair.Key);
                    if(approvedSheets.Contains(pair.Key)) wanted.Add(pair.Key);
                }
            }
            approvedSheets.IntersectWith(wanted);
            if(sheetRequest!=null && !approvedSheets.Contains(currentSheet)) sheetRequest.Cancel();
            bool clss=hasPof;
            UI<System.Windows.Documents.Run>("GursLayer").Text="Geodetska uprava Republike Slovenije (GURS) · "+
                (clss?"POF RGB"+(gaps.Count>0?" + DOF025":""):"DOF025");
            UI<System.Windows.Documents.Run>("AirDate").Text=(clss?"CLSS 2023–2025 · ":"")+
                (gaps.Count==0?"":Lang.T("Service as accessed ")+DateTime.Today.ToString("yyyy-MM-dd",Inv)+" · ");
        }
        void DownloadArea(bool all) {
            if(!online || detail!=Detail.Slovenia || !CanStartTransfer || !LocalView(level,viewCount)) return;
            UpdateImagery();
            if(pofLimited || missing.Count==0 || trimming) return;
            // Freeze the approved IDs. A resize can remove sheets but never
            // adds a new one to the user's selection.
            autoPofTimer.Stop();autoStopped=true;autoBatch=false;
            approvedSheets.UnionWith(missing.Take(all?remainingSheets:1));
            fitted=false;
            CloseImagery();
            RenderTiles();
        }
        void DrawSheet(string id,Rect sheet,HashSet<string> active) {
            int count=level>=18?5:1;
            double size=1000.0/count;
            for(int y=0;y<count;y++) for(int x=0;x<count;x++) {
                var origin=new Point(sheet.Left+x*size,sheet.Bottom-y*size);
                var part=new Rect(origin.X,origin.Y-size,size,size);
                if(!viewBounds.IntersectsWith(part) || !Pof.Intersects(footprint,part)) continue;
                string key="POF/"+id+"/"+(count==1?(level<=14?"250":"1250"):x+"/"+y);
                var image=Tile(key,active,true);
                Panel.SetZIndex(image,2);
                ProjectTile(image,origin,size);
            }
        }
        bool NeedsFallback(Point origin,double size) {
            var tile=new Rect(origin.X,origin.Y-size,size,size);
            if(!viewBounds.IntersectsWith(tile)) return false;
            if(!hasPof) return Pof.Intersects(footprint,tile);
            foreach(var gap in gaps)
                if(Pof.Intersects(footprint,Rect.Intersect(gap,tile))) return true;
            return false;
        }
        // Identical corner projection for the POF mosaic and WMTS fallback.
        void ProjectTile(Image img,Point origin,double size) {
            Point tl=ToScreen(MapProjection.Geographic(origin));
            Vector across=ToScreen(MapProjection.Geographic(origin+new Vector(size,0)))-tl;
            Vector down=ToScreen(MapProjection.Geographic(origin-new Vector(0,size)))-tl;
            Canvas.SetLeft(img,tl.X);
            Canvas.SetTop(img,tl.Y);
            img.SnapsToDevicePixels=false;
            img.Width=img.Height=256;
            across*=1+.7/across.Length;
            down*=1+.7/down.Length;
            img.RenderTransform=new MatrixTransform(across.X/256,across.Y/256,down.X/256,down.Y/256,0,0);
        }

        async void RequestSheet() {
            if(pofBusy || wanted.Count==0 || requests==null || requests.IsCancellationRequested || settle.IsEnabled) return;
            pofBusy=true;
            sheetPreparing=false;sheetDone=0;sheetTotal=null;
            string id=currentSheet=wanted[0];
            sheetRequest=CancellationTokenSource.CreateLinkedTokenSource(requests.Token);
            var cancel=sheetRequest.Token;
            ShowLoading();
            try {
                await Task.Delay(450,cancel);
                if(!approvedSheets.Contains(id)) return;
                Directory.CreateDirectory(pof.Root);
                // Only one process may resolve and transfer this square.
                using(var guard=new FileStream(Path.Combine(pof.Root,id+".lock"),FileMode.CreateNew,
                    FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose)) {
                    if(pof.Available(id)) return;
                    if(pof.Paused || !pof.Reserve(DateTime.UtcNow,false)) {
                        approvedSheets.Clear();
                        return;
                    }
#if TEST
                    if(testSheet==null) throw new InvalidOperationException("No live CLSS requests during tests.");
                    await testSheet(id,cancel);
#else
                    if(!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()) throw new IOException();
                    var uri=await ClssViewer.Find(win,id,Path.Combine(pof.Root,"Viewer"),cancel);
                    cancel.ThrowIfCancellationRequested();
                    if(uri==null) throw new InvalidDataException();
                    await pof.Download(id,uri,cancel,(preparing,done,total)=>{
                        if(cancel.IsCancellationRequested) return;
                        win.Dispatcher.BeginInvoke(new Action(()=>{
                            if(cancel.IsCancellationRequested || sheetRequest==null || sheetRequest.Token!=cancel) return;
                            sheetPreparing=preparing;sheetDone=done;sheetTotal=total;
                            ShowLoading();
                        }));
                    });
#endif
                }
            } catch(Exception ex) {
                if(!cancel.IsCancellationRequested) {
                    System.Diagnostics.Trace.WriteLine(ex);
                    if(!pof.Paused) {
                        unavailable[id]=DateTime.UtcNow.AddMinutes(15);
                        if(autoBatch) autoRetry=unavailable[id];
                    }
                    approvedSheets.Clear();
                }
            } finally {
                sheetRequest.Dispose();sheetRequest=null;pofBusy=false;
                if(online && requests!=null && detail==Detail.Slovenia) {
                    pof.Invalidate();
                    // A late cancellation must not restart the debounce timer
                    // or rebuild a view that was opened in the meantime.
                    if(!cancel.IsCancellationRequested) {
                        approvedSheets.Remove(id);
                        UpdateImagery();
                        RenderTiles();
                    } else if(wanted.Count>0) UpdateLoad();
                    else QueueAutoPof();
                    if(UI<Grid>("ImageryPanel").IsVisible) {
                        if(!trimming) CheckCache(false);
                        else UpdateImagery();
                    }
                }
            }
        }
#if TEST
        internal Func<string,CancellationToken,Task> testSheet;
#endif
    }
}
