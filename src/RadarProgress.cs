// From Uiverse.io by pradipkaityuiux - https://uiverse.io/pradipkaityuiux/mean-yak-69
// MIT License, Copyright (c) pradipkaityuiux (PradipKaity)
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Orchard
{
    sealed class RadarProgress : FrameworkElement
    {
        public static readonly TimeSpan Period=TimeSpan.FromMinutes(1);
        public static readonly DependencyProperty ProgressProperty=DependencyProperty.Register(
            "Progress",typeof(double),typeof(RadarProgress),
            new FrameworkPropertyMetadata(0.0,FrameworkPropertyMetadataOptions.AffectsRender));
        public double Progress{
            get{return (double)GetValue(ProgressProperty);}
        }
        readonly Pen track=new Pen(new SolidColorBrush(Color.FromArgb(66,0,102,255)),1.4);
        readonly Pen trail=new Pen(new SolidColorBrush(Color.FromRgb(0,102,255)),1.6){
            StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        readonly Brush point=new SolidColorBrush(Color.FromRgb(0,174,255));
        readonly RadialGradientBrush glow=new RadialGradientBrush();

        public RadarProgress(){
            Width=Height=16;
            IsHitTestVisible=false;
            VerticalAlignment=VerticalAlignment.Center;
            glow.GradientStops.Add(new GradientStop(Color.FromRgb(0,102,255),0));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(195,0,102,255),.35));
            glow.GradientStops.Add(new GradientStop(Color.FromArgb(0,0,102,255),1));
            track.Freeze();trail.Freeze();point.Freeze();glow.Freeze();
        }
        public void StartCycle(){
            var cycle=new DoubleAnimation(0,1,Period);
            Timeline.SetDesiredFrameRate(cycle,10);
            BeginAnimation(ProgressProperty,cycle);
        }
        public void StopCycle(){BeginAnimation(ProgressProperty,null);}
        protected override void OnRender(DrawingContext dc){
            var center=new Point(8,8);
            const double radius=6.7;
            var p=Math.Max(0,Math.Min(1,Progress));
            var angle=p*2*Math.PI;
            var dot=new Point(8+radius*Math.Sin(angle),8-radius*Math.Cos(angle));
            dc.DrawEllipse(null,track,center,radius,radius);
            if(p>=1)dc.DrawEllipse(null,trail,center,radius,radius);
            else if(p>0){
                var arc=new StreamGeometry();
                using(var g=arc.Open()){
                    g.BeginFigure(new Point(8,8-radius),false,false);
                    g.ArcTo(dot,new Size(radius,radius),0,p>.5,SweepDirection.Clockwise,true,false);
                }
                dc.DrawGeometry(null,trail,arc);
            }
            dc.DrawEllipse(glow,null,dot,4.3,4.3);
            dc.DrawEllipse(point,null,dot,1.8,1.8);
        }
    }
}
