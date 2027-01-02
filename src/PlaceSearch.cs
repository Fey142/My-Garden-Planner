using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Orchard
{
    // GeoNames extract sorted by normalized name for prefix lookup. Load off
    // the UI thread, once, shared by place search and the imagery labels.
    internal sealed class Place
    {
        public string Name { get; private set; }
        public string Subtitle { get; private set; }
        public Point Geo { get; private set; }
        int rank, population;
        static readonly Lazy<Task<string[]>> index=new Lazy<Task<string[]>>(()=>Task.Run(new Func<string[]>(Load)));
        internal static Task<string[]> Rows {get{return index.Value;}}
        static string[] Load() {
            using(var file=AssetResources.Open("places.tsv.gz"))
            using(var zip=new GZipStream(file,CompressionMode.Decompress))
            using(var reader=new StreamReader(zip)) {
                var lines=new List<string>();
                string row;
                while((row=reader.ReadLine())!=null) lines.Add(row);
                return lines.ToArray();
            }
        }
        public static async Task<Place[]> Find(string text) {
            var query=text.Split(new[]{','},2);
            string key=Catalog.Fold(query[0]);
            string area=query.Length>1?Catalog.Fold(query[1]):"";
            if(key.Length==0) return new Place[0];
            var rows=await index.Value.ConfigureAwait(false);
            int lo=0,hi=rows.Length;
            while(lo<hi) {
                int mid=(lo+hi)/2;
                if(String.CompareOrdinal(rows[mid],0,key,0,key.Length)<0) lo=mid+1;
                else hi=mid;
            }
            var matches=new List<Place>();
            for(int i=lo;i<rows.Length && rows[i].StartsWith(key,StringComparison.Ordinal);i++) {
                string[] f=rows[i].Split('\t');
                if(area!="" && !Catalog.Fold(f[4]).Contains(area)) continue;
                matches.Add(new Place {
                    Name=f[3], Subtitle=f[4],
                    Geo=new Point(Double.Parse(f[6],CultureInfo.InvariantCulture),Double.Parse(f[5],CultureInfo.InvariantCulture)),
                    rank=(f[0]==key?0:2)+(f[1]=="0"?0:1),
                    population=Int32.Parse(f[2],CultureInfo.InvariantCulture)
                });
            }
            return matches.OrderBy(p=>p.rank).ThenByDescending(p=>p.population)
                .GroupBy(p=>p.Geo).Select(g=>g.First()).Take(8).ToArray();
        }
    }

    sealed partial class App
    {
        readonly Popup placePopup=new Popup { Placement=PlacementMode.Bottom, VerticalOffset=3,
            StaysOpen=true, AllowsTransparency=true };
        readonly ListBox placeMenu=new ListBox { Focusable=false, BorderThickness=new Thickness(0),
            HorizontalContentAlignment=HorizontalAlignment.Stretch,MaxHeight=255 };
        OriginMenuMotion placeMotion;
        int placeRequest, displayedRequest;
        bool settingPlace;
        Place lastVisited;

        bool ClosePlaces(bool immediate=false) {
            placeRequest++;
            if(placeMotion==null) return false;
            bool open=placeMotion.IsOpen;
            placeMotion.Close(immediate);
            return open;
        }
        bool CurrentPlaces {get{return placeMotion.IsOpen && displayedRequest==placeRequest;}}
        void SetupPlaceSearch() {
            SetupBookmarks();
            var input=Input("GoLocation");
            placeMenu.ItemTemplate=(DataTemplate)win.Resources["Choice"];
            placeMenu.ItemContainerStyle=(Style)win.Resources["ChoiceItem"];
            ScrollViewer.SetHorizontalScrollBarVisibility(placeMenu,ScrollBarVisibility.Disabled);
            var results=new StackPanel();
            results.Children.Add(placeMenu);
            results.Children.Add(new TextBlock {Text=Lang.T("Place names © GeoNames · CC BY 4.0"),FontSize=12,
                Margin=new Thickness(9,5,9,5),Foreground=theme["ChoiceHint"]});
            results.Resources.MergedDictionaries.Add(theme.Resources);
            placeMenu.Background=System.Windows.Media.Brushes.Transparent;
            placePopup.PlacementTarget=input;
            var frame=new Border {Child=results,Background=theme["Paper"],
                BorderBrush=theme["PopupEdge"],BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(4)};
            placeMotion=new OriginMenuMotion(placePopup,frame,150);
            input.TextChanged+=(s,e)=>{
                Show("GoHint",input.Text.Length==0);
                if(!settingPlace && input.IsKeyboardFocused && wanted.Count>0) {
                    CancelPofPlan();
                    RenderTiles();
                }
                if(!settingPlace) lastVisited=null;
                if(!settingPlace && input.IsKeyboardFocused && input.Text.Trim().Length>=2) SearchPlaces(false);
                else ClosePlaces();
            };
            input.LostKeyboardFocus+=(s,e)=>ClosePlaces();
            input.IsVisibleChanged+=(s,e)=>{if(!input.IsVisible) ClosePlaces(true);};
            win.Deactivated+=(s,e)=>ClosePlaces(true);
            win.LocationChanged+=(s,e)=>ClosePlaces(true);
            win.SizeChanged+=(s,e)=>ClosePlaces(true);
            win.Closed+=(s,e)=>ClosePlaces(true);
            win.PreviewMouseDown+=(s,e)=>{if(!input.IsMouseOver) ClosePlaces();};
            placeMenu.PreviewMouseLeftButtonDown+=(s,e)=>{
                var item=ItemsControl.ContainerFromElement(placeMenu,e.OriginalSource as DependencyObject) as ListBoxItem;
                if(item==null) return;
                e.Handled=true;
                if(CurrentPlaces) VisitPlace((Place)item.DataContext);
            };
            input.PreviewKeyDown+=(s,e)=>{
                if(e.Key==Key.Enter) {
                    e.Handled=true;
                    if(CurrentPlaces && placeMenu.SelectedItem!=null) VisitPlace((Place)placeMenu.SelectedItem);
                    else SearchPlaces(true);
                } else if(e.Key==Key.Down || e.Key==Key.Up) {
                    e.Handled=true;
                    if(!CurrentPlaces) {SearchPlaces(false);return;}
                    int next=placeMenu.SelectedIndex+(e.Key==Key.Down?1:-1);
                    placeMenu.SelectedIndex=Math.Max(0,Math.Min(placeMenu.Items.Count-1,next));
                    placeMenu.ScrollIntoView(placeMenu.SelectedItem);
                }
            };
            Click("GoCenter",()=>SearchPlaces(true));
        }
        async void SearchPlaces(bool submit) {
            int request=++placeRequest;
            var input=Input("GoLocation");
            string text=input.Text.Trim();
            if(submit && lastVisited!=null && text==lastVisited.Name) { VisitPlace(lastVisited);return; }
            MapLocation point;
            string error;
            if(CoordinateSearch.Parse(text,out point,out error)) {
                ClosePlaces();
                if(!submit) return;
                if(error!=null) {
                    ClearSelection();
                    Text("Coordinates").Text=Lang.T(error);
                    return;
                }
                if(!online || !CanNavigate(point.Geo)) SwitchLayer(Layer.Auto);
                SetView(point.Geo,satellite?14:19);
                SelectGround(point);
                return;
            }
            if(text.Length<2) {
                ClosePlaces();
                if(submit) Text("Coordinates").Text=Lang.T("Enter a place or latitude, longitude");
                return;
            }
            try {
                if(!submit) await Task.Delay(130);
                if(request!=placeRequest) return;
                var places=await Place.Find(text);
                if(request!=placeRequest) return;
                if(places.Length==0) {
                    ClosePlaces();
                    if(submit) Text("Coordinates").Text=Lang.T("Place not found. Try a nearby town or coordinates.");
                    return;
                }
                if(submit) {VisitPlace(places[0]);return;}
                if(!input.IsVisible || !input.IsKeyboardFocused) return;
                placeMenu.ItemsSource=places;
                placeMenu.SelectedIndex=0;
                placeMenu.ScrollIntoView(places[0]);
                placePopup.Width=input.ActualWidth;
                displayedRequest=request;
                placeMotion.Show(input,180,true);
            } catch(Exception ex) {
                System.Diagnostics.Trace.WriteLine(ex);
                if(request==placeRequest) {
                    ClosePlaces();
                    Text("Coordinates").Text=Lang.T("Place search unavailable. Enter coordinates.");
                }
            }
        }
        void VisitPlace(Place place) {
            ClosePlaces();
            var field=Input("GoLocation");
            lastVisited=place;
            settingPlace=true;
            field.Text=place.Name;
            field.SelectAll();
            settingPlace=false;
            if(!online || !automatic) SwitchLayer(Layer.Auto);
            // Navigating to a town should never select its center as a tree trunk.
            ClearSelection();
            SetView(place.Geo,15);
            Text("Coordinates").Text=place.Name+" · "+place.Subtitle;
        }
    }
}
