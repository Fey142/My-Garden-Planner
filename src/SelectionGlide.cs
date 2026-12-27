using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Orchard
{
    sealed partial class App
    {
        void SetupSelectionGlides()
        {
            foreach(string name in new[]{"Tab","Filter","Status","Harvest","Language","Palette"})
                new SelectionGlide(UI<Border>(name+"Glide"));
        }
    }

    // The canvas and the button panel occupy the same grid cell. Only the
    // indicator is transformed, so a moving selection never intercepts input.
    sealed class SelectionGlide
    {
        readonly Border pill;
        readonly Panel choices;
        readonly ScaleTransform scale=new ScaleTransform();
        readonly TranslateTransform move=new TranslateTransform();
        Rect target=Rect.Empty;
        FrameworkElement selected;

        internal SelectionGlide(Border indicator)
        {
            pill=indicator;
            var host=(Grid)((Canvas)pill.Parent).Parent;
            choices=(Panel)host.Children[1];
            var transform=new TransformGroup();
            transform.Children.Add(scale);
            transform.Children.Add(move);
            pill.RenderTransformOrigin=new Point(.5,.5);
            pill.RenderTransform=transform;
            choices.IsVisibleChanged+=(s,e)=>{
                if(choices.IsVisible) {
                    choices.LayoutUpdated+=Update;
                    Update(null,EventArgs.Empty);
                } else {
                    choices.LayoutUpdated-=Update;
                    Reset();
                }
            };
            // Foreground-only changes need not trigger another layout pass.
            choices.AddHandler(ButtonBase.ClickEvent,new RoutedEventHandler(Update),true);
            choices.AddHandler(ToggleButton.CheckedEvent,new RoutedEventHandler(Update),true);
        }

        void Reset()
        {
            selected=null;
            target=Rect.Empty;
            pill.Opacity=0;
            StopMotion();
        }

        void StopMotion()
        {
            move.BeginAnimation(TranslateTransform.XProperty,null);
            move.BeginAnimation(TranslateTransform.YProperty,null);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty,null);
        }

        void Update(object sender,EventArgs args)
        {
            if(!choices.IsVisible || !choices.IsArrangeValid) return;
            for(int i=0;i<choices.Children.Count;i++) {
                var button=(FrameworkElement)choices.Children[i];
                var card=button as RadioButton;
                if(card==null ? button.Tag as string!="active" : card.IsChecked!=true) continue;
                if(!button.IsArrangeValid || button.ActualWidth<=0 || button.ActualHeight<=0) return;
                var offset=VisualTreeHelper.GetOffset(button);
                var bounds=new Rect(offset.X,offset.Y,button.ActualWidth,button.ActualHeight);
                if(button==selected && bounds==target) return;
                Place(button,bounds,selected!=null && selected!=button && SystemParameters.ClientAreaAnimation);
                return;
            }
            if(selected!=null) Reset();
        }

        void Place(FrameworkElement button,Rect bounds,bool animate)
        {
            // Sample the current transformed centre and size before redirecting
            // a rapid second click. Never queue transitions behind each other.
            var previous=target;
            var shift=new Vector(move.X,move.Y);
            double sx=scale.ScaleX,sy=scale.ScaleY;
            StopMotion();
            selected=button;
            target=bounds;
            Canvas.SetLeft(pill,bounds.X);
            Canvas.SetTop(pill,bounds.Y);
            pill.Width=bounds.Width;
            pill.Height=bounds.Height;
            pill.Opacity=1;
            if(!animate) return;
            double dx=previous.X-bounds.X+(previous.Width-bounds.Width)/2+shift.X;
            double dy=previous.Y-bounds.Y+(previous.Height-bounds.Height)/2+shift.Y;
            bool vertical=Math.Abs(dy)>Math.Abs(dx);
            Slide(TranslateTransform.XProperty,dx);
            Slide(TranslateTransform.YProperty,dy);
            Stretch(ScaleTransform.ScaleXProperty,sx*previous.Width/bounds.Width,vertical?.95:1.24);
            Stretch(ScaleTransform.ScaleYProperty,sy*previous.Height/bounds.Height,vertical?1.19:.90);
        }

        void Slide(DependencyProperty property,double distance)
        {
            if(Math.Abs(distance)>.01)
                move.BeginAnimation(property,Frames(distance,distance*.975,distance*.53,distance*.012,0));
        }

        void Stretch(DependencyProperty property,double start,double peak)
        {
            bool along=peak>1;
            scale.BeginAnimation(property,Frames(start,(start*.975+.025)*(along?.955:.92),
                (start*.53+.47)*peak,along?.98:1.015,1));
        }

        // Tap, stretch along the direction of travel, then settle without bouncing.
        static DoubleAnimationUsingKeyFrames Frames(double start,double tap,double peak,double settle,double end)
        {
            var frames=new DoubleAnimationUsingKeyFrames { Duration=TimeSpan.FromMilliseconds(300),FillBehavior=FillBehavior.Stop };
            frames.KeyFrames.Add(new LinearDoubleKeyFrame(start,KeyTime.FromPercent(0)));
            frames.KeyFrames.Add(new SplineDoubleKeyFrame(tap,KeyTime.FromPercent(.13),new KeySpline(0,0,.58,1)));
            frames.KeyFrames.Add(new SplineDoubleKeyFrame(peak,KeyTime.FromPercent(.45),new KeySpline(.43,0,.7,.52)));
            frames.KeyFrames.Add(new SplineDoubleKeyFrame(settle,KeyTime.FromPercent(.85),new KeySpline(.18,.45,.32,1)));
            frames.KeyFrames.Add(new SplineDoubleKeyFrame(end,KeyTime.FromPercent(1),new KeySpline(0,0,.58,1)));
            frames.Freeze();
            return frames;
        }
    }
}
