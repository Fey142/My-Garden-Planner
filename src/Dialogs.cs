using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace Orchard
{
    // Startup recovery and the updater helper can run before App and its artwork load.
    static class Dialogs
    {
        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo
        {
            public int Size;
            public int Left,Top,Right,Bottom;
            public int WorkLeft,WorkTop,WorkRight,WorkBottom;
            public int Flags;
        }
        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromWindow(IntPtr window,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);

        internal static Size AvailableSize(Window owner)
        {
            var handle=owner==null?IntPtr.Zero:new WindowInteropHelper(owner).Handle;
            var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};
            const uint nearest=2;
            if(handle==IntPtr.Zero || !GetMonitorInfo(MonitorFromWindow(handle,nearest),ref info))
                return SystemParameters.WorkArea.Size;
            var dpi=VisualTreeHelper.GetDpi(owner);
            return new Size((info.WorkRight-info.WorkLeft)/dpi.DpiScaleX,
                            (info.WorkBottom-info.WorkTop)/dpi.DpiScaleY);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct NativeRect { public int Left,Top,Right,Bottom; }
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out NativeRect rect);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);

        internal static Window PhotoFrame(Window owner,string title,FrameworkElement body,ResourceDictionary resources)
        {
            var area=AvailableSize(owner);
            // Bound the preview to the actual monitor work area, not to the
            // owner's potentially maximized size or the image's natural size.
            var dialog=Frame(owner,title,body,Math.Min(1200,area.Width*.82),resources);
            dialog.SizeToContent=SizeToContent.Manual;
            dialog.MaxWidth=Math.Max(1,area.Width-32);
            dialog.MaxHeight=Math.Max(1,area.Height-32);
            dialog.Height=Math.Min(900,area.Height*.78);
            dialog.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;dialog.Close();}};
            dialog.Loaded+=(s,e)=>{
                var hwnd=new WindowInteropHelper(dialog).Handle;
                var parent=owner==null?hwnd:new WindowInteropHelper(owner).Handle;
                if(parent==IntPtr.Zero)parent=hwnd;
                var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};
                NativeRect rect;
                if(!GetMonitorInfo(MonitorFromWindow(parent,2),ref info) || !GetWindowRect(hwnd,out rect))return;
                // WPF's CenterOwner can position a dialog outside the working
                // area, particularly across monitors with different DPI.
                // Center in native monitor coordinates and keep a safe margin.
                int w=Math.Min(rect.Right-rect.Left,Math.Max(1,info.WorkRight-info.WorkLeft-32));
                int h=Math.Min(rect.Bottom-rect.Top,Math.Max(1,info.WorkBottom-info.WorkTop-32));
                int x=info.WorkLeft+(info.WorkRight-info.WorkLeft-w)/2;
                int y=info.WorkTop+(info.WorkBottom-info.WorkTop-h)/2;
                SetWindowPos(hwnd,IntPtr.Zero,x,y,w,h,0x0004|0x0010);
            };
            return dialog;
        }

        internal static ResourceDictionary StartupResources(ColorPalette choice)
        {
            var palette=new Palette();
            palette.Apply(choice);
            using(var stream=typeof(Dialogs).Assembly.GetManifestResourceStream("Main.xaml")) {
                var shell=(Window)XamlReader.Load(stream);
                Lang.Apply(shell);
                var resources=shell.Resources;
                shell.Resources=new ResourceDictionary();
                resources.MergedDictionaries.Add(palette.Resources);
                shell.Close();
                return resources;
            }
        }

        internal static Window Create(Window owner,FrameworkElement panel,string title,double width,ResourceDictionary resources=null)
        {
            var dialog=new Window {
                Title="My Garden Planner · "+title,Content=panel,
                WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
                Background=Brushes.Transparent,FontFamily=new FontFamily("Segoe UI"),FontSize=14,
                ShowInTaskbar=owner==null,UseLayoutRounding=true,
                WindowStartupLocation=owner==null?WindowStartupLocation.CenterScreen:WindowStartupLocation.CenterOwner,
                Width=Math.Min(width,AvailableSize(owner).Width-24),SizeToContent=SizeToContent.Height
            };
            dialog.Resources.MergedDictionaries.Add(resources??owner.Resources);
            dialog.SetResourceReference(Window.ForegroundProperty,"Text");
            return dialog;
        }

        internal static void Message(Window owner,string text,bool error=false)
        {
            Prompt(owner,Lang.T(error?"Warning":"Information"),text,null,Lang.T("Close"));
        }

        internal static bool Ask(Window owner,string text,ResourceDictionary resources=null)
        {
            return Prompt(owner,Lang.T("Confirm"),text,Lang.T("Confirm"),Lang.T("Cancel"),resources);
        }

        internal static bool Prompt(Window owner,string title,string text,string action,string cancel,ResourceDictionary resources=null)
        {
            resources=resources??(owner==null?StartupResources(ColorPalette.CharcoalGrove):owner.Resources);
            var panel=(FrameworkElement)((DataTemplate)resources["DiscardConfirmation"]).LoadContent();
            var dialog=Create(owner,panel,title,480,resources);
            if(owner!=null)dialog.Owner=owner;
            ((TextBlock)panel.FindName("DiscardTitle")).Text=title;
            ((TextBlock)panel.FindName("DiscardQuestion")).Text=text;
            ((ScrollViewer)panel.FindName("PromptScroll")).MaxHeight=Math.Max(90,AvailableSize(owner).Height-240);
            var keep=(Button)panel.FindName("KeepEditing");
            var discard=(Button)panel.FindName("DiscardChanges");
            var close=(Button)panel.FindName("CloseDiscard");
            keep.Content=cancel;
            discard.Content=action;
            if(action==null)discard.Visibility=Visibility.Collapsed;
            System.Windows.Automation.AutomationProperties.SetName(close,Lang.T("Close"));
            close.Click+=(s,e)=>dialog.DialogResult=false;
            keep.Click+=(s,e)=>dialog.DialogResult=false;
            discard.Click+=(s,e)=>dialog.DialogResult=true;
            dialog.Loaded+=(s,e)=>keep.Focus();
            return dialog.ShowDialog()==true;
        }

        internal static Window Frame(Window owner,string title,FrameworkElement body,double width,ResourceDictionary resources,FrameworkElement subtitle=null,
            Func<TextBlock,FrameworkElement> titleLayout=null)
        {
            var layout=new DockPanel{Margin=new Thickness(20,16,20,16)};
            var border=new Border{Child=layout,CornerRadius=new CornerRadius(14),BorderThickness=new Thickness(1)};
            border.SetResourceReference(Border.BackgroundProperty,"Paper");
            border.SetResourceReference(Border.BorderBrushProperty,"PopupEdge");
            var dialog=Create(owner,border,title,width,resources);
            if(owner!=null)dialog.Owner=owner;
            var header=new DockPanel{Margin=new Thickness(0,0,0,14)};
            var close=new Button{Style=(Style)resources["ClosePanel"]};
            close.Click+=(s,e)=>dialog.Close();
            System.Windows.Automation.AutomationProperties.SetName(close,Lang.T("Close"));
            DockPanel.SetDock(close,Dock.Right);
            header.Children.Add(close);
            var caption=new TextBlock{FontFamily=new FontFamily("Georgia"),FontSize=23,VerticalAlignment=VerticalAlignment.Center};
            caption.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Title"){Source=dialog});
            dialog.Title=title;
            FrameworkElement heading=titleLayout==null?caption:titleLayout(caption);
            if(subtitle==null)header.Children.Add(heading);
            else{
                var titles=new StackPanel();
                titles.Children.Add(heading);
                titles.Children.Add(subtitle);
                header.Children.Add(titles);
                header.Margin=new Thickness(0,0,0,6);
                close.VerticalAlignment=VerticalAlignment.Top;
            }
            header.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed)dialog.DragMove();};
            DockPanel.SetDock(header,Dock.Top);
            layout.Children.Add(header);
            layout.Children.Add(body);
            return dialog;
        }

    }
}
