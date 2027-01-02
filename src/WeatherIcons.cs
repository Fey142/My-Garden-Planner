using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Orchard
{
    sealed partial class App
    {
        static int DropCount(double? millimetres){
            return millimetres>=20?3:millimetres>=5?2:1;
        }

        // Open-Meteo reports the direction the wind comes FROM, clockwise from north.
        static double? WindTo(double? from,double? speed){
            if(!(speed>0 && from>=0 && from<=360))return null;
            return (from.Value+180)%360;
        }

        FrameworkElement WindRow(double? speed,double? from,bool current=false,bool detailRow=false){
            var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            if(current)row.Children.Add(HT(H("Wind","Veter","Wind")+" "));
            var angle=WindTo(from,speed);
            if(angle.HasValue){
                string[] points=H("N|NE|E|SE|S|SW|W|NW","S|SV|V|JV|J|JZ|Z|SZ","N|NO|O|SO|S|SW|W|NW").Split('|');
                string hint=(current?H("Blowing towards","Veter piha proti","Wind weht nach"):
                    H("Prevailing wind towards","Prevladujoči veter piha proti","Vorherrschender Wind nach"))+
                    " "+points[(int)((angle.Value+22.5)/45)%8];
                var arrow=new Path{Name="WindArrow",Width=14,Height=14,Stroke=theme["WeatherBlue"],
                    StrokeThickness=1.8,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                    StrokeLineJoin=PenLineJoin.Round,Data=Geometry.Parse("M7 13 V1 M2 6 L7 1 12 6"),
                    RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(angle.Value),
                    VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(1,0,3,0)};
                System.Windows.Automation.AutomationProperties.SetName(arrow,hint);
                row.ToolTip=hint;
                row.Children.Add(arrow);
            }
            row.Children.Add(HT(WN(speed," km/h"),current||detailRow?14:12,detailRow?"Green":current?"Text":"Muted",detailRow));
            return new Viewbox{Child=row,StretchDirection=StretchDirection.DownOnly,
                HorizontalAlignment=current||detailRow?HorizontalAlignment.Left:HorizontalAlignment.Center};
        }

        // Draw in a 64 by 64 coordinate system, independent of screen DPI.
        FrameworkElement WeatherIcon(double? code,double? mm,double size,bool night=false){
            if(!code.HasValue)return HT("—");
            int c=(int)code.Value;
            var canvas=new Canvas{Width=64,Height=64};
            var light=new LinearGradientBrush(theme["CloudLight"].Color,theme["CloudBase"].Color,90);
            var heavy=new LinearGradientBrush(Color.FromRgb(178,197,224),Color.FromRgb(110,137,172),90);
            var gold=new LinearGradientBrush(Color.FromRgb(255,223,104),Color.FromRgb(255,152,19),70);
            Action<Shape,double,double,double> place=(part,x,y,scale)=>{
                Canvas.SetLeft(part,x);Canvas.SetTop(part,y);
                part.RenderTransform=new ScaleTransform(scale,scale);
                canvas.Children.Add(part);
            };
            Action<double,double,double,Brush> cloud=(x,y,k,fill)=>place(new Path{Fill=fill,
                Data=Geometry.Parse("M15 42 a10 10 0 0 1 -1 -20 15.6 15.6 0 0 1 30 -2.5 A11.5 11.5 0 1 1 48 42 Z")},x,y,k);
            Action<double,double,double> sun=(x,y,k)=>{
                place(new Ellipse{Width=28,Height=28,Fill=gold},x-14*k,y-14*k,k);
                place(new Path{Stroke=new SolidColorBrush(Color.FromRgb(255,179,49)),StrokeThickness=4,
                    StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                    Data=Geometry.Parse("M0 -19 V-24 M0 19 V24 M19 0 H24 M-19 0 H-24 M13.5 -13.5 L17 -17 M-13.5 -13.5 L-17 -17 M-13.5 13.5 L-17 17 M13.5 13.5 L17 17")},x,y,k);
            };
            Action<double,double,double> moon=(x,y,k)=>{
                place(new Path{Fill=light,Data=Geometry.Parse("M38 7 A25 25 0 1 0 56 41 A25 25 0 0 1 38 7 Z")},x,y,k);
                place(new Path{Fill=theme["CloudBase"],Data=Geometry.Parse("M46 8 l2 7 6 2 -6 2 -2 7 -2 -7 -6 -2 6 -2 Z")},x,y,k);
            };
            Action<double,double,double> drop=(x,y,k)=>{
                var g=Geometry.Parse("M0 0 Q-4.8 9.5 -4.8 13 a4.8 4.8 0 0 0 9.6 0 Q4.8 9.5 0 0 Z").Clone();
                g.Transform=new RotateTransform(32);
                place(new Path{Name="RainDrop",Data=g,Fill=theme["RainBlue"]},x,y,k);
            };
            string label;
            if(c==0){
                if(night)moon(0,0,1);else sun(32,32,1);
                label=night?H("Clear night","Jasna noč","Klare Nacht"):H("Sunny","Sončno","Sonnig");
            }else if(c<=2){
                if(night)moon(3,0,.8);else sun(24,23,.8);
                cloud(8,15,.88,night?heavy:light);
                label=H("Partly cloudy","Delno oblačno","Teilweise bewölkt");
            }else if(c==3){
                cloud(15,4,.77,heavy);cloud(0,11,.92,light);
                label=H("Cloudy","Oblačno","Bewölkt");
            }else if(c==45||c==48){
                cloud(4,-3,.89,heavy);
                place(new Path{Stroke=theme["CloudBase"],StrokeThickness=4.3,StrokeStartLineCap=PenLineCap.Round,
                    StrokeEndLineCap=PenLineCap.Round,Data=Geometry.Parse("M9 42 H46 M20 51 H54")},0,0,1);
                label=H("Fog","Megla","Nebel");
            }else if(c>=95){
                cloud(0,-5,1,heavy);
                place(new Path{Fill=Brushes.Gold,Stroke=Brushes.SlateGray,StrokeThickness=1,
                    Data=Geometry.Parse("M31 27 H44 L33 41 H42 L20 62 26 46 H18 Z")},0,0,1);
                drop(16,41,.75);drop(52,41,.75);
                label=H("Thunderstorm","Nevihta","Gewitter");
            }else if((c>=71&&c<=77)||c==85||c==86){
                cloud(0,-6,1,light);
                for(int i=0;i<3;i++)place(new Path{Stroke=theme["SnowBlue"],StrokeThickness=3.3,
                    StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                    Data=Geometry.Parse("M0 -7 V7 M-6 -3.5 L6 3.5 M-6 3.5 L6 -3.5")},16+16*i,i==1?54:47,1);
                label=H("Snow","Sneg","Schnee");
            }else{
                bool shower=c>=80&&c<=82;
                int count=DropCount(mm);
                if(shower){
                    if(night)moon(3,0,.69);else sun(23,20,.72);
                    cloud(8,6,.87,count==3?heavy:light);
                }else cloud(0,-5,1,count==3?heavy:light);
                for(int i=0;i<count;i++)drop(37+(i-(count-1)*.5)*15,
                    (shower?44:41)+(count==3 && i==1?3:0),shower?.93:1);
                label=shower?H("Showers","Plohe","Schauer"):H("Rain","Dež","Regen");
            }
            var icon=new Viewbox{Name="WeatherIcon",Child=canvas,Width=size,Height=size,ToolTip=label,
                HorizontalAlignment=HorizontalAlignment.Center};
            System.Windows.Automation.AutomationProperties.SetName(icon,label);
            return icon;
        }
    }
}
