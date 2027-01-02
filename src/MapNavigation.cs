using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Orchard
{
    internal static class CoordinateSearch
    {
        const string Separator=@"(?:\s*[,;]\s*|\s+)";
        const string Number=@"([+-]?[0-9]{1,6}(?:\.[0-9]+)?)";
        const string Angle=@"([0-9]{1,3})\s*(?:[°º]|DEG|D)\s*([0-9]{1,2})\s*['′’‘]\s*([0-9]{1,2}(?:[.,][0-9]+)?)\s*(?:[""″”“]|''|′′)\s*";
        static readonly Regex Dms=new Regex("^"+Angle+@"([NS])\s*[,;]?\s*"+Angle+"([EW])$");
        static readonly Regex Pair=new Regex("^"+Number+Separator+Number+"$");
        static readonly Regex Grid=new Regex(@"^(?:(?:D96/TM|EPSG:3794)\s*:?\s*)?(?:E\s*[=:]?\s*)?([0-9]{6}(?:\.[0-9]+)?)"+
            Separator+@"(?:N\s*[=:]?\s*)?([0-9]{1,6}(?:\.[0-9]+)?)$");

        static double Value(Match match,int i) {
            return Double.Parse(match.Groups[i].Value.Replace(',','.'),CultureInfo.InvariantCulture);
        }
        static double Degrees(Match match,int i) {
            double minutes=Value(match,i+1),seconds=Value(match,i+2);
            if(minutes>=60 || seconds>=60) return Double.NaN;
            double angle=Value(match,i)+minutes/60+seconds/3600;
            string direction=match.Groups[i+3].Value;
            return direction=="S" || direction=="W"?-angle:angle;
        }
        // false means a place query. A malformed coordinate must never select a similar place.
        internal static bool Parse(string input,out MapLocation location,out string error) {
            string text=input.Trim().ToUpperInvariant().Replace('−','-');
            location=default(MapLocation);
            error=null;
            // A decimal comma in GPS is unambiguous with a semicolon separator.
            if(text.Contains(";") && !text.Contains(".")) text=text.Replace(',','.');
            // Explicit northing labels also separate decimal-comma grid values.
            var grid=Grid.Match(Regex.IsMatch(text,@"\bN\s*[=:]?\s*\d")?
                Regex.Replace(text,@"(?<=\d),(?=\d)","."):text);
            if(grid.Success) {
                var point=new Point(Value(grid,1),Value(grid,2));
                location=MapLocation.FromGrid(point);
                if(!MapProjection.InRegion(location.Geo)) error="Use D96/TM easting then northing in Slovenia.";
                return true;
            }
            var angle=Dms.Match(text);
            var pair=Pair.Match(text);
            if(!angle.Success && !pair.Success) {
                // Numeric place names ("100 Mile House", "1A") belong to GeoNames.
                // Keep malformed numeric pairs, grid labels and DMS out of place lookup.
                bool coordinateSyntax=Regex.IsMatch(text,@"^(?:[EN]\s*[=:]?\s*[0-9]|D96/TM|EPSG:3794)|[°º′″]") ||
                    Regex.IsMatch(text,@"^[+-]?\d[\d.,;\s+\-'"":NSEW]*$") ||
                    Regex.IsMatch(text,@"^\d{1,3}\s*(?:DEG|D)\s*\d");
                if(!coordinateSyntax) return false;
                error="Invalid coordinates. Use latitude, longitude or D96/TM E, N.";
                return true;
            }
            double lat=angle.Success?Degrees(angle,1):Value(pair,1);
            double lon=angle.Success?Degrees(angle,5):Value(pair,2);
            var geo=new Point(lon,lat);
            if(!(Math.Abs(lat)<=90 && Math.Abs(lon)<=180))
                error="Check latitude (±90°), longitude (±180°) and minutes and seconds (below 60).";
            else if(!MapProjection.OnWorldMap(geo))
                error="This map only displays latitudes up to 85.0511° north or south.";
            else location=MapLocation.FromGeo(geo);
            return true;
        }
    }

    sealed partial class App
    {
        MapBookmark editingBookmark;
        Point? bookmarkTarget;
        static DoubleAnimation PointActionWidthAnimation(bool open,bool three=false) {
            // BackEase overshoots below the minimum when closing (about 28.5 DIP).
            // Preserve the outward bounce, but close monotonically to a full circle.
            IEasingFunction ease=open?(IEasingFunction)new BackEase{Amplitude=.4,EasingMode=EasingMode.EaseOut}:
                new QuadraticEase{EasingMode=EasingMode.EaseOut};
            return new DoubleAnimation(open?(three?112:72):32,TimeSpan.FromMilliseconds(380)){EasingFunction=ease};
        }
        void SetupPointActions() {
            var split=UI<Grid>("PointActions");
            var bridge=UI<FrameworkElement>("PointBridge");
            var plus=UI<FrameworkElement>("PointPlus");
            bool expanded=false;
            int transition=0;
            Action update=()=>{
                bool open=split.IsVisible && (split.IsMouseOver || split.IsKeyboardFocusWithin);
                if(open==expanded)return;
                expanded=open;
                int current=++transition;
                bridge.Visibility=Visibility.Visible;
                var width=PointActionWidthAnimation(open,ThreePointActions);
                width.Completed+=(s,e)=>{
                    if(current==transition) bridge.Visibility=Visibility.Collapsed;
                };
                split.BeginAnimation(FrameworkElement.WidthProperty,width);
                bridge.BeginAnimation(FrameworkElement.HeightProperty,new DoubleAnimation(open?0:32,TimeSpan.FromMilliseconds(300)){
                    From=Double.IsNaN(bridge.Height)?32:bridge.Height,
                    EasingFunction=new QuadraticEase{EasingMode=open?EasingMode.EaseIn:EasingMode.EaseOut}});
                plus.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(open?0:1,TimeSpan.FromMilliseconds(130)));
                foreach(var choice in new[]{Btn("BookmarkHere"),Btn("AddHere"),Btn("WeatherHere")}) {
                    choice.IsHitTestVisible=open;
                    choice.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(open?1:0,TimeSpan.FromMilliseconds(170)){
                        BeginTime=TimeSpan.FromMilliseconds(open?100:0)});
                }
            };
            split.MouseEnter+=(s,e)=>update();
            split.MouseLeave+=(s,e)=>update();
            split.IsKeyboardFocusWithinChanged+=(s,e)=>update();
            split.IsVisibleChanged+=(s,e)=>update();

            Click("WeatherHere",()=>{
                if(editing || picking || !clickedPoint.HasValue || !OnLayer(clickedPoint.Value))return;
                var point=clickedPoint.Value.Geo;
                if(weatherPick!=null)weatherPick(point);
                else if(ThreePointActions)ReturnWeatherLocation(point);
            });
            Click("BookmarkHere",()=>{
                if(!picking && clickedPoint.HasValue) EditBookmark(null,clickedPoint.Value.Geo);
            });
        }
        OriginMenuMotion bookmarkMotion;
        MapBookmark preferredBookmark;
        MapBookmark CurrentBookmark() {
            if((online && requests==null) || (!online && (!localAvailable || mapImage.Source==null || !mapImage.RenderTransform.Value.HasInverse))) return null;
            var center=ViewCenter();
            Func<MapBookmark,bool> matches=b=>Math.Abs(b.Latitude-center.Y)<1e-7 && Math.Abs(b.Longitude-center.X)<1e-7 &&
                (online?b.Zoom==level:b.LocalScale>0 && Math.Abs(b.LocalScale-mapImage.RenderTransform.Value.M11)<1e-6);
            return preferredBookmark!=null && db.Bookmarks.Contains(preferredBookmark) && matches(preferredBookmark)?
                preferredBookmark:db.Bookmarks.FirstOrDefault(matches);
        }
        void RefreshBookmarkButtonWidth() {
            var button=Btn("OpenBookmarks");
            var label=Text("BookmarkLabel");
            var measured=new FormattedText(Lang.T("Bookmarks"),Lang.Culture,label.FlowDirection,
                new Typeface(label.FontFamily,label.FontStyle,label.FontWeight,label.FontStretch),label.FontSize,Brushes.Black,VisualTreeHelper.GetDpi(label).PixelsPerDip);
            // Keep the normal toolbar width, expanding only for a longer translated caption.
            double width=Math.Max(135,Math.Ceiling(measured.WidthIncludingTrailingWhitespace)+21+16+23+6);
            button.Width=width;
            UI<Grid>("BookmarkButtonGrid").Width=width-23;
            UI<Popup>("BookmarkPopup").HorizontalOffset=width-UI<Border>("BookmarkSurface").Width;
        }
        void UpdateBookmarkLabel() {
            if(bookmarkMotion==null) return;
            var item=CurrentBookmark();
            var button=Btn("OpenBookmarks");
            string label=item==null?Lang.T("Bookmarks"):item.Name;
            Text("BookmarkLabel").Text=label;
            button.ToolTip=item==null?label:Lang.T("Bookmarks")+" · "+item.Name;
            System.Windows.Automation.AutomationProperties.SetName(button,(string)button.ToolTip);
            button.Tag=bookmarkMotion.IsOpen?"MapMenuOpen":"MapMenuClosed";
            bool highlighted=item!=null || bookmarkMotion.IsOpen;
            button.Background=theme[highlighted?"ActiveRow":"Paper"];
            button.BorderBrush=theme[highlighted?"ActiveEdge":"ButtonEdge"];
            UI<System.Windows.Shapes.Path>("BookmarkArrow").RenderTransform=bookmarkMotion.IsOpen?new RotateTransform(180):Transform.Identity;
        }
        void SetupBookmarks() {
            var button=Btn("OpenBookmarks");
            var popup=UI<Popup>("BookmarkPopup");
            var surface=UI<Border>("BookmarkSurface");
            popup.PlacementTarget=button;
            RefreshBookmarkButtonWidth();
            bookmarkMotion=new OriginMenuMotion(popup,surface,185);
            button.Click+=(s,e)=>{if(bookmarkMotion.IsOpen) CloseBookmarks();else OpenBookmarkList();};
            button.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Down){e.Handled=true;OpenBookmarkList();}};
            surface.PreviewKeyDown+=(s,e)=>{
                if(e.Key==Key.Escape){e.Handled=true;CloseBookmarks();return;}
                if(e.Key!=Key.Up && e.Key!=Key.Down && e.Key!=Key.Home && e.Key!=Key.End) return;
                var names=UI<StackPanel>("BookmarkRows").Children.Cast<DockPanel>().Select(r=>(Button)r.Children[2]).ToList();
                names.Add(Btn("NewBookmark"));
                int i=names.FindIndex(b=>b.IsKeyboardFocused);
                int next=e.Key==Key.Home?0:e.Key==Key.End?names.Count-1:e.Key==Key.Down?i+1:i-1;
                names[(Math.Max(-1,next)+names.Count)%names.Count].Focus();
                e.Handled=true;
            };
            win.PreviewMouseDown+=(s,e)=>{if(!button.IsMouseOver && !surface.IsMouseOver) HideBookmarkList(false);};
            win.Deactivated+=(s,e)=>HideBookmarkList(true);
            win.SizeChanged+=(s,e)=>HideBookmarkList(true);
            win.LocationChanged+=(s,e)=>HideBookmarkList(true);
            win.Closed+=(s,e)=>HideBookmarkList(true);
            button.IsVisibleChanged+=(s,e)=>{if(!button.IsVisible) HideBookmarkList(true);};
            Click("CloseBookmarks",CloseBookmarks);
            Click("NewBookmark",()=>EditBookmark(null));
            Click("CancelBookmark",OpenBookmarkList);
            Click("DismissBookmark",CloseBookmarks);
            Click("SaveBookmark",SaveBookmark);
            UI<CheckBox>("BookmarkMove").Click+=(s,e)=>BookmarkCoordinates();
            Input("BookmarkName").KeyDown+=(s,e)=>{
                if(e.Key==Key.Enter) { e.Handled=true; SaveBookmark(); }
            };
        }
        void OpenBookmarkList() {
            LayerMenu(false,true);
            ClosePlaces(true);
            Show("BookmarksPanel",false);
            RefreshBookmarks();
            var button=Btn("OpenBookmarks");
            if(!button.IsVisible) return;
            bookmarkMotion.Show(button,310);
            UpdateBookmarkLabel();
            var rows=UI<StackPanel>("BookmarkRows");
            var current=CurrentBookmark();
            var row=rows.Children.Cast<DockPanel>().FirstOrDefault(r=>r.Tag==current) ??
                rows.Children.Cast<DockPanel>().FirstOrDefault();
            var target=row==null?Btn("NewBookmark"):(Button)row.Children[2];
            target.Focus();
            target.BringIntoView();
        }
        void HideBookmarkList(bool immediate) {
            if(bookmarkMotion==null) return;
            bool open=bookmarkMotion.IsOpen;
            if(open || immediate) bookmarkMotion.Close(immediate);
            if(open) UpdateBookmarkLabel();
        }
        void CloseBookmarks() {
            HideBookmarkList(false);
            Show("BookmarksPanel",false);
            Btn("OpenBookmarks").Focus();
        }
        void BookmarkCoordinates() {
            var b=editingBookmark;
            var center=b==null || UI<CheckBox>("BookmarkMove").IsChecked==true?(bookmarkTarget??ViewCenter()):new Point(b.Longitude,b.Latitude);
            Text("BookmarkCenter").Text=String.Format(Inv,"{0:F7}, {1:F7}",center.Y,center.X);
        }
        void EditBookmark(MapBookmark item,Point? selected=null) {
            bookmarkTarget=selected;
            HideBookmarkList(true);
            Show("BookmarksPanel",true);
            editingBookmark=item;
            Show("BookmarkError",false);
            Show("BookmarkMove",item!=null);
            UI<CheckBox>("BookmarkMove").IsChecked=false;
            Text("BookmarkHeading").Text=Lang.T(item==null?"New bookmark":"Edit bookmark");
            BookmarkCoordinates();
            var input=Input("BookmarkName");
            input.Text=item==null?"":item.Name;
            input.Focus();
            input.SelectAll();
            input.BringIntoView();
        }
        Button BookmarkAction(string path,string label,string color) {
            return new Button{ToolTip=label,Width=33,MinHeight=34,Padding=new Thickness(4),
                Background=Brushes.Transparent,BorderBrush=Brushes.Transparent,
                Content=new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Stroke=theme[color],
                    StrokeThickness=1.5,StrokeLineJoin=PenLineJoin.Round,VerticalAlignment=VerticalAlignment.Center}};
        }
        void RefreshBookmarks() {
            editingBookmark=null;
            UpdateBookmarkLabel();
            var active=CurrentBookmark();
            Text("BookmarkCount").Text=db.Bookmarks.Count.ToString(Lang.Culture);
            Show("NoBookmarks",db.Bookmarks.Count==0);
            var rows=UI<StackPanel>("BookmarkRows");
            rows.Children.Clear();
            foreach(var item in db.Bookmarks.OrderBy(b=>b.Name,StringComparer.CurrentCultureIgnoreCase)) {
                bool selected=item==active;
                var row=new DockPanel{Margin=new Thickness(0,3,0,0),Tag=item};
                var delete=BookmarkAction("M0,4 H16 M3,4 L4,17 H12 L13,4 M6,4 V1 H10 V4 M7,7 V14 M10,7 V14",Lang.T("Delete"),"Danger");
                var edit=BookmarkAction("M1,12 L12,1 Q14,-1 16,2 L17,4 L5,16 L0,17 Z M10,3 L14,7",Lang.T("Edit"),"Green");
                var content=new DockPanel{Width=192};
                content.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(selected?"M1,8 L6,13 L16,2":"M2,1 H14 V17 L8,13 L2,17 Z"),
                    Stroke=theme["Green"],StrokeThickness=1.6,VerticalAlignment=VerticalAlignment.Center,Width=24});
                var lines=new StackPanel();
                lines.Children.Add(new TextBlock{Text=item.Name,Foreground=theme["Text"],TextTrimming=TextTrimming.CharacterEllipsis});
                string zoom=item.LocalScale>0?Lang.T("Local image")+" · "+item.LocalScale.ToString("0.##",Lang.Culture)+"×":
                    String.Format(Lang.Culture,Lang.T("Zoom level {0}"),item.Zoom);
                string subtitle=(selected?Lang.T("Selected")+" · ":"")+zoom;
                lines.Children.Add(new TextBlock{Text=subtitle,FontWeight=FontWeights.Normal,Foreground=theme["Muted"],FontSize=12,TextTrimming=TextTrimming.CharacterEllipsis});
                content.Children.Add(lines);
                var name=new Button{Content=content,Padding=new Thickness(4,6,4,6),Background=selected?theme["ActiveRow"]:Brushes.Transparent,
                    BorderBrush=selected?theme["ActiveEdge"]:Brushes.Transparent,ToolTip=String.Format(Inv,"{0}\n{1:F7}, {2:F7}",item.Name,item.Latitude,item.Longitude)};
                System.Windows.Automation.AutomationProperties.SetName(name,item.Name+" · "+subtitle);
                System.Windows.Automation.AutomationProperties.SetName(edit,edit.ToolTip+" "+item.Name);
                System.Windows.Automation.AutomationProperties.SetName(delete,delete.ToolTip+" "+item.Name);
                edit.Click+=(s,e)=>EditBookmark(item);
                delete.Click+=(s,e)=>{
                    HideBookmarkList(true);
                    if(Ask(Lang.T("Delete this bookmark?")+"\n"+item.Name)) DeleteBookmark(item);
                    else OpenBookmarkList();
                };
                name.Click+=(s,e)=>VisitBookmark(item);
                DockPanel.SetDock(delete,Dock.Right);
                DockPanel.SetDock(edit,Dock.Right);
                row.Children.Add(delete);
                row.Children.Add(edit);
                row.Children.Add(name);
                rows.Children.Add(row);
            }
        }
        void BookmarkError(string text) {
            Text("BookmarkError").Text=Lang.T(text);
            Show("BookmarkError",true);
            Text("BookmarkError").BringIntoView();
        }
        void CommitBookmarks(List<MapBookmark> items,MapBookmark saved=null) {
            try { db.SaveBookmarks(items); }
            catch(Exception ex) {
                System.Diagnostics.Trace.WriteLine(ex);
                if(UI<Grid>("BookmarksPanel").Visibility==Visibility.Visible) BookmarkError("Could not save bookmarks.");
                else Message(Lang.T("Could not save bookmarks."),true);
                return;
            }
            if(saved!=null) preferredBookmark=saved;
            OpenBookmarkList();
        }
        void DeleteBookmark(MapBookmark item) {
            var next=new List<MapBookmark>(db.Bookmarks);
            if(next.Remove(item)) CommitBookmarks(next);
        }
        void SaveBookmark() {
            string name=Input("BookmarkName").Text.Trim();
            if(name.Length==0) { BookmarkError("Enter a bookmark name."); return; }
            var old=editingBookmark;
            if(db.Bookmarks.Any(b=>b!=old && String.Equals(b.Name,name,StringComparison.OrdinalIgnoreCase))) {
                BookmarkError("This name is already in use.");
                return;
            }
            bool move=old==null || UI<CheckBox>("BookmarkMove").IsChecked==true;
            var center=move?(bookmarkTarget??ViewCenter()):new Point(old.Longitude,old.Latitude);
            if(!MapProjection.OnWorldMap(center)) {BookmarkError("Invalid map bookmark.");return;}
            var item=new MapBookmark{Name=name,Latitude=center.Y,Longitude=center.X,
                Zoom=move?(online?level:19):old.Zoom,
                LocalScale=move?(online?0:mapImage.RenderTransform.Value.M11):old.LocalScale};
            var next=new List<MapBookmark>(db.Bookmarks);
            if(old==null) next.Add(item);
            else {
                int index=next.IndexOf(old);
                if(index<0) { RefreshBookmarks(); return; }
                next[index]=item;
            }
            CommitBookmarks(next,item);
        }
        void VisitBookmark(MapBookmark item) {
            preferredBookmark=item;
            CloseBookmarks();
            ClosePlaces();
            Input("GoLocation").Clear();
            var point=new Point(item.Longitude,item.Latitude);
            ClearSelection();
            if(!online && item.LocalScale>0 && localAvailable && MapProjection.InRegion(point)) {
                var inverse=pixelToGround;
                inverse.Invert();
                var pixel=inverse.Transform(MapProjection.Ground(point));
                double scale=Math.Max(fitScale/4,Math.Min(fitScale*32,item.LocalScale));
                fitted=false;
                mapImage.RenderTransform=new MatrixTransform(scale,0,0,scale,Mid.X-scale*pixel.X,Mid.Y-scale*pixel.Y);
                PositionMarkers();
            } else {
                if(!online || !CanNavigate(point)) SwitchLayer(Layer.Auto);
                SetView(point,item.Zoom,true);
            }
            Text("Coordinates").Text=String.Format(Inv,"{0:F7}, {1:F7}",point.Y,point.X);
        }
    }
}
