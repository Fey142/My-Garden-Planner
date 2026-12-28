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
            if(caption.Visibility!=Visibility.Visible)return;
            string variety=Input("VarietyInput").Text.Trim();
            caption.Text=Input("SpeciesInput").Text.Trim()+(variety.Length==0?"":"  ·  "+variety);
            caption.ToolTip=caption.Text;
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
            bool active=photo.Visibility==Visibility.Visible;
            header.Height=active?Math.Max(84,Math.Min(172,Math.Min(editor.ActualHeight*.22,editor.ActualWidth*.20))):double.NaN;
            if(active) {
                // Cap the crop as on the plant card. Only the soft background grows on wide screens.
                double width=editor.ActualWidth+46;
                photo.Width=Math.Min(width*.47,header.Height*(photo.Tag as string=="japanese-rosehip"?1.8:2.15));
                UI<Border>("DraftBackdrop").Width=Math.Max(photo.Width,Math.Min(width*.73,width-300));
            }
            Text("EditTitle").FontSize=active && editor.ActualWidth<500?21:26;
        }

        static Rect BackdropSample(string artwork)
        {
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
            Show("DraftCaption",active);
            Show("DraftHeadingLine",active);
            var text=UI<StackPanel>("DraftHeadingText");
            Grid.SetColumnSpan(text,active?1:2);
            text.Margin=active?new Thickness(24,0,0,0):new Thickness(0);
            UI<Grid>("EditorHeading").Margin=active?new Thickness(-23,-17,-23,14):new Thickness(0,0,0,14);
            if(!active)Text("DraftCaption").Text="";
            UpdateDraftCaption();
            SizeDraftHeader();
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
