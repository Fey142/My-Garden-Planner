using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Data;

namespace Orchard
{
    // Keep the normal editable field. Browsing suggestions never replaces typed text
    // until the user accepts a row with a click, Enter or Tab.
    sealed class SuggestBox
    {
        internal const string ChanceSeedling="Chance seedling";
        static readonly Suggestion seedling=new Suggestion(ChanceSeedling){Category="No named variety"};
        static readonly Suggestion allSpecies=new Suggestion("All fruit species"){Category="All plants"};
        readonly TextBox field,species;
        readonly Button arrow,clear;
        readonly TextBlock sexBadge,parthenoBadge;
        internal TextBlock SexBadge {get{return sexBadge;}}
        internal TextBlock ParthenoBadge {get{return parthenoBadge;}}
        void UpdateFieldControls()
        {
            if(clear==null) return;
            bool filled=field.Text.Length>0;
            clear.Visibility=filled?Visibility.Visible:Visibility.Collapsed;
            double right=filled?62:35;
            if(sexBadge==null) {
                field.Padding=new Thickness(11,8,right,8);
                return;
            }
            string sex=catalog.SexFor(species.Text,field.Text);
            bool parthenocarpic=catalog.ParthenocarpyFor(species.Text,field.Text);
            sexBadge.Text=CultivarSex.Glyph(sex,false);
            sexBadge.Visibility=sex==""?Visibility.Collapsed:Visibility.Visible;
            sexBadge.Width=sex.EndsWith("?")?29:20;
            sexBadge.SetResourceReference(TextBlock.ForegroundProperty,CultivarSex.Resource(sex));
            sexBadge.ToolTip=sex==""?null:CultivarSex.Label(sex);
            parthenoBadge.Visibility=parthenocarpic?Visibility.Visible:Visibility.Collapsed;
            parthenoBadge.ToolTip=parthenocarpic?CultivarSex.ParthenocarpyLabel(true):null;
            System.Windows.Automation.AutomationProperties.SetName(sexBadge,CultivarSex.Label(sex));
            System.Windows.Automation.AutomationProperties.SetName(parthenoBadge,CultivarSex.ParthenocarpyLabel(parthenocarpic));
            System.Windows.Automation.AutomationProperties.SetHelpText(field,CultivarSex.ReproductiveLabel(sex,parthenocarpic));
            field.Padding=new Thickness(11,8,right+(sex==""?0:sexBadge.Width+4)+(parthenocarpic?19:0),8);
        }
        internal void Translate()
        {
            arrow.ToolTip=Lang.T("Browse suggestions (Alt+Down)");
            System.Windows.Automation.AutomationProperties.SetName(arrow,Lang.T(kind=="S"?"Browse species":kind=="V"?"Browse varieties":"Browse rootstocks"));
            if(clear!=null) {
                string label=Lang.T(kind=="S"?"Clear fruit species":kind=="V"?"Clear variety":"Clear rootstock");
                clear.ToolTip=label;
                System.Windows.Automation.AutomationProperties.SetName(clear,label);
            }
            if(provider!=null){
                System.Windows.Automation.AutomationProperties.SetName(arrow,Lang.T("Browse suggestions (Alt+Down)"));
                if(clear!=null)System.Windows.Automation.AutomationProperties.SetName(clear,Lang.T("Clear"));
            }
            UpdateFieldControls();
        }
        readonly string kind;
        readonly Func<string,List<Suggestion>> provider;
        readonly Catalog catalog;
        readonly Store store;
        readonly Popup popup=new Popup{Placement=PlacementMode.Bottom,AllowsTransparency=true,StaysOpen=true,VerticalOffset=3};
        readonly OriginMenuMotion motion;
        Suggestion markedSpecies;
        readonly ListBox menu=new ListBox{MaxHeight=237,BorderThickness=new Thickness(0),Focusable=false,HorizontalContentAlignment=HorizontalAlignment.Stretch};
        readonly TextBlock hint=new TextBlock{FontSize=12,Margin=new Thickness(9,7,9,7),TextWrapping=TextWrapping.Wrap};
        bool ignore;
        string query;
        readonly Func<string,bool> confirm;
        internal Func<string> GrapeFilter, ShapeFilter;
        internal Action<bool> ShapeSelected;
        public bool Visible {get{return motion.IsOpen;}}
        // WPF popups live in a separate window and do not follow a moved input.
        internal void Reposition()
        {
            if(!Visible)return;
            double offset=popup.VerticalOffset;
            popup.VerticalOffset=offset+1;
            popup.VerticalOffset=offset;
        }
        public void Close() {motion.Close();}
        public SuggestBox(Palette theme,Window win,TextBox input,TextBox fruit,string type,Store data,Func<string,bool> ask,
            Func<string,List<Suggestion>> choices=null)
        {
            provider=choices;
            field=input; species=fruit; kind=type; store=data; catalog=data.Catalog; confirm=ask;
            var parent=(Panel)input.Parent;
            int index=parent.Children.IndexOf(input);
            parent.Children.RemoveAt(index);
            var container=new Grid();
            parent.Children.Insert(index,container);
            input.Padding=new Thickness(11,8,input.Name=="SpeciesFilter"?62:35,8);
            container.Children.Add(input);
            arrow=new Button{Focusable=false,HorizontalAlignment=HorizontalAlignment.Right,Width=31,MinHeight=22,
                Margin=new Thickness(0,4,4,4),BorderThickness=new Thickness(0),Padding=new Thickness(0),Background=Brushes.Transparent,
                Content=new TextBlock{FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),Text="\uE70D",FontSize=13},
                ToolTip="Browse suggestions (Alt+Down)"};
            if(input.Name!="SpeciesFilter") {
                clear=new Button{Style=(Style)win.Resources["ClearFieldButton"],Focusable=false};
                clear.Click+=(s,e)=>{ field.Focus(); field.Clear(); };
                container.Children.Add(clear);
                input.TextChanged+=(s,e)=>UpdateFieldControls();
            }
            if(kind=="V" && provider==null) {
                sexBadge=new TextBlock{FontFamily=new FontFamily("Segoe UI Symbol"),
                    FontSize=17,FontWeight=FontWeights.SemiBold,HorizontalAlignment=HorizontalAlignment.Right,
                    VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center,
                    Width=20,Visibility=Visibility.Collapsed};
                parthenoBadge=new TextBlock{Text="P",FontFamily=new FontFamily("Segoe UI"),FontSize=12,
                    FontWeight=FontWeights.SemiBold,Foreground=theme["Muted"],VerticalAlignment=VerticalAlignment.Center,
                    TextAlignment=TextAlignment.Center,Width=15,Margin=new Thickness(4,0,0,0),Visibility=Visibility.Collapsed};
                var badges=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,
                    VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,63,0)};
                badges.Children.Add(sexBadge); badges.Children.Add(parthenoBadge);
                container.Children.Add(badges);
                species.TextChanged+=(s,e)=>UpdateFieldControls();
            }
            Translate();
            container.Children.Add(arrow);
            var body=new DockPanel();
            DockPanel.SetDock(hint,Dock.Bottom); body.Children.Add(hint); body.Children.Add(menu);
            var frame=new Border{Child=body,Background=theme["Paper"],BorderBrush=theme["PopupEdge"],BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(4)};
            frame.Resources.MergedDictionaries.Add(theme.Resources);
            menu.Background=Brushes.Transparent;
            hint.Foreground=theme["ChoiceHint"];
            popup.PlacementTarget=input;
            motion=new OriginMenuMotion(popup,frame,180);
            if(kind=="S") menu.Resources["SpeciesCheck"]=win.Resources["SpeciesCheck"];
            bool speciesPicker=kind=="S";
            if(speciesPicker || kind=="V")InstallSearchLabels(menu,()=>query);
            menu.ItemTemplate=(DataTemplate)win.Resources[speciesPicker?"SpeciesChoice":kind=="V"?"VarietyChoice":"Choice"];
            if(kind=="V")menu.MaxHeight=320;
            if(kind=="S") {
                menu.GroupStyle.Add(new GroupStyle{HeaderTemplate=(DataTemplate)win.Resources["FruitHeading"]});
                menu.MaxHeight=320;
            }
            menu.ItemContainerStyle=(Style)win.Resources[speciesPicker?"SpeciesChoiceItem":kind=="V"?"VarietyChoiceItem":"ChoiceItem"];
            ScrollViewer.SetHorizontalScrollBarVisibility(menu,ScrollBarVisibility.Disabled);
            ScrollViewer.SetVerticalScrollBarVisibility(menu,ScrollBarVisibility.Auto);
            VirtualizingStackPanel.SetIsVirtualizing(menu,true);
            VirtualizingStackPanel.SetVirtualizationMode(menu,VirtualizationMode.Recycling);
            menu.PreviewMouseLeftButtonDown+=(s,e)=>{
                var item=ItemsControl.ContainerFromElement(menu,e.OriginalSource as DependencyObject) as ListBoxItem;
                if(item==null) return;
                // Let the trash button receive its click without accepting the row.
                for(var node=e.OriginalSource as Visual;node!=null && node!=item;node=VisualTreeHelper.GetParent(node) as Visual)
                    if(node is Button) return;
                e.Handled=true;
                Accept((Suggestion)item.DataContext);
            };
            menu.AddHandler(Button.ClickEvent,new RoutedEventHandler((s,e)=>{
                var button=e.OriginalSource as Button;
                if(button==null) return;
                e.Handled=true;
                Remove(button.DataContext as Suggestion);
            }));
            arrow.Click+=(s,e)=>ToggleBrowse();
            input.TextChanged+=(s,e)=>{
                if(ignore) return;
                if(input.IsKeyboardFocusWithin && input.IsVisible && input.IsEnabled) Open(true);
            };
            input.IsKeyboardFocusWithinChanged+=(s,e)=>{ if(!input.IsKeyboardFocusWithin) Close(); };
            input.IsVisibleChanged+=(s,e)=>{ if(!input.IsVisible) motion.Close(true); };
            input.PreviewKeyDown+=(s,e)=>{
                var key=e.Key==Key.System?e.SystemKey:e.Key;
                if(Visible && key==Key.Delete && Keyboard.Modifiers==ModifierKeys.Shift && menu.SelectedItem!=null) {
                    e.Handled=true;
                    Remove(menu.SelectedItem as Suggestion);
                } else if(key==Key.Down || key==Key.Up) {
                    e.Handled=true;
                    if(!Visible || Keyboard.Modifiers==ModifierKeys.Alt) Open();
                    if(menu.Items.Count==0) return;
                    int i=menu.SelectedIndex;
                    menu.SelectedIndex=key==Key.Down?Math.Min(i+1,menu.Items.Count-1):(i<=0?menu.Items.Count-1:i-1);
                    menu.ScrollIntoView(menu.SelectedItem);
                } else if(Visible && (key==Key.Enter || key==Key.Tab)) {
                    var item=menu.SelectedItem as Suggestion;
                    if(item==null && key==Key.Enter && menu.Items.Count>0) item=(Suggestion)menu.Items[0];
                    if(item!=null) Accept(item); else Close();
                    e.Handled=key==Key.Enter;
                }
            };
            if(provider!=null){
                // Dynamic garden fields should not be retained by events on the main window.
                input.Unloaded+=(s,e)=>motion.Close(true);
                input.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape&&Visible){Close();e.Handled=true;}};
                return;
            }
            win.PreviewMouseDown+=(s,e)=>{ if(Visible && !container.IsMouseOver) Close(); };
            win.Deactivated+=(s,e)=>motion.Close(true);
            win.LocationChanged+=(s,e)=>motion.Close(true);
            win.SizeChanged+=(s,e)=>motion.Close(true);
            win.Closed+=(s,e)=>motion.Close(true);
        }
        void Remove(Suggestion choice)
        {
            if(choice==null || !choice.CanRemove || field.Name=="SpeciesFilter") return;
            Close();
            if(confirm(String.Format(Lang.T("Remove “{0}” from suggestions? Saved plants will not change."),choice.Name))) {
                try { store.RemoveSuggestion(choice); }
                catch(Exception ex) {
                    Dialogs.Message(Window.GetWindow(field),Lang.T("Could not remove the suggestion.")+"\n\n"+ex.Message,true);
                }
            }
            if(field.IsVisible && field.IsEnabled) {
                field.Focus();
                Open();
            }
        }
        internal void Accept(Suggestion choice)
        {
            ignore=true;
            try {
                bool flat=provider==null && kind=="S" && Catalog.FlatQuery(choice.Name,field.Text);
                Close();
                field.Text=choice==allSpecies?"":flat && field.Name=="SpeciesFilter"?
                    Catalog.FlatLabel(choice.Name):choice.DisplayName;
                if(ShapeSelected!=null)ShapeSelected(flat);
                field.Focus();
                field.CaretIndex=field.Text.Length;
            }
            finally { ignore=false; }
        }
#if TEST
        internal ListBox TestMenu { get {return menu;} }
        internal Button TestClear { get {return clear;} }
#endif
        internal int VisibleResultCount { get { return menu.Items.Count; } }
        internal string ActiveQuery { get { return query; } }
        internal void ToggleBrowse()
        {
            if(Visible) { Close(); return; }
            field.Focus();
            Open();
        }
        internal List<Suggestion> Suggestions(string text)
        {
            if(provider!=null)return provider(text);
            if(field.Name=="SpeciesFilter") {
                var options=catalog.OrchardSpecies(text);
                if(String.IsNullOrWhiteSpace(text)) options.Insert(0,allSpecies);
                return options;
            }
            if(kind=="R" && !catalog.ShowsRootstock(species.Text)) return new List<Suggestion>();
            if(kind=="V" && ShapeFilter!=null && catalog.ShapeSpecies(species.Text)!="") {
                string form=ShapeFilter();
                if(form!="C" && Catalog.FlatQuery(catalog.ShapeSpecies(species.Text),text) &&
                    (Catalog.FlatTerm(text) || new[]{"flat","flach","ploscat","ploscata","ploscate","platt"}.Contains(Catalog.Fold(text)))) {
                    form="F";
                    text="";
                }
                if(form!="A")return catalog.Search(species.Text,kind,text,store.UserOptions)
                    .Where(x=>x.Shape==form).ToList();
            }
            var results=catalog.Search(species.Text,kind,text,store.UserOptions);
            if(kind=="V") {
                string filter=GrapeFilter==null?"":GrapeFilter();
                if(catalog.IsGrapevine(species.Text) && filter!="") {
                    results.RemoveAll(o=>!o.MatchesGrapeUse(filter));
                    return results;
                }
                int rank=seedling.Rank(Catalog.Fold(text));
                if(rank==0) results.Insert(0,seedling);
                else if(rank<99) results.Add(seedling);
            }
            return results;
        }
        internal static void InstallSearchLabels(ListBox list,Func<string> query)
        {
            var style=new Style(typeof(TextBlock));
            style.Setters.Add(new EventSetter(FrameworkElement.LoadedEvent,
                new RoutedEventHandler((s,e)=>HighlightSpecies((TextBlock)s,query()))));
            style.Setters.Add(new EventSetter(Binding.TargetUpdatedEvent,
                new EventHandler<DataTransferEventArgs>((s,e)=>{
                    if(e.Property==FrameworkElement.TagProperty)HighlightSpecies((TextBlock)s,query());
                })));
            list.Resources["SearchLabel"]=style;
        }
        // Keep the original character offsets when folding accents, spaces and German sharp S.
        internal static void HighlightSpecies(TextBlock label,string query)
        {
            var species=label.Tag as Suggestion;
            string text=species==null?(label.Tag as string??""):species.MatchingSpeciesAlias(query);
            // A binding may first update before the template has its data. Always restore
            // nonempty lines on the next update, including on recycled list items.
            label.Visibility=text.Length==0?Visibility.Collapsed:Visibility.Visible;
            label.Text=text;
            string term=Catalog.Fold(query??"");
            if(term.Length==0 || text.Length==0)return;
            string folded=Catalog.Fold(text);
            var terms=folded.Contains(term)?new[]{term}:query.Split(' ').Select(Catalog.Fold)
                .Where(t=>t.Length>0 && folded.Contains(t)).Distinct().ToArray();
            if(terms.Length==0)return;
            var offsets=new List<int>();
            var elements=System.Globalization.StringInfo.GetTextElementEnumerator(text);
            while(elements.MoveNext()) {
                int length=Catalog.Fold(elements.GetTextElement()).Length;
                for(int i=0;i<length;i++)offsets.Add(elements.ElementIndex);
            }
            var matched=new bool[folded.Length];
            foreach(string part in terms)
                for(int pos=folded.IndexOf(part,StringComparison.Ordinal);pos>=0;
                    pos=folded.IndexOf(part,pos+part.Length,StringComparison.Ordinal))
                    for(int i=pos;i<pos+part.Length;i++)matched[i]=true;
            label.Inlines.Clear();
            int cursor=0;
            for(int pos=0;pos<matched.Length;pos++) {
                if(!matched[pos])continue;
                int start=offsets[pos];
                while(pos+1<matched.Length && matched[pos+1])pos++;
                int end=offsets[pos];
                if(start<cursor)continue;
                end+=System.Globalization.StringInfo.GetNextTextElement(text,end).Length;
                if(start>cursor)label.Inlines.Add(text.Substring(cursor,start-cursor));
                label.Inlines.Add(new System.Windows.Documents.Run(text.Substring(start,end-start)){
                    FontWeight=FontWeights.Bold,TextDecorations=TextDecorations.Underline});
                cursor=end;
            }
            if(cursor<text.Length)label.Inlines.Add(text.Substring(cursor));
        }

        // The applied filter is independent of the keyboard highlight. Bind
        // the tick to the actual row so it survives container recycling.
        void MarkSpecies(Suggestion current)
        {
            if(markedSpecies==current) return;
            markedSpecies=current;
            var style=new Style(typeof(System.Windows.Shapes.Path));
            style.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Collapsed));
            if(current!=null) {
                var match=new DataTrigger{Binding=new Binding(),Value=current};
                match.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Visible));
                style.Triggers.Add(match);
            }
            menu.Resources["SpeciesCheck"]=style;
        }

        void Open(bool typing=false)
        {
            // Typed, selected and previously saved values are the same visible filter.
            string text=(provider!=null&&!typing)||String.IsNullOrWhiteSpace(field.Text)?"":field.Text;
            query=text;
            var results=Suggestions(text);
            if(field.Name=="SpeciesFilter") {
                var current=text==""?allSpecies:catalog.Known(text)?
                    results.FirstOrDefault(row=>catalog.Filter(row.Name,text)):
                    results.FirstOrDefault(row=>Catalog.Fold(row.Name)==Catalog.Fold(text));
                MarkSpecies(current);
            }
            if(kind=="S" && field.Name!="SpeciesFilter" && String.IsNullOrWhiteSpace(text)) {
                var grouped=new ListCollectionView(results);
                grouped.GroupDescriptions.Add(new PropertyGroupDescription("DisplayCategory"));
                menu.ItemsSource=grouped;
            } else menu.ItemsSource=results;
            menu.SelectedIndex=-1;
            menu.Visibility=results.Count>0?Visibility.Visible:Visibility.Collapsed;
            hint.Text=results.Count==0 ? (field.Name=="SpeciesFilter"?Lang.T("No matching species."):provider==null && kind!="S" && !catalog.Known(species.Text)?Lang.T("Select a listed species for suggestions, or type your own value."):Lang.T("No matches. You can keep your own text."))
                :Lang.Count(results.Count,"result","results","zadetek","zadetka","zadetki","zadetkov")+Lang.T("   ·   ↑ ↓  Browse    Enter  Select    Esc  Close");
            popup.Width=Math.Max(325,field.ActualWidth);
            motion.Show(typing?(FrameworkElement)field:arrow,typing?150:300,typing);
            if(results.Count>0) {
                if(kind=="S" && String.IsNullOrWhiteSpace(text)) menu.UpdateLayout();
                menu.ScrollIntoView(results[0]);
            }
        }
    }

    sealed partial class App
    {
        Catalog catalog { get { return db.Catalog; } }
        readonly List<SuggestBox> boxes=new List<SuggestBox>();
        bool CloseSuggestions()
        {
            bool open=false;
            foreach(var box in boxes) {open|=box.Visible;box.Close();}
            return open;
        }
        void SetupCatalog()
        {
            var fruit=Input("SpeciesInput");
            boxes.Add(new SuggestBox(theme,win,Input("SpeciesFilter"),fruit,"S",db,Ask));
            boxes.Add(new SuggestBox(theme,win,fruit,fruit,"S",db,Ask));
            boxes.Add(new SuggestBox(theme,win,Input("VarietyInput"),fruit,"V",db,Ask));
            boxes[2].GrapeFilter=()=>grapeFilter;
            boxes[2].ShapeFilter=()=>ShapeFilter;
            boxes[1].ShapeSelected=flat=>ShapeFilter=flat?"F":"A";
            UI<ComboBox>("FruitShapeFilter").SelectionChanged+=(s,e)=>boxes[2].Close();
            var grapeUsage=UI<ComboBox>("GrapeUsageFilter");
            grapeUsage.SelectionChanged+=(s,e)=>{
                var selected=e.AddedItems.Count>0?e.AddedItems[0] as ComboBoxItem:null;
                string code=selected==null?null:selected.Tag as string;
                if(code!=null) SetGrapeFilter(code=="A"?"":code);
            };
            boxes.Add(new SuggestBox(theme,win,Input("RootInput"),fruit,"R",db,Ask));
            var editScroll=UI<ScrollViewer>("EditScroll");
            editScroll.ScrollChanged+=(s,e)=>{
                // Nested TextBox content scrolling during typing is not editor scrolling.
                if(ReferenceEquals(e.OriginalSource,editScroll) && e.VerticalChange!=0) CloseSuggestions();
            };
            var books=UI<System.Windows.Controls.Primitives.UniformGrid>("BookGrid");
            books.SizeChanged+=(s,e)=>{
                int columns=Math.Max(1,Math.Min(3,(int)(books.ActualWidth/231)));
                if(books.Columns!=columns) books.Columns=columns;
            };
            Click("References",()=>References(true));
            Click("CloseLibrary",()=>References(false));
            Click("Open202202",()=>OpenPDF(202202));
            Click("Open2022",()=>OpenPDF(2022));
            Click("Open2026",()=>OpenPDF(2026));
            Click("Open1923",()=>OpenPDF(1923));
            foreach(int edition in Library.Earlier) {
                int year=edition;
                Click("Open"+year,()=>OpenPDF(year));
            }
            if(catalog.UsingFallback) win.Loaded+=(s,e)=>Message(Lang.T("The local catalog could not be read. The built-in catalog is in use."),true);
        }
        void References(bool show)
        {
            CloseSuggestions();
            Show("LibraryPanel",show);
            UI<Grid>("Workspace").IsEnabled=!show;
            if(show) { UI<Grid>("LibraryPanel").Focus(); LoadCovers(); }
            else Btn("References").Focus();
        }
    }
}
