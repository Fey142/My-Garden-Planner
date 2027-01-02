using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;

namespace Orchard
{
    // CLSS publishes links per square in the interactive map, not a URL
    // template. Use its normal square selection; never guess flight blocks.
    internal static class ClssViewer
    {
        // Both CLSS controllers can surface the browser flyout for a popup download.
        // Transfer progress and cancellation are already available on the map.
        internal static void HideBrowserChrome(CoreWebView2 view) {
            // The offscreen portal can show its hovered download URL over the WPF map.
            // Keep the real transfer and progress intact, but suppress native browser chrome.
            view.Settings.IsStatusBarEnabled=false;
            view.IsDefaultDownloadDialogOpenChanged+=(sender,args)=>{
                if(view.IsDefaultDownloadDialogOpen) view.CloseDefaultDownloadDialog();
            };
            if(view.IsDefaultDownloadDialogOpen) view.CloseDefaultDownloadDialog();
        }

        static bool loaderConfigured;
        internal static Task<CoreWebView2Environment> CreateEnvironment(string folder)
        {
            if(!loaderConfigured){
                CoreWebView2Environment.SetLoaderDllFolderPath(BridgeResources.LoaderFolder);
                loaderConfigured=true;
            }
            return CoreWebView2Environment.CreateAsync(null,folder,null);
        }
        public static async Task Download(Window owner,string id,Pof pof,CancellationToken cancel,Pof.Report report)
        {
            cancel.ThrowIfCancellationRequested();
            var env=await CreateEnvironment(Path.Combine(pof.Root,"Viewer"));
            cancel.ThrowIfCancellationRequested();
            // The page lays out its map only in an active controller. Keep that
            // surface separate from the orchard, with no focus or taskbar entry.
            var host=new Window{Owner=owner,ShowInTaskbar=false,ShowActivated=false,
                WindowStyle=WindowStyle.None,Opacity=0,Width=1,Height=1};
            host.Show();
            CoreWebView2Controller control=null;
            try {
                control=await env.CreateCoreWebView2ControllerAsync(new WindowInteropHelper(host).Handle);
                cancel.ThrowIfCancellationRequested();
                control.IsVisible=true;
                control.ShouldDetectMonitorScaleChanges=false;
                control.RasterizationScale=1;
                control.Bounds=new System.Drawing.Rectangle(0,0,1600,900);
                var web=control.CoreWebView2;
                HideBrowserChrome(web);
                web.Settings.AreHostObjectsAllowed=false;
                web.Settings.IsWebMessageEnabled=false;
                web.Settings.AreDefaultScriptDialogsEnabled=false;
                web.Settings.AreDevToolsEnabled=false;
                web.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
                web.NewWindowRequested+=(s,e)=>e.Handled=true;
                EventHandler<CoreWebView2DownloadStartingEventArgs> deny=(s,e)=>{e.Handled=true;e.Cancel=true;};
                EventHandler<CoreWebView2NavigationStartingEventArgs> viewer=(s,e)=>{
                    if(!e.Uri.StartsWith("https://clss.si/",StringComparison.Ordinal)) e.Cancel=true;
                };
                web.DownloadStarting+=deny;
                web.NavigationStarting+=viewer;
                // No point clouds are needed to select a square in the 2D map.
                web.AddWebResourceRequestedFilter("*/ept-data/*",CoreWebView2WebResourceContext.All);
                web.WebResourceRequested+=(s,e)=>e.Response=env.CreateWebResourceResponse(null,204,"No Content","");
                CoreWebView2Frame map=null;
                web.FrameCreated+=(s,e)=>{
                    var frame=e.Frame;
                    // The host can load additional frames after the map.
                    // Never let an unrelated frame replace the CLSS viewer.
                    frame.NavigationCompleted+=async (sender,args)=>{
                        if(!args.IsSuccess || cancel.IsCancellationRequested) return;
                        try {
                            string trusted=await frame.ExecuteScriptAsync("location.origin === 'https://lift.clss.si'");
                            if(trusted=="true" && !cancel.IsCancellationRequested) map=frame;
                        } catch(InvalidOperationException) {}
                        catch(System.Runtime.InteropServices.COMException) {}
                    };
                };
                web.Navigate(Pof.ViewerUrl(id));
                for(int i=0;i<60;i++) {
                    await Task.Delay(400,cancel);
                    if(map==null) continue;
                    // Select the center of the left-hand map once it has rendered.
                    string point=await map.ExecuteScriptAsync(@"(()=>{
                        if(location.origin!=='https://lift.clss.si')return null;
                        const canvas=document.querySelector('.ol-viewport canvas');
                        if(!canvas)return null;
                        const r=canvas.closest('.ol-viewport').getBoundingClientRect();
                        return r.width>100&&r.height>100?{x:r.left+r.width/2,y:r.top+r.height/2}:null;
                    })()");
                    if(point=="null") continue;
                    if(i%6==0) {
                        string pos=await web.ExecuteScriptAsync(@"(()=>{const f=Array.from(document.querySelectorAll('iframe'))
                            .find(el=>el.src.startsWith('https://lift.clss.si/') && el.clientWidth>100 && el.clientHeight>100);
                            if(!f)return null;const r=f.getBoundingClientRect();const p="+point+
                            ";return {x:r.left+p.x,y:r.top+p.y}})()");
                        if(pos=="null") continue;
                        foreach(var action in new[]{"mousePressed","mouseReleased"})
                        {
                            cancel.ThrowIfCancellationRequested();
                            await web.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",pos.TrimEnd('}')+
                                ",\"button\":\"left\",\"type\":\""+action+"\",\"clickCount\":1}");
                        }
                    }
                    string link=await map.ExecuteScriptAsync(@"(()=>{if(location.origin!=='https://lift.clss.si')return null;
                        const a=Array.from(document.links).find(a=>a.pathname.endsWith('/POF_"+id+@".tif'));
                        return a?encodeURIComponent(a.href):null;})()");
                    if(link=="null") continue;
                    var uri=Pof.PublicLink(id,Uri.UnescapeDataString(link.Trim('"')));
                    if(uri==null) throw new InvalidDataException();
                    // Follow the actual link as the browser does, retaining the
                    // portal document as the opener. Do not navigate directly to
                    // assets.flycom.si or synthesize cookies/referer headers.
                    var opener=web;
                    var receiving=await env.CreateCoreWebView2ControllerAsync(new WindowInteropHelper(host).Handle);
                    try {
                        receiving.Bounds=new System.Drawing.Rectangle(0,0,1600,900);
                        receiving.IsVisible=true;
                        var target=receiving.CoreWebView2;
                        HideBrowserChrome(target);
                        target.Settings.AreHostObjectsAllowed=false;
                        target.Settings.IsWebMessageEnabled=false;
                        target.Settings.AreDefaultScriptDialogsEnabled=false;
                        target.Settings.AreDevToolsEnabled=false;
                        target.PermissionRequested+=(sender,args)=>args.State=CoreWebView2PermissionState.Deny;
                        target.NewWindowRequested+=(sender,args)=>args.Handled=true;
                        await pof.Download(id,uri,cancel,(part,token,progress)=>
                            Receive(opener,target,map,link,uri,pof,part,token,progress),report);
                    } finally { receiving.Close(); }
                    return;
                }
                throw new InvalidDataException("CLSS link unavailable");
            } finally { if(control!=null) control.Close(); if(host.IsVisible) host.Close(); }
        }

        // Let the portal open the published link in a same-profile WebView. Never export its cookies,
        // follow redirects, retry a rejected request or save other downloads.
        internal static async Task Receive(CoreWebView2 opener,CoreWebView2 web,CoreWebView2Frame map,
            string encodedLink,Uri link,Pof pof,string part,CancellationToken token,Pof.Report report) {
            var done=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            CoreWebView2DownloadOperation file=null;
            bool started=false,headers=false,acceptedPopup=false,requested=false;
            ulong navigationId=0;
            EventHandler<CoreWebView2WebResourceRequestedEventArgs> request=(s,e)=>{
                // WebView raises two provisional navigation events for this popup.
                // Permit exactly one actual selected file request, never a duplicate.
                if(e.Request.Uri!=link.AbsoluteUri || requested || token.IsCancellationRequested) {
                    e.Response=web.Environment.CreateWebResourceResponse(null,204,"No Content","");
                    if(e.Request.Uri==link.AbsoluteUri && requested)
                        done.TrySetException(new InvalidDataException("Duplicate CLSS request"));
                } else requested=true;
            };
            EventHandler<CoreWebView2NewWindowRequestedEventArgs> popup=(s,e)=>{
                e.Handled=true;
                Uri origin;
                if(acceptedPopup || done.Task.IsCompleted || token.IsCancellationRequested ||
                    !e.IsUserInitiated || e.Uri!=link.AbsoluteUri ||
                    e.OriginalSourceFrameInfo==null ||
                    !Uri.TryCreate(e.OriginalSourceFrameInfo.Source,UriKind.Absolute,out origin) ||
                    origin.Scheme!="https" || origin.Host!="lift.clss.si" || !origin.IsDefaultPort)
                    return;
                acceptedPopup=true;
                e.NewWindow=web;
                web.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
                web.WebResourceRequested+=request;
            };
            EventHandler<CoreWebView2NavigationStartingEventArgs> navigate=(s,e)=>{
                if(!acceptedPopup || requested || e.IsRedirected || e.Uri!=link.AbsoluteUri) {
                    e.Cancel=true;
                    done.TrySetException(new InvalidDataException("Unexpected CLSS navigation"));
                } else {started=true;navigationId=e.NavigationId;}
            };
            EventHandler<CoreWebView2WebResourceResponseReceivedEventArgs> response=(s,e)=>{
                if(e.Request.Uri!=link.AbsoluteUri) return;
                try {
                    var h=e.Response.Headers;
                    headers=true;
                    pof.CheckResponse(e.Response.StatusCode,h.Contains("Retry-After")?h.GetHeader("Retry-After"):null,h.Contains("Date")?h.GetHeader("Date"):null);
                } catch(Exception ex) {done.TrySetException(ex);}
            };
            EventHandler<object> changed=(s,e)=>{
                try {
                    long bytes=file.BytesReceived;
                    long? size=checked((long?)file.TotalBytesToReceive);
                    if(size<=0) size=null;
                    if(bytes>Pof.MaxBytes || size>Pof.MaxBytes || file.State==CoreWebView2DownloadState.Interrupted)
                        throw new IOException("CLSS download interrupted or too large");
                    if(report!=null) report(false,bytes,size);
                    if(file.State==CoreWebView2DownloadState.Completed) {
                        if(size.HasValue && bytes!=size) throw new InvalidDataException();
                        done.TrySetResult(true);
                    }
                } catch(Exception ex) {done.TrySetException(ex);}
            };
            EventHandler<CoreWebView2DownloadStartingEventArgs> download=(s,e)=>{
                e.Handled=true;
                if(!acceptedPopup || done.Task.IsCompleted || file!=null || e.DownloadOperation.Uri!=link.AbsoluteUri ||
                    e.DownloadOperation.TotalBytesToReceive>Pof.MaxBytes) {
                    e.Cancel=true;
                    done.TrySetException(new InvalidDataException("Unexpected CLSS download"));
                    return;
                }
                e.ResultFilePath=part;
                file=e.DownloadOperation;
                file.BytesReceivedChanged+=changed;
                file.StateChanged+=changed;
                changed(file,EventArgs.Empty);
            };
            EventHandler<CoreWebView2NavigationCompletedEventArgs> loaded=async (s,e)=>{
                // A download can complete navigation with OperationCanceled before
                // DownloadStarting. Allow the response headers and that event to arrive.
                if(!started || e.NavigationId!=navigationId || done.Task.IsCompleted || file!=null) return;
                int status=e.HttpStatusCode;
                await Task.Delay(1500);
                if(e.NavigationId!=navigationId || file!=null || done.Task.IsCompleted) return;
                try {
                    if(!headers && status!=0) pof.CheckResponse(status,null);
                    throw new InvalidDataException("CLSS did not return a file");
                } catch(Exception ex) {done.TrySetException(ex);}
            };
            web.NavigationStarting+=navigate;
            web.WebResourceResponseReceived+=response;
            web.DownloadStarting+=download;
            web.NavigationCompleted+=loaded;
            opener.NewWindowRequested+=popup;
            try {
                using(token.Register(()=>done.TrySetCanceled())) {
                    token.ThrowIfCancellationRequested();
                    string point=await map.ExecuteScriptAsync(@"(()=>{
                        if(location.origin!=='https://lift.clss.si')return null;
                        const a=Array.from(document.links).find(a=>encodeURIComponent(a.href)==="+encodedLink+@");
                        if(!a || a.target!=='_blank')return null;
                        a.scrollIntoView({block:'center',inline:'nearest',behavior:'instant'});
                        const r=a.getBoundingClientRect();
                        const x=r.left+r.width/2,y=r.top+r.height/2;
                        const el=document.elementFromPoint(x,y);
                        return r.width>0&&r.height>0&&el&&(a===el||a.contains(el))?{x,y}:null;
                    })()");
                    if(point=="null")throw new InvalidDataException("CLSS download link not visible");
                    string pos=await opener.ExecuteScriptAsync(@"(()=>{const f=Array.from(document.querySelectorAll('iframe'))
                        .find(el=>el.src.startsWith('https://lift.clss.si/') && el.clientWidth>100 && el.clientHeight>100);
                        if(!f)return null;const r=f.getBoundingClientRect();const p="+point+
                        ";return {x:r.left+p.x,y:r.top+p.y}})()");
                    if(pos=="null")throw new InvalidDataException("CLSS download frame unavailable");
                    foreach(var action in new[]{"mousePressed","mouseReleased"}) {
                        token.ThrowIfCancellationRequested();
                        await opener.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",pos.TrimEnd('}')+
                            ",\"button\":\"left\",\"type\":\""+action+"\",\"clickCount\":1}");
                    }
                    var initiated=await Task.WhenAny(done.Task,Task.Delay(10000,token));
                    if(initiated!=done.Task && !acceptedPopup)
                        throw new InvalidDataException("CLSS did not open the selected download");
                    await done.Task;
                }
            } finally {
                opener.NewWindowRequested-=popup;
                if(acceptedPopup){web.WebResourceRequested-=request;web.RemoveWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);}
                web.NavigationStarting-=navigate;
                web.WebResourceResponseReceived-=response;
                web.DownloadStarting-=download;
                web.NavigationCompleted-=loaded;
                if(file!=null) {
                    file.BytesReceivedChanged-=changed;
                    file.StateChanged-=changed;
                    if(file.State==CoreWebView2DownloadState.InProgress) file.Cancel();
                }
            }
        }
    }
}
