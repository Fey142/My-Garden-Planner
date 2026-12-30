using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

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

        void SetupImagery() {
            quotaTimer.Tick+=(s,e)=>{
                if(sheetUnavailable && unavailable.Values.Any(t=>t<=DateTime.UtcNow)) RenderTiles();
                else UpdateImagery();
            };
            win.Closed+=(s,e)=>quotaTimer.Stop();
            UI<Grid>("ImageryPanel").IsVisibleChanged+=(s,e)=>{
                if((bool)e.NewValue) quotaTimer.Start();
                else { quotaTimer.Stop(); ResumeMapDownloads(); }
            };
            Click("OpenImagery",()=>{
                ClosePlaces(true);
                Show("ImageryPanel",true);
                UI<ScrollViewer>("ImageryScroll").ScrollToHome();
                Btn("CloseImagery").Focus();
                if(sheetUnavailable) RenderTiles();
                if(!trimming) CheckCache(false);
                else UpdateImagery();
            });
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
                if(!trimming && Ask(Lang.T("Remove older map images to reach the selected size? Downloading them again may use your allowance."))) CheckCache(true);
            });
            Click("ClearMapCache",()=>{
                if(Btn("ClearMapCache").IsEnabled && Ask(Lang.T("Delete all downloaded map images, including visible images and POF16? Download limits will not reset. To use the images offline again, download them again.")))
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
            Btn("OpenImagery").Focus();
        }
        void UpdateImagery() {
            remainingSheets=pof.Remaining(DateTime.UtcNow);
            bool paused=pof.Paused;
            pofLimited=remainingSheets<=0 || paused;
            bool running=wanted.Count>0;
            int count=Math.Max(0,Math.Min(remainingSheets,missing.Count));
            Text("PofQuota").Text=(remainingSheets<0?"—":remainingSheets.ToString())+" / "+Pof.Limit;
            string hint=running?"Downloading the selected area. Moving the map cancels the request.":
                detail!=Detail.Slovenia || !LocalView(level,viewCount)?"Zoom in on Slovenia to level 17 or closer, with at most ten visible squares.":
                missing.Count==0 && !sheetUnavailable?"All visible squares are available offline.":
                paused?"CLSS has paused downloads. Saved images remain available.":
                remainingSheets<0?"Cannot read the download allowance. Check folder permissions.":
                remainingSheets==0?"No local attempts left. The allowance renews gradually over 24 hours.":
                sheetUnavailable?"Some squares are unavailable. Wait 15 minutes before trying those again.":
                "Each square covers 1 km² and may exceed 80 MB. Start with the missing square nearest the center.";
            Text("PofHint").Text=String.Format(Lang.Culture,Lang.T("Zoom level {0}"),level)+" · "+Lang.T(hint);
            Btn("PofNearest").Content=Lang.T("Download nearest square");
            Btn("PofArea").Content=Lang.T("Download visible squares")+" ("+count+")";
            bool ready=detail==Detail.Slovenia && !running && count>0 && !pofLimited && !pofBusy && !trimming;
            Show("PofNearest",!running && detail==Detail.Slovenia && LocalView(level,viewCount));
            Show("PofArea",!running && detail==Detail.Slovenia && count>1);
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
            Btn("TrimCache").IsEnabled=!trimming && !pofBusy && wanted.Count==0 && cacheBytes>cacheTarget*1000000L;
            Btn("ClearMapCache").IsEnabled=!trimming && !pofBusy && wanted.Count==0 && cacheBytes>0;
        }
        async void CheckCache(bool shrink,bool clear=false) {
            if(trimming || (clear && (pofBusy || wanted.Count!=0))) return;
            int scan=++cacheScan;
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
