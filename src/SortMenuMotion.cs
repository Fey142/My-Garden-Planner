using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Orchard
{
    // The ComboBox still owns selection, focus and mouse capture. Its native
    // popup stays open briefly after dismissal to finish drawing the exit.
    sealed class SortMenuMotion
    {
        static readonly DependencyPropertyDescriptor OpenProperty=
            DependencyPropertyDescriptor.FromProperty(ComboBox.IsDropDownOpenProperty,typeof(ComboBox));
        readonly ComboBox control;
        OriginMenuMotion motion;
        FrameworkElement anchor;

        internal SortMenuMotion(ComboBox control)
        {
            this.control=control;
            control.Loaded+=Loaded;
            control.Unloaded+=Unloaded;
            control.IsVisibleChanged+=(s,e)=>{
                if(!control.IsVisible && motion!=null) {
                    control.IsDropDownOpen=false;
                    motion.Close(true);
                }
            };
        }

        void Loaded(object sender,RoutedEventArgs e)
        {
            OpenProperty.AddValueChanged(control,Changed);
            if(control.IsDropDownOpen) Changed(control,EventArgs.Empty);
        }

        void Unloaded(object sender,RoutedEventArgs e)
        {
            OpenProperty.RemoveValueChanged(control,Changed);
            if(motion!=null) motion.Close(true);
            motion=null;
        }

        void Changed(object sender,EventArgs e)
        {
            if(!control.IsDropDownOpen) {
                if(motion!=null) motion.Close();
                return;
            }
            // The editor filters start collapsed and have no template parts
            // until the first relevant species is selected.
            if(motion==null) {
                control.ApplyTemplate();
                var popup=(Popup)control.Template.FindName("PART_Popup",control);
                var surface=(Border)control.Template.FindName("SortSurface",control);
                anchor=control.Template.FindName("MenuArrow",control) as FrameworkElement ?? control;
                // Data-bound lists contain models, not fixed ComboBoxItem controls.
                motion=new OriginMenuMotion(popup,surface,215,control.ItemsSource==null?control:null);
            }
            motion.Show(anchor,340);
        }
    }

    // Keep layout and native popup placement stable. Only the inner border
    // moves. Logical dismissal is immediate, even during the exit animation.
    sealed class OriginMenuMotion
    {
        readonly Popup popup;
        readonly Border surface;
        readonly ComboBox choices;
        readonly int closeMs;
        readonly ScaleTransform scale=new ScaleTransform();
        FrameworkElement anchor;
        bool gentle;
        int transition;
        internal bool IsOpen {get; private set;}

        internal OriginMenuMotion(Popup popup,Border surface,int closeMs,ComboBox choices=null)
        {
            this.popup=popup;
            this.surface=surface;
            this.closeMs=closeMs;
            this.choices=choices;
            if(choices==null && popup.Child==null) popup.Child=new Grid{Children={surface}};
            surface.RenderTransform=scale;
        }

        internal void Show(FrameworkElement origin,int duration,bool typing=false)
        {
            if(IsOpen && popup.IsOpen) return;
            anchor=origin;
            gentle=typing;
            Change(true,duration);
        }

        internal void Close(bool immediate=false)
        {
            if(IsOpen || (immediate && popup.IsOpen)) Change(false,immediate?0:closeMs);
        }

        void Change(bool opening,int duration)
        {
            IsOpen=opening;
            int current=++transition;
            bool fresh=!popup.IsOpen;
            if(!opening && fresh) return;
            surface.IsHitTestVisible=opening;
            if(opening) popup.IsOpen=true;
            if(current!=transition) return;
            if(duration==0 || !SystemParameters.ClientAreaAnimation || !anchor.IsVisible ||
                PresentationSource.FromVisual(anchor)==null ||
                PresentationSource.FromVisual(surface)==null) {
                scale.BeginAnimation(ScaleTransform.ScaleXProperty,null);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty,null);
                surface.BeginAnimation(UIElement.OpacityProperty,null);
                if(choices!=null)
                    foreach(ComboBoxItem item in choices.Items) item.BeginAnimation(UIElement.OpacityProperty,null);
                popup.IsOpen=opening;
                return;
            }

            if(fresh || !opening) {
                // Map the button centre into the popup window after WPF has
                // chosen a side and adjusted placement for the monitor edges.
                var host=(FrameworkElement)popup.Child;
                var centre=anchor.PointToScreen(new Point(anchor.ActualWidth/2,anchor.ActualHeight/2));
                var local=host.PointFromScreen(centre);
                double x=Math.Max(0,Math.Min(1,local.X/Math.Max(1,host.ActualWidth)));
                surface.RenderTransformOrigin=new Point(x,local.Y<host.ActualHeight/2?0:1);
            }
            double smallX=gentle?.97:.115, smallY=gentle?.88:.20;
            var ease=opening?new KeySpline(.19,.85,.25,1):new KeySpline(.47,0,.68,.35);
            var horizontal=Motion(fresh?smallX:scale.ScaleX,opening?1:smallX,duration,ease);
            var vertical=Motion(fresh?smallY:scale.ScaleY,opening?1:smallY,duration,ease);
            if(!opening) {
                horizontal.Completed+=(s,args)=>{
                    if(current==transition && !IsOpen) popup.IsOpen=false;
                };
            }
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,horizontal);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty,vertical);
            surface.BeginAnimation(UIElement.OpacityProperty,
                Motion(fresh?0:surface.Opacity,opening?1:0,opening?130:duration,new KeySpline(.3,0,.7,1)));

            // Stagger only fixed, short menus. Search rows are recycled.
            if(choices==null) return;
            for(int i=0;i<choices.Items.Count;i++) {
                var item=(ComboBoxItem)choices.Items[i];
                int order=surface.RenderTransformOrigin.Y==0?i:choices.Items.Count-1-i;
                int delay=opening && fresh?44+19*order:0;
                item.BeginAnimation(UIElement.OpacityProperty,
                    Motion(fresh?0:item.Opacity,opening?1:0,opening?155:95,new KeySpline(0,0,.58,1),delay));
            }
        }

        static DoubleAnimationUsingKeyFrames Motion(double from,double to,int duration,KeySpline easing,int delay=0)
        {
            var frames=new DoubleAnimationUsingKeyFrames();
            frames.KeyFrames.Add(new LinearDoubleKeyFrame(from,KeyTime.FromTimeSpan(TimeSpan.Zero)));
            if(delay>0) frames.KeyFrames.Add(new LinearDoubleKeyFrame(from,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delay))));
            frames.KeyFrames.Add(new SplineDoubleKeyFrame(to,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delay+duration)),easing));
            return frames;
        }
    }
}
