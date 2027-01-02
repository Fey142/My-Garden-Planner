using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Orchard
{
    internal sealed partial class GardenWorkspace
    {
        DockPanel seedPanel;
        StackPanel seedRows,seedEditor;
        WrapPanel seedActions;
        TextBox seedSearch;
        Action seedSave,seedAdd;
        int season=DateTime.Today.Year;
        string cropFilter,varietyFilter,brandFilter,statusFilter,seedQuery="";
        Guid? selectedLot;
        bool seedDirty;
        readonly List<SuggestBox> seedBoxes=new List<SuggestBox>();
        static string SeedState(string value){
            return L("In stock|Reserved|Used|Expired|Missing","Na zalogi|Rezervirano|Porabljeno|Poteklo|Manjka",
                "Vorrätig|Reserviert|Verbraucht|Abgelaufen|Fehlt").Split('|')[Array.IndexOf(SeedInventory.States,value)];
        }
        static string SeedUnit(string value){
            return L("seeds|g|packets","semen|g|vrečk","Körner|g|Tüten").Split('|')[Array.IndexOf(SeedInventory.Units,value)];
        }
        static string SeedNumber(decimal? n){return n.HasValue?n.Value.ToString("0.############################",Lang.Culture):"";}
        static decimal? ReadNumber(string value){
            if(String.IsNullOrWhiteSpace(value))return null;
            decimal n;
            if(!Decimal.TryParse(value.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n))
                throw new FormatException(L("Invalid number","Neveljavno število","Ungültige Zahl")+" · "+value);
            return n;
        }
        static int? ReadYear(string text){
            if(String.IsNullOrWhiteSpace(text))return null;
            int y;
            if(!Int32.TryParse(text,out y)||y<1||y>9999)throw new FormatException(L("Invalid year","Neveljavno leto","Ungültiges Jahr"));
            return y;
        }
        static string SeedDate(string text,bool save){
            if(String.IsNullOrWhiteSpace(text))return "";
            DateTime d;
            if(!DateTime.TryParseExact(text.Trim(),new[]{"yyyy-MM-dd","d.M.yyyy","d. M. yyyy","M/d/yyyy"},
                CultureInfo.InvariantCulture,DateTimeStyles.None,out d))throw new FormatException(L("Check the date","Preveri datum","Datum prüfen")+" · "+text);
            return d.ToString(save?"yyyy-MM-dd":Lang.Code=="en"?"M/d/yyyy":"d. M. yyyy",CultureInfo.InvariantCulture);
        }
        bool SeedKey(KeyEventArgs e){
            if(e.Key==Key.Escape){
                var open=seedBoxes.FirstOrDefault(b=>b.Visible);
                if(open!=null)open.Close();else CloseSeeds();
                return true;
            }
            if(Keyboard.Modifiers!=ModifierKeys.Control)return false;
            if(e.Key==Key.F){seedSearch.Focus();seedSearch.SelectAll();}
            else if(e.Key==Key.N)seedAdd();
            else if(e.Key==Key.S){if(seedSave!=null)seedSave();}
            else return false;
            return true;
        }
        internal bool DiscardSeeds(){
            return !seedDirty||Dialogs.Ask(win,L("Discard changes to this entry?","Zavržem spremembe vnosa?","Änderungen verwerfen?"));
        }
        void CloseSeeds(){
            if(!DiscardSeeds())return;
            root.Children.Remove(seedPanel);seedPanel=null;seedBoxes.Clear();
            seedEditor=seedRows=null;seedActions=null;seedSave=seedAdd=null;seedDirty=false;
            dock.Visibility=Visibility.Visible;
        }
        ComboBox SeedChoice(Panel host,string title,IEnumerable<string> options,int current){
            var box=new ComboBox{Style=(Style)win.Resources["VarietyFilter"],Foreground=theme["Text"],
                Height=36,Margin=new Thickness(3),ItemsSource=options.ToList(),SelectedIndex=current};
            new SortMenuMotion(box);
            SetName(box,title);host.Children.Add(box);
            return box;
        }
        static ScrollViewer SeedScroll(UIElement body){
            return new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        }
        void ResetSeedFilters(){
            cropFilter=varietyFilter=brandFilter=statusFilter=null;seedQuery="";
        }
        void OpenSeeds(Guid? focus=null){
            if(seedPanel!=null)root.Children.Remove(seedPanel);
            dock.Visibility=Visibility.Collapsed;
            seedPanel=new DockPanel();root.Children.Add(seedPanel);
            var side=new StackPanel();
            var card=Card(SeedScroll(side),10);card.Margin=new Thickness(0,0,14,0);
            Action resize=()=>card.Width=Math.Max(265,Math.Min(360,root.ActualWidth*.32));
            seedPanel.SizeChanged+=(s,e)=>resize();resize();
            Put(seedPanel,card,Dock.Left);
            seedEditor=new StackPanel();
            var content=new DockPanel();
            seedActions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,8,0,0)};
            Put(content,seedActions,Dock.Bottom);
            content.Children.Add(SeedScroll(seedEditor));
            seedPanel.Children.Add(Card(content,15));
            var bar=new WrapPanel();side.Children.Add(bar);
            ButtonIn(bar,L("← Garden","← Vrt","← Garten"),CloseSeeds);
            bar.Children.Add(Text(L("Seeds","Semena","Saatgut"),21));
            seedAdd=()=>{if(DiscardSeeds())EditSeed(null);};
            ButtonIn(bar,L("+ Add seed","+ Dodaj seme","+ Saatgut"),seedAdd,null,true);
            var seasons=Enumerable.Range(Math.Max(1,season-8),17).Where(y=>y<=9999).Concat(db.Seeds.Lots.Select(l=>l.Season))
                .Concat(db.Seeds.Shopping.Select(l=>l.Season)).Concat(new[]{DateTime.Today.Year}).Distinct().OrderByDescending(y=>y).ToList();
            var caption=L("Season","Sezona","Saison");
            var year=SeedChoice(side,caption,seasons.Select(y=>caption+"   "+y),seasons.IndexOf(season));
            year.SelectionChanged+=(s,e)=>{
                if(year.SelectedIndex<0||seasons[year.SelectedIndex]==season)return;
                if(!DiscardSeeds()){year.SelectedIndex=seasons.IndexOf(season);return;}
                season=seasons[year.SelectedIndex];ResetSeedFilters();OpenSeeds();
            };
            seedSearch=new TextBox{Tag=L("Search seed inventory…","Poišči seme ali serijo …","Saatgut suchen …"),Text=seedQuery,Margin=new Thickness(3,8,3,6)};
            SetName(seedSearch,(string)seedSearch.Tag);side.Children.Add(seedSearch);
            seedSearch.TextChanged+=(s,e)=>{seedQuery=seedSearch.Text;ListSeeds();};
            var filters=new StackPanel();
            var toggle=new WrapPanel();side.Children.Add(toggle);
            ButtonIn(toggle,L("Filters ⌄","Filtri ⌄","Filter ⌄"),()=>filters.Visibility=filters.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible);
            ButtonIn(toggle,L("Clear filters","Počisti filtre","Filter löschen"),()=>{if(DiscardSeeds()){ResetSeedFilters();OpenSeeds();}});
            filters.Visibility=cropFilter==null&&varietyFilter==null&&brandFilter==null?Visibility.Collapsed:Visibility.Visible;
            side.Children.Add(filters);
            var lots=db.Seeds.Filter(season).ToList();
            var crops=lots.SelectMany(l=>{
                var c=db.Seeds.Get(l.Crop);
                return c.IsSubtype?new[]{c.Parent,c.Id}:new[]{c.Id};
            }).Distinct().OrderBy(db.Seeds.Name).ToList();
            var species=SeedChoice(filters,L("Crop","Vrsta","Art"),new[]{L("All crops","Vse vrste","Alle Arten")}.Concat(crops.Select(db.Seeds.Name)),1+crops.IndexOf(cropFilter));
            var vars=new List<string>();
            var variety=SeedChoice(filters,Lang.T("Variety"),new string[0],-1);
            Action fill=()=>{
                vars=lots.Where(l=>db.Seeds.MatchesCrop(l.Crop,cropFilter)).Select(l=>l.Variety).Where(v=>!String.IsNullOrEmpty(v)).Distinct().OrderBy(db.Seeds.Name).ToList();
                variety.ItemsSource=new[]{L("All varieties","Vse sorte","Alle Sorten")}.Concat(vars.Select(db.Seeds.Name)).ToList();
                variety.SelectedIndex=1+vars.IndexOf(varietyFilter);
            };
            fill();
            species.SelectionChanged+=(s,e)=>{cropFilter=species.SelectedIndex>0?crops[species.SelectedIndex-1]:null;varietyFilter=null;fill();ListSeeds();};
            variety.SelectionChanged+=(s,e)=>{varietyFilter=variety.SelectedIndex>0?vars[variety.SelectedIndex-1]:null;ListSeeds();};
            var brands=db.Seeds.Brands.OrderBy(b=>b).ToList();
            var brand=SeedChoice(filters,L("Brand","Znamka","Marke"),new[]{L("All brands","Vse znamke","Alle Marken")}.Concat(brands),brands.IndexOf(brandFilter)+1);
            brand.SelectionChanged+=(s,e)=>{brandFilter=brand.SelectedIndex>0?brands[brand.SelectedIndex-1]:null;ListSeeds();};
            var state=SeedChoice(side,L("Stock","Zaloga","Bestand"),new[]{L("All stock","Vsa stanja","Alle Bestände")}.Concat(SeedInventory.States.Select(SeedState)),Array.IndexOf(SeedInventory.States,statusFilter)+1);
            state.SelectionChanged+=(s,e)=>{statusFilter=state.SelectedIndex>0?SeedInventory.States[state.SelectedIndex-1]:null;ListSeeds();};
            ButtonIn(side,L("Shopping list","Nakupni seznam","Einkaufsliste")+" · "+db.Seeds.Shopping.Count(x=>x.Season==season&&!x.Bought),()=>{if(DiscardSeeds())Shopping();});
            ButtonIn(side,L("Carry stock to ","Prenesi zalogo v ","Übertragen nach ")+(season+1),()=>{
                if(!DiscardSeeds()||!Dialogs.Ask(win,L("Copy remaining stock to ","Prenesem preostalo zalogo v ","Restbestand übertragen nach ")+(season+1)+"?"))return;
                SeedAction(()=>{
                    var d=db.Seeds.Copy();int count=d.Carry(season);
                    if(count>0){db.SaveSeeds(d);season++;ResetSeedFilters();OpenSeeds();}
                    else Dialogs.Message(win,L("No new lots to transfer.","Ni novih serij za prenos.","Keine neuen Chargen zum Übertragen."),false);
                });
            }).IsEnabled=season<9999;
            seedRows=new StackPanel();side.Children.Add(seedRows);
            EditSeed(Filtered().FirstOrDefault(l=>l.Id==focus)??Filtered().FirstOrDefault());
        }
        IEnumerable<SeedLot> Filtered(){
            return db.Seeds.Filter(season,seedQuery,cropFilter,varietyFilter,brandFilter,statusFilter).OrderBy(l=>db.Seeds.Name(l.Crop)).ThenBy(l=>db.Seeds.Name(l.Variety));
        }
        FrameworkElement SeedIcon(string id,int size){
            var approved=VegetableArtwork.Icon(id);
            if(approved!=null)return new Image{Source=approved,Width=size,Height=size,Stretch=Stretch.Uniform};
            int index=Array.IndexOf(GardenPlan.Kinds,id);
            if(index>=0&&index<6)return new Image{Source=GardenCanvas.Art[index],Width=size,Height=size};
            return new System.Windows.Shapes.Path{Width=size*.7,Height=size*.7,Stretch=Stretch.Uniform,
                Fill=theme["HarvestActive"],Data=Geometry.Parse("M1,16 Q0,1 19,1 Q19,18 3,17 L14,6 Z")};
        }
        void ListSeeds(){
            seedRows.Children.Clear();
            foreach(var l in Filtered()){
                var crop=db.Seeds.Get(l.Crop);
                string info=String.Join(" · ",new[]{db.Seeds.Name(l.Variety),l.Packet,l.Home?L("Home-saved","Domače seme","Eigenes Saatgut"):l.Brand,
                    l.Quantity.HasValue?SeedNumber(l.Quantity)+" "+SeedUnit(l.Unit):null,SeedState(l.State)}.Where(v=>!String.IsNullOrEmpty(v)));
                var row=ButtonIn(seedRows,crop.FullName,()=>{if(DiscardSeeds())EditSeed(l);},crop.FullName+" · "+info,false,selectedLot==l.Id);
                row.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                row.Padding=new Thickness(5);
                var panel=new DockPanel();
                Put(panel,new Border{Background=theme["IconGround"],CornerRadius=new CornerRadius(8),Padding=new Thickness(3),Child=SeedIcon(l.Crop,34),VerticalAlignment=VerticalAlignment.Center},Dock.Left);
                var labels=new StackPanel();
                var name=Text(crop.FullName,15);name.FontWeight=FontWeights.SemiBold;
                name.Inlines.Add(new System.Windows.Documents.Run("  "+crop.Botanical){FontSize=12,FontStyle=FontStyles.Italic,Foreground=theme["Muted"]});
                labels.Children.Add(name);labels.Children.Add(Text(info,12,true));
                panel.Children.Add(labels);row.Content=panel;
            }
            if(seedRows.Children.Count==0)seedRows.Children.Add(Text(L("No matching lots.","Ni ustreznih serij.","Keine passenden Chargen."),13,true));
        }
        void SeedAction(Action work){
            try{work();}
            catch(Exception ex){Dialogs.Message(win,ex.Message,true);}
        }
        UniformGrid SeedGrid(Panel parent){
            var grid=new UniformGrid{Columns=3};
            parent.Children.Add(grid);
            Action size=()=>grid.Columns=grid.ActualWidth<470?2:3;
            grid.SizeChanged+=(s,e)=>size();
            return grid;
        }
        StackPanel Cell(Panel group){
            var cell=new StackPanel{Margin=new Thickness(2)};
            group.Children.Add(cell);return cell;
        }
        TextBox InputSeed(Panel parent,string title,string value,string name=null){
            var field=Field(Cell(parent),title,value??"");
            if(name!=null)field.Name=name;
            field.MaxLength=250;field.MinHeight=36;
            return field;
        }
        ComboBox PickSeed(Panel parent,string title,string[] items,int selected){
            var cell=Cell(parent);cell.Children.Add(Text(title,13,true));
            return SeedChoice(cell,title,items,selected);
        }
        Suggestion SeedSuggestion(Vegetable v){
            var s=new Suggestion(v.Name){Category=L("Vegetables","Zelenjadnice","Gemüse"),
                CultivarNames=new[]{"","",v.En,v.Sl,v.De},VegetableIcon=VegetableArtwork.Icon(v.Id)};
            foreach(string alias in (v.Aliases??"").Split(';'))if(alias!="")s.Add(alias);
            if(v.IsCrop)s.SetSpeciesLabels(v.Botanical);
            else s.ParentSpecies=SeedSuggestion(db.Seeds.Get(v.Parent));
            s.SetDisplayAliases(Lang.Code,(v.Aliases??"").Replace(';','|'));
            return s;
        }
        Vegetable ExactCrop(string parent,string value){
            if(String.IsNullOrWhiteSpace(value))return null;
            return VegetableCatalog.Reference.Search(db.Seeds.Custom,parent,value).FirstOrDefault(v=>
                new[]{v.En,v.Sl,v.De}.Concat((v.Aliases??"").Split(';')).Any(a=>String.Equals(a,value.Trim(),StringComparison.OrdinalIgnoreCase)));
        }
        void SelectSeedCrop(TextBox crop,ComboBox subtype,string id){
            var item=db.Seeds.Get(id);
            if(item==null)return;
            crop.Text=item.IsSubtype?db.Seeds.Name(item.Parent):item.Name;
            subtype.SelectedItem=item.IsSubtype?item:null;
        }
        static string ResolveCrop(SeedInventory draft,TextBox crop,ComboBox subtype){
            var item=subtype.SelectedItem as Vegetable;
            return item==null?draft.Resolve("",crop.Text):item.Id;
        }
        ComboBox SeedPickers(TextBox crop,TextBox variety,string initial,Action<Vegetable> update){
            var cat=VegetableCatalog.Reference;
            var cell=(StackPanel)variety.Parent;
            var grid=(Panel)cell.Parent;
            var section=new StackPanel{Margin=new Thickness(2)};
            grid.Children.Insert(grid.Children.IndexOf(cell),section);
            var label=L("Subtype","Podtip","Untertyp");
            section.Children.Add(Text(label,13,true));
            var subtype=SeedChoice(section,label,new string[0],-1);
            subtype.Name="SeedSubtype";
            var saved=db.Seeds.Get(initial);
            if(saved!=null&&saved.IsSubtype)crop.Text=db.Seeds.Name(saved.Parent);
            Func<Vegetable> selected=()=>subtype.SelectedItem as Vegetable??ExactCrop("",crop.Text);
            Action fill=()=>{
                var root=ExactCrop("",crop.Text);
                var options=root==null?new List<Vegetable>():cat.Subtypes[root.Id].ToList();
                subtype.ItemsSource=options;
                section.Visibility=options.Count==0?Visibility.Collapsed:Visibility.Visible;
                variety.IsEnabled=options.Count==0&&!String.IsNullOrWhiteSpace(crop.Text);
            };
            fill();
            if(saved!=null&&saved.IsSubtype){subtype.SelectedItem=saved;variety.IsEnabled=true;}
            seedBoxes.Add(new SuggestBox(theme,win,crop,crop,"S",db,null,q=>
                cat.Search(db.Seeds.Custom,"",q).Select(SeedSuggestion).ToList()));
            var choices=new SuggestBox(theme,win,variety,crop,"V",db,null,q=>{
                var c=selected();
                return c==null?new List<Suggestion>():cat.Search(db.Seeds.Custom,c.Id,q).Select(SeedSuggestion).ToList();
            });
            seedBoxes.Add(choices);
            crop.TextChanged+=(s,e)=>{variety.Clear();choices.Close();fill();update(selected());};
            subtype.SelectionChanged+=(s,e)=>{
                variety.Clear();choices.Close();
                variety.IsEnabled=subtype.SelectedItem!=null;
                update(selected());
            };
            variety.TextChanged+=(s,e)=>update(selected());
            update(selected());
            return subtype;
        }
        void SeedDetails(Panel host,Vegetable crop,Vegetable v){
            host.Children.Clear();
            if(crop==null){
                host.Children.Add(Text(L("Select a crop or type your own crop and variety.","Izberi vrsto ali vpiši svojo vrsto in sorto.","Art auswählen oder eigene Art und Sorte eingeben."),13,true));
                return;
            }
            var cat=VegetableCatalog.Reference;
            var header=new WrapPanel();
            var banner=new DockPanel{LastChildFill=true,Margin=new Thickness(0,0,0,8)};
            var picture=VegetableArtwork.Photo(crop.Id);
            if(picture!=null){
                var art=new Border{Name="SeedCropPhoto",Width=240,Height=160,Margin=new Thickness(8,0,0,0),CornerRadius=new CornerRadius(8),
                    VerticalAlignment=VerticalAlignment.Top,Background=new ImageBrush(picture){Stretch=Stretch.UniformToFill},
                    ToolTip=L("Illustrative crop image (AI)","Ilustrativna slika zelenjadnice (AI)","Illustratives Gemüsebild (KI)")};
                Put(banner,art,Dock.Right);
            }
            banner.Children.Add(header);host.Children.Add(banner);
            header.Children.Add(Text(crop.FullName+"  "+crop.Botanical+(v==null?"":"  ·  "+v.Name),16));
            var sources=new StackPanel{Visibility=Visibility.Collapsed};host.Children.Add(sources);
            var ids=new List<string>();
            Action<string,string> line=(label,value)=>{
                if(String.IsNullOrEmpty(value))return;
                var row=new UniformGrid{Columns=2};row.Children.Add(Text(label,13,true));row.Children.Add(Text(value));
                host.Children.Add(new Border{Background=theme[host.Children.Count%2==0?"TopBar":"Paper"],Child=row});
            };
            foreach(var entry in new[]{crop,v}.Where(x=>x!=null)){
                if(!String.IsNullOrEmpty(entry.Source)&&cat.Sources.ContainsKey(entry.Source))ids.Add(entry.Source);
                line(L("Also known as","Sopomenke","Synonyme"),(entry.Aliases??"").Replace(";",", "));
                line(L("Registration (Slovenia)","Registrska št. (Slovenija)","Registernummer (Slowenien)"),entry.Registration);
                line(L("Date of addition","Datum vpisa","Eintragungsdatum"),entry.Listed);
                foreach(var f in cat.Facts[entry.Id]){
                    int k=Array.IndexOf(new[]{"growth","fruit","use","storage","harvest","sowing","group","maintenance","origin"},f[1]);
                    string label=L("Growth|Characteristics|Use|Storage|Harvest|Sowing|Group|Maintenance breeding|Origin",
                        "Rast|Lastnosti|Uporaba|Skladiščenje|Spravilo|Setev|Skupina|Vzdrževalna selekcija|Izvor","Wuchs|Merkmale|Verwendung|Lagerung|Ernte|Aussaat|Gruppe|Erhaltungszüchtung|Herkunft");
                    line(k<0?f[1]:label.Split('|')[k],L(f[2],f[3],f[4]));ids.Add(f[5]);
                }
            }
            if(ids.Count==0)return;
            var book=ButtonIn(header,L("Sources","Viri","Quellen"),()=>sources.Visibility=sources.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible);
            book.Content=new System.Windows.Shapes.Path{Width=20,Height=20,Stretch=Stretch.Uniform,Stroke=theme["Green"],StrokeThickness=1.6,
                Data=Geometry.Parse("M12,6 Q7,3 2,4.5 V19 Q7,17.5 12,20 Q17,17.5 22,19 V4.5 Q17,3 12,6 V20")};
            foreach(var id in ids.Distinct()){
                var source=cat.Sources[id];
                ButtonIn(sources,source[1],()=>SeedAction(()=>System.Diagnostics.Process.Start(source[2])),source[2]);
            }
        }
        void BeginSeedEditor(Guid? id,string title){
            selectedLot=id;ListSeeds();seedBoxes.Clear();seedSave=null;
            seedEditor.Children.Clear();seedActions.Children.Clear();
            var scroll=seedEditor.Parent as ScrollViewer;
            if(scroll!=null)scroll.ScrollToTop();
            var heading=Text(title+"   ·   "+season,26);heading.FontFamily=new FontFamily("Georgia");heading.FontWeight=FontWeights.Normal;
            seedEditor.Children.Add(heading);
        }
        void WatchSeed(DependencyObject node){
            var text=node as TextBox;if(text!=null)text.TextChanged+=(s,e)=>seedDirty=true;
            var combo=node as ComboBox;if(combo!=null)combo.SelectionChanged+=(s,e)=>seedDirty=true;
            var check=node as CheckBox;if(check!=null)check.Click+=(s,e)=>seedDirty=true;
            var panel=node as Panel;if(panel!=null)foreach(UIElement child in panel.Children)WatchSeed(child);
        }
        void EditSeed(SeedLot existing){
            var stock=db.Seeds;
            var lot=existing==null?new SeedLot{Season=season}:existing.Copy();
            BeginSeedEditor(lot.Id,existing==null?L("Add seed","Dodaj seme","Saatgut hinzufügen"):L("Edit seed","Uredi seme","Saatgut bearbeiten"));
            var mode=new WrapPanel();seedEditor.Children.Add(mode);
            var icon=new ContentControl{Width=60,Height=60,Margin=new Thickness(10,0,10,0)};
            var banner=new DockPanel();
            var title=seedEditor.Children[0];seedEditor.Children.RemoveAt(0);
            Put(banner,icon,Dock.Right);
            banner.Children.Add(title);
            seedEditor.Children.Insert(0,new Border{Background=theme["ReferenceHint"],CornerRadius=new CornerRadius(8),Child=banner,Padding=new Thickness(8,3,8,3)});
            var home=new CheckBox{Content=L("Home-saved seed","Domače seme","Eigenes Saatgut"),IsChecked=lot.Home,Foreground=theme["Text"],Margin=new Thickness(7)};
            mode.Children.Add(home);
            var grid=SeedGrid(seedEditor);
            var crop=InputSeed(grid,L("Crop *","Vrsta *","Art *"),stock.Name(lot.Crop),"SeedCrop");
            var quantity=InputSeed(grid,L("Quantity","Količina","Menge"),SeedNumber(lot.Quantity),"SeedAmount");
            var units=L("seeds|g|packets","semena|g|vrečke","Körner|g|Tüten").Split('|');
            var unit=PickSeed(grid,L("Unit","Enota","Einheit"),units,Array.IndexOf(SeedInventory.Units,lot.Unit));
            var variety=InputSeed(grid,Lang.T("Variety"),stock.Name(lot.Variety),"SeedVariety");
            var state=PickSeed(grid,L("Stock","Stanje","Bestand"),SeedInventory.States.Select(SeedState).ToArray(),Array.IndexOf(SeedInventory.States,lot.State));
            state.SelectionChanged+=(s,e)=>{if(state.SelectedIndex==2)quantity.Text="0";};
            var year=InputSeed(grid,L("Seed year","Letnik","Saatjahr"),lot.Year.ToString());
            var brand=InputSeed(grid,L("◇  Brand or producer","◇  Znamka ali proizvajalec","◇  Marke oder Hersteller"),lot.Brand,"SeedBrand");
            var supplier=InputSeed(grid,L("Supplier","Dobavitelj","Lieferant"),lot.Supplier);
            var packet=InputSeed(grid,L("Lot number","Številka serije","Chargennummer"),lot.Packet,"SeedPacket");
            string format=Lang.Code=="en"?" (M/D/YYYY)":Lang.Code=="sl"?" (d. m. llll)":" (T. M. JJJJ)";
            var acquired=InputSeed(grid,L("Bought / collected","Nakup / pobiranje","Kauf / Ernte"),SeedDate(lot.Acquired,false));
            acquired.Tag=format.Trim(' ','(',')');
            var expires=InputSeed(grid,L("Expires","Uporabno do","Haltbar bis"),SeedDate(lot.Expires,false));
            expires.Tag=acquired.Tag;
            var germination=InputSeed(grid,L("Germination (%)","Kalivost (%)","Keimfähigkeit (%)"),SeedNumber(lot.Germination));
            var types=new WrapPanel();seedEditor.Children.Add(types);
            string[] labels=L("Open-pollinated|F1|Organic|Treated|Pelleted","Prosto oprašeno|F1|Ekološko|Tretirano|Peletirano","Samenfest|F1|Bio|Behandelt|Pilliert").Split('|');
            for(int i=0;i<labels.Length;i++)types.Children.Add(new CheckBox{Content=labels[i],Margin=new Thickness(6),Foreground=theme["Text"],
                Tag=SeedInventory.Types[i],IsChecked=(lot.Types??"").Split(',').Contains(SeedInventory.Types[i])});
            var notes=InputSeed(seedEditor,L("Notes","Opombe","Notizen"),lot.Notes);
            notes.MaxLength=16000;notes.AcceptsReturn=true;notes.TextWrapping=TextWrapping.Wrap;notes.MaxHeight=120;
            var provenance=new StackPanel();seedEditor.Children.Add(provenance);
            provenance.Children.Add(Text(L("Original seed source","Izvor domačega semena","Ursprung des Saatguts"),17));
            var origin=lot.Origin??new SeedOrigin();
            var parents=stock.Lots.Where(p=>p.Id!=lot.Id&&p.Season<=season).OrderByDescending(p=>p.Season).ToList();
            var source=SeedGrid(provenance);
            var parent=PickSeed(source,L("Previous lot","Predhodna serija","Vorgängercharge"),new[]{"—"}.Concat(parents.Select(p=>
                p.Season+" · "+stock.Name(p.Crop)+" "+stock.Name(p.Variety)+" · "+(p.Packet??"")+" · "+p.Id.ToString("N").Substring(0,5))).ToArray(),
                1+parents.FindIndex(p=>p.Id==lot.Parent));
            var plant=InputSeed(source,L("Parent plant","Matična rastlina","Mutterpflanze"),lot.ParentPlant);
            var harvest=InputSeed(source,L("Harvest year","Leto pobiranja","Erntejahr"),lot.HarvestYear.ToString());
            var original=InputSeed(source,L("Original brand","Prvotna znamka","Ursprungsmarke"),origin.Brand);
            var cultivar=InputSeed(source,L("Original variety","Izvorna sorta","Ursprungssorte"),origin.Variety);
            var serial=InputSeed(source,L("Packet / lot","Vrečka / serija","Tüte / Charge"),origin.Packet);
            var provider=InputSeed(source,L("Source supplier","Prvotni dobavitelj","Erstlieferant"),origin.Supplier);
            var person=InputSeed(source,L("Person or place","Oseba ali kraj","Person oder Ort"),origin.Person);
            var originalYear=InputSeed(source,L("Source year","Izvorno leto","Ursprungsjahr"),origin.Year.ToString());
            ComboBox subtype=null;
            parent.SelectionChanged+=(s,e)=>{
                if(parent.SelectedIndex<=0)return;
                var previous=parents[parent.SelectedIndex-1];
                var snapshot=new SeedLot();stock.Link(snapshot,previous);
                SelectSeedCrop(crop,subtype,previous.Crop);variety.Text=stock.Name(previous.Variety);
                var o=snapshot.Origin;original.Text=o.Brand;cultivar.Text=o.Variety;serial.Text=o.Packet;
                provider.Text=o.Supplier;person.Text=o.Person;originalYear.Text=o.Year.ToString();
            };
            Action sync=()=>{brand.IsEnabled=home.IsChecked!=true;provenance.Visibility=brand.IsEnabled?Visibility.Collapsed:Visibility.Visible;};
            home.Click+=(s,e)=>sync();sync();
            var details=new StackPanel();seedEditor.Children.Add(details);
            Action<Vegetable> refresh=c=>{
                var v=c==null?null:ExactCrop(c.Id,variety.Text);
                icon.Content=c==null?null:SeedIcon(c.Id,56);
                SeedDetails(details,c,v);
            };
            subtype=SeedPickers(crop,variety,lot.Crop,refresh);
            seedBoxes.Add(new SuggestBox(theme,win,brand,crop,"B",db,null,q=>stock.Brands.Where(b=>VegetableCatalog.Matches(q,b))
                .Select(b=>new Suggestion(b){Category="",CultivarNames=new[]{"","",b,b,b}}).ToList()));
            var buttons=seedActions;
            if(existing!=null)ButtonIn(buttons,Lang.T("Delete"),()=>{
                if(Dialogs.Ask(win,Lang.T("Delete")+" · "+stock.Name(existing.Crop)+" "+existing.Packet+"?"))
                    SeedAction(()=>{var d=stock.Copy();d.Delete(existing.Id);db.SaveSeeds(d);ResetSeedFilters();OpenSeeds();});
            }).Foreground=theme["Danger"];
            ButtonIn(buttons,Lang.T("Cancel"),()=>{if(DiscardSeeds())OpenSeeds();});
            seedSave=()=>SeedAction(()=>{
                var d=stock.Copy();
                var x=lot.Copy();
                x.Crop=ResolveCrop(d,crop,subtype);
                if(x.Crop==null)throw new InvalidDataException(L("Select a crop.","Izberi vrsto.","Art auswählen."));
                x.Variety=d.Resolve(x.Crop,variety.Text);
                x.Home=home.IsChecked==true;x.Brand=x.Home?null:d.RememberBrand(brand.Text);
                x.Year=ReadYear(year.Text);x.Quantity=ReadNumber(quantity.Text);x.Unit=SeedInventory.Units[unit.SelectedIndex];
                x.State=SeedInventory.States[state.SelectedIndex];x.Supplier=supplier.Text.Trim();x.Packet=packet.Text.Trim();
                x.Acquired=SeedDate(acquired.Text,true);x.Expires=SeedDate(expires.Text,true);
                x.Germination=ReadNumber(germination.Text);x.Notes=notes.Text;
                x.Types=String.Join(",",types.Children.OfType<CheckBox>().Where(c=>c.IsChecked==true).Select(c=>(string)c.Tag));
                x.Parent=x.Home&&parent.SelectedIndex>0?(Guid?)parents[parent.SelectedIndex-1].Id:null;
                x.ParentPlant=x.Home?plant.Text:null;x.HarvestYear=x.Home?ReadYear(harvest.Text):null;
                x.Origin=x.Home?new SeedOrigin{Brand=original.Text,Variety=cultivar.Text,Packet=serial.Text,
                    Supplier=provider.Text,Person=person.Text,Year=ReadYear(originalYear.Text)}:null;
                if(existing==null)d.Lots.Add(x);else d.Lots[d.Lots.FindIndex(l=>l.Id==x.Id)]=x;
                db.SaveSeeds(d);ResetSeedFilters();OpenSeeds(x.Id);
            });
            ButtonIn(buttons,L("Save seed","Shrani seme","Saatgut speichern"),seedSave,null,true);
            WatchSeed(seedEditor);seedDirty=false;
        }
        internal static string BedCrop(GardenBed b){
            if(String.IsNullOrEmpty(b.CropId))return Crop(Array.IndexOf(GardenPlan.Kinds,b.Kind));
            Vegetable c,v;
            var entries=VegetableCatalog.Reference.Entries;
            var name=entries.TryGetValue(b.CropId,out c)?c.FullName:b.CropLabel;
            string variety=b.VarietyId!=null&&entries.TryGetValue(b.VarietyId,out v)?v.Name:b.VarietyLabel;
            return name+(String.IsNullOrEmpty(variety)?"":" · "+variety);
        }
        void ChooseBedCrop(GardenBed b){
            var body=new StackPanel();
            var crop=InputSeed(body,L("Crop","Vrsta","Art"),db.Seeds.Name(b.CropId??b.Kind));
            var variety=InputSeed(body,Lang.T("Variety"),db.Seeds.Name(b.VarietyId));
            var details=new StackPanel();body.Children.Add(details);
            var subtype=SeedPickers(crop,variety,b.CropId??b.Kind,c=>
                SeedDetails(details,c,c==null?null:ExactCrop(c.Id,variety.Text)));
            try{
                Form(L("Crop and variety","Vrsta in sorta","Art und Sorte"),body,()=>{
                    var draft=db.Seeds.Copy();
                    var id=ResolveCrop(draft,crop,subtype);
                    if(id==null)return false;
                    b.CropId=id;b.VarietyId=draft.Resolve(id,variety.Text);
                    b.CropLabel=draft.Name(id);b.VarietyLabel=draft.Name(b.VarietyId);
                    // Kind selects an existing drawing. CropId identifies the actual vegetable.
                    b.Kind=GardenPlan.Kinds.Take(6).Contains(id)?id:"lettuce";
                    if(draft.Custom.Count!=db.Seeds.Custom.Count){
                        try{db.SaveSeeds(draft);}
                        catch(Exception ex){Dialogs.Message(win,ex.Message,true);return false;}
                    }
                    return SaveBed(b);
                });
            }finally{seedBoxes.Clear();}
        }
        void Shopping(){
            BeginSeedEditor(null,L("Shopping list","Nakupni seznam","Einkaufsliste"));
            var draft=db.Seeds.Copy();
            var items=new StackPanel();seedEditor.Children.Add(items);
            var readers=new Dictionary<SeedPurchase,Action>();
            Action render=()=>{
                items.Children.Clear();readers.Clear();
                foreach(var item in draft.Shopping.Where(x=>x.Season==season).ToList()){
                    var row=new StackPanel();
                    var line=new WrapPanel();
                    row.Children.Add(line);
                    var bought=new CheckBox{Content=draft.Name(item.Crop)+" · "+draft.Name(item.Variety),
                        IsChecked=item.Bought,Foreground=theme["Text"],Margin=new Thickness(6),VerticalAlignment=VerticalAlignment.Center};
                    line.Children.Add(bought);
                    ButtonIn(line,Lang.T("Delete"),()=>{draft.Shopping.Remove(item);readers.Remove(item);items.Children.Remove(row);seedDirty=true;});
                    var grid=SeedGrid(row);
                    var amount=InputSeed(grid,L("Quantity","Količina","Menge"),SeedNumber(item.Quantity),"Amount");
                    var units=PickSeed(grid,L("Unit","Enota","Einheit"),SeedInventory.Units.Select(SeedUnit).ToArray(),Array.IndexOf(SeedInventory.Units,item.Unit));
                    var notes=InputSeed(grid,L("Notes","Opombe","Notizen"),item.Notes,"Notes");
                    readers.Add(item,()=>{
                        item.Bought=bought.IsChecked==true;
                        item.Quantity=ReadNumber(amount.Text);
                        item.Unit=SeedInventory.Units[units.SelectedIndex];
                        item.Notes=notes.Text;
                    });
                    items.Children.Add(row);
                    WatchSeed(row);
                }
            };
            Action collect=()=>{
                foreach(var read in readers.Values)read();
            };
            render();
            var entry=SeedGrid(seedEditor);
            var crop=InputSeed(entry,L("Crop","Vrsta","Art"),"");
            var variety=InputSeed(entry,Lang.T("Variety"),"");
            WatchSeed(entry);
            var subtype=SeedPickers(crop,variety,null,c=>{});
            var controlsBar=new WrapPanel();seedEditor.Children.Add(controlsBar);
            ButtonIn(controlsBar,L("+ Add","+ Dodaj","+ Hinzufügen"),()=>SeedAction(()=>{
                collect();string id=ResolveCrop(draft,crop,subtype);if(id==null)return;
                draft.Shopping.Add(new SeedPurchase{Crop=id,Variety=draft.Resolve(id,variety.Text),Season=season});
                crop.Clear();render();seedDirty=true;
            }));
            ButtonIn(controlsBar,L("Add missing seeds","Dodaj manjkajoča semena","Fehlendes Saatgut ergänzen"),()=>SeedAction(()=>{
                collect();
                foreach(var l in draft.Filter(season).Where(x=>x.State=="missing"))
                    draft.Need(season,l.Crop,l.Variety,l.Unit,null);
                if(!demo)foreach(var b in plan.Beds.Where(x=>!x.Planted&&Array.IndexOf(GardenPlan.Kinds,x.Kind)<6))
                    draft.Need(season,b.CropId??b.Kind,b.VarietyId,"seed",null);
                render();seedDirty=true;
            }));
            ButtonIn(seedActions,Lang.T("Cancel"),()=>{if(DiscardSeeds())OpenSeeds();});
            seedSave=()=>SeedAction(()=>{collect();db.SaveSeeds(draft);OpenSeeds();Shopping();});
            ButtonIn(seedActions,L("Save list","Shrani seznam","Liste speichern"),seedSave,null,true);
            seedEditor.Children.Add(Text(L("Unknown quantities stay blank. Plant counts are not seed counts.",
                "Neznane količine ostanejo prazne. Število rastlin ne določa števila semen.",
                "Unbekannte Mengen bleiben leer. Pflanzenzahl und Saatgutmenge sind unabhängig."),13,true));
            seedDirty=false;
        }
    }
}
