using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Orchard
{
    sealed partial class App
    {
        GardenWorkspace garden;
        bool OnGarden {get{return UI<Grid>("GardenPage").Visibility==Visibility.Visible;}}
        void OpenGarden(){
            if(editing || picking || OnGarden)return;
            SelectMap(false);
            Show("TreePage",false);
            Btn("TreesTab").Tag=null;
            Btn("GardenTab").Tag="active";
            Show("GardenPage",true);
            if(garden==null) garden=new GardenWorkspace(win,UI<Grid>("GardenPage"),db,theme);
        }
    }

    internal sealed partial class GardenWorkspace
    {
        internal static string L(string en,string sl,string de){return Lang.Code=="sl"?sl:Lang.Code=="de"?de:en;}
        static string Crop(int i){
            return L("Tomato|Lettuce|Carrot|Onion|Cabbage|Pepper|Empty bed|Path|Greenhouse",
                "Paradižnik|Solata|Korenje|Čebula|Zelje|Paprika|Prazna greda|Pot|Rastlinjak",
                "Tomate|Salat|Karotte|Zwiebel|Kohl|Paprika|Leeres Beet|Weg|Gewächshaus").Split('|')[i];
        }
        static string BedTitle(GardenPlan p,GardenBed b){
            if(b.Name!="")return b.Name;
            if(b.Kind=="path"||b.Kind=="house")return Crop(Array.IndexOf(GardenPlan.Kinds,b.Kind));
            return L("Bed ","Greda ","Beet ")+(1+p.Beds.TakeWhile(x=>x!=b).Count(x=>x.Kind!="path"&&x.Kind!="house"));
        }
        internal static string Caption(GardenPlan p,GardenBed b){
            if(b.Name!=""||b.Kind=="house"||b.Kind=="empty")return BedTitle(p,b);
            return BedTitle(p,b).Split(' ').Last()+" · "+BedCrop(b);
        }
        readonly Window win;
        readonly Store db;
        readonly Grid root;
        readonly Palette theme;
        readonly DockPanel dock=new DockPanel();
        readonly StackPanel left=new StackPanel(),right=new StackPanel();
        readonly WrapPanel top=new WrapPanel(),tools=new WrapPanel(),bottom=new WrapPanel();
        readonly GardenCanvas view;
        readonly List<GardenPlan> undo=new List<GardenPlan>(),redo=new List<GardenPlan>();
        GardenPlan plan {get{return view.Plan;}}
        GardenBed bed {get{return view.Active;}}
        bool demo,foldLeft,foldRight,move;
        int add=-1,dragKind=-1,filter;
        string search="";
        TextBox find;
        Point? start;
        Vector oldPan;

        internal static string M(int cm){return (cm/100.0).ToString("0.##",Lang.Code=="en"?CultureInfo.InvariantCulture:CultureInfo.GetCultureInfo("sl-SI"));}
        static string SizeText(int x,int y){return M(x)+" × "+M(y)+" m";}
        static void SetName(FrameworkElement el,string name){AutomationProperties.SetName(el,name);el.ToolTip=name;}
        TextBlock Text(string text,double size=14,bool muted=false){
            return new TextBlock{Text=text,FontSize=size,Foreground=theme[muted?"Muted":"Text"],TextWrapping=TextWrapping.Wrap,
                VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5,5,5,5),FontWeight=size>=17?FontWeights.SemiBold:FontWeights.Normal};
        }
        Button ButtonIn(Panel panel,string title,Action click,string tip=null,bool primary=false,bool active=false){
            var b=new Button{Content=title,MinHeight=32,Padding=new Thickness(8,4,8,4),Margin=new Thickness(2),FontSize=13};
            if(primary)b.Style=(Style)win.Resources["Primary"];
            if(active){b.Background=theme["ActiveRow"];b.BorderBrush=theme["Green"];}
            SetName(b,tip??title);b.Click+=(s,e)=>click();panel.Children.Add(b);return b;
        }
        Border Card(UIElement child,double pad){
            return new Border{Child=child,Style=(Style)win.Resources["Card"],Padding=new Thickness(pad)};
        }
        static void Put(DockPanel p,UIElement item,Dock side){
            DockPanel.SetDock(item,side);p.Children.Add(item);
        }
        readonly Border leftCard,rightCard;
        internal GardenWorkspace(Window window,Grid host,Store store,Palette palette){
            win=window;root=host;db=store;theme=palette;
            view=new GardenCanvas{Theme=theme,ClipToBounds=true,Focusable=true};
            root.Children.Add(dock);
            leftCard=Card(new ScrollViewer{Content=left,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},6);
            rightCard=Card(new ScrollViewer{Content=right,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},6);
            leftCard.Margin=new Thickness(0,0,12,0);rightCard.Margin=new Thickness(12,0,0,0);
            Put(dock,leftCard,Dock.Left);Put(dock,rightCard,Dock.Right);
            var centre=new DockPanel();
            top.Margin=new Thickness(6,5,6,0);tools.Margin=new Thickness(6,2,6,6);bottom.Margin=new Thickness(6,5,6,5);
            Put(centre,top,Dock.Top);Put(centre,tools,Dock.Top);Put(centre,bottom,Dock.Bottom);
            centre.Children.Add(view);dock.Children.Add(Card(centre,2));
            dock.SizeChanged+=(s,e)=>{FitSides();SizePalette();};
            view.MouseWheel+=(s,e)=>{Zoom(e.Delta>0?1.2:1/1.2,e.GetPosition(view));e.Handled=true;};
            view.MouseLeftButtonDown+=Down;view.MouseMove+=Drag;view.MouseLeftButtonUp+=Up;
            view.LostMouseCapture+=(s,e)=>{start=null;tapeDrag=-1;view.Ghost=null;Measure(bed);view.InvalidateVisual();};
            view.AllowDrop=true;
            view.DragOver+=(s,e)=>{e.Effects=Dragging(e)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
            view.Drop+=(s,e)=>{if(Dragging(e))Place(dragKind,e.GetPosition(view));e.Handled=true;};
            Switch(db.Gardens.FirstOrDefault());
        }
        bool Dragging(DragEventArgs e){
            return dragKind>=0 && e.Data.GetDataPresent("MGP.Crop",false);
        }
        void FitSides(){
            leftCard.Width=foldLeft?66:Math.Max(174,Math.Min(256,dock.ActualWidth*.19));
            rightCard.Width=foldRight?58:Math.Max(193,Math.Min(282,dock.ActualWidth*.21));
        }
        void Switch(GardenPlan p){
            demo=p==null;view.Plan=p??GardenPlan.Example();view.Active=plan.Beds.FirstOrDefault();
            undo.Clear();redo.Clear();move=false;add=-1;filter=0;view.Tape=false;view.Fit();Refresh();
        }
        internal void Refresh(){
            FitSides();Left();Right();Toolbar();Footer();view.InvalidateVisual();
            if(seedPanel!=null)OpenSeeds();
        }
        void Left(){
            left.Children.Clear();
            ButtonIn(left,foldLeft?"»":L("‹   Vegetables","‹   Zelenjava","‹   Gemüse"),()=>{foldLeft=!foldLeft;Refresh();},
                foldLeft?L("Expand catalog","Razširi katalog","Katalog öffnen"):L("Collapse catalog","Zloži katalog","Katalog einklappen"));
            find=null;
            if(!foldLeft){
                find=new TextBox{Tag=L("Search vegetables…","Išči zelenjavo …","Gemüse suchen …"),Text=search,Margin=new Thickness(2,9,2,8),Padding=new Thickness(7,6,7,6)};
                AutomationProperties.SetName(find,(string)find.Tag);
                left.Children.Add(find);
            }
            var list=new StackPanel();left.Children.Add(list);
            Action populate=()=>{
                list.Children.Clear();
                for(int j=0;j<GardenPlan.Kinds.Length;j++){
                    int i=j;string name=Crop(i);
                    if(i==6 && !foldLeft && search=="")list.Children.Add(Text(L("Layout","Ureditev","Gestaltung"),15,true));
                    if(!foldLeft && search!="" && !Catalog.Fold(name).Contains(Catalog.Fold(search)))continue;
                    var row=ButtonIn(list,name,()=>{shape=0;add=add==i?-1:i;move=false;Refresh();},name,false,
                        add==i || (add<0 && bed!=null && bed.Kind==GardenPlan.Kinds[i]));
                    row.HorizontalContentAlignment=HorizontalAlignment.Left;
                    row.Padding=new Thickness(4);
                    if(add!=i && !(add<0 && bed!=null && bed.Kind==GardenPlan.Kinds[i]))row.BorderBrush=Brushes.Transparent;
                    var cell=new StackPanel{Orientation=Orientation.Horizontal};
                    cell.Children.Add(new Image{Source=(ImageSource)VegetableArtwork.Icon(GardenPlan.Kinds[i])??GardenCanvas.Art[i],Width=30,Height=30});
                    if(!foldLeft)cell.Children.Add(Text(name,13));
                    row.Content=cell;
                    Point? press=null;
                    row.PreviewMouseLeftButtonDown+=(s,e)=>press=e.GetPosition(row);
                    row.PreviewMouseLeftButtonUp+=(s,e)=>press=null;
                    row.PreviewMouseMove+=(s,e)=>{
                        if(!press.HasValue || e.LeftButton!=MouseButtonState.Pressed || (e.GetPosition(row)-press.Value).Length<6)return;
                        press=null;row.ReleaseMouseCapture();
                        dragKind=i;
                        try{DragDrop.DoDragDrop(row,new DataObject("MGP.Crop",GardenPlan.Kinds[i]),DragDropEffects.Copy);}
                        finally{dragKind=-1;}
                    };
                }
            };
            if(find!=null)find.TextChanged+=(s,e)=>{search=find.Text.Trim();populate();};
            populate();
            if(!foldLeft)left.Children.Add(Text(L("Drag onto the plan or select and click.","Povleci na načrt ali izberi in klikni.","Auf den Plan ziehen oder auswählen und klicken."),12,true));
        }
        void Right(){
            right.Children.Clear();
            ButtonIn(right,foldRight?"«":L("Details   ›","Podrobnosti   ›","Details   ›"),()=>{foldRight=!foldRight;Refresh();},
                foldRight?L("Expand details","Razširi podatke","Details öffnen"):L("Collapse details","Zloži podatke","Details einklappen"));
            right.Margin=new Thickness(0);if(foldRight)return;
            right.Margin=new Thickness(2);
            ShapeMenu();
            if(bed==null){
                right.Children.Add(Text(L("Choose a bed","Izberi gredo","Beet auswählen"),18));
                right.Children.Add(Text(SizeText(plan.Width,plan.Height)));
            } else {
                int i=Array.IndexOf(GardenPlan.Kinds,bed.Kind);
                if(i<6){
                    var state=Text(Lang.T(bed.Planted?"Planted status":"Planned status"),12);
                    state.Foreground=theme[bed.Planted?"Planted":"HarvestPlanned"];
                    right.Children.Add(state);
                }
                right.Children.Add(Text(BedTitle(plan,bed),20));
                if(i<6){
                    var cropLine=new DockPanel();
                    Put(cropLine,SeedIcon(bed.CropId??bed.Kind,36),Dock.Left);
                    cropLine.Children.Add(Text(BedCrop(bed),17));right.Children.Add(cropLine);
                    ButtonIn(right,L("Crop and variety","Vrsta in sorta","Art und Sorte"),()=>ChooseBedCrop(bed.Copy())).IsEnabled=!bed.Locked;
                }
                Dimensions();
                if(i<6)right.Children.Add(Text(L("Plants","Rastline","Pflanzen")+"   "+bed.Count));
                if(i<6 && bed.HarvestFrom>0)right.Children.Add(Text(L("Harvest","Spravilo","Ernte")+"   "+
                    PlantingDate.MonthName(bed.HarvestFrom)+" – "+PlantingDate.MonthName(bed.HarvestTo),13,true));
                ButtonIn(right,Lang.T("Edit"),()=>EditBed(bed.Copy(),false),null,true).IsEnabled=!bed.Locked;
                var del=ButtonIn(right,Lang.T("Delete"),Remove);del.Foreground=theme["Danger"];del.IsEnabled=!bed.Locked;
            }
            var group=new ComboBox{Style=(Style)win.Resources["VarietyFilter"],Foreground=theme["Text"],Height=32,Margin=new Thickness(2,12,2,6)};
            foreach(var name in L("All on plan|Planted|Planned|Paths and structures","Vse na načrtu|Posajene|Načrtovane|Poti in objekti","Alles im Plan|Gepflanzt|Geplant|Wege und Gebäude").Split('|'))group.Items.Add(name);
            group.SelectedIndex=filter;
            group.SelectionChanged+=(s,e)=>{if(group.SelectedIndex>=0 && group.SelectedIndex!=filter){filter=group.SelectedIndex;Right();}};
            right.Children.Add(group);
            foreach(var item in plan.Beds){
                bool structure=item.Kind=="path"||item.Kind=="house";
                if(filter==3?!structure:filter!=0&&(structure||item.Kind=="empty"||item.Planted!=(filter==1)))continue;
                var b=item;
                var row=ButtonIn(right,Caption(plan,b),()=>{view.Active=b;move=false;add=-1;view.Tape=false;Refresh();},null,false,b==bed);
                row.Content=new TextBlock{Text=Caption(plan,b),TextTrimming=TextTrimming.CharacterEllipsis};
            }
        }
        void Toolbar(){
            top.Children.Clear();tools.Children.Clear();
            var choose=new ComboBox{Style=(Style)win.Resources["VarietyFilter"],Foreground=theme["Text"],MaxWidth=200,MinWidth=105,Height=33,Margin=new Thickness(2)};
            SetName(choose,L("Garden","Vrt","Garten"));
            if(demo)choose.Items.Add(L("Sample garden","Vzorčni vrt","Beispielgarten"));
            foreach(var g in db.Gardens)choose.Items.Add(g.Name);
            choose.SelectedIndex=demo?0:db.Gardens.FindIndex(g=>g.Id==plan.Id);
            choose.SelectionChanged+=(s,e)=>{if(choose.SelectedIndex>=0 && !demo)Switch(db.Gardens[choose.SelectedIndex]);};
            top.Children.Add(choose);
            ButtonIn(top,L("Seed inventory","Semena","Saatgut"),()=>OpenSeeds());
            ButtonIn(top,"+",()=>EditGarden(true),L("New garden","Nov vrt","Neuer Garten"));
            ButtonIn(top,demo?L("Save as…","Shrani kot …","Speichern als …"):L("Edit garden","Uredi vrt","Garten bearbeiten"),()=>EditGarden(false),null,demo);
            top.Children.Add(Text(SizeText(plan.Width,plan.Height),12,true));
            if(move||add>=0)view.Tape=false;
            ButtonIn(tools,"↖",()=>{move=false;add=-1;view.Tape=false;Refresh();},L("Select or move","Izberi ali premakni","Auswählen oder verschieben"),false,!move&&add<0&&!view.Tape);
            ButtonIn(tools,"✥",()=>{move=true;add=-1;Refresh();},L("Pan","Premakni pogled","Ansicht verschieben"),false,move);
            ButtonIn(tools,L("Snap","Pripni","Einrasten"),()=>{magnet=!magnet;Refresh();},
                L("Snap to nearby beds","Pripni na bližnje grede","An benachbarten Beeten einrasten"),false,magnet);
            ScaleTools();
            ButtonIn(tools,"▦ "+(view.Step==0?"–":view.Step+" cm"),()=>{view.Step=view.Step==25?50:view.Step==50?0:view.Step==0?1:view.Step==1?5:view.Step==5?10:25;Refresh();},
                L("Grid and snapping","Mreža in pripenjanje","Raster und Einrasten"),false,view.Step>0);
            ButtonIn(tools,"Aa",()=>{view.Labels=!view.Labels;Refresh();},L("Labels","Oznake","Beschriftung"),false,view.Labels);
            ButtonIn(tools,"↶",()=>History(undo,redo),L("Undo","Razveljavi","Rückgängig")+" (Ctrl+Z)").IsEnabled=undo.Count>0;
            ButtonIn(tools,"↷",()=>History(redo,undo),L("Redo","Ponovi","Wiederholen")+" (Ctrl+Y)").IsEnabled=redo.Count>0;
            Compass();
            view.Cursor=move?Cursors.Hand:add>=0||view.Tape?Cursors.Cross:Cursors.Arrow;
        }
        void Footer(){
            bottom.Children.Clear();
            Func<Point> mid=()=>new Point(view.ActualWidth/2,view.ActualHeight/2);
            ButtonIn(bottom,"−",()=>Zoom(1/1.2,mid()),L("Zoom out","Pomanjšaj","Verkleinern"));
            ButtonIn(bottom,view.Zoom.ToString("0%"),()=>{view.Fit();Footer();},L("Fit garden","Prikaži cel vrt","Gesamter Garten"));
            ButtonIn(bottom,"+",()=>Zoom(1.2,mid()),L("Zoom in","Povečaj","Vergrößern"));
            if(view.Tape){TapeControls();return;}
            string info=add>=0?(add==6?ShapeName(shape):Crop(add))+" · "+L("Click or draw","Klikni ali nariši","Klicken oder zeichnen"):
                demo?L("Sample · not saved","Vzorec · ni shranjeno","Beispiel · ungespeichert"):Lang.T("Saved on this device");
            modeText=Text(info,12,true);bottom.Children.Add(modeText);
            measurement=Text("",12);bottom.Children.Add(measurement);Measure(bed);
        }
        void Zoom(double factor,Point target){if(!start.HasValue){view.Magnify(factor,target);Footer();}}
        bool Persist(GardenPlan next,bool create=false){
            try{
                if(!demo || create){
                    var plans=new List<GardenPlan>(db.Gardens);
                    if(create)plans.Add(next);
                    else {
                        int index=plans.FindIndex(p=>p.Id==plan.Id);
                        if(index<0)return false;
                        plans[index]=next;
                    }
                    db.SaveGardens(plans);
                } else GardenPlan.Validate(new List<GardenPlan>{next});
                return true;
            }catch(Exception e){Dialogs.Message(win,L("Could not save garden.","Vrta ni bilo mogoče shraniti.","Garten konnte nicht gespeichert werden.")+" "+e.Message,true);return false;}
        }
        void Apply(GardenPlan p,Guid active){
            view.Plan=p;view.Active=p.Beds.FirstOrDefault(b=>b.Id==active);
            add=-1;move=false;view.Tape=false;Refresh();
        }
        bool Commit(GardenPlan p,Guid active){
            if(!Persist(p))return false;
            undo.Add(plan);if(undo.Count>60)undo.RemoveAt(0);redo.Clear();Apply(p,active);return true;
        }
        void History(List<GardenPlan> from,List<GardenPlan> to){
            if(from.Count==0)return;
            var p=from.Last();if(!Persist(p))return;
            from.RemoveAt(from.Count-1);to.Add(plan);
            Apply(p,bed==null?Guid.Empty:bed.Id);
        }
        internal bool Handle(KeyEventArgs e){
            if(seedPanel!=null)return SeedKey(e);
            if(start.HasValue && e.Key!=Key.Escape)return true;
            if(e.Key==Key.Escape&&view.Tape){
                if(tapeDrag>=0){view.A=oldA;view.B=oldB;view.ReleaseMouseCapture();}
                else view.Tape=false;
                Refresh();return true;
            }
            if(e.Key==Key.Escape && (start.HasValue||add>=0||move)){
                view.ReleaseMouseCapture();move=false;add=-1;Refresh();return true;
            }
            if(Keyboard.Modifiers!=ModifierKeys.Control)return false;
            if(e.Key==Key.N){EditGarden(true);return true;}
            if(e.Key==Key.F){foldLeft=false;Refresh();find.Focus();find.SelectAll();return true;}
            if(Keyboard.FocusedElement is TextBox)return false;
            if(e.Key==Key.Z)History(undo,redo);
            else if(e.Key==Key.Y)History(redo,undo);
            else return false;
            return true;
        }
        void DeleteGarden(Window owner){
            if(demo || !Dialogs.Ask(owner,L("Delete this garden and all its beds?","Izbrišem vrt in vse njegove grede?","Diesen Garten und alle Beete löschen?")+" "+plan.Name))return;
            try{db.SaveGardens(db.Gardens.Where(p=>p.Id!=plan.Id).ToList());}
            catch(Exception e){Dialogs.Message(owner,e.Message,true);return;}
            owner.Close();
            Switch(db.Gardens.FirstOrDefault());
        }
        void Remove(){
            if(bed==null || bed.Locked || !Dialogs.Ask(win,Lang.T("Delete")+" · "+Caption(plan,bed)+"?"))return;
            var p=plan.Copy();p.Beds.RemoveAll(b=>b.Id==bed.Id);Commit(p,Guid.Empty);
        }
        bool SaveBed(GardenBed b){
            if(!b.Fits(plan)){Dialogs.Message(win,L("Keep the entire bed inside the garden.","Celotna greda mora biti znotraj vrta.","Das Beet muss im Garten liegen."));return false;}
            var p=plan.Copy();int index=p.Beds.FindIndex(x=>x.Id==b.Id);
            if(index<0)p.Beds.Add(b);else p.Beds[index]=b;
            return Commit(p,b.Id);
        }
        void Rotate(){
            var b=bed.Copy();b.Angle=Degrees(b.Angle+90);b.Clamp(plan);SaveBed(b);
        }
        void Duplicate(){
            var b=bed.Copy();b.Id=Guid.NewGuid();b.Locked=false;
            int gap=Math.Max(10,view.Step);
            foreach(var pos in new[]{new Point(b.Width+gap,0),new Point(0,b.Height+gap),new Point(-b.Width-gap,0),new Point(0,-b.Height-gap),new Point(gap,gap),new Point(-gap,-gap)}){
                b.X=bed.X+(int)pos.X;b.Y=bed.Y+(int)pos.Y;
                if(b.Fits(plan)&&!plan.Beds.Any(x=>x.Bounds==b.Bounds)){SaveBed(b);return;}
            }
            Dialogs.Message(win,L("Move or shrink the bed first.","Najprej premakni ali pomanjšaj gredo.","Beet zuerst verschieben oder verkleinern."));
        }
        int Snap(double cm){int step=Math.Max(1,view.Step);return (int)Math.Round(cm/step)*step;}
        void Down(object sender,MouseButtonEventArgs e){
            view.Focus();
            var pt=e.GetPosition(view);
            if(view.Tape){TapeDown(pt);e.Handled=true;return;}
            grip=-1;
            if(!move && add<0){
                grip=view.Grip(pt);
                var label=view.AtLabel(pt);
                if(grip<0 && label!=null){e.Handled=true;EditMeasure(label);return;}
                if(grip<0)view.Active=view.Hit(pt);
                Right();Left();Measure(bed);view.InvalidateVisual();
                if(bed!=null&&bed.Locked)return;
                if(e.ClickCount==2 && bed!=null && grip<0){EditBed(bed.Copy(),false);return;}
            }
            oldPan=view.Pan;start=pt;view.CaptureMouse();e.Handled=true;
        }
        GardenBed Draft(Point end){
            var from=view.World(start.Value);var to=view.World(end);
            if(add>=0){
                int x=Math.Max(0,Math.Min(plan.Width,Snap(Math.Min(from.X,to.X))));
                int y=Math.Max(0,Math.Min(plan.Height,Snap(Math.Min(from.Y,to.Y))));
                var fresh=new GardenBed{X=x,Y=y,Width=Math.Min(plan.Width-x,Snap(Math.Abs(from.X-to.X))),
                    Height=Math.Min(plan.Height-y,Snap(Math.Abs(from.Y-to.Y))),Kind=GardenPlan.Kinds[add],Count=GardenPlan.Counts[add]};
                if(add==6)fresh.SetShape(shape);
                return fresh;
            }
            return TransformBed(from,to);
        }
        void Drag(object sender,MouseEventArgs e){
            var pt=e.GetPosition(view);
            if(view.Tape){
                if(tapeDrag>=0){view.SetEnd(tapeDrag,pt);measurement.Text=view.Distance;}
                return;
            }
            if(!start.HasValue){
                if(!move&&add<0){
                    int g=view.Grip(pt);
                    view.Cursor=g>=8?Cursors.Hand:g<0?(view.AtLabel(pt)==null?Cursors.Arrow:Cursors.Hand):
                        new[]{Cursors.SizeNWSE,Cursors.SizeNS,Cursors.SizeNESW,Cursors.SizeWE}[((g+(int)Math.Round(bed.Angle/45.0))%4)];
                }
                return;
            }
            if(move || (add<0&&bed==null))view.Pan=oldPan+(pt-start.Value);
            else{
                var b=Draft(pt);view.Ghost=b;Measure(b);
            }
            view.InvalidateVisual();
        }
        void Up(object sender,MouseButtonEventArgs e){
            if(!start.HasValue)return;
            var pt=e.GetPosition(view);
            if(tapeDrag>=0){
                if((pt-start.Value).Length>1)view.SetEnd(tapeDrag,pt);
                view.Endpoint=1-tapeDrag;view.ReleaseMouseCapture();Footer();return;
            }
            bool dragged=(pt-start.Value).Length>4;
            var b=dragged && !move && (add>=0||bed!=null)?Draft(pt):null;
            view.ReleaseMouseCapture();
            if(b!=null && b.Fits(plan)){
                if(add>=0)EditBed(b,true);
                else if(b.Bounds!=bed.Bounds||b.Angle!=bed.Angle||grip>=9)SaveBed(b);
            } else if(!dragged && add>=0)Place(add,pt);
        }
        void Place(int kind,Point pt){
            var pos=view.World(pt);
            if(!new Rect(0,0,plan.Width,plan.Height).Contains(pos))return;
            var hit=view.Hit(pt);
            bool reuse=kind<6 && hit!=null && hit.Kind!="path" && hit.Kind!="house";
            var b=reuse?hit.Copy():new GardenBed{Width=Math.Min(200,plan.Width),Height=Math.Min(kind==7?25:100,plan.Height)};
            if(reuse&&hit.Locked)return;
            if(!reuse){
                if(kind==6&&add==6)b.SetShape(shape);
                b.X=Math.Max(0,Math.Min(plan.Width-b.Width,Snap(pos.X-b.Width/2)));
                b.Y=Math.Max(0,Math.Min(plan.Height-b.Height,Snap(pos.Y-b.Height/2)));
            }
            if(b.Kind!=GardenPlan.Kinds[kind]||(b.CropId!=null&&b.CropId!=GardenPlan.Kinds[kind])){
                b.CropId=b.VarietyId=b.CropLabel=b.VarietyLabel=null;
                b.Kind=GardenPlan.Kinds[kind];b.Count=GardenPlan.Counts[kind];b.Planted=false;b.HarvestFrom=b.HarvestTo=0;
            }
            EditBed(b,!reuse);
        }
        // Dialog edits are isolated from both the journal and the undo stack until accepted.
        TextBox Field(Panel panel,string title,string value){
            panel.Children.Add(Text(title,13,true));
            var field=new TextBox{Text=value,MaxLength=60,Margin=new Thickness(3),Padding=new Thickness(8,5,8,5)};
            AutomationProperties.SetName(field,title);panel.Children.Add(field);return field;
        }
        static bool Metres(string value,out int cm){
            cm=0;decimal number;
            if(!decimal.TryParse(value.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out number)
               ||number<.1m||number>500||number*100!=Math.Truncate(number*100))return false;
            cm=(int)(number*100);return true;
        }
        void Form(string title,StackPanel body,Func<bool> accept){
            var shell=new StackPanel();
            shell.Children.Add(Text(title,21));
            shell.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                MaxHeight=Math.Min(430,Math.Max(190,win.ActualHeight-210))});
            var error=Text("",13);error.Foreground=theme["Danger"];shell.Children.Add(error);
            var actions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};shell.Children.Add(actions);
            var dialog=Dialogs.Create(win,Card(shell,18),title,410);
            dialog.Owner=win;
            ButtonIn(actions,Lang.T("Cancel"),()=>dialog.DialogResult=false).IsCancel=true;
            ButtonIn(actions,L("Save","Shrani","Speichern"),()=>{
                if(accept())dialog.DialogResult=true;
                else error.Text=L("Check the name, dimensions and garden boundaries.","Preveri ime, mere in meje vrta.","Name, Maße und Gartengrenzen prüfen.");
            },null,true).IsDefault=true;
            dialog.ShowDialog();
        }
        void EditGarden(bool blank){
            if(blank && demo && undo.Count>0 && !Dialogs.Ask(win,L("Discard changes to the example and start a blank garden?","Zavržem spremembe vzorca in začnem s praznim vrtom?","Änderungen am Beispiel verwerfen und mit einem leeren Garten beginnen?")))return;
            var body=new StackPanel();var p=blank?new GardenPlan():plan.Copy();
            var name=Field(body,L("Garden name","Ime vrta","Gartenname"),blank?"":demo?L("Home garden","Domači vrt","Hausgarten"):p.Name);
            var w=Field(body,L("Width (m)","Širina (m)","Breite (m)"),M(p.Width));
            var h=Field(body,L("Length (m)","Dolžina (m)","Länge (m)"),M(p.Height));
            body.Children.Add(Text(L("1–500 m per side. Use + for a new empty garden.","Vsaka stranica od 1 do 500 m. S + ustvariš prazen vrt.","1–500 m je Seite. Mit + einen leeren Garten erstellen."),13,true));
            if(!blank && !demo)ButtonIn(body,L("Delete garden","Izbriši vrt","Garten löschen"),()=>DeleteGarden(Window.GetWindow(body))).Foreground=theme["Danger"];
            Form(blank?L("New garden","Nov vrt","Neuer Garten"):L("Garden plan","Načrt vrta","Gartenplan"),body,()=>{
                p.Name=name.Text.Trim();
                if(p.Name==""||db.Gardens.Any(x=>x.Id!=p.Id && String.Equals(x.Name,p.Name,StringComparison.OrdinalIgnoreCase))||
                    !Metres(w.Text,out p.Width)||!Metres(h.Text,out p.Height)||p.Width<100||p.Height<100||p.Beds.Any(x=>!x.Fits(p)))return false;
                if(blank||demo){if(!Persist(p,true))return false;Switch(p);}
                else if(!Commit(p,bed==null?Guid.Empty:bed.Id))return false;
                view.Fit();Footer();return true;
            });
        }
        void EditBed(GardenBed b,bool fresh){
            var body=new StackPanel();
            var name=Field(body,L("Name (optional)","Ime (neobvezno)","Name (optional)"),b.Name);
            var crop=new ComboBox{Style=(Style)win.Resources["VarietyFilter"],Foreground=theme["Text"],Height=36,Margin=new Thickness(3)};
            for(int i=0;i<9;i++)crop.Items.Add(Crop(i));
            int current=Array.IndexOf(GardenPlan.Kinds,b.Kind);
            if(b.CropId!=null)crop.Items[current]=BedCrop(b);
            crop.SelectedIndex=current;
            body.Children.Add(crop);
            var w=Field(body,L("Width (m)","Širina (m)","Breite (m)"),M(b.Width));
            var h=Field(body,L("Length (m)","Dolžina (m)","Länge (m)"),M(b.Height));
            var count=Field(body,L("Plant count","Število rastlin","Pflanzenzahl"),b.Count.ToString());
            var form=new ComboBox{Style=(Style)win.Resources["VarietyFilter"],Foreground=theme["Text"],Height=34,Margin=new Thickness(3)};
            for(int i=0;i<6;i++)form.Items.Add(ShapeName(i));
            int initial=b.Shape==0&&b.Round?3:b.Shape;
            form.SelectedIndex=initial;body.Children.Add(form);
            Action equal=()=>{h.IsEnabled=!form.IsEnabled||(form.SelectedIndex!=1&&form.SelectedIndex!=2);if(!h.IsEnabled)h.Text=w.Text;};
            form.SelectionChanged+=(s,e)=>equal();w.TextChanged+=(s,e)=>equal();
            var planted=new CheckBox{Content=Lang.T("Planted status"),IsChecked=b.Planted,Foreground=theme["Text"],Margin=new Thickness(6)};
            body.Children.Add(planted);
            body.Children.Add(Text(L("Harvest months","Meseci spravila","Erntemonate"),13,true));
            var months=new StackPanel{Orientation=Orientation.Horizontal};body.Children.Add(months);
            Func<int,ComboBox> month=value=>{
                var box=new ComboBox{Style=(Style)win.Resources["VarietyFilter"],Foreground=theme["Text"],Height=34,Width=115,Margin=new Thickness(3)};
                box.Items.Add("–");for(int i=1;i<=12;i++)box.Items.Add(PlantingDate.MonthName(i));
                box.SelectedIndex=value;months.Children.Add(box);return box;
            };
            var first=month(b.HarvestFrom);var last=month(b.HarvestTo);
            Action update=()=>{months.IsEnabled=planted.IsEnabled=count.IsEnabled=crop.SelectedIndex<6;form.IsEnabled=crop.SelectedIndex<7;equal();};
            crop.SelectionChanged+=(s,e)=>{if(crop.SelectedIndex>=0){
                count.Text=GardenPlan.Counts[crop.SelectedIndex].ToString();planted.IsChecked=false;
                first.SelectedIndex=last.SelectedIndex=0;update();
            }};
            update();
            Form(fresh?L("Add to garden","Dodaj na vrt","Zum Garten hinzufügen"):L("Edit","Uredi","Bearbeiten"),body,()=>{
                if(crop.SelectedIndex<0||!Metres(w.Text,out b.Width)||!Metres(h.Text,out b.Height)||
                    !int.TryParse(count.Text,out b.Count)||b.Count<0||b.Count>10000)return false;
                if(b.Kind!=GardenPlan.Kinds[crop.SelectedIndex])b.CropId=b.VarietyId=b.CropLabel=b.VarietyLabel=null;
                b.Name=name.Text.Trim();b.Kind=GardenPlan.Kinds[crop.SelectedIndex];int choice=form.IsEnabled?form.SelectedIndex:0;
                if(choice!=initial)b.SetShape(choice);
                if(!b.Fits(plan))return false;
                b.Planted=planted.IsChecked==true;
                b.HarvestFrom=first.SelectedIndex==0?last.SelectedIndex:first.SelectedIndex;
                b.HarvestTo=last.SelectedIndex==0?b.HarvestFrom:last.SelectedIndex;
                return SaveBed(b);
            });
        }
    }
}
