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

        internal static Window Frame(Window owner,string title,FrameworkElement body,double width,ResourceDictionary resources)
        {
            var layout=new DockPanel{Margin=new Thickness(20,16,20,16)};
            var border=new Border{Child=layout,CornerRadius=new CornerRadius(14),BorderThickness=new Thickness(1)};
            border.SetResourceReference(Border.BackgroundProperty,"Paper");
            border.SetResourceReference(Border.BorderBrushProperty,"PopupEdge");
            var dialog=Create(owner,border,title,width,resources);
            if(owner!=null)dialog.Owner=owner;
            var header=new DockPanel{Margin=new Thickness(0,0,0,14)};
            var close=new Button{Style=(Style)resources["ClosePanel"],IsCancel=true};
            System.Windows.Automation.AutomationProperties.SetName(close,Lang.T("Close"));
            DockPanel.SetDock(close,Dock.Right);
            header.Children.Add(close);
            var caption=new TextBlock{FontFamily=new FontFamily("Georgia"),FontSize=23,VerticalAlignment=VerticalAlignment.Center};
            caption.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Title"){Source=dialog});
            dialog.Title=title;
            header.Children.Add(caption);
            header.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed)dialog.DragMove();};
            DockPanel.SetDock(header,Dock.Top);
            layout.Children.Add(header);
            layout.Children.Add(body);
            return dialog;
        }

    }
}
