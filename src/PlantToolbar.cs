using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Orchard
{
    sealed partial class App
    {
        bool plantSearchOpen;
        PlantSplitSurface newPlantSurface;
        const int SearchExpandMs=345;

        void SetupPlantToolbar()
        {
            var search=Input("Search");
            var species=Input("SpeciesFilter");
            var track=UI<Grid>("SearchTrack");
            var face=UI<Grid>("NewFace");
            newPlantSurface=new PlantSplitSurface(Btn("New"),Text("NewLabel"),theme);
            face.Children.Insert(0,newPlantSurface);
            UI<DockPanel>("ListHeading").SizeChanged+=(s,e)=>FitPlantHeading();
            track.SizeChanged+=(s,e)=>{
                if(!e.WidthChanged) return;
                species.FontSize=track.ActualWidth<204?13:14;
                SizePlantSearch(false);
            };
            species.TextChanged+=(s,e)=>{
                Show("ClearSpecies",species.Text.Length>0);
                UpdatePlantSearchLabels();
                if(!changing) Refresh(current==null?null:current.Id);
            };
            Click("ClearSpecies",()=>{ species.Clear(); species.Focus(); });
            Click("ExpandSearch",()=>{
                if(!plantSearchOpen) OpenPlantSearch();
                else { search.Clear(); SetPlantSearch(false); }
            });
            Click("ClearSearch",ClearOrCloseSearch);
            search.TextChanged+=(s,e)=>{
                if(search.Text.Length>0 && !plantSearchOpen) SetPlantSearch(true);
                if(search.Text.Length==0 && !search.IsKeyboardFocusWithin && plantSearchOpen)
                    SetPlantSearch(false);
                UpdatePlantSearchLabels();
                if(!changing) Refresh(current==null?null:current.Id);
            };
            win.PreviewMouseDown+=(s,e)=>{
                if(plantSearchOpen && search.Text.Length==0 && !track.IsMouseOver) SetPlantSearch(false);
            };
            UpdatePlantSearchLabels();
        }

        void FitPlantHeading()
        {
            var heading=UI<DockPanel>("ListHeading");
            var label=Text("NewLabel");
            // Reserve room for the count so filtering never moves the button.
            var title=Text("PlantsHeading");
            var probe=new TextBlock {FontFamily=title.FontFamily,FontSize=title.FontSize,
                FontWeight=title.FontWeight,Text=Lang.T("Plants")};
            var unlimited=new Size(double.PositiveInfinity,double.PositiveInfinity);
            probe.Measure(unlimited);
            double space=heading.ActualWidth-probe.DesiredSize.Width-41;
            probe.FontSize=Btn("New").FontSize;
            probe.Text=Lang.T("Add plant");
            probe.Measure(unlimited);
            label.Text=probe.DesiredSize.Width+68<=space?probe.Text:Lang.T("Add");
        }

        void UpdatePlantSearchLabels()
        {
            var search=Input("Search");
            string fruit=Input("SpeciesFilter").Text.Trim();
            string hint=fruit.Length==0?Lang.T("Search plants…"):String.Format(Lang.T("Search · {0}…"),fruit);
            search.Tag=hint;
            search.ToolTip=hint;
            AutomationProperties.SetHelpText(search,hint);
            var scope=Input("SpeciesFilter");
            scope.Padding=new Thickness(10,8,scope.Text.Length==0?32:61,8);
            scope.ToolTip=fruit.Length==0?Lang.T("All fruit species"):fruit;
            string close=Lang.T("Close search");
            var clear=Btn("ClearSearch");
            clear.ToolTip=search.Text.Length>0?Lang.T("Clear search"):close;
            AutomationProperties.SetName(clear,(string)clear.ToolTip);
            var toggle=Btn("ExpandSearch");
            toggle.ToolTip=plantSearchOpen?close:Lang.T("Search plants")+" (Ctrl+F)";
            AutomationProperties.SetName(toggle,plantSearchOpen?close:Lang.T("Search plants"));
        }

        void OpenPlantSearch()
        {
            CloseSuggestions();
            SetPlantSearch(true);
            Input("Search").Focus();
            Input("Search").SelectAll();
        }

        void ClearOrCloseSearch()
        {
            var search=Input("Search");
            if(search.Text.Length>0) {
                search.Focus();
                search.Clear();
            } else {
                Btn("ExpandSearch").Focus();
                SetPlantSearch(false);
            }
        }

        void SetPlantSearch(bool open)
        {
            if(plantSearchOpen==open) return;
            plantSearchOpen=open;
            var scope=UI<Grid>("SpeciesFilterRow");
            var inside=UI<Grid>("SearchInside");
            scope.IsEnabled=!open;
            scope.IsHitTestVisible=!open;
            inside.IsEnabled=open;
            inside.IsHitTestVisible=open;
            FadeSearchControl(inside,open);
            FadeSearchControl(scope,!open);
            SizePlantSearch(true);
            UpdatePlantSearchLabels();
        }

        static void FadeSearchControl(Grid control,bool show)
        {
            double from=control.Visibility==Visibility.Visible?control.Opacity:0;
            control.BeginAnimation(UIElement.OpacityProperty,null);
            control.Opacity=show?1:0;
            if(show) control.Visibility=Visibility.Visible;
            if(!MotionAllowed(control) || from==control.Opacity) {
                if(!show) control.Visibility=Visibility.Hidden;
                return;
            }
            var fade=new DoubleAnimationUsingKeyFrames{FillBehavior=FillBehavior.Stop};
            fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(from,TimeSpan.Zero));
            if(show) fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(from,TimeSpan.FromMilliseconds(140)));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(control.Opacity,TimeSpan.FromMilliseconds(show?300:155)));
            if(!show) fade.Completed+=(s,e)=>{if(!control.IsEnabled) control.Visibility=Visibility.Hidden;};
            control.BeginAnimation(UIElement.OpacityProperty,fade);
        }

        static bool MotionAllowed(FrameworkElement element)
        {
            return element.IsVisible && SystemParameters.ClientAreaAnimation &&
                !SystemParameters.HighContrast && PresentationSource.FromVisual(element)!=null;
        }

        void SizePlantSearch(bool animate)
        {
            var shell=UI<Border>("SearchShell");
            double from=shell.Width;
            double to=plantSearchOpen?Math.Max(40,UI<Grid>("SearchTrack").ActualWidth):40;
            shell.BeginAnimation(FrameworkElement.WidthProperty,null);
            shell.Width=to;
            if(animate && MotionAllowed(shell) && Math.Abs(from-to)>1)
                shell.BeginAnimation(FrameworkElement.WidthProperty,new DoubleAnimation(from,to,
                    TimeSpan.FromMilliseconds(SearchExpandMs)){
                    EasingFunction=new ExponentialEase{Exponent=4,EasingMode=EasingMode.EaseInOut},
                    FillBehavior=FillBehavior.Stop});
        }

        // Draw both lobes in one button. The label, bridge and plus share a
        // single animation clock and do not change the heading's layout.
        sealed class PlantSplitSurface : FrameworkElement
        {
            internal const int SplitMs=390;
            static readonly DependencyProperty SplitProperty=DependencyProperty.Register("Split",typeof(double),
                typeof(PlantSplitSurface),new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender,
                    (d,e)=>((PlantSplitSurface)d).shift.X=-25*(double)e.NewValue));
            static readonly DependencyProperty HoverProperty=DependencyProperty.Register("PlusHover",typeof(double),
                typeof(PlantSplitSurface),new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
            readonly TranslateTransform shift=new TranslateTransform();
            readonly Button button;
            bool adding;
            internal bool SplitTarget { get {return (double)GetAnimationBaseValue(SplitProperty)==1;} }
            readonly SolidColorBrush fill;
            static readonly Pen plus=MakePlus();
            static Pen MakePlus()
            {
                var pen=new Pen(Brushes.White,1.53){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                pen.Freeze();
                return pen;
            }
            internal PlantSplitSurface(Button owner,TextBlock label,Palette palette)
            {
                button=owner;
                fill=palette["Green"];
                label.RenderTransform=shift;
                button.MouseEnter+=(s,e)=>UpdateSplit();
                button.MouseLeave+=(s,e)=>UpdateSplit();
                button.IsKeyboardFocusedChanged+=(s,e)=>UpdateSplit();
                button.IsEnabledChanged+=(s,e)=>UpdateSplit();
                button.IsVisibleChanged+=(s,e)=>UpdateSplit();
                button.MouseMove+=(s,e)=>UpdatePlus(e.GetPosition(button));
            }
            // The editor disables the sidebar. Keep the split as a visual
            // indicator until the draft actually closes, including failed saves.
            internal void SetAdding(bool value)
            {
                if(adding==value) return;
                adding=value;
                if(adding) button.Opacity=1;
                else button.ClearValue(UIElement.OpacityProperty);
                Transition(HoverProperty,false,145);
                Transition(SplitProperty,adding,SplitMs);
            }
            void UpdateSplit()
            {
                if(adding) return;
                bool open=button.IsEnabled && button.IsVisible &&
                    (button.IsMouseOver || (button.IsKeyboardFocused && InputManager.Current.MostRecentInputDevice is KeyboardDevice));
                Transition(SplitProperty,open,SplitMs);
                if(!open || !button.IsMouseOver) Transition(HoverProperty,false,145);
                else UpdatePlus(Mouse.GetPosition(button));
            }
            void UpdatePlus(Point p)
            {
                Transition(HoverProperty,!adding && button.IsEnabled && (p-new Point(button.ActualWidth-20,20)).LengthSquared<=400,145);
            }
            void Transition(DependencyProperty property,bool on,int milliseconds)
            {
                double to=on?1:0;
                if((double)GetAnimationBaseValue(property)==to) return;
                double from=(double)GetValue(property);
                BeginAnimation(property,null);
                SetValue(property,to);
                if(MotionAllowed(this))
                    BeginAnimation(property,new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(milliseconds)){
                        EasingFunction=new CubicEase{EasingMode=EasingMode.EaseInOut},FillBehavior=FillBehavior.Stop});
            }
            protected override void OnRender(DrawingContext dc)
            {
                double p=(double)GetValue(SplitProperty),hover=(double)GetValue(HoverProperty);
                double width=ActualWidth;
                if(width<90) return;
                double left=10*(1-p),right=width-10-40*p;
                double x=width-20-11*(1-p),radius=15+5*p+1.5*hover*p;
                var orange=new SolidColorBrush(Color.FromRgb(255,(byte)(99+19*hover),(byte)(45+25*hover)));
                orange.Freeze();
                dc.DrawEllipse(orange,null,new Point(x,20),radius,radius);
                double gap=x-radius-right;
                if(gap>-12 && gap<8) {
                    // A narrowing curved neck breaks just before the circle settles.
                    double neck=(8-gap)*.65,edge=neck+5;
                    double a=right-10,b=x-radius+10,mid=(a+b)/2;
                    var g=new StreamGeometry();
                    using(var c=g.Open()) {
                        c.BeginFigure(new Point(a,20-edge),true,true);
                        c.BezierTo(new Point(mid,20-neck+1.6),new Point(mid,20-neck+1.6),new Point(b,20-edge),true,false);
                        c.LineTo(new Point(b,20+edge),true,false);
                        c.BezierTo(new Point(mid,20+neck-1.6),new Point(mid,20+neck-1.6),new Point(a,20+edge),true,false);
                    }
                    g.Freeze();
                    dc.DrawGeometry(new LinearGradientBrush(fill.Color,orange.Color,0),null,g);
                }
                dc.DrawRoundedRectangle(fill,null,new Rect(left,0,right-left,40),20,20);
                if(p<=.28) return;
                double t=(p-.28)/.72;
                dc.PushOpacity(t);
                dc.PushTransform(new RotateTransform((t-1)*100,x,20));
                dc.DrawLine(plus,new Point(x-7*t,20),new Point(x+7*t,20));
                dc.DrawLine(plus,new Point(x,20-7*t),new Point(x,20+7*t));
                dc.Pop();
                dc.Pop();
            }
        }
    }
}
