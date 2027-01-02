using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Orchard
{
    internal sealed partial class Catalog
    {
        readonly Dictionary<string,string[]> photos=Rows("variety-photos.tsv",9,true)
            // Show the first photograph when a cultivar has multiple credits.
            .GroupBy(r=>MainSpecies(r[0])+"/V/"+r[1],StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g=>g.Key,g=>g.First(),StringComparer.OrdinalIgnoreCase);

        // Species images are illustrative and must never resolve as cultivar matches.
        readonly Dictionary<string,string[]> speciesPhotos=Rows("species-photos.tsv",7,true)
            .ToDictionary(r=>r[3],StringComparer.OrdinalIgnoreCase);

        public string[] SpeciesPhotoFor(string fruit,string variety="")
        {
            string[] row;
            return speciesPhotos.TryGetValue(ArtworkVariant(fruit,variety)??SpeciesKey(fruit),out row)?row:null;
        }

        public string[] PhotoFor(Tree tree)
        {
            if(tree==null) return null;
            string key=VarietyKey(tree.Species,tree.Variety,k=>true);
            string[] row;
            if(key!=null && photos.TryGetValue(key,out row))return row;
            foreach(string linked in LinkedKeys(tree.Species,tree.Variety))
                if(photos.TryGetValue(linked,out row))return row;
            return null;
        }
    }

    sealed partial class App
    {
        readonly Dictionary<string,BitmapFrame> headerPhotos=new Dictionary<string,BitmapFrame>();
        ImageSource headerImage;
        string headerSpeciesId;
        BitmapFrame CatalogImage(string resource)
        {
            BitmapFrame photo;
            if(headerPhotos.TryGetValue(resource,out photo)) return photo;
            using(var stream=AssetResources.Open(resource)) {
                if(stream==null) return null;
                photo=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                photo.Freeze();
                if(headerPhotos.Count>=12) headerPhotos.Clear();
                headerPhotos.Add(resource,photo);
                return photo;
            }
        }

        void UpdateDraftCaption()
        {
            var caption=Text("DraftCaption");
            if(UI<Border>("DraftImage").Visibility!=Visibility.Visible)return;
            string variety=Input("VarietyInput").Text.Trim();
            caption.Text=Input("SpeciesInput").Text.Trim()+(variety.Length==0?"":"  ·  "+variety);
            caption.ToolTip=caption.Text;
            SizeDraftHeader();
        }

        void PaintDraftFade()
        {
            var layer=UI<Border>("DraftFade");
            if(!layer.IsVisible || layer.ActualWidth<=0 || layer.ActualHeight<=0)return;
            var dpi=VisualTreeHelper.GetDpi(layer);
            int pixels=Math.Max(2,(int)Math.Round(layer.ActualWidth*dpi.DpiScaleX));
            var tile=HeaderFade(theme["Paper"].Color,pixels);
            var brush=new ImageBrush(tile) {
                TileMode=TileMode.FlipXY,
                Viewport=new Rect(0,0,1,tile.PixelHeight/(layer.ActualHeight*dpi.DpiScaleY))
            };
            brush.Freeze();
            layer.Background=brush;
        }

        void SizeDraftHeader()
        {
            var editor=UI<DockPanel>("Editor");
            var header=UI<Grid>("EditorHeading");
            var photo=UI<Border>("DraftImage");
            var heading=UI<StackPanel>("DraftHeadingText");
            var form=UI<Grid>("DraftForm");
            var identity=UI<Grid>("DraftIdentity");
            var cultivar=UI<StackPanel>("DraftCultivarSection");
            var host=UI<StackPanel>("DraftEntryHeaderHost");
            bool active=photo.Visibility==Visibility.Visible;

            // Measure the entire card, even before a species is selected. Typing
            // an exact match must not change the layout under the open picker.
            const double controlsWidth=434, nameWidth=266, gap=16, statusWidth=204, left=248;
            const double groupWidth=nameWidth+gap+controlsWidth;
            double width=Math.Max(360,editor.ActualWidth+46);
            bool wide=width>=left+groupWidth+18+170;
            bool narrow=width<controlsWidth+gap+232+32;
            bool shortWindow=narrow && editor.ActualHeight>0 && editor.ActualHeight<435;
            double inset=narrow?Math.Min(24,Math.Max(8,(width-controlsWidth)/2)):
                Math.Min(24,Math.Max(16,(width-groupWidth)/2));
            double bannerHeight=wide?Math.Max(154,Math.Min(172,editor.ActualHeight*.22)):
                shortWindow?54:active?116:88;
            // The subtitle can use the unused space before the artwork, and wraps
            // on narrow or wide side-by-side headers rather than hiding the cultivar.
            double headingWidth=wide?Math.Max(statusWidth,left-inset-12):
                Math.Max(statusWidth,Math.Min(420,width-inset-12-Math.Min(width*.47,bannerHeight*2.15)));
            var caption=Text("DraftCaption");
            if(active && !shortWindow && caption.Text.Length>0) {
                var measure=new FormattedText(caption.Text,Lang.Culture,FlowDirection.LeftToRight,
                    new Typeface(caption.FontFamily,caption.FontStyle,caption.FontWeight,caption.FontStretch),
                    caption.FontSize,Brushes.Black,VisualTreeHelper.GetDpi(caption).PixelsPerDip);
                double singleLine=measure.Height;
                measure.MaxTextWidth=Math.Max(1,headingWidth-1);
                bannerHeight+=Math.Max(0,Math.Ceiling(measure.Height-singleLine));
            }
            header.Margin=new Thickness(-23,-17,-23,shortWindow?5:14);
            header.Height=wide && active?bannerHeight:double.NaN;
            header.RowDefinitions[0].Height=new GridLength(bannerHeight);
            header.RowDefinitions[1].Height=GridLength.Auto;
            Grid.SetRow(form,wide?0:1);
            form.Margin=wide?new Thickness(left,0,0,12):new Thickness(inset,shortWindow?0:4,0,shortWindow?5:10);
            form.Width=Math.Min(narrow?560:groupWidth,width-2*inset);

            // Move the existing fields between grid cells without recreating
            // their suggestion popups, focus, selection or unsaved values.
            form.ColumnDefinitions[1].Width=new GridLength(narrow?0:gap);
            form.ColumnDefinitions[2].Width=new GridLength(narrow?0:controlsWidth);
            Grid.SetRow(host,narrow?1:0);
            Grid.SetColumn(host,narrow?0:2);
            host.Margin=new Thickness(0,narrow?7:0,0,0);
            identity.ColumnDefinitions[1].Width=new GridLength(narrow?12:0);
            identity.ColumnDefinitions[2].Width=narrow?new GridLength(1,GridUnitType.Star):new GridLength(0);
            Grid.SetRow(cultivar,narrow?0:1);
            Grid.SetColumn(cultivar,narrow?2:0);
            cultivar.Margin=new Thickness(0,narrow?0:4,0,0);
            UI<DockPanel>("SpeciesHeader").Margin=narrow?new Thickness(0,3,0,5):new Thickness(0,0,0,6);
            Show("GrapeUsageLabel",!narrow || form.Width>=490);

            // At minimum height use a single title/status row so the journal
            // and cultivar details still have a usable scrolling area.
            heading.Orientation=shortWindow?Orientation.Horizontal:Orientation.Vertical;
            heading.VerticalAlignment=wide?VerticalAlignment.Bottom:VerticalAlignment.Center;
            heading.Margin=new Thickness(inset,0,0,wide?12:0);
            heading.Width=shortWindow?double.NaN:headingWidth;
            heading.HorizontalAlignment=HorizontalAlignment.Left;
            UI<StackPanel>("DraftStatusSection").Margin=shortWindow?new Thickness(12,0,0,0):new Thickness(0,6,0,0);
            var title=Text("EditTitle");
            title.VerticalAlignment=VerticalAlignment.Center;
            bool longTitle=title.Text.Length>17;
            title.FontSize=shortWindow?(longTitle?15:18):(longTitle?22:26);
            title.MaxWidth=shortWindow?Math.Max(96,width-inset-statusWidth-104):statusWidth;
            Show("DraftCaption",active && !shortWindow);
            if(active) {
                double photoRoom=wide?width-left-form.Width-18:width-inset-(shortWindow?statusWidth:headingWidth)-(shortWindow?title.MaxWidth+20:12);
                photo.Width=Math.Max(0,Math.Min(Math.Min(width*.47,bannerHeight*(photo.Tag as string=="japanese-rosehip"?1.8:2.15)),photoRoom));
                UI<Border>("DraftBackdrop").Width=Math.Max(photo.Width,Math.Min(width*.73,width-300));
            }

            // Align narrow columns unless a long rootstock label needs more
            // room. Keep two pixels for fractional-DPI border rounding.
            double fieldWidth=narrow?form.Width:controlsWidth;
            double dateWidth=Math.Max(154,Math.Min((fieldWidth-12)/2-2,fieldWidth-280));
            foreach(string name in new[]{"DraftEntryUpper","DraftEntryLower"}) {
                var grid=UI<Grid>(name);
                grid.Margin=new Thickness(0,0,2,0);
                grid.ColumnDefinitions[2].Width=new GridLength(dateWidth);
            }
            var year=UI<StackPanel>("YearSection");
            year.MaxWidth=dateWidth;
            year.HorizontalAlignment=Grid.GetColumnSpan(year)==3?HorizontalAlignment.Right:HorizontalAlignment.Stretch;
            Input("RootInput").FontSize=fieldWidth-14-dateWidth<244?13:14;
        }

        static Rect BackdropSample(string artwork)
        {
            // The default crop crosses a sharply lit leaf on each panoramic image.
            if(artwork=="kousa-dogwood") return new Rect(.08,.89,.07,.06);
            if(artwork=="arctic-kiwi") return new Rect(.12,.12,.10,.08);
            // Both olive branches cross the left edge. Sample the soft foliage below them.
            if(artwork=="autumn-olive" || artwork=="autumn-olive-yellow")
                return new Rect(.065,.82,.09,.11);
            return new Rect(.005,.34,.18,.18);
        }

        void UpdateDraftHeader()
        {
            string fruit=Input("SpeciesInput").Text.Trim(),variety=Input("VarietyInput").Text.Trim();
            if(original!=null && Catalog.FlatTerm(original.Species) && fruit==catalog.FruitLabel(original.Species) &&
                variety==catalog.VarietyLabel(original.Species,original.Variety))fruit=original.Species;
            var species=catalog.SpeciesPhotoFor(fruit,variety);
            var image=species==null?null:CatalogImage("Species."+species[2]);
            bool active=image!=null;
            var photo=UI<Border>("DraftImage");
            var backdrop=UI<Border>("DraftBackdrop");
            var old=photo.Background as ImageBrush;
            if(active && (old==null || old.ImageSource!=image)) {
                photo.Tag=species[3];
                photo.Background=new ImageBrush(image){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Right,
                    AlignmentY=species[3]=="japanese-rosehip"?AlignmentY.Top:AlignmentY.Center};
                backdrop.Background=new ImageBrush(image){Viewbox=BackdropSample(species[3]),Stretch=Stretch.UniformToFill};
                photo.BeginAnimation(UIElement.OpacityProperty,SystemParameters.ClientAreaAnimation?
                    new System.Windows.Media.Animation.DoubleAnimation(0,1,TimeSpan.FromMilliseconds(190)){
                        FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop}:null);
            }
            if(!active) {
                photo.Tag=null;
                photo.Background=backdrop.Background=null;
            }
            Show("DraftBackdrop",active);
            photo.ToolTip=active?(species[3]=="flat-peach"?Catalog.FlatLabel("Peach"):Lang.Fruit(species[0]))+" · "+species[1]+"\n"+Lang.T("AI-generated illustration · ChatGPT · December 2026"):null;
            Show("DraftImage",active);
            Show("DraftHeadingLine",active);
            if(!active)Text("DraftCaption").Text="";
            UpdateDraftCaption();
            SizeDraftHeader();
        }

        string[] draftCatalogPhoto;

        string[] ResolveDraftCatalogPhoto()
        {
            string fruit=Input("SpeciesInput").Text.Trim();
            string variety=Input("VarietyInput").Text.Trim();
            if(original!=null && Catalog.FlatTerm(original.Species) &&
                fruit==catalog.FruitLabel(original.Species) && variety==catalog.VarietyLabel(original.Species,original.Variety))
                fruit=original.Species;
            return catalog.PhotoFor(new Tree{Species=fruit,Variety=catalog.StoredVariety(fruit,variety)});
        }

        void RefreshDraftCatalogPhoto()
        {
            // Do not reload personal thumbnails for every typed character.
            if(paths!=null && !Object.ReferenceEquals(draftCatalogPhoto,ResolveDraftCatalogPhoto())) Gallery(true);
        }

        Grid DraftCatalogPhotoTile(string[] row)
        {
            var photo=row==null?null:CatalogImage("Variety."+row[2]);
            if(photo==null)return null;
            string label=Lang.T("Cultivar photo");
            string credit=catalog.VarietyLabel(row[0],row[1])+" \u2022 "+row[3]+"\n"+row[4]+
                (row[7].Contains("commons.wikimedia.org")?" \u2022 Wikimedia Commons":"")+"\n"+
                (row[5].StartsWith("Open Government")?Lang.T("Contains public sector information licensed under the "):"")+
                row[5]+"\n"+row[6]+"\n"+row[7];
            var content=new StackPanel();
            content.Children.Add(new Image{Source=photo,Stretch=Stretch.Uniform,Height=51});
            content.Children.Add(new TextBlock{Text=label,FontSize=11,HorizontalAlignment=HorizontalAlignment.Center,
                TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(1,2,1,0)});
            var tile=new Button{Content=content,Padding=new Thickness(2),ToolTip=credit,Background=theme["Tile"]};
            System.Windows.Automation.AutomationProperties.SetName(tile,label);
            tile.Click+=(s,e)=>ViewCatalogPhoto(photo,label,credit);
            var cell=new Grid{Width=102,Height=78,Margin=new Thickness(0,3,10,4),Tag="catalog-photo"};
            cell.Children.Add(tile);
            return cell;
        }

        void ViewCatalogPhoto(ImageSource photo,string label,string credit)
        {
            var layout=new DockPanel();
            var caption=new TextBlock{Text=credit,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(8,8,8,0)};
            var creditScroll=new ScrollViewer{Content=caption,MaxHeight=100,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            DockPanel.SetDock(creditScroll,Dock.Bottom);
            layout.Children.Add(creditScroll);
            layout.Children.Add(new Border{Background=theme["PhotoViewer"],CornerRadius=new CornerRadius(8),
                Child=new Image{Source=photo,Stretch=Stretch.Uniform,Margin=new Thickness(6)}});
            var viewer=Dialogs.PhotoFrame(win,label,layout,win.Resources);
            viewer.ShowDialog();
        }

        void SelectHeader(Tree tree)
        {
            var species=tree==null?null:catalog.SpeciesPhotoFor(tree.Species,tree.Variety);
            var image=species==null?null:CatalogImage("Species."+species[2]);
            headerImage=image==null?orchardHeader:image;
            headerSpeciesId=image==null?null:species[3];
            UI<Border>("Banner").ToolTip=image==null?null:
                (species[3]=="flat-peach"?Catalog.FlatLabel("Peach"):Lang.Fruit(species[0]))+" · "+species[1]+"\n"+Lang.T("AI-generated illustration · ChatGPT · December 2026");
            PaintHeader();

            var row=catalog.PhotoFor(tree);
            var cultivar=UI<Image>("CultivarImage");
            cultivar.Source=row==null?null:CatalogImage("Variety."+row[2]);
            cultivar.ToolTip=cultivar.Source==null?null:catalog.VarietyLabel(tree.Species,row[1])+" · "+row[3]+"\n"+row[4]+
                (row[7].Contains("commons.wikimedia.org")?" · Wikimedia Commons":"")+"\n"+
                (row[5].StartsWith("Open Government")?Lang.T("Contains public sector information licensed under the "):"")+
                row[5]+"\n"+row[6]+"\n"+row[7];
            Show("CultivarPanel",cultivar.Source!=null);
        }

        // A long WPF gradient repeats the same rounded channels down whole columns.
        // Dither the premultiplied overlay at display resolution, never the photo.
        BitmapSource fadeTile;
        Color fadeColor;

        BitmapSource HeaderFade(Color color,int pixels)
        {
            if(fadeTile!=null && fadeTile.PixelWidth==pixels && fadeColor==color) return fadeTile;
            const int rows=128;
            var bytes=new byte[4*pixels*rows];
            var random=new Random(731);
            for(int x=0;x<pixels;x++) {
                double t=(double)x/(pixels-1);
                double opacity=1-t*t*(3-2*t);
                double strength=Math.Min(1,Math.Min(t,1-t)*24);
                for(int y=0;y<rows;y++) {
                    int i=(y*pixels+x)*4;
                    int alpha=(int)(255*opacity+random.NextDouble());
                    double weight=alpha/255.0;
                    // Identical noise in all channels avoids colored speckles.
                    double noise=.5+strength*(random.NextDouble()-random.NextDouble())*1.35;
                    bytes[i]=(byte)Math.Max(0,Math.Min(alpha,color.B*weight+noise));
                    bytes[i+1]=(byte)Math.Max(0,Math.Min(alpha,color.G*weight+noise));
                    bytes[i+2]=(byte)Math.Max(0,Math.Min(alpha,color.R*weight+noise));
                    bytes[i+3]=(byte)alpha;
                }
            }
            fadeTile=BitmapSource.Create(pixels,rows,96,96,PixelFormats.Pbgra32,null,bytes,pixels*4);
            fadeTile.Freeze();
            fadeColor=color;
            return fadeTile;
        }

        void PaintHeader()
        {
            var host=UI<Border>("Banner");
            if(current==null) { host.Background=scene; return; }
            double w=host.ActualWidth,h=host.ActualHeight;
            if(w<=0 || h<=0) return;
            // Limit the crop on panoramic displays. Extend only the soft background.
            bool illustrated=headerImage!=orchardHeader;
            // Keep the blossom and bud near the top of the approved rugosa photo visible.
            bool rugosa=illustrated && headerSpeciesId=="japanese-rosehip";
            double photoWidth=illustrated?Math.Min(w*.405,h*(rugosa?1.8:2.15)):w*.4;
            double scale=Math.Max(photoWidth/headerImage.Width,h/headerImage.Height);
            double width=headerImage.Width*scale, height=headerImage.Height*scale;
            var bounds=new Rect(0,0,w,h);
            var imageRect=new Rect(w-width,(h-height)*(rugosa?0:illustrated?.53:.5),width,height);
            var drawing=new DrawingGroup{ClipGeometry=new RectangleGeometry(bounds)};
            using(var dc=drawing.Open()) {
                var fill=theme["HeroFill"].Clone();
                dc.DrawRectangle(fill,null,bounds);
                double edge=w-photoWidth;
                double start=edge+2, end=edge+photoWidth*.34;
                if(illustrated) {
                    double textLimit=UI<Grid>("Hero").ColumnDefinitions[0].MaxWidth;
                    start=Math.Max(w*.385,Math.Min(edge,textLimit));
                    end=edge+photoWidth*(rugosa?.12:.19);
                    // Sample the left background of the same illustration behind the transition.
                    var backdrop=new ImageBrush(headerImage) {
                        ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,
                        Viewbox=BackdropSample(headerSpeciesId), Stretch=Stretch.UniformToFill
                    };
                    dc.DrawRectangle(backdrop,null,bounds);
                    dc.PushOpacityMask(new LinearGradientBrush(Colors.Transparent,Colors.Black,
                        new Point(edge,0),new Point(edge+photoWidth*(rugosa?.12:.22),0)){MappingMode=BrushMappingMode.Absolute});
                }
                dc.DrawImage(headerImage,imageRect);
                if(illustrated) dc.Pop();
                var dpi=VisualTreeHelper.GetDpi(host);
                start=Math.Ceiling(start*dpi.DpiScaleX)/dpi.DpiScaleX;
                int pixels=Math.Max(2,(int)Math.Round((end-start)*dpi.DpiScaleX));
                var tile=HeaderFade(fill.Color,pixels);
                var fade=new ImageBrush(tile) {
                    TileMode=TileMode.FlipXY,
                    Viewport=new Rect(0,0,1,tile.PixelHeight/(h*dpi.DpiScaleY))
                };
                // Overlap the opaque edge to avoid a hairline at fractional DPI.
                dc.DrawRectangle(fill,null,new Rect(0,0,start+2/dpi.DpiScaleX,h));
                dc.DrawRectangle(fade,null,new Rect(start,0,pixels/dpi.DpiScaleX,h));
            }
            var brush=new DrawingBrush(drawing){Stretch=Stretch.Uniform,AlignmentX=AlignmentX.Right};
            brush.Freeze();
            host.Background=brush;
        }
    }
}
