using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using Screen=System.Windows.Forms.Screen;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Orchard
{
    internal sealed partial class GardenWorkspace
    {
        internal void CheckEditor(Action<bool,string> check){
            check(demo && palette.Children.Count==7,"seven garden drawing tools in temporary workspace");
            for(int i=0;i<7;i++){
                ((Button)palette.Children[i]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                check(add==(i==6?7:6) && (i==6||shape==i),"sidebar shape selection "+i);
            }
            add=-1;shape=0;
            var cornerBed=bed.Copy();cornerBed.SetShape(4);cornerBed.X=200;cornerBed.Y=200;
            check(SaveBed(cornerBed),"L shape from sidebar");
            grip=8;
            var turned=TransformBed(cornerBed.Centre+new Vector(0,-100),cornerBed.Centre+new Vector(100,0));
            check(turned.Angle==90 && SaveBed(turned),"rotate handle and apply");
            History(undo,redo);check(bed.Angle==0&&bed.Shape==4,"undo garden rotation");
            History(redo,undo);check(bed.Angle==90,"redo garden rotation");
            var locked=bed.Copy();locked.Locked=true;
            check(SaveBed(locked)&&view.Grip(new Point())==-1&&TransformBed(new Point(),new Point(30,40)).Angle==90,
                "locked bed ignores rotate gesture");
            grip=-1;
            Switch(null);
            var original=plan;
            var arranged=Arrange(original,6,2,30,60,35);
            check(arranged!=null&&arranged.Beds.All(b=>b.Fits(arranged))&&
                arranged.Beds.Where(b=>!Fixed(b)).All(b=>!arranged.Beds.Any(b.Overlaps)),
                "sample layout fits around paths and greenhouse");
            check(original.Beds[0].Width==300&&arranged.Beds.Select(b=>b.Id).SequenceEqual(original.Beds.Select(b=>b.Id))
                &&arranged.Beds.Where(Fixed).Select(b=>b.Bounds).SequenceEqual(original.Beds.Where(Fixed).Select(b=>b.Bounds)),
                "preview preserves all identities, paths and greenhouse");
            check(Commit(arranged,bed.Id),"apply whole arrangement");
            History(undo,redo);check(plan==original,"single undo restores previous garden layout");
            int before=undo.Count;
            view.Tape=true;view.Across(bed);
            check(Math.Abs((view.B-view.A).Length-bed.Width)<.001,"A-B spans selected bed");
            view.SetEnd(0,view.Screen(new Point(0,0)));
            view.SetEnd(1,view.Screen(new Point(300,400)));
            check(Math.Abs((view.B-view.A).Length-500)<.001&&undo.Count==before,"diagonal tape in garden cm leaves history unchanged");
            view.Tape=false;
            Nudge(1,0);check(bed.X==50,"nudge by one grid increment");
            Switch(null);
        }
    }

    sealed partial class App
    {
        static void CheckGardenPlans(string root)
        {
            var blank=new GardenPlan{Width=900,Height=540};
            var grid=GardenWorkspace.Arrange(blank,6,3,30,60,60);
            Check(grid!=null&&blank.Beds.Count==0&&grid.Beds.Count==6&&grid.Beds[5].Bounds==new Rect(630,300,240,210),
                "preview dimensions match six beds, edge and aisle controls");
            Check(GardenWorkspace.Arrange(grid,6,3,30,500,60)==null&&grid.Beds[0].Width==240,
                "reject impossible layout without changing beds");
            var firstBed=grid.Beds[0];firstBed.Locked=true;
            grid.Beds[1].SetShape(5);grid.Beds[1].Angle=35;grid.Beds[2].SetShape(2);
            var stable=GardenWorkspace.Arrange(grid,5,2,10,30,30);
            Check(stable!=null&&stable.Beds[0].Bounds==firstBed.Bounds&&stable.Beds[0].Locked&&
                stable.Beds[1].Angle==35&&stable.Beds[1].Shape==5&&stable.Beds[2].Width==stable.Beds[2].Height&&
                stable.Beds.All(b=>!stable.Beds.Any(b.Overlaps)),"locked, polygon, rotated and circular beds in auto layout");
            string path=Path.Combine(root,"garden-fixture");
            string zip=Path.Combine(root,"garden-test.zip");
            var sample=GardenPlan.Example();
            sample.Name="Zelenjavni vrt";
            sample.North=315;
            var l=sample.Beds[1];
            l.SetShape(4);l.Locked=true;
            var testBed=new GardenBed{X=l.X+140,Y=l.Y+10,Width=20,Height=20,Kind="empty"};
            Check(!l.Overlaps(testBed) && Math.Abs(l.Area-25125)<.01,"L cutout has no collision and correct area");
            foreach(int shape in new[]{2,3,4,5}){
                var test=l.Copy();test.SetShape(shape);
                var slots=test.CropSlots(test.Bounds,18);
                Check(slots.Count==18 && slots.All(slot=>test.Footprint().FillContains(new Point(slot.X+slot.Width/2,slot.Y+slot.Height/2))),
                    "crop symbols inside shaped bed "+shape);
            }
            testBed.X=l.X+15;
            Check(l.Overlaps(testBed),"L arm collision");
            testBed.X=l.X-20;
            Check(!l.Overlaps(testBed),"touching bed edges allowed");
            var poly=sample.Beds[2];poly.SetShape(5);
            var bad=poly.Copy();bad.Vertices[0]=1;bad.Vertices[1]=1;
            Check(poly.Vertices[0]==0&&!bad.ValidShape(),"polygon edits isolated and crossing rejected");
            var rot=sample.Beds[4];rot.Width=125;rot.Angle=35;
            Check(rot.Fits(sample)&&rot.Footprint().FillContains(rot.Centre),"rotated bed geometry");
            var outside=rot.Copy();outside.X=0;
            Check(!outside.Fits(sample),"rotated corner outside garden");
            outside.Clamp(sample);Check(outside.Fits(sample),"rotated bed clamped inside garden");
            var circle=rot.Copy();circle.SetShape(2);
            for(int i=0;i<8;i++){
                var resized=circle.Copy();
                GardenWorkspace.Resize(resized,i,GardenBed.Turn(GardenCanvas.Handles[i]*10,35),10);
                Check(resized.Width==135&&resized.Height==135,"circle resize grip "+i);
            }
            var legacy=rot.Copy();legacy.Round=true;
            Check(legacy.Oval&&legacy.ValidShape()&&Math.Abs(legacy.Area-125*125*Math.PI/4)<.01,"legacy round bed");
            var near=new GardenBed{X=329,Y=60,Width=20,Height=20,Kind="empty"};
            near.Align(new GardenPlan{Beds={sample.Beds[0]}},6);
            Check(near.X==325,"snap adjacent edges");
            var copy=sample.Copy();
            copy.Beds[0].Width=150;
            Check(sample.Beds[0].Width==300 && sample.Id==copy.Id && sample.Beds[0].Id==copy.Beds[0].Id,
                "garden history is isolated and retains bed identity");
            using(var journal=new Store(path)) {
                journal.SaveGardens(new List<GardenPlan>{sample,new GardenPlan{Name="Vikend"}});
                var invalid=sample.Copy();invalid.Beds[0].X=Int32.MaxValue;
                bool blocked=false;
                try {journal.SaveGardens(new List<GardenPlan>{invalid});}catch(InvalidDataException){blocked=true;}
                Check(blocked && journal.Gardens[0]==sample,"invalid bed cannot overwrite a garden");
                journal.Export(zip);
                journal.SaveGardens(new List<GardenPlan>{copy});
                string safety=journal.Restore(zip);
                var saved=journal.Gardens[0];
                Check(saved.North==315&&saved.Beds[1].Locked&&saved.Beds[1].Shape==4&&
                    saved.Beds[2].Vertices.SequenceEqual(poly.Vertices)&&saved.Beds[4].Angle==35,"garden geometry restored from backup");
                Check(File.Exists(safety) && journal.Gardens.Count==2 && journal.Gardens[0].Beds[0].Width==300,
                    "garden-only backup, restore and recovery copy");
                journal.Upsert(new Tree{Species="Apple",Variety="Gala"},new string[0]);
                journal.SaveBookmarks(new List<MapBookmark>{new MapBookmark{Name="Test",Latitude=46,Longitude=15,Zoom=14}});
            }
            using(var journal=new Store(path)) {
                Check(journal.Trees.Count==1 && journal.Bookmarks.Count==1 && journal.Gardens.Count==2 &&
                    journal.Gardens[0].Beds[0].Id==sample.Beds[0].Id && journal.Gardens[0].Beds[0].HarvestFrom==7,
                    "garden beds survive orchard and bookmark changes across sessions");
            }
        }
        // A blank, single-strip GeoTIFF for checkouts without a private map.
        static string TestMap(string root) {
            var path=Path.GetFullPath(@"..\references\orchard-orthophoto.tif");
            if(File.Exists(path)) return path;
            path=Path.Combine(root,"fixture.tif");
            using(var w=new BinaryWriter(File.Create(path))) {
                w.Write((ushort)0x4949); w.Write((ushort)42); w.Write(8);
                const int count=11, matrix=8+2+count*12+4, keys=matrix+128, pixels=keys+24;
                w.Write((ushort)count);
                Action<int,int,int,int> tag=(id,type,n,value)=>{
                    w.Write((ushort)id); w.Write((ushort)type); w.Write(n); w.Write(value);
                };
                tag(256,4,1,1024); tag(257,4,1,1024); tag(258,3,1,8);
                tag(259,3,1,1); tag(262,3,1,1); tag(273,4,1,pixels);
                tag(277,3,1,1); tag(278,4,1,1024); tag(279,4,1,1024*1024);
                tag(34264,12,16,matrix); tag(34735,3,12,keys); w.Write(0);
                foreach(double d in new double[]{.25,0,0,Math.Round(OrchardCenter.X)-128,
                    0,-.25,0,Math.Round(OrchardCenter.Y*2)/2+128,0,0,1,0,0,0,0,1}) w.Write(d);
                foreach(ushort k in new ushort[]{1,1,0,2,1025,0,1,1,3072,0,1,3794}) w.Write(k);
                w.Write(new byte[1024*1024]);
            }
            return path;
        }
        static string ExpectedCoordinates(Point p) {
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,"E {0:F2}   N {1:F2}",p.X,p.Y);
        }
        static bool SameFile(string path,string resource) {
            using(var hash=System.Security.Cryptography.SHA256.Create())
            using(var a=File.OpenRead(path))
            using(var b=AssetResources.Open(resource))
                return b!=null && hash.ComputeHash(a).SequenceEqual(hash.ComputeHash(b));
        }
        static void PreviewSheet(System.Collections.Generic.List<Suggestion> types,Catalog catalog) {
            var sheet=new System.Windows.Controls.Primitives.UniformGrid{Columns=8,Rows=10,Background=Brushes.White};
            foreach(var kind in types) {
                var cell=new StackPanel();
                cell.Children.Add(new Image{Source=Art.Fruit(catalog.Icon(kind.Name)),Height=79});
                cell.Children.Add(new TextBlock{Text=kind.Name,TextAlignment=TextAlignment.Center,FontSize=12});
                sheet.Children.Add(cell);
            }
            sheet.Measure(new Size(1312,1040));sheet.Arrange(new Rect(0,0,1312,1040));sheet.UpdateLayout();
            var image=new RenderTargetBitmap(1312,1040,96,96,PixelFormats.Pbgra32);
            image.Render(sheet);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
            using(var f=File.Create(@"..\tmp\preview.png")) encoder.Save(f);
        }
        static void Check(bool ok,string description) {
            if(!ok) throw new Exception("FAILED: "+description);
            Console.WriteLine("PASS  "+description);
        }
        static void CheckRadarBackup(App ui){
            var now=new DateTime(2027,1,2,15,0,0,DateTimeKind.Utc);
            const string sample=@"mapOverlay[12] = ""https://www.1a-vreme.si/uploads/radar/02January2027/0123456789abcdef0123456789abcdef.png"";
                mapOverlayTime[12] = ""15:50"";";
            var data=BackupRadarTimes(sample,now);
            Check(data.Length==1 && data[0].Backup && data[0].Time==now.AddMinutes(-10) &&
                data[0].path.StartsWith("/uploads/radar/"),"1A radar pairs indexed local winter times and paths");
            Check(BackupRadarTimes(sample.Replace("January","July"),now.AddMonths(6)).Single().Time==now.AddMonths(6).AddMinutes(-70),
                "1A radar uses Slovenian summer time even on computers in another zone");
            Check(BackupRadarTimes(sample.Replace("www.","fake.")+sample.Replace("Time[12]","Time[11]")+
                sample.Replace("15:50","16:55")+sample.Replace("January","Fake")+sample.Replace("radar/","radar/../"),now).Length==0,
                "1A radar rejects unrelated hosts, mismatches, future times and invalid paths");
            var midnight=BackupRadarTimes(sample.Replace("02January","01January").Replace("15:50","23:50")+
                sample.Replace("15:50","00:00"),now);
            Check(midnight.Length==2 && (midnight[1].Time-midnight[0].Time).TotalMinutes==10,"1A radar dates across midnight");
            var empty=new RadarFrame[0];
            var token=System.Threading.CancellationToken.None;
            var picture=new DrawingImage();picture.Freeze();
            int calls=0;
            Func<bool,int,RadarFrame[]> feed=(backup,age)=>new[]{new RadarFrame{Backup=backup,Time=now.AddMinutes(-age),path=backup?"b":"a"}};
            var sources=new RadarSources(ui);
            var primary=sources.Dots[0];
            var backupDot=sources.Dots[1];
            var backupRow=(StackPanel)backupDot.Parent;
            Check(primary.Visibility==Visibility.Hidden && backupRow.Visibility==Visibility.Collapsed,
                "Radar shows no dots or backup label before requests");
            var result=LoadRadarWindow(now,empty,b=>{calls++;return feed(b,5);},f=>picture,token,sources.Report);
            Check(calls==1 && !result.Last().Backup,"Fresh ARSO radar never requests 1A");
            Check(primary.Fill==ui.theme["Muted"],"Radar success is not green until image is displayed");
            sources.Display(result.Last().Backup);
            sources.Measure(new Size(400,100));
            double sourceHeight=sources.DesiredSize.Height;
            Check(primary.Fill==ui.theme["HarvestSwitchOn"] && backupRow.Visibility==Visibility.Collapsed,
                "Fresh ARSO shows a single green source");
            bool attempted=false;
            result=LoadRadarWindow(now,empty,b=>{
                if(!b)throw new TimeoutException();
                attempted=backupRow.Visibility==Visibility.Visible && primary.Fill==ui.theme["Trash"] && backupDot.Fill==ui.theme["Muted"];
                return feed(true,10);
            },f=>picture,token,sources.Report);
            Check(result.Last().Backup && result.Last().Picture==picture,"1A radar serves a primary index outage");
            sources.Display(result.Last().Backup);
            sources.Measure(new Size(400,100));
            Check(attempted && primary.Fill==ui.theme["Trash"] && backupDot.Fill==ui.theme["HarvestSwitchOn"] &&
                sourceHeight==sources.DesiredSize.Height,"1A appears on request and turns green without resizing the radar");
            try{LoadRadarWindow(now,result,b=>empty,f=>picture,token,sources.Report);}catch(InvalidDataException){}
            Check(primary.Fill==ui.theme["Trash"] && backupDot.Fill==ui.theme["Trash"],"Both failed radar feeds are red even with cached imagery");
            result=LoadRadarWindow(now,empty,b=>feed(b,5),f=>{if(!f.Backup)throw new InvalidDataException();return picture;},token);
            Check(result.Last().Backup,"1A radar takes over when only the ARSO image fails");
            result=LoadRadarWindow(now,result,b=>feed(b,4),f=>picture,token,sources.Report);
            sources.Display(result.Last().Backup);
            Check(primary.Fill==ui.theme["HarvestSwitchOn"] && backupRow.Visibility==Visibility.Collapsed,
                "Radar hides the backup row when ARSO resumes");
            Check(!result.Last().Backup,"Recovered ARSO radar resumes without reopening");
            result=LoadRadarWindow(now,empty,b=>feed(b,b?10:30),f=>picture,token);
            Check(result.Last().Backup,"Stale ARSO radar replaced by fresher 1A");
            result=LoadRadarWindow(now,result,b=>feed(b,b?10:30),f=>{throw new Exception();},token);
            Check(result.Last().Picture==picture,"Reuse decoded 1A radar without downloading it again");
            bool kept=false;
            try{LoadRadarWindow(now,result,b=>feed(b,35),f=>picture,token);}catch(InvalidDataException){kept=true;}
            Check(kept && result.Last().Picture==picture,"Older feeds cannot replace newer cached radar");
            result=LoadRadarWindow(now,empty,b=>feed(b,b?50:30),f=>picture,token);
            Check(!result.Last().Backup && OldRadar(result.Last().Time,now),"Newest stale radar remains marked as old");
        }
        static void CheckCultivarCapitalization(string root)
        {
            string originalLanguage=Lang.Code;
            using(var data=new Store(Path.Combine(root,"capitalization-"+Guid.NewGuid().ToString("N")))) {
                var ui=new App(data);
                var catalog=ui.catalog;
                var species=catalog.Search("","S","").Select(o=>o.Name).ToList();
                Func<string,bool> valid=value=>String.IsNullOrWhiteSpace(value) || !Char.IsLower(value[0]);
                try {
                    foreach(string language in new[]{"en","sl","de"}) {
                        Lang.Code=language;
                        var varieties=species.SelectMany(f=>catalog.Search(f,"V","")).ToList();
                        var rootstocks=species.Where(f=>catalog.ShowsRootstock(f)).SelectMany(f=>catalog.Search(f,"R","")).ToList();
                        Check(varieties.Count>6000 && varieties.All(o=>valid(o.DisplayName)) &&
                            rootstocks.Count>380 && rootstocks.All(o=>valid(o.DisplayName)),
                            "All cultivar and rootstock display names start uppercase when alphabetic: "+language);
                        Check(Lang.Variety("da Ponte")=="Da Ponte" &&
                            Lang.Variety("la Nationale")=="La Nationale" &&
                            Lang.Variety("3 N Prato")=="3 N Prato" &&
                            Lang.Variety("UCB1")=="UCB1" && Lang.Rootstock("m9")=="M9",
                            "Initial capitalization preserves remaining spelling, numeric codes and acronyms: "+language);
                    }
                    Lang.Code="en";
                    var historical=catalog.Search("Pear","V","charneuska");
                    Check(historical.Any(o=>o.Name=="charneuska" && o.DisplayName=="Charneuska" && o.Source.Contains("Historical reference")),
                        "Historical name label capitalized without modifying printed identity");
                    var lower=new Tree{Species="Apple",Variety="la Nationale",Rootstock="m9"};
                    var originalPhoto=catalog.PhotoFor(lower);
                    var upperPhoto=catalog.PhotoFor(new Tree{Species="Apple",Variety="La Nationale"});
                    Check(originalPhoto!=null && upperPhoto!=null && originalPhoto.SequenceEqual(upperPhoto) &&
                        catalog.Describe("Fig","da Ponte").Any() &&
                        catalog.Describe("Fig","da Ponte").SequenceEqual(catalog.Describe("Fig","Da Ponte")),
                        "Case-normalized labels retain linked cultivar photos and descriptions");
                    ui.Edit(lower);
                    Check(ui.Input("VarietyInput").Text=="La Nationale" &&
                        ui.Input("RootInput").Text=="M9" && ui.Draft().Variety=="la Nationale" && ui.Draft().Rootstock=="m9",
                        "Opening an existing lower-case saved plant displays capitals without rewriting its data");
                    ui.Mode(false);
                } finally { Lang.Code=originalLanguage; }
            }
        }
        static void CheckPlantSort(string root)
        {
            string folder=Path.Combine(root,"plant-sort-"+Guid.NewGuid().ToString("N"));
            using(var store=new Store(folder)) {
                var pear=new Tree{Species="Pear",Variety="Anjou",Year="2026",Location="North"};
                var gala=new Tree{Species="Apple",Variety="Gala",Year="2026",PlantingMonth=1,PlantingDay=5,Location="North"};
                var brae=new Tree{Species="apple",Variety="braeburn",Year="2026",PlantingMonth=11,Location="North"};
                var cox=new Tree{Species="Jablana",Variety="Cox",Year="2021",Location="North"};
                var cherry=new Tree{Species="Cherry",Variety="Burlat"};
                var jazz=new Tree{Species="Apple",Variety="Jazz",Location="North"};
                var other=new Tree{Species="Apple",Variety="Aroma",Year="2023",Location="South"};
                var plan=new Tree{Species="Apple",Variety="Idared",Year="2028",Location="North",Status="Planned"};
                pear.Ripening=gala.Ripening=brae.Ripening=RipeningPeriod.Week(7,12);
                cox.Ripening=RipeningPeriod.Week(12,29);
                jazz.Ripening=RipeningPeriod.Week(1,3);
                plan.Ripening=RipeningPeriod.Week(7,11);
                var original=new[]{pear,gala,cherry,plan,jazz,cox,other,brae};
                store.Trees.AddRange(original);
                var ui=new App(store);
                var sort=ui.UI<ComboBox>("PlantSort");
                Func<Tree[],bool> order=items=>ui.list.Items.Cast<Row>().Select(r=>r.Data).SequenceEqual(items);
                Check(sort.SelectedIndex==0 && order(new[]{other,brae,cox,gala,plan,jazz,cherry,pear}),
                    "A-Z by English species including aliases, then case-insensitive variety");
                Func<string> cardPeriod=()=>ui.Text("RipeningValue").Text;
                Check(cardPeriod()=="" && ui.UI<Border>("RipeningFact").Visibility==Visibility.Collapsed,"card with no ripening period");
                ui.list.SelectedIndex=2;
                Check(cardPeriod()=="29 Dec – 4 Jan" && ui.UI<Border>("RipeningFact").Visibility==Visibility.Visible,"card shows full period across New Year");
                ui.list.SelectedIndex=3;
                Check(cardPeriod()=="12–18 Jul","switching plants refreshes ripening period without editing");
                sort.SelectedIndex=1;
                Check(order(new[]{plan,brae,gala,pear,other,cox,jazz,cherry}) && ui.current==gala &&
                    ((Row)ui.list.SelectedItem).Data==gala,"newest first, ties by A-Z, undated last, selection retained");
                sort.SelectedIndex=2;
                Check(order(new[]{cox,other,brae,gala,pear,plan,jazz,cherry}) && ui.current==gala,
                    "oldest first ignores month and day and keeps both undated plants last");
                sort.SelectedValue="Ripening";
                Check(order(new[]{jazz,plan,brae,gala,pear,cox,other,cherry}) && ui.current==gala,
                    "ripening by start including New Year, A-Z ties and missing periods last");
                Check(store.LoadPlantSort()=="Ripening" && new App(store).UI<ComboBox>("PlantSort").SelectedIndex==3,
                    "restore ripening order");
                sort.SelectedIndex=2;
                ui.Input("Search").Text="north";
                ui.Input("SpeciesFilter").Text="Apple";
                ui.Btn("Planted").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(order(new[]{cox,brae,gala,jazz}),"year sort stays active after filtering");
                sort.SelectedValue="Ripening";
                Check(order(new[]{jazz,brae,gala,cox}) && ui.current==gala && ui.Input("Search").Text=="north" &&
                    ui.Input("SpeciesFilter").Text=="Apple" && ui.filter=="Planted","ripening preserves search, filters and selection");
                sort.SelectedIndex=1;
                Check(order(new[]{brae,gala,cox,jazz}) && ui.Input("Search").Text=="north" &&
                    ui.Input("SpeciesFilter").Text=="Apple" && ui.filter=="Planted" && ui.current==gala &&
                    ((Row)ui.list.SelectedItem).Data==gala,"sorting preserves search, both filters and selected plant");
                sort.SelectedIndex=0;
                Check(order(new[]{brae,cox,gala,jazz}) && ui.current==gala && store.Trees.SequenceEqual(original),
                    "return to A-Z without changing the stored order");
                ui.Input("Search").Text="Gala";
                Check(order(new[]{gala}) && ui.plantSearchOpen && ui.Input("Search").Tag.ToString().Contains("Apple"),
                    "expanded search narrows multiple apples without losing the species filter");
                ui.Input("Search").Text="Anjou";
                Check(ui.list.Items.Count==0,"expanded search cannot leak a pear into the apples");
                ui.Btn("ExpandSearch").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(!ui.plantSearchOpen && ui.Input("SpeciesFilter").Text=="Apple" && ui.filter=="Planted" &&
                    order(new[]{other,brae,cox,gala,jazz}),"closing the lens restores all planted apples only");
                ui.Input("Search").Text="no match 913";
                sort.SelectedIndex=2;
                Check(ui.list.Items.Count==0 && ui.current==null,"sort an empty result without resetting search");
            }
            using(var reopened=new Store(folder)) {
                var sort=new App(reopened).UI<ComboBox>("PlantSort");
                Check((string)sort.SelectedValue=="Oldest","restore last sort even after an empty result");
                sort.SelectedValue="Newest";
                Check(reopened.LoadPlantSort()=="Newest","remember newest first immediately");
                sort.SelectedIndex=0;
                Check(reopened.LoadPlantSort()=="Alphabetical","remember a return to A-Z");
                File.WriteAllText(Path.Combine(folder,"plant-sort.txt"),"invalid");
                Check(new App(reopened).UI<ComboBox>("PlantSort").SelectedIndex==0,"invalid saved sort falls back to A-Z");
            }
        }
        static void CheckJournalBoundaries(string root)
        {
            string language=Lang.Code;
            string wrongPath=Path.Combine(root,"blocked-journal");
            string lockFile=Path.Combine(wrongPath,"session.lock");
            Directory.CreateDirectory(Path.Combine(wrongPath,"orchard.json"));
            try {
                foreach(string code in new[]{"sl","de","en"}) {
                    File.WriteAllText(Path.Combine(wrongPath,"language.txt"),code);
                    Lang.Code=Store.LoadLanguage(wrongPath);
                    bool denied=false;
                    try { using(new Store(wrongPath)) {} }
                    catch(UnauthorizedAccessException ex) { denied=ex.Message.Contains(Lang.T("Cannot read the garden file. Check its location and permissions.")); }
                    Check(denied && !File.Exists(lockFile),"inaccessible manifest cannot appear as an empty garden "+code);
                    File.WriteAllText(lockFile,"");
                    File.SetAttributes(lockFile,FileAttributes.ReadOnly);
                    denied=false;
                    try { using(new Store(wrongPath)) {} }
                    catch(UnauthorizedAccessException ex) { denied=ex.Message.Contains(Lang.T("Cannot write to the Data folder. Open the application from a writable folder.")); }
                    finally { File.SetAttributes(lockFile,FileAttributes.Normal); File.Delete(lockFile); }
                    Check(denied,"read-only session reports a writable folder requirement "+code);
                }
            } finally { Lang.Code=language; }
            string path=Path.Combine(root,"Žužemberk – Garten 2"),zip=Path.Combine(root,"Čist vrt.zip");
            string manifest=Path.Combine(path,"orchard.json");
            using(var journal=new Store(path)) {
                var plant=new Tree{Species="Apple",Variety="Beličnik",Notes="Ščuka",Ripening=RipeningPeriod.Week(12,29)};
                journal.Upsert(plant,new[]{@"..\references\fruit-icons\apple.png"});
                var current=journal.Trees.Single();
                bool lockedOut=false;
                try { using(new Store(path)) {} } catch(IOException) { lockedOut=true; }
                Check(lockedOut,"second writer cannot open the same garden");
                var before=File.ReadAllBytes(manifest);
                string photo=current.Photos.Single();
                bool refused=false;
                try { journal.Upsert(current,new[]{@"..\references\fruit-icons\pear.png","unsupported.txt"}); }
                catch(InvalidDataException) { refused=true; }
                Check(refused && current.Photos.Single()==photo && File.Exists(journal.Photo(photo)) &&
                    Directory.GetFiles(Path.Combine(path,"Photos")).Length==1 &&
                    File.ReadAllBytes(manifest).SequenceEqual(before),"failed photo edit keeps journal, references and photo bytes");
                string asset=Path.Combine(path,AssetResources.PackName);
                File.WriteAllText(asset,"preserve");
                refused=false;
                try { journal.Export(asset); } catch(InvalidDataException) { refused=true; }
                Check(refused && File.ReadAllText(asset)=="preserve","backup cannot replace the application image pack");
                var c=journal.Catalog;
                var sample=new Tree{Species="Apple",Variety="Beličnik",Notes="Ščuka"};
                Check(c.Matches(sample,"scuka Klarapfel"),"combined accent-free notes and cultivar alias");
                sample.Notes="Žužemberk";
                Check(c.Matches(sample,"zuzemberk") && !c.Matches(sample,"scuka"),"editing notes invalidates search cache");
                Check(Catalog.Fold("Beličnik\ud800")=="belicnik" && Catalog.Fold("\uffffŽ\udc00")=="z" &&
                    Catalog.Fold("🍏 Č")=="c","search tolerates truncated Unicode and preserves neighboring text");
                var group=new HarvestGroup(c,"Apple",new[]{current,new Tree{Species="Apple",Variety="Gala",Ripening=RipeningPeriod.Week(1,2)}});
                Check(group.SamePlants(0,0) && !group.SamePlants(0,1) && group.SamePlants(2,1) &&
                    !group.SamePlants(3,4) && !group.SamePlants(-1,0),"calendar detects membership changes across overlapping New Year periods");
                var duplicate=current.WithPhotos(current.Photos.ToList());
                duplicate.Id=current.Id.ToUpperInvariant();
                foreach(var invalid in new[]{duplicate,new Tree{Species="Pear",E=1e101,N=1e101}}) {
                    refused=false;
                    try { journal.Save(new System.Collections.Generic.List<Tree>{current,invalid}); }
                    catch(InvalidDataException) { refused=true; }
                    Check(refused && journal.Trees.Count==1 && File.ReadAllBytes(manifest).SequenceEqual(before),
                        "reject invalid grid or duplicated plant identity without writing "+invalid.Species);
                }
                using(var locked=File.Open(manifest,FileMode.Open,FileAccess.Read,FileShare.None)) {
                    refused=false;
                    try { journal.SetArchived(current,true); } catch(IOException) { refused=true; }
                    Check(refused && !journal.Trees.Single().Archived && !Directory.GetFiles(path,"*.tmp").Any(),
                        "locked manifest leaves archive state and journal unchanged");
                }
                journal.Export(zip);
                foreach(var key in new[]{"orchard.json","Photos/"+photo}) {
                    string broken=Path.Combine(root,"duplicate-"+Path.GetFileName(key)+".zip");
                    File.Copy(zip,broken);
                    using(var file=File.Open(broken,FileMode.Open,FileAccess.ReadWrite))
                    using(var archive=new ZipArchive(file,ZipArchiveMode.Update)) archive.CreateEntry(key);
                    refused=false;
                    try { journal.Restore(broken); } catch(InvalidDataException) { refused=true; }
                    Check(refused && File.ReadAllBytes(manifest).SequenceEqual(before) && File.Exists(journal.Photo(photo)) &&
                        !Directory.GetFiles(path,"Before restore*").Any(),"ambiguous backup rejected before writes "+key);
                }
            }
            using(var restored=new Store(Path.Combine(root,"Wiederherstellung č"))) {
                restored.Restore(zip);
                var t=restored.Trees.Single();
                Check(t.Variety=="Beličnik" && t.Notes=="Ščuka" && File.Exists(restored.Photo(t.Photos.Single())),
                    "restore a valid backup on paths with spaces and non-ASCII characters");
            }
        }
        static void CheckKiwiMigration(string root)
        {
            string path=Path.Combine(root,"kiwi-legacy"),zip=Path.Combine(root,"kiwi-legacy.zip");
            var old=new Tree{Species="Kiwi",Variety="Issai",Rootstock="Bruno",Notes="trellis",
                VarietyDescription="own description",Latitude=46.1,Longitude=14.5,Location="east"};
            using(var journal=new Store(path)) {
                journal.Upsert(old,new[]{@"..\references\fruit-icons\kiwi.png"});
                journal.Upsert(new Tree{Species="Kivi",Variety="Ananasnaya",Archived=true},new string[0]);
                journal.Upsert(new Tree{Species="Kiwi",Variety="Issai seedling"},new string[0]);
                journal.Export(zip);
            }
            foreach(bool restore in new[]{false,true})
            using(var journal=new Store(restore?Path.Combine(root,"kiwi-restored"):path)) {
                if(restore) journal.Restore(zip);
                var c=journal.Catalog;
                var plant=journal.Trees.Single(t=>t.Id==old.Id);
                Check(plant.Species=="Kiwiberry" && plant.Variety=="Issai" && plant.Rootstock=="Bruno" &&
                    plant.Location=="east" && plant.Latitude==46.1 && plant.Longitude==14.5 && plant.Notes=="trellis" &&
                    plant.VarietyDescription=="own description" && plant.Photos.SequenceEqual(old.Photos) &&
                    File.Exists(journal.Photo(plant.Photos.Single())) && c.PhotoFor(plant)[2]=="commons-33881169.jpg" &&
                    c.Filter(plant,"Kiwiberry") && !c.Filter(plant,"Kiwi") && plant.ForStorage().Species=="Kiwi" &&
                    journal.Trees.Single(t=>t.Archived).Species=="Kiwiberry" &&
                    journal.Trees.Single(t=>t.Variety=="Issai seedling").Species=="Kiwi",
                    "legacy kiwi journal preserves plants, photos and custom choices, restore="+restore);
                var editor=new App(journal);
                editor.Edit(plant);
                editor.Input("NotesInput").Text="Changed note";
                journal.Upsert(editor.Draft(),editor.paths);
                var updated=journal.Trees.Single(t=>t.Id==old.Id);
                Check(updated.ForStorage().Species=="Kiwi" && updated.Species=="Kiwiberry" &&
                    updated.Variety=="Issai" && updated.Notes=="Changed note" && updated.Photos.SequenceEqual(old.Photos),
                    "note-only edit preserves original species in legacy kiwi exports, restore="+restore);
                editor.Mode(false);
                editor.win.Close();
            }
        }
        static void CheckMalePollinators(string root)
        {
            using(var store=new Store(Path.Combine(root,"male-pollinators"))) {
                var oldDate=RipeningPeriod.Week(7,12);
                var male=new Tree{Species="Kiwiberry",Variety="Weiki M",Ripening=oldDate,Status="Planted"};
                var maleUndated=new Tree{Species="Kiwi",Variety="Tomuri",Status="Planted"};
                var malePlanned=new Tree{Species="Kiwiberry",Variety="Meader male",Status="Planned",Ripening=oldDate};
                var female=new Tree{Species="Kiwiberry",Variety="Weiki F",Ripening=oldDate,Status="Planted"};
                var undated=new Tree{Species="Apple",Variety="Burlat",Status="Planted"};
                var malePistachio=new Tree{Species="Pistachio",Variety="Peters",Ripening=oldDate,Status="Planted"};
                var maleSeaBuckthorn=new Tree{Species="Sea buckthorn",Variety="Pollmix 2",Ripening=oldDate,Status="Planted"};
                store.Trees.AddRange(new[]{male,maleUndated,malePlanned,female,undated,malePistachio,maleSeaBuckthorn});
                var ui=new App(store);
                Check(new[]{"Matua","Tomuri","Belen"}.All(v=>ui.catalog.IsMalePollinator("Kiwi",v)) &&
                    new[]{"Audrey","Meader M","Meader male","Weiki M","Bayern Kiwi male","74-52 M"}.All(v=>ui.catalog.IsMalePollinator("Kiwiberry",v)) &&
                    !ui.catalog.IsMalePollinator("Kiwiberry","Weiki F") && !ui.catalog.IsMalePollinator("Kiwiberry","Meader F") &&
                    !ui.catalog.IsMalePollinator("Kiwiberry","Issai") && !ui.catalog.IsMalePollinator("Kiwiberry","Ken's Red") &&
                    !ui.catalog.IsMalePollinator("Kiwiberry","Weiki") && !ui.catalog.IsMalePollinator("Apple","Tomuri") &&
                    !ui.catalog.IsMalePollinator("Kiwiberry","Weiki M test"),
                    "Only verified male selections and exact species-specific aliases are pollinators");
                Check(new[]{"Peters","Randy","Famoso","UC Westside","Tejon","Zarand","Pete 1 M","Askar","C-Especial","Egino","Chaparrillo","Guerrero","Mateur M","Nazar","02-18","A","Ask","B","C","Enk","M-11","M-2","M-25A","M-3","M-36","M-37","M-38","M-47","M-5","M-502","M-57","M-8","M-9","M-P3","M-P9","Túnez","Chico","Greco","M-999","Uygur","Atlı","Kaşka","Öztürk","C-16","K-13"}.All(v=>ui.catalog.IsMalePollinator("Pistachio",v)) &&
                    ui.catalog.IsMalePollinator("Pistachio","Peter") && ui.catalog.IsMalePollinator("Pistachio","Mateur male") &&
                    ui.catalog.IsMalePollinator("Pistachio","Pete 1 male") &&
                    !ui.catalog.IsMalePollinator("Pistachio","Mateur") && !ui.catalog.IsMalePollinator("Pistachio","Pete 1 F") &&
                    !ui.catalog.IsMalePollinator("Pistachio","Kerman") &&
                    ui.catalog.Search("Pecan","V","").All(o=>!ui.catalog.IsMalePollinator("Pecan",o.Name)),
                    "Pistachio male pollinizers correctly identified; female pistachios and pecans remain fruit-bearing");

                var pomologyRows=File.ReadLines(@"..\Catalog\pomology.tsv").Skip(1).Select(line=>line.Split('\t')).ToList();
                Check(pomologyRows.Count==2670 && pomologyRows.All(r=>r.Length==12 && r[4].StartsWith("https://pomology.eu/varieties/")) &&
                    pomologyRows.Select(r=>r[4]).Distinct().Count()==2670 &&
                    pomologyRows.Count(r=>r[11]=="New")==1990,
                    "Pomology public profiles are unique, attributed and deduplicated");
                var grapeOptions=ui.catalog.Search("Grapevine","V","");
                Check(grapeOptions.Count==189 && grapeOptions.All(o=>o.GrapeUse!="" && o.GrapeUseSource!="") &&
                    ui.catalog.StoredFruit(Lang.Fruit("Table grape"))=="Table grape" &&
                    ui.catalog.Icon("Grapevine")=="grape" &&
                    ui.catalog.Search("Grapevine","R","").Select(o=>o.Name).SequenceEqual(ui.catalog.Search("Table grape","R","").Select(o=>o.Name)),
                    "Unified grapevine keeps the stable table-grape key, all 189 cultivars and existing rootstocks");
                Check(grapeOptions.Single(o=>o.Name=="Cardinal").MatchesGrapeUse("T") &&
                    !grapeOptions.Single(o=>o.Name=="Cardinal").MatchesGrapeUse("W") &&
                    grapeOptions.Single(o=>o.Name=="Cabernet Sauvignon").MatchesGrapeUse("W") &&
                    !grapeOptions.Single(o=>o.Name=="Cabernet Sauvignon").MatchesGrapeUse("T") &&
                    new[]{"T","W","B"}.All(f=>grapeOptions.Single(o=>o.Name=="Sultanina").MatchesGrapeUse(f)),
                    "Table, wine and dual grape use filters preserve one choice per cultivar");
                var nurseryGrapes=File.ReadLines(@"..\Catalog\entries.tsv").Skip(1).Select(line=>line.Split('\t'))
                    .Where(r=>r[4]=="SAD_OFFER").ToList();
                Check(nurseryGrapes.Count==15 && nurseryGrapes.Select(r=>r[2]).Distinct().Count()==15 &&
                    nurseryGrapes.All(r=>grapeOptions.Any(o=>o.Name==r[2] && o.MatchesGrapeUse("T")) &&
                        ui.catalog.Describe("Table grape",r[2]).Any(n=>n.SourceUrl!=null)),
                    "All 15 missing nursery grape cultivars have one sourced entry and a table-use classification");
                Check(ui.catalog.Search("Table grape","V","Alphonse Lavallee").Any(o=>o.Name=="Ribier") &&
                    ui.catalog.Search("Table grape","V","Kardinal").Any(o=>o.Name=="Cardinal") &&
                    ui.catalog.Search("Table grape","V","Poloskei Muskotaly").Any(o=>o.Name=="Pološki muškat") &&
                    ui.catalog.Search("Table grape","V","Teréz").Any(o=>o.Name=="Tereza") &&
                    ui.catalog.Search("Table grape","V","Muškat New York").Any(o=>o.Name=="New York Muscat") &&
                    ui.catalog.SexFor("Table grape","Talisman")=="F",
                    "Nursery aliases resolve to distinct canonical cultivars and Talisman has documented female flowers");
                Check(new[]{"Teran","Teranovka","Terrano"}.All(alias=>
                    ui.catalog.Search("Table grape","V",alias).Any(o=>o.Name=="Refošk") &&
                    ui.catalog.Describe("Table grape",alias).Any(n=>n.SourceUrl=="https://pisrs.si/api/datoteke/integracije/351458733")) &&
                    grapeOptions.Count(o=>o.Name=="Refošk" || o.Name=="Teran" || o.Name=="Terrano" || o.Name=="Teranovka")==1,
                    "Refošk aliases resolve to one canonical variety with its regional classification");
                var regionalGrapes=File.ReadLines(@"..\Catalog\entries.tsv").Skip(1).Select(line=>line.Split('\t'))
                    .Where(r=>r[4]=="RAJ2021").ToList();
                Check(regionalGrapes.Count==60 && regionalGrapes.Select(r=>r[2]).Distinct().Count()==60 &&
                    regionalGrapes.All(r=>grapeOptions.Any(o=>o.Name==r[2] && o.MatchesGrapeUse("W") && o.Source.Contains("Slovenian vine selection")) &&
                        ui.catalog.Describe("Table grape",r[2]).Any(n=>n.SourceUrl=="https://pisrs.si/api/datoteke/integracije/351458733")),
                    "All 60 Slovenian appendix cultivars are sourced, searchable wine or dual-use choices with regional notes");
                Check(ui.catalog.Search("Table grape","V","Chasselas").Any(o=>o.Name=="Bela žlahtnina") &&
                    ui.catalog.Search("Table grape","V","Chasselas Rose").Any(o=>o.Name=="Rdeča žlahtnina") &&
                    ui.catalog.Search("Table grape","V","Rumeni muškat").Count(o=>o.Name.StartsWith("Rumeni muškat ("))==2 &&
                    ui.catalog.Describe("Table grape","Rumeni muškat").Any(n=>n.Edition==2026) &&
                    ui.catalog.Describe("Table grape","Muscat Blanc à Petits Grains").Any(n=>n.SourceUrl=="https://pisrs.si/api/datoteke/integracije/351458733") &&
                    ui.catalog.SexFor("Table grape","Cipro")=="F" && ui.catalog.SexFor("Table grape","Pikolit")=="F",
                    "Distinct white and red Chasselas and two yellow Muscats retain legacy identity; female grapes documented");
                ui.Input("SpeciesInput").Text=Lang.Fruit("Table grape");
                var usage=ui.UI<ComboBox>("GrapeUsageFilter");
                Check(usage.Items.Count==4 && usage.SelectedValue.Equals("A"),"Compact grape-use selector has four options and starts with All");
                usage.SelectedValue="W";
                Check(ui.grapeFilter=="W" && ui.UI<StackPanel>("GrapeUsageSection").Visibility==Visibility.Visible &&
                    ui.boxes[2].Suggestions("").Any(o=>o.Name=="Cabernet Sauvignon") &&
                    !ui.boxes[2].Suggestions("").Any(o=>o.Name=="Cardinal") &&
                    ui.boxes[2].Suggestions("").Any(o=>o.Name=="Sultanina"),"Grape usage filter in Add/Edit variety picker");
                ui.Input("SpeciesInput").Text="Apple";
                Check(ui.UI<StackPanel>("GrapeUsageSection").Visibility==Visibility.Collapsed && ui.grapeFilter=="" && Equals(usage.SelectedValue,"A"),
                    "Changing species resets and hides grape-only filter");
                ui.Input("SpeciesInput").Clear();
                Check(pomologyRows.Where(r=>r[11]=="New" || r[11]=="Match").All(r=>
                    ui.catalog.Search(r[0],"V",r[1]).Any(o=>o.Name==r[1] && o.Source.Contains("Pomology.eu")) && ui.catalog.Search(r[0],"V",r[2]).Any(o=>o.Name==r[1])),
                    "Every named Pomology record resolves to a sourced catalog entry");
                Check(ui.catalog.Search("Fig","V","3 N Prato").Any(o=>o.Name=="3 N Prato") &&
                    ui.catalog.Search("Fig","V","Tres Num Prato 1").Any(o=>o.Name=="3 N Prato") &&
                    ui.catalog.Search("Apple","V","Reine des Reinettes").Any(o=>o.Name=="Zlata parmena") &&
                    ui.catalog.Search("Table grape","V","Cardinal").Any(o=>o.Name=="Cardinal") &&
                    ui.catalog.Search("Bilberry","V","").Count==0,
                    "Pomology synonyms, distinct cultivars and species-only records");
                Check(ui.catalog.SexFor("Kiwi","Atlas")=="M" && ui.catalog.IsMalePollinator("Kiwi","Atlas") &&
                    ui.catalog.SexFor("Kiwi","Chieftain")=="M" && ui.catalog.IsMalePollinator("Kiwi","Chieftain") &&
                    ui.catalog.SexFor("Kiwi","ZESY002")=="F" && ui.catalog.SexFor("Kiwiberry","Hortgem Tahi")=="F" && ui.catalog.SexFor("Table grape","Allison")=="",
                    "Added kiwi sex and pollinator metadata");

                var sexRows=File.ReadLines(@"..\Catalog\entries.tsv").Skip(1).Select(line=>line.Split('\t'))
                    .Where(r=>r.Length>11 && CultivarSex.Valid(r[10])).ToList();
                Check(sexRows.Count==292 && sexRows.Count(r=>r[10]=="M")==67 && sexRows.Count(r=>r[10]=="F")==193 &&
                    sexRows.Count(r=>r[10]=="B")==28 && sexRows.Count(r=>r[10]=="B?")==1 &&
                    sexRows.Count(r=>r[10]=="F?")==2 && sexRows.Count(r=>r[10]=="U")==1 &&
                    sexRows.Select(r=>r[0]+"/"+r[2]).Distinct().Count()==290 &&
                    sexRows.All(r=>ui.catalog.SexFor(r[0],r[2])==r[10] && r[11].StartsWith("https://")),
                    "All 292 reproductive classifications retain exact canonical identity and HTTPS evidence");
                Check(ui.catalog.Search("Kiwi","V","").Count==20 && ui.catalog.Search("Kiwi","V","").All(o=>o.Sex!="") &&
                    ui.catalog.Search("Kiwiberry","V","").Count==32 && ui.catalog.Search("Kiwiberry","V","").All(o=>o.Sex!=""),
                    "All 52 kiwi and kiwiberry choices have a documented or explicitly uncertain classification");
                Check(new[]{"Issai","Ananasnaya"}.All(n=>!ui.catalog.Search("Kiwi","V",n).Any() &&
                    ui.catalog.Search("Kiwiberry","V",n).Count(o=>o.Name==n)==1),
                    "Issai and Ananasnaya are only offered under kiwiberry");
                Check(ui.catalog.SexFor("Kiwi","Jenny")=="B" && ui.catalog.SexFor("Kiwiberry","Kokuwa")=="B?" &&
                    ui.catalog.SexFor("Kiwiberry","Clamony")=="F?" && ui.catalog.SexFor("Kiwiberry","Mykros")=="U" &&
                    CultivarSex.Glyph("B",false)=="\u26A5" && CultivarSex.Glyph("F?",false)=="\u2640?" && CultivarSex.Glyph("U",false)=="?",
                    "Bisexual, probable and unknown classifications have distinct glyphs");
                Check(sexRows.Count(r=>r.Length>13 && r[12]=="P" && r[13].StartsWith("https://"))==21 &&
                    ui.catalog.ParthenocarpyFor("Kiwi","Jenny") &&
                    new[]{"Issai","Kokuwa","Vitikiwi","Hokey Pokey"}.All(v=>ui.catalog.ParthenocarpyFor("Kiwiberry",v)) &&
                    !ui.catalog.ParthenocarpyFor("Kiwiberry","Weiki M") && !ui.catalog.ParthenocarpyFor("Apple","Issai") &&
                    !ui.catalog.ParthenocarpyFor("Carob","Mollar 1"),
                    "Parthenocarpy is separate, source-linked and never inferred from bisexuality");
                var persimmons=ui.catalog.Search("Persimmon","V","");
                Check(persimmons.Count==15 && persimmons.All(o=>o.Sex!="" && o.Parthenocarpic) &&
                    new[]{"Fuji","Fuyu","Suruga","Jiro","Jiro C-24276","Hachiya","Amankaki","Tone Wase","Triumph","Rojo Brillante","Kaki Tipo"}.All(v=>ui.catalog.SexFor("Persimmon",v)=="F") &&
                    new[]{"Cioccolatino","Vaniglia","Meader"}.All(v=>ui.catalog.SexFor("Persimmon",v)=="B") &&
                    ui.catalog.SexFor("Persimmon","Vaniglia di Misilmeri")=="F?",
                    "All 15 persimmon cultivars have distinct sourced reproductive metadata");
                Check(ui.catalog.Search("Persimmon","V","Cioccolatino").Single().Name=="Cioccolatino" && ui.catalog.Search("Persimmon","V","Čokolatino").Single().Name=="Cioccolatino" && ui.catalog.Search("Persimmon","V","cokolatino").Single().Name=="Cioccolatino" && ui.catalog.SexFor("Persimmon","Čokolatino")=="B" && ui.catalog.ParthenocarpyFor("Persimmon","Čokolatino") &&
                    ui.catalog.SexFor("Persimmon","Cioccolatino")=="B" && ui.catalog.ParthenocarpyFor("Persimmon","Cioccolatino") &&
                    ui.catalog.Search("Persimmon","V","Meader").Single().Name=="Meader" &&
                    ui.catalog.SexFor("Kiwiberry","Meader female")=="F" &&
                    !ui.catalog.IsMalePollinator("Persimmon","Cioccolatino") &&
                    !ui.catalog.IsMalePollinator("Persimmon","Vaniglia"),
                    "Persimmon aliases, species isolation and fruit-bearing pollinizers");
                Check(new[]{"Kaki Tipo","Rojo Brillante","Triumph","Vaniglia di Misilmeri","Fuyu","Jiro","Hachiya","Cioccolatino","Suruga","Meader"}
                    .All(v=>persimmons.Single(p=>p.Name==v).Source.Contains("Pomology.eu")),
                    "Every Pomology.eu persimmon profile has catalog attribution without duplicates");
                Check(new[]{"Fuyu","Suruga","Meader","Vaniglia di Misilmeri","Cioccolatino"}
                    .All(v=>ui.catalog.Describe("Persimmon",v).Any(n=>n.SourceUrl.StartsWith("https://pomology.eu/"))),
                    "New persimmon profiles have source-linked descriptions");
                var bothRow=ui.catalog.PlantRow(new Tree{Species="Kiwi",Variety="Jenny"});
                Check(bothRow.SexGlyph==" \u26A5" && bothRow.ParthenocarpyGlyph==" P" && bothRow.VarietyLabel=="Jenny",
                    "List displays combined symbol and separate P with unchanged cultivar");
                Check(ui.catalog.SexFor("Sea buckthorn","Pollmix II")=="M" &&
                    ui.catalog.SexFor("Sea buckthorn","Leikora")=="F" &&
                    ui.catalog.SexFor("Pistachio","Mateur male")=="M" && ui.catalog.SexFor("Pistachio","Mateur")=="F" &&
                    ui.catalog.SexFor("Kiwiberry","Meader female")=="F" &&
                    ui.catalog.SexFor("Kiwiberry","Weiki")=="" && ui.catalog.SexFor("Kiwiberry","Issai")=="F" &&
                    ui.catalog.SexFor("Kiwiberry","Weiki M test")=="" && ui.catalog.SexFor("Apple","Weiki M")=="" &&
                    ui.catalog.SexFor("Carob","Mollar 1")=="B" && ui.catalog.SexFor("Carob","Mollar")=="F" &&
                    new[]{"Mulberry","Fig","Pecan"}.All(s=>ui.catalog.Search(s,"V","").All(o=>o.Sex=="")),
                    "Exact aliases display explicit sex; excluded and ambiguous entries remain unmarked");
                var conflicted=new Suggestion("Conflict");
                conflicted.RecordSex("M","https://example.com/m");
                conflicted.RecordSex("F","https://example.com/f");
                Check(conflicted.Sex=="" && conflicted.SexGlyph=="","Conflicting sex evidence does not choose a symbol");
                var maleRow=ui.catalog.PlantRow(male);
                var femaleRow=ui.catalog.PlantRow(female);
                Check(maleRow.Icon=="kiwiberry-male" && femaleRow.Icon=="kiwiberry-blush" &&
                    ui.catalog.PlantRow(maleUndated).Icon=="kiwi-male","male kiwi list icons are distinct from fruit");
                Check(maleRow.SexGlyph==" \u2642" && femaleRow.SexGlyph==" \u2640" &&
                    maleRow.VarietyLabel=="Weiki M" && femaleRow.VarietyLabel=="Weiki F" &&
                    ui.catalog.PlantRow(undated).SexGlyph=="","List shows display-only symbols and no suffix on unverified variety");
                ui.Refresh(female.Id);
                Check(ui.Text("Kind").Inlines.OfType<System.Windows.Documents.Run>().Any(r=>r.Text==" \u2640") &&
                    female.Variety=="Weiki F" && female.Ripening.HasValue,"Female card shows glyph without altering cultivar or date");
                ui.Refresh(male.Id);
                Check(ui.headerSpeciesId=="kiwiberry-male","saved male kiwiberry uses the flower header");
                Check(ui.Text("Kind").Inlines.OfType<System.Windows.Documents.Run>().Any(r=>r.Text==" \u2642"),
                    "Male card shows separate gender glyph");
                Check(ui.Text("RipeningValue").Text==Lang.T("Pollinator") && ui.UI<Border>("RipeningFact").Visibility==Visibility.Visible &&
                    male.Ripening.HasValue,"Legacy male plant card hides old date without modifying the record");
                ui.Edit(male);
                foreach(var language in new[]{"sl|Opraševalec","de|Befruchter","en|Pollinator"}) {
                    var fields=language.Split('|');
                    ui.ChangeLanguage(fields[0]);
                    string sexLabel=fields[0]=="sl"?"Moška sorta":fields[0]=="de"?"Männliche Sorte":"Male cultivar";
                    Check((string)ui.UI<Border>("DraftImage").Tag=="kiwiberry-male" &&
                        ui.catalog.Icon(Lang.Fruit("Kiwi"),"Belen")=="kiwi-male" &&
                        ui.catalog.Icon(Lang.Fruit("Kiwiberry"),"Bayern Kiwi male")=="kiwiberry-male",
                        "localized pollinator preview and aliases "+fields[0]);
                    Check(new[]{"Actinidia chinensis","Actinidia deliciosa","Actinidia spp."}.All(q=>
                        ui.catalog.Search("","S",q).Single().ScientificName=="Actinidia chinensis" &&
                        ui.catalog.Matches(new Tree{Species="Kiwi",Variety="Hayward"},q)) &&
                        ui.catalog.Search("","S","Actinidia arguta").Single().Name=="Kiwiberry",
                        "botanical kiwi search "+fields[0]);
                    foreach(var name in new[]{"Jinyan","Issai","Ken's Red","Bingo"}) {
                        var notes=ui.catalog.Describe(name=="Jinyan"?"Kiwi":"Kiwiberry",name).ToList();
                        var cross=notes.Single(n=>n.IsParentage);
                        Check(notes.Any(n=>!n.IsParentage) && cross.SourceUrl.StartsWith("https://") &&
                            cross.DisplaySummary.Contains(" × ") && cross.DisplaySummary.StartsWith(
                            fields[0]=="sl"?"Medvrstno":fields[0]=="de"?"Interspezifische":"Reported"),
                            "localized kiwi parentage and original description "+fields[0]+" "+name);
                    }
                    Check(ui.boxes[2].SexBadge.Text=="\u2642" && ui.boxes[2].SexBadge.Visibility==Visibility.Visible &&
                        (string)ui.boxes[2].SexBadge.ToolTip==sexLabel &&
                        ui.Input("VarietyInput").Text=="Weiki M" && ui.Draft().Variety=="Weiki M",
                        "Edit sex indicator is localized and display-only "+fields[0]);
                    if(fields[0]=="sl") {
                        Check(Lang.Fruit("Kiwiberry")=="Bavarski kivi" && Lang.Fruit("Mini kivi")=="Bavarski kivi" &&
                            ui.Input("SpeciesInput").Text=="Bavarski kivi" && ui.Draft().Species=="Kiwiberry" &&
                            ui.catalog.StoredFruit("Bavarski kivi")=="Kiwiberry" &&
                            ui.catalog.Search("","S","Bavarski kivi").Single().Name=="Kiwiberry" &&
                            ui.catalog.Search("","S","Mini kivi").Single().Name=="Kiwiberry" &&
                            ui.catalog.Filter("Mini kivi","Bavarski kivi") &&
                            ui.catalog.IsMalePollinator("Bavarski kivi","Weiki M"),
                            "Bavarski kivi localization, legacy alias, stable identity and pollinator");
                        Check(Lang.Fruit("Cornelian cherry")=="Rumeni dren" &&
                            Lang.Fruit("Debeloplodni dren")=="Rumeni dren" &&
                            ui.catalog.StoredFruit("Rumeni dren")=="Cornelian cherry" &&
                            ui.catalog.Search("","S","Rumeni dren").Single().Name=="Cornelian cherry" &&
                            ui.catalog.Search("","S","Debeloplodni dren").Single().Name=="Cornelian cherry" &&
                            ui.catalog.Filter("Debeloplodni dren","Rumeni dren") &&
                            ui.catalog.Describe("Rumeni dren","Jolico").Any(),
                            "Rumeni dren localization, legacy alias and cultivar identity");
                        Check(Lang.Fruit("Cherry plum")=="Mirabolana" &&
                            Lang.Fruit("Češnjeva sliva")=="Mirabolana" &&
                            ui.catalog.StoredFruit("Mirabolana")=="Cherry plum" &&
                            ui.catalog.Search("","S","Mirabolana").Single().Name=="Cherry plum" &&
                            ui.catalog.Search("","S","cesnjeva sliva").Single().Name=="Cherry plum" &&
                            ui.catalog.Filter("Češnjeva sliva","Mirabolana") &&
                            ui.catalog.Icon("Mirabolana")=="cherry-plum",
                            "Mirabolana localization, legacy alias and stable species identity");
                    }
                    Check(!ui.Btn("PickRipening").IsEnabled && (string)ui.Btn("PickRipening").Content==fields[1] &&
                        !ui.Draft().Ripening.HasValue && ui.MayDiscard(),"Pollinator field in "+fields[0]);
                    ui.Btn("PickRipening").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(ui.UI<Grid>("RipeningPanel").Visibility!=Visibility.Visible,"Disabled picker cannot open "+fields[0]);
                }
                ui.Input("VarietyInput").Text="Weiki F";
                var choice=ui.boxes[2].Suggestions("Weiki F").Single(x=>x.Name=="Weiki F");
                Check(choice.SexGlyph==" \u2640" && choice.ChoiceTitle=="Weiki F" &&
                    choice.SexSource.StartsWith("https://") && ui.boxes[2].SexBadge.Text=="\u2640" &&
                    ui.Draft().Variety=="Weiki F","Female suggestion and edit indicator preserve exact cultivar");
                var bothChoice=ui.catalog.Search("Kiwi","V","Jenny").Single(x=>x.Name=="Jenny");
                Check(bothChoice.SexGlyph==" \u26A5" && bothChoice.ParthenocarpyGlyph==" P" && bothChoice.ChoiceTitle=="Jenny",
                    "Suggestion combined sex and P stay separate from cultivar name");
                ui.Input("SpeciesInput").Text="Kiwi";
                ui.Input("VarietyInput").Text="Jenny";
                Check(ui.boxes[2].SexBadge.Text=="\u26A5" && ui.boxes[2].SexBadge.Foreground is LinearGradientBrush &&
                    ui.boxes[2].ParthenoBadge.Visibility==Visibility.Visible && ui.Draft().Variety=="Jenny" &&
                    ui.Btn("PickRipening").IsEnabled, "Edit combined sex gradient and separate P keep fruit-bearing dates enabled");
                foreach(var color in new[]{ColorPalette.MossyMidnight,ColorPalette.CharcoalGrove,ColorPalette.DaylightBlaze}) {
                    ui.theme.Apply(color);
                    var bothBrush=(LinearGradientBrush)ui.boxes[2].SexBadge.Foreground;
                    Check(bothBrush==ui.theme.Resources["BothSex"] &&
                        bothBrush.GradientStops.First().Color==ui.theme["FemaleSex"].Color &&
                        bothBrush.GradientStops.Last().Color==ui.theme["MaleSex"].Color,
                        "Combined symbol preserves both colors in "+color);
                }
                ui.Input("SpeciesInput").Text="Kiwiberry";
                ui.Input("VarietyInput").Text="Kokuwa";
                Check(ui.boxes[2].SexBadge.Text=="\u26A5?" && ui.boxes[2].ParthenoBadge.Visibility==Visibility.Visible,
                    "Uncertain bisexual claim visibly marked separately from proven parthenocarpy");
                ui.Input("VarietyInput").Text="Weiki F";
                Check(ui.boxes[2].SexBadge.Text=="\u2640" && ui.boxes[2].ParthenoBadge.Visibility==Visibility.Collapsed,
                    "Selecting another variety removes P without changing its sex");
                foreach(var palette in new[]{ColorPalette.MossyMidnight,ColorPalette.CharcoalGrove,ColorPalette.DaylightBlaze}) {
                    ui.theme.Apply(palette);
                    Check(ui.boxes[2].SexBadge.Foreground==ui.theme.Resources["FemaleSex"] &&
                        ui.theme["FemaleSex"].Color!=ui.theme["MaleSex"].Color,"Sex indicator uses contrasting live palette "+palette);
                }
                Check(ui.Btn("PickRipening").IsEnabled && !ui.Draft().Ripening.HasValue,"Switch to fruiting variety re-enables date without resurrecting legacy male date");
                ui.SetRipening(oldDate);
                ui.boxes[2].Accept(ui.boxes[2].Suggestions("Weiki M").Single(x=>x.Name=="Weiki M"));
                Check(!ui.Btn("PickRipening").IsEnabled && !ui.Draft().Ripening.HasValue,"Selecting male cultivar disables existing draft period");
                ui.Input("VarietyInput").Text="Weiki F";
                Check(ui.Btn("PickRipening").IsEnabled && ui.Draft().Ripening.Value.Equals(oldDate),"Changing back before saving preserves the unsaved fruiting date");
                ui.Input("VarietyInput").Text="Weiki M";
                ui.Input("SpeciesInput").Text="Apple";
                Check(ui.boxes[2].SexBadge.Visibility==Visibility.Collapsed && ui.boxes[2].SexBadge.Text=="",
                    "Changing species clears unverified edit sex badge");
                Check(ui.Btn("PickRipening").IsEnabled,"Identical text in a different species is not a male match");
                ui.Input("SpeciesInput").Text="Kiwiberry";
                Check(!ui.Btn("PickRipening").IsEnabled,"Returning to kiwi species restores role restriction");
                store.Upsert(ui.Draft(),ui.paths);
                ui.Mode(false);
                Check(!store.Trees.Single(t=>t.Id==male.Id).Ripening.HasValue,"Saving male cultivar clears its invalid date");
                ui.Refresh(malePistachio.Id);
                Check(ui.Text("RipeningValue").Text==Lang.T("Pollinator"),"Pistachio male card hides its legacy ripening date");
                ui.Edit(malePistachio);
                Check(!ui.Btn("PickRipening").IsEnabled && !ui.Draft().Ripening.HasValue,"Pistachio male ripening input disabled");
                ui.Mode(false);
                ui.ShowHarvest();
                ui.UI<CheckBox>("ShowPlannedHarvest").IsChecked=true;
                foreach(HarvestMode mode in Enum.GetValues(typeof(HarvestMode))) {
                    ui.ChangeHarvestMode(mode);
                    Check(ui.inspectedHarvest!=null && ui.inspectedHarvest.Plants.Length==1 &&
                        ui.inspectedHarvest.Plants[0].Id==female.Id &&
                        ui.UI<Panel>("UndatedRows").Children.OfType<Grid>().Count(g=>g.Tag is Tree)==1 &&
                        ui.UI<Panel>("UndatedRows").Children.OfType<Grid>().Single(g=>g.Tag is Tree).Tag==undated &&
                        ui.HarvestCountText().Contains("1 of 2"),
                        "Pollinators excluded from dated and undated calendar and counts "+mode);
                    ui.InspectDay(oldDate.Start,false);
                    Check(ui.UI<WrapPanel>("SummaryPlants").Children.OfType<Button>().All(b=>((Tree)b.Tag).Id==female.Id),
                        "No male entries in day summary "+mode);
                }
                store.Trees.RemoveAll(t=>!ui.catalog.IsMalePollinator(t));
                ui.RenderHarvest();
                Check(ui.inspectedHarvest==null && ui.Text("UndatedCount").Text=="0" &&
                    ui.Text("HarvestEmpty").Text==Lang.T("No fruit-bearing plants in the calendar."),
                    "Calendar with only male pollinators has meaningful empty state");
            }
        }
        static void CheckPlannedBands(string root)
        {
            using(var store=new Store(Path.Combine(root,"planned-bands"))) {
                store.Trees.Add(new Tree{Species="Apple",Variety="Gala",Status="Planted",Ripening=RipeningPeriod.Week(7,1)});
                store.Trees.Add(new Tree{Species="Apple",Variety="Alba",Status="Planned",Ripening=RipeningPeriod.Week(7,5)});
                store.Trees.Add(new Tree{Species="Apple",Variety="Ontario",Status="Planned",Ripening=RipeningPeriod.Week(7,9)});
                var ui=new App(store);
                ui.ShowHarvest();
                foreach(var language in new[]{"sl","de","en"}) {
                    ui.ChangeLanguage(language);
                    foreach(HarvestMode mode in Enum.GetValues(typeof(HarvestMode))) {
                        ui.ChangeHarvestMode(mode);
                        var legend=ui.UI<StackPanel>("HarvestLegend");
                        var controls=(DockPanel)legend.Parent;
                        controls.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
                        Check(legend.Children.Count==4 && ui.Text("HarvestPlantedLabel").Text==Lang.T("Ripening of planted plants") &&
                            ui.Text("HarvestPlannedLabel").Text==Lang.T("Ripening of planned plants") &&
                            controls.DesiredSize.Width<=750,"two legend entries and controls fit "+language+" "+mode+" "+controls.DesiredSize.Width);
                    }
                }
                foreach(ColorPalette palette in Enum.GetValues(typeof(ColorPalette))) {
                    ui.UI<RadioButton>(palette.ToString()).IsChecked=true;
                    foreach(HarvestMode mode in Enum.GetValues(typeof(HarvestMode))) {
                        ui.ChangeHarvestMode(mode);
                        var rows=ui.UI<StackPanel>("HarvestRows").Children;
                        HarvestTimeline bar;
                        if(mode==HarvestMode.Individual)
                            bar=rows.OfType<Grid>().First(r=>r.Tag is Tree && ((Tree)r.Tag).Status=="Planned").Children.OfType<HarvestTimeline>().Single();
                        else if(mode==HarvestMode.Species)
                            bar=((Grid)rows.OfType<System.Windows.Controls.Primitives.ToggleButton>().Single().Content).Children.OfType<HarvestTimeline>().Single();
                        else bar=ui.UI<StackPanel>("SummaryTimeline").Children.OfType<HarvestTimeline>().Last();
                        int width=366*4,height=(int)bar.Height;
                        bar.Measure(new Size(width,height));
                        bar.Arrange(new Rect(0,0,width,height));
                        var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
                        bitmap.Render(bar);
                        Func<int,int,Color> sample=(day,offset)=>{
                            var pixel=new byte[4];
                            bitmap.CopyPixels(new Int32Rect(4*RipeningPeriod.Index(7,day)+2,height/2+offset,1,1),pixel,4,0);
                            return Color.FromRgb(pixel[2],pixel[1],pixel[0]);
                        };
                        var amber=ui.theme["HarvestPlanned"].Color;
                        Check(((SolidColorBrush)ui.UI<Border>("HarvestPlannedSwatch").Background).Color==amber &&
                            sample(8,0)==amber,"rendered planned band matches legend "+mode+" "+palette);
                        if(mode!=HarvestMode.Individual) {
                            var olive=Color.FromRgb(0x89,0x8D,0x4A);
                            Check(sample(4,0)==ui.theme["HarvestActive"].Color &&
                                Enumerable.Range(5,3).All(d=>sample(d,-5)==olive && sample(d,0)==olive && sample(d,5)==olive) &&
                                sample(10,-4)==ui.theme["HarvestPlannedOverlap"].Color && sample(13,0)==amber,
                                "solid olive only on shared dates with original colours on either side "+mode+" "+palette);
                        } else Check(sample(6,0)==amber,"individual planned band stays amber "+palette);
                    }
                }
            }
        }

        static void CheckHarvestCursor(App ui)
        {
            var plot=ui.UI<Grid>("HarvestPlot");
            var marker=ui.UI<Grid>("HarvestMarker");
            var scale=ui.harvestScale;
            var hint=ui.Text("HarvestPinHint");
            Check(hint.Visibility==Visibility.Visible && hint.Text.Contains("Esc"),
                "pin and Esc instructions appear above the timeline: "+ui.harvestMode);
            foreach(int width in new[]{820,1536}) {
                plot.Measure(new Size(width,Double.PositiveInfinity));
                plot.Arrange(new Rect(0,0,width,plot.DesiredSize.Height));
                plot.UpdateLayout();
                var origin=scale.TranslatePoint(new Point(0,scale.ActualHeight),plot);
                Func<int,double> x=day=>origin.X+(day+.5)*scale.ActualWidth/RipeningPeriod.Days;
                Check(ui.DayInPlot(new Point(x(0),origin.Y+1))==0 &&
                    ui.DayInPlot(new Point(x(365),plot.ActualHeight-1))==365 &&
                    ui.DayInPlot(new Point(x(0),origin.Y-1))==-1 &&
                    ui.DayInPlot(new Point(origin.X-1,origin.Y+1))==-1,
                    "cursor covers only dated tracks from January to December: "+ui.harvestMode+" "+width);
                int july=RipeningPeriod.Index(7,13);
                ui.InspectPosition(new Point(x(july),plot.ActualHeight-4),true);
                plot.UpdateLayout();
                Check(ui.Text("SummaryDate").Text=="13 Jul" && ui.UI<WrapPanel>("SummaryPlants").Children.Count>=2 &&
                    Math.Abs(marker.TranslatePoint(new Point(5,0),plot).X-x(july))<1 &&
                    Math.Abs(marker.ActualHeight+origin.Y-plot.ActualHeight)<1 && !marker.IsHitTestVisible,
                    "marker, date and plants align across rows: "+ui.harvestMode+" "+width);
                var compactItem=(StackPanel)ui.UI<WrapPanel>("SummaryPlants").Children.OfType<Button>().First().Content;
                Check(ui.UI<WrapPanel>("SummaryPlants").MinHeight==26 && ui.Text("SummaryDate").FontSize==11.5 &&
                    compactItem.Children.OfType<Image>().Single().Height==20 &&
                    compactItem.Children.OfType<TextBlock>().Single().FontSize==11.5,
                    "pinned day summary remains visually smaller than the main chart");
                Check(ui.UI<DockPanel>("SummaryCentered").HorizontalAlignment==HorizontalAlignment.Stretch&&ui.UI<WrapPanel>("SummaryPlants").HorizontalAlignment==HorizontalAlignment.Left&&
                    ui.Text("SummaryDate").VerticalAlignment==VerticalAlignment.Center,
                    "pinned date and plant links stay left and vertically centered");
                Check(ui.UI<DockPanel>("SummaryCentered").Margin.Top==11 && ui.UI<DockPanel>("SummaryCentered").Margin.Bottom==3 &&
                    ui.Text("SummaryDate").Margin.Right==12,"summary has balanced spacing and a readable date gap");
                var gap=new Point(x(RipeningPeriod.Index(2,29)),origin.Y+5);
                ui.InspectPosition(gap,false);
                Check(ui.TableDayPinned && ui.Text("SummaryDate").Text=="13 Jul" &&
                    Math.Abs(marker.TranslatePoint(new Point(5,0),plot).X-x(july))<1 &&
                    ui.UI<WrapPanel>("SummaryPlants").Children.Count>=2,
                    "moving the pointer keeps the clicked date, line and plant list pinned");
                ui.InspectPosition(gap,true);
                Check(ui.Text("SummaryDate").Text=="29 Feb" && ui.TableDayPinned,"click moves table pin to a day with no harvest");
                var anchor=new Point(x(july),origin.Y+10);
                ui.InspectPosition(anchor,true);
                ui.InspectPosition(anchor,true);
                Check(!ui.TableDayPinned,"second click on the same day unlocks the timeline");
                ui.InspectPosition(gap,false);
                Check(ui.Text("SummaryDate").Text=="29 Feb" && ui.pinnedDay==july &&
                    ((TextBlock)ui.UI<WrapPanel>("SummaryPlants").Children.OfType<Border>().Single().Child).Text=="No plants ripening",
                    "leap day in a gap does not replace pinned date");
                var footer=ui.UI<DockPanel>("SummaryCentered");
                var empty=(TextBlock)ui.UI<WrapPanel>("SummaryPlants").Children.OfType<Border>().Single().Child;
                ui.win.UpdateLayout();
                Check(Math.Abs(empty.TranslatePoint(new Point(0,empty.ActualHeight/2),footer).Y-
                    ui.Text("SummaryDate").TranslatePoint(new Point(0,ui.Text("SummaryDate").ActualHeight/2),footer).Y)<1.1,
                    "empty harvest message vertically aligns with selected date");
                ui.InspectPosition(new Point(origin.X-1,origin.Y+5),false);
                Check(ui.Text("SummaryDate").Text=="13 Jul","leaving track restores pinned date");
            }
        }

        static void CheckHarvestGroups(App ui)
        {
            var list=ui.UI<StackPanel>("HarvestRows");
            var missing=ui.UI<StackPanel>("UndatedRows");
            var original=ui.db.Trees.ToArray();
            ui.ChangeHarvestMode(HarvestMode.Species);
            var toggles=list.Children.OfType<System.Windows.Controls.Primitives.ToggleButton>().ToArray();
            var groups=toggles.Select(b=>(HarvestGroup)b.Tag).ToArray();
            Check(groups.Select(g=>g.Species).SequenceEqual(new[]{"Plum","Medlar","Apple","Pear","Mulberry"}) &&
                toggles.All(b=>b.IsChecked==false),"species summaries sorted chronologically, initially collapsed");
            CheckHarvestCursor(ui);
            var apple=groups[2];
            Check(apple.CountLabel=="2 varieties" && apple.Range.ToString()=="13–26 Jul" && apple.Active.Count(day=>day)==14 &&
                apple.Overlap.Count(d=>d)==7 && apple.Hint(apple.Range.Start).Contains("Gala") && apple.Hint(apple.Range.Start).Contains("Alba"),
                "overlapping periods count once and the tooltip names both varieties");
            toggles[2].IsChecked=true;
            toggles[3].IsChecked=true;
            var children=list.Children.OfType<StackPanel>().ToArray();
            Check(children[2].Children.Cast<Grid>().Select(r=>((Tree)r.Tag).Variety).SequenceEqual(new[]{"Alba","Gala"}),
                "expanded group keeps its plant order");
            CheckHarvestCursor(ui);
            toggles[2].IsChecked=false;
            Check(children[2].Visibility==Visibility.Collapsed && children[3].Visibility==Visibility.Visible,
                "species can be collapsed independently");
            ui.ChangeHarvestMode(HarvestMode.Everything);
            CheckHarvestCursor(ui);
            Check(list.Children.Count==0 && ui.Text("SummaryCounts").Text=="6 plants · 5 species" &&
                ui.Text("SummaryDate").Text=="13 Jul" && ui.UI<WrapPanel>("SummaryPlants").Children.Count>=2,
                "combined harvest shows all dated plants in a single timeline");
            ui.InspectDay(RipeningPeriod.Index(4,1),false);
            Check(((TextBlock)ui.UI<WrapPanel>("SummaryPlants").Children.OfType<Border>().Single().Child).Text=="No plants ripening",
                "a gap in the combined harvest has no plants");
            ui.ChangeHarvestMode(HarvestMode.Individual);
            CheckHarvestCursor(ui);
            Check(ui.db.Trees.SequenceEqual(original) && list.Children.Count==7 && missing.Children.Count==0,
                "ungrouping restores the list without changing the plants");

            foreach(var mode in new[]{HarvestMode.Individual,HarvestMode.Species,HarvestMode.Everything}){
                ui.ChangeHarvestMode(mode);
                ui.InspectDay(RipeningPeriod.Index(7,13),true);
                var links=ui.UI<WrapPanel>("SummaryPlants").Children.OfType<Button>().ToArray();
                var link=links.First(b=>((Tree)b.Tag).Variety=="Gala");
                var intended=(Tree)link.Tag;
                link.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(ui.editing && ui.original.Id==intended.Id && ui.returnToHarvest,"summary link opens exact editable plant "+mode);
                ui.Cancel();
                Check(ui.OnHarvest && !ui.editing && ui.harvestMode==mode,"cancel returns to previous harvest view "+mode);
            }
            ui.ChangeHarvestMode(HarvestMode.Individual);

            foreach(var palette in new[]{ColorPalette.MossyMidnight,ColorPalette.CharcoalGrove,ColorPalette.DaylightBlaze}){
                ui.UI<RadioButton>(palette.ToString()).IsChecked=true;
                ui.InspectDay(RipeningPeriod.Index(7,13),true);
                var footerName=((StackPanel)ui.UI<WrapPanel>("SummaryPlants").Children.OfType<Button>().First().Content).Children.OfType<TextBlock>().Single();
                var expectedColor=palette==ColorPalette.DaylightBlaze?(Color)ColorConverter.ConvertFromString("#243F31"):Colors.White;
                Check(((SolidColorBrush)footerName.Foreground).Color==expectedColor &&
                    ((SolidColorBrush)ui.Text("SummaryDate").Foreground).Color==expectedColor,"legible summary text "+palette);
            }
            // Measure the complete card independently after the timeline hit-target tests.
            var card=ui.UI<Border>("HarvestDatedCard");
            var plot=ui.UI<Grid>("HarvestPlot");
            foreach(int day in new[]{RipeningPeriod.Index(7,13),RipeningPeriod.Index(2,29)}){
                ui.InspectDay(day,true);
                card.Measure(new Size(1536,Double.PositiveInfinity));
                card.Arrange(new Rect(0,0,1536,card.DesiredSize.Height));
                card.UpdateLayout();
                double plotBottom=plot.TranslatePoint(new Point(0,plot.ActualHeight),card).Y;
                var date=ui.Text("SummaryDate");
                double center=date.TranslatePoint(new Point(0,date.ActualHeight/2),card).Y;
                Check(card.ActualHeight>plotBottom&&Math.Abs(center-(plotBottom+card.ActualHeight)/2)<1.1,
                    "summary centered between graph bottom and outer card bottom "+day);
            }
            var fall=new HarvestGroup(ui.catalog,"Apple",new[]{
                new Tree{Variety="Zlati delišes",Ripening=new RipeningPeriod{StartMonth=9,StartDay=1,EndMonth=9,EndDay=14}},
                new Tree{Variety="Rdeči delišes",Ripening=RipeningPeriod.Week(9,23)},
                new Tree{Variety="Ontario",Ripening=new RipeningPeriod{StartMonth=10,StartDay=14,EndMonth=10,EndDay=28}}});
            Check(fall.Range.ToString()=="1 Sep – 28 Oct" && fall.Range.Length==58 && fall.Active.Count(d=>d)==36 &&
                !fall.Active[RipeningPeriod.Index(9,15)] && !fall.Active[RipeningPeriod.Index(10,13)] &&
                fall.Hint(RipeningPeriod.Index(10,13))=="" && fall.Hint(RipeningPeriod.Index(10,14)).Contains("Ontario"),
                "empty gaps have no tooltip while the date column keeps the full range");
            var repeated=new HarvestGroup(ui.catalog,"Apple",new[]{
                new Tree{Species="Apple",Variety="Cigančica",Ripening=RipeningPeriod.Week(7,1)},
                new Tree{Species="Apple",Variety="Rdeči jesenski kalvil",Ripening=RipeningPeriod.Week(7,1)},
                new Tree{Species="Apple",Variety="cigančica",Ripening=RipeningPeriod.Week(7,1)},
                new Tree{Species="Apple",Ripening=RipeningPeriod.Week(7,1)}});
            Check(!repeated.Overlap.Any(v=>v),"aliases, repeated varieties and unknown plants do not imply overlap");
            var mixed=new HarvestGroup(ui.catalog,"All plants",new[]{
                new Tree{Species="Apple",Variety="Same name",Ripening=RipeningPeriod.Week(9,1)},
                new Tree{Species="Pear",Variety="Same name",Ripening=RipeningPeriod.Week(9,4)}});
            Check(mixed.Overlap.Count(v=>v)==4 && mixed.Active.Count(v=>v)==10,
                "same custom variety name on different species counts as distinct");
            var crossing=new HarvestGroup(ui.catalog,"Apple",new[]{
                new Tree{Species="Apple",Variety="A",Ripening=RipeningPeriod.Week(12,28)},
                new Tree{Species="Apple",Variety="B",Ripening=RipeningPeriod.Week(12,31)},
                new Tree{Species="Apple",Variety="C",Ripening=RipeningPeriod.Week(1,2)}});
            Check(crossing.Overlap.Count(v=>v)==7 && crossing.Overlap[365] && crossing.Overlap[0] &&
                !crossing.Overlap[6] && !crossing.Overlap[364],"two and three varieties overlap only on their common days across New Year");
            var winter=new HarvestGroup(ui.catalog,"Apple",new[]{
                new Tree{Ripening=RipeningPeriod.Week(12,29)},new Tree{Ripening=RipeningPeriod.Week(1,9)}});
            Check(winter.Range.ToString()=="29 Dec – 15 Jan" && winter.Range.Length==18 && winter.Active.Count(d=>d)==14 &&
                !winter.Active[4] && winter.Active[0] && winter.Active[365],"winter summary wraps across New Year without spanning summer");
        }

        static void CheckArchive(string root,bool create)
        {
            string folder=Path.Combine(root,"archive"), zip=Path.Combine(root,"archive.zip");
            const string reason="Poškodbe zaradi vetra.\r\nZamenjava čez leto.";
            string dayFile=Path.Combine(root,"archive-day.txt");
            var legacy=Path.Combine(root,"before-archive");
            Directory.CreateDirectory(legacy);
            File.WriteAllText(Path.Combine(legacy,"orchard.json"),
                "{\"Version\":1,\"Trees\":[{\"Id\":\"11111111111111111111111111111111\",\"Species\":\"Apple\",\"Variety\":\"Gala\",\"Rootstock\":\"M9\",\"Year\":\"2020\",\"Notes\":\"Old\",\"Location\":\"Gate\",\"Status\":\"Planned\",\"Photos\":[]}]}");
            using(var old=new Store(legacy))
                Check(!old.NeedsRecovery && old.ActivePlants.Single().Status=="Planned" && old.Trees.Single().Notes=="Old",
                    "pre-archive orchard opens as active with original data");
            using(var store=new Store(folder)) {
                if(create) {
                    store.Upsert(new Tree{Species="Apple",Variety="Gala",Status="Planned",Notes="Test",Location="Gate",
                        Latitude=46,Longitude=15,Year="2020",PlantingMonth=7,Rootstock="M9",VarietyDescription="Custom",
                        Ripening=RipeningPeriod.Week(7,4)},new[]{@"..\references\fruit-icons\apple.png"});
                    store.Upsert(new Tree{Species="Pear",E=500000,N=95000},new string[0]);
                }
                var ui=new App(store);
                Action<string> click=k=>ui.Btn(k).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(create) {
                    click("Archived");
                    ui.Input("Search").Text="zzz-no-plant";
                    foreach(var pair in new[]{"sl|Ni arhiviranih rastlin.","de|Keine archivierten Pflanzen.","en|No archived plants."}) {
                        var parts=pair.Split('|');
                        ui.ChangeLanguage(parts[0]);
                        Check(ui.list.Items.Count==0 && ui.Text("Greeting").Text==parts[1] && ui.Text("ListEmpty").Text==parts[1] &&
                            ui.Text("Prompt").Visibility==Visibility.Collapsed && ui.Btn("Start").Visibility==Visibility.Collapsed,
                            "empty archive ignores search and hides suggestions "+parts[0]);
                    }
                    click("All");
                    Check(ui.Text("Prompt").Visibility==Visibility.Visible && ui.Btn("Start").Visibility==Visibility.Visible &&
                        (string)ui.Btn("Start").Content=="Clear filters","switching from empty archive restores normal search actions");
                    ui.Input("Search").Clear();
                    click("Planned");
                    var archive=ui.Btn("BeginArchive");
                    var label=(StackPanel)archive.Content;
                    Check(label.Children.OfType<System.Windows.Shapes.Path>().Any() && label.Children.OfType<TextBlock>().Single().Text=="Archive" &&
                        System.Windows.Automation.AutomationProperties.GetName(archive)=="Archive plant" &&
                        archive.Parent==ui.UI<Border>("ArchiveFooter").Child && ui.UI<Border>("ArchiveFooter").Visibility==Visibility.Visible,
                        "fixed archive footer has folder icon, label and accessible name");
                    var trash=ui.Btn("DeleteFromCard");
                    var editorIcon=((Panel)ui.Btn("Delete").Content).Children.OfType<System.Windows.Shapes.Path>().Single();
                    var confirm=ui.Text("ConfirmCardDelete");
                    Check(trash.Parent==archive.Parent && confirm.Visibility==Visibility.Collapsed &&
                        ((StackPanel)trash.Content).Children.OfType<System.Windows.Shapes.Path>().Single().Style==editorIcon.Style &&
                        System.Windows.Automation.AutomationProperties.GetName(trash)=="Delete" && (string)trash.ToolTip=="Delete",
                        "card delete shortcut uses editor trash icon and accessible name next to archive");
                    click("DeleteFromCard");
                    Check(confirm.Visibility==Visibility.Visible && confirm.Text=="Confirm deletion" && store.Trees.Count==2 &&
                        System.Windows.Automation.AutomationProperties.GetName(trash)==confirm.Text && (string)trash.ToolTip==confirm.Text,
                        "first click expands delete without deleting");
                    click("Planted");
                    Check(ui.current.Species=="Pear" && confirm.Visibility==Visibility.Collapsed && (string)trash.ToolTip=="Delete",
                        "switching plants cancels inline deletion");
                    click("DeleteFromCard"); click("Planned");
                    Check(store.Trees.Count==2 && ui.current.Species=="Apple" && confirm.Visibility==Visibility.Collapsed,
                        "another plant needs a fresh confirmation");
                    click("DeleteFromCard"); click("Edit");
                    var editorDelete=ui.Btn("Delete");
                    var editorLabel=ui.Text("ConfirmEditorDelete");
                    Check(confirm.Visibility==Visibility.Collapsed && editorLabel.Visibility==Visibility.Collapsed &&
                        editorDelete.Style==trash.Style,"editor starts with the same unarmed trash button as the card");
                    ui.Input("NotesInput").Text="Draft note";
                    click("Delete");
                    Check(ui.editing && editorLabel.Visibility==Visibility.Visible && editorLabel.Text=="Confirm deletion" &&
                        System.Windows.Automation.AutomationProperties.GetName(editorDelete)==editorLabel.Text && store.Trees.Count==2,
                        "first editor click asks inline without deleting");
                    ui.CancelDelete();
                    Check(ui.editing && ui.Input("NotesInput").Text=="Draft note" && ui.original.Notes=="Test" &&
                        editorLabel.Visibility==Visibility.Collapsed && (string)editorDelete.ToolTip=="Delete",
                        "cancel deletion retains unsaved edits");
                    click("Delete"); ui.Mode(false);
                    Check(editorLabel.Visibility==Visibility.Collapsed && store.Trees.Count==2,"leaving editor disarms deletion");
                    ui.Edit(null); click("Delete");
                    Check(editorDelete.Visibility==Visibility.Collapsed && ui.pendingDeleteButton==null,"new plant has no delete action");
                    ui.Mode(false);
                    var plus=ui.Btn("AddPhotos");
                    Check(plus.Parent==ui.Text("PhotosHeading").Parent && ((TextBlock)plus.Content).Text=="\uE710" &&
                        System.Windows.Automation.AutomationProperties.GetName(plus)=="Add photos" && (string)plus.ToolTip=="Add photos",
                        "add photos is a labeled plus next to Photos");
                    click("BeginArchive");
                    ui.Input("ArchiveReason").Text="Cancelled reason";
                    foreach(string language in new[]{"sl","de","en"}) {
                        ui.ChangeLanguage(language);
                        Check(ui.UI<Border>("ArchiveForm").Visibility==Visibility.Visible &&
                            ui.UI<Border>("ArchiveFooter").Visibility==Visibility.Collapsed &&
                            ui.Input("ArchiveReason").Text=="Cancelled reason" && ui.current.Species=="Apple",
                            "archive draft stays visible on language switch "+language);
                    }
                    click("CancelArchive");
                    Check(ui.current.Species=="Apple" && store.ActivePlants.Count()==2 && ui.current.ArchiveDate==null &&
                        ui.current.ArchiveReason==null,"cancel archive leaves date and reason empty");
                    Check(!Tree.ValidArchiveDate("2025-02-29") && Tree.ValidArchiveDate("2024-02-29"),"archive date checks");
                    click("BeginArchive");
                    Check(ui.Input("ArchiveReason").Text=="" && ui.win.FindName("ArchiveDate")==null &&
                        ui.win.FindName("Dead")==null,"one empty free-text field, no date or presets");
                    ui.Input("ArchiveReason").Text=reason;
                    var before=DateTime.Today;
                    click("ConfirmArchive");
                    var recorded=store.Trees.Single(t=>t.Species=="Apple").ArchiveDate;
                    Check(new[]{before,DateTime.Today}.Any(d=>d.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture)==recorded),
                        "archive records local date on confirmation");
                    File.WriteAllText(dayFile,recorded);
                    Check(ui.list.Items.Count==0 && store.Trees.Count==2,"archive removes from planned without deleting");
                    Check(ui.UI<Border>("ArchiveFooter").Visibility==Visibility.Collapsed,"empty results hide archive footer");
                    click("All"); Check(ui.list.Items.Count==1 && ui.current.Species=="Pear","All excludes archived");
                    Check(ui.UI<WrapPanel>("Photos").Children.Count==0 && ui.UI<WrapPanel>("Photos").Margin.Bottom==0 &&
                        plus.Visibility==Visibility.Visible,"empty card has no first-photo placeholder");
                    click("Planted"); Check(ui.list.Items.Count==1,"Planted only active");
                    ui.online=true; ui.DrawMarkers();
                    Check(ui.markers.Children.Count==1,"map excludes archived marker");
                    ui.online=false; ui.RenderHarvest();
                    Check(ui.HarvestCountText().StartsWith("With ripening period: 0 of 1 ") && ui.Text("UndatedCount").Text=="1","harvest excludes archived plant");
                    click("BeginArchive"); click("ConfirmArchive");
                    var pear=store.Trees.Single(t=>t.Species=="Pear");
                    Check(!store.ActivePlants.Any() && !String.IsNullOrEmpty(pear.ArchiveDate) && pear.ArchiveReason==null,
                        "archive without reason still records date");
                    ui.RenderHarvest();
                    Check(ui.Text("UndatedCount").Text=="0","undated archive hidden");
                    store.Export(zip);
                }
                click("Archived");
                Check(ui.list.Items.Count==2,"archived filter and persistence");
                ui.Input("Search").Text="zzz-no-plant";
                foreach(var lang in new[]{"sl","de","en"}) {
                    ui.ChangeLanguage(lang);
                    Check(ui.list.Items.Count==0 && ui.Text("Greeting").Text==Lang.T("No matching plants") &&
                        ui.Text("ListEmpty").Text==Lang.T("No matching plants.") && ui.Text("Prompt").Visibility==Visibility.Visible &&
                        ui.Text("Prompt").Text==Lang.T("Try a different search or clear the filters to see all your plants.") &&
                        ui.Btn("Start").Visibility==Visibility.Visible && (string)ui.Btn("Start").Content==Lang.T("Clear filters"),
                        "nonempty archive with no matches keeps localized guidance "+lang);
                }
                ui.Input("Search").Clear();
                Check(ui.list.Items.Count==2 && ui.current.Archived && ui.UI<StackPanel>("Welcome").Visibility==Visibility.Collapsed &&
                    ui.Text("ListEmpty").Visibility==Visibility.Collapsed,"archived cards return after clearing search");
                foreach(var action in new[]{"RestorePlant","DeleteArchived"}) {
                    var button=ui.Btn(action);
                    string name=action=="RestorePlant"?"Restore plant":"Delete permanently";
                    bool hasIcon=button.Content is Viewbox || ((StackPanel)button.Content).Children.OfType<Viewbox>().Any();
                    Check(hasIcon && (string)button.ToolTip==name &&
                        System.Windows.Automation.AutomationProperties.GetName(button)==name,
                        "archive icon, tooltip and accessible name for "+name);
                }
                Check(ui.UI<Border>("ArchiveFooter").Visibility==Visibility.Collapsed && ui.Btn("AddPhotos").Visibility==Visibility.Collapsed,
                    "archived cards hide archive and add photos actions");
                click("DeleteFromCard");
                Check(store.Trees.Count==2 && ui.pendingDeleteButton==null,"card delete cannot bypass the archived plant controls");
                var shredder=ui.Btn("DeleteArchived");
                var prompt=ui.Text("ConfirmArchiveDelete");
                click("DeleteArchived");
                Check(store.Trees.Count==2 && prompt.Visibility==Visibility.Visible && prompt.Text=="Confirm deletion" &&
                    (string)shredder.ToolTip==prompt.Text && System.Windows.Automation.AutomationProperties.GetName(shredder)==prompt.Text,
                    "archive shredder asks inline on first click");
                ui.list.SelectedIndex=ui.list.SelectedIndex==0?1:0;
                Check(store.Trees.Count==2 && prompt.Visibility==Visibility.Collapsed && (string)shredder.ToolTip=="Delete permanently",
                    "switching archived records disarms shredder");
                Check(ArchiveDateLabel("2026-03-05")=="05-03-2026" && ArchiveDateLabel("2024-02-29")=="29-02-2024" &&
                    ArchiveDateLabel(null)=="","archive date label uses day-month-year and supports undated records");
                ui.Input("Search").Text="Gala";
                Check(ui.list.Items.Count==1 && ui.current.ArchiveDate==File.ReadAllText(dayFile) && ui.current.ArchiveReason==reason && ui.current.CustomArchiveReason && ui.Text("ArchiveSummary").Text.Contains(ArchiveDateLabel(ui.current.ArchiveDate)) && ui.Text("ArchiveSummary").Text.Contains(reason) &&
                    ui.current.Status=="Planned" && ui.Btn("Edit").Visibility==Visibility.Collapsed,"archived search and details");
                if(!create) {
                    click("RestorePlant");
                    click("DeleteArchived"); click("DeleteArchived");
                    Check(ui.pendingDeleteButton==null && store.Trees.Count==2,"shredder cannot delete an active plant");
                    Check(ui.filter=="All" && ui.current.Status=="Planned" && !ui.current.Archived && ui.current.ArchiveReason==null && ui.current.ArchiveDate==null && ui.current.Latitude==46 &&
                        ui.current.Notes=="Test" && ui.current.Rootstock=="M9" && ui.current.Location=="Gate" && ui.current.Ripening.HasValue &&
                        ui.current.VarietyDescription=="Custom" && ui.current.PlantingMonth==7,"restore original planned plant and details");
                    click("Archived"); click("RestorePlant");
                    Check(ui.current.Status=="Planted" && store.ActivePlants.Count()==2,"restore planted status");
                    ui.online=true; ui.DrawMarkers();
                    Check(ui.markers.Children.Count==2,"restored map markers");
                    ui.RenderHarvest();
                    Check(ui.HarvestCountText().StartsWith("With ripening period: 1 of 2 "),"restored harvest");
                    click("DeleteFromCard"); click("DeleteFromCard");
                    Check(store.Trees.Single().Species=="Apple" && ui.current.Species=="Apple" &&
                        ui.Text("ConfirmCardDelete").Visibility==Visibility.Collapsed,"second click deletes only the selected plant and resets confirmation");
                    click("Edit"); click("Delete"); click("Delete");
                    Check(!ui.editing && store.Trees.Count==0 && ui.current==null && ui.pendingDeleteButton==null,
                        "second editor click deletes the selected record and exits the editor");
                    using(var backup=new Store(Path.Combine(root,"archive-restored"))) {
                        backup.Restore(zip);
                        var a=backup.Trees.Single(t=>t.Species=="Apple");
                        Check(backup.Trees.All(t=>t.Archived) && a.ArchiveReason==reason && a.CustomArchiveReason && a.ArchiveDate==File.ReadAllText(dayFile) &&
                            a.Status=="Planned" && File.Exists(backup.Photo(a.Photos.Single())),"archive ZIP preserves photo, status, date and reason");
                        var restored=new App(backup);
                        Action<string> press=k=>restored.Btn(k).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        press("Archived"); restored.Refresh(a.Id);
                        press("DeleteArchived"); press("DeleteArchived");
                        Check(backup.Trees.Single().Species=="Pear" && restored.current.Archived &&
                            restored.pendingDeleteButton==null && restored.Text("ConfirmArchiveDelete").Visibility==Visibility.Collapsed,
                            "second archive click deletes only selected plant and resets confirmation");
                    }
                }
            }
        }

        static void CheckPhotoUndo(string root,bool create)
        {
            string folder=Path.Combine(root,"photo-undo");
            var files=new[]{"akebia.png","almond.png","apple.png"}.Select(n=>Path.Combine(folder,n)).ToArray();
            using(var store=new Store(folder)) {
                if(create) {
                    foreach(var f in files) File.Copy(Path.Combine(@"..\references\fruit-icons",Path.GetFileName(f)),f);
                    store.Upsert(new Tree{Species="Apple",Notes="Test notes"},files);
                    store.Upsert(new Tree{Species="Pear"},new[]{files[0]});
                }
                var ui=new App(store);
                Func<Tree> apple=()=>store.Trees.Single(t=>t.Species=="Apple");
                Func<Tree> pear=()=>store.Trees.Single(t=>t.Species=="Pear");
                var names=apple().Photos.ToArray();
                if(create) {
                    Action<Button> click=b=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Func<WrapPanel> gallery=()=>ui.UI<WrapPanel>(ui.editing?"DraftPhotos":"Photos");
                    Action<int> undo=i=>click((Button)gallery().Children[i]);
                    Action<int> remove=i=>{
                        var panel=ui.UI<WrapPanel>(ui.editing?"DraftPhotos":"Photos");
                        var tile=(Grid)panel.Children[i];
                        click(tile.Children.OfType<Button>().Single(b=>
                            System.Windows.Automation.AutomationProperties.GetName(b)==Lang.T("Remove photo")));
                    };
                    ui.Refresh(apple().Id);
                    Check(((ImageBrush)((Row)ui.list.SelectedItem).Preview).ImageSource==Art.Fruit("apple"),
                        "multiple personal photos do not replace the species icon");
                    remove(1);
                    Check(apple().Photos.SequenceEqual(new[]{names[0],names[2]}) && File.Exists(store.Photo(names[1])) &&
                        gallery().Children.Count==3 && gallery().Children[1] is Button && gallery().Children[2] is Grid,
                        "middle photo replaced in place and retained for undo");
                    ui.Refresh(pear().Id);
                    Check(gallery().Children.Count==1 && gallery().Children[0] is Grid,"notice stays on its own plant");
                    ui.Refresh(apple().Id);
                    undo(1);
                    Check(apple().Photos.SequenceEqual(names) && ui.current==apple() && pear().Photos.Single()==names[0],
                        "undo restores the original position on the original plant after navigation");
                    ui.Refresh(apple().Id);
                    remove(2); remove(0);
                    undo(2); undo(0);
                    Check(apple().Photos.SequenceEqual(names),"undo slots independently in removal order");
                    remove(0); remove(2);
                    ui.ExpirePhoto(ui.removedPhotos.First());
                    Check(gallery().Children.Count==2 && gallery().Children[1] is Button,"expiration closes just the earlier gap");
                    undo(1);
                    Check(apple().Photos.SequenceEqual(names.Skip(1)),"later undo accounts for closed gap");
                    store.ChangePhotos(apple(),names.ToList());
                    ui.Refresh(apple().Id);
                    ui.Edit(apple());
                    Check(ui.UI<Grid>("CardReader").Visibility==Visibility.Collapsed,"editor hides pinned archive action");
                    remove(1); undo(1);
                    Check(ui.paths.SequenceEqual(names.Select(store.Photo)),"edit draft restores order");
                    remove(0); ui.Mode(false);
                    Check(apple().Photos.SequenceEqual(names),"discarding a draft leaves photos intact");
                    ui.Edit(null);
                    ui.Input("SpeciesInput").Text=ui.catalog.FruitLabel("Apple");
                    ui.Input("VarietyInput").Text=ui.catalog.VarietyLabel("Apple","Beli\u010dnik");
                    Check(ui.paths.Count==0 && gallery().Children.Count==2 &&
                        gallery().Children.OfType<Grid>().Single().Tag.Equals("catalog-photo"),
                        "catalog photo visible immediately in an empty unsaved entry");
                    ui.AddFiles(files); remove(1); undo(1);
                    Check(ui.paths.SequenceEqual(files),"add draft restores imported paths");
                    var beforePhotoLanguage=Lang.Code;
                    foreach(string locale in new[]{"en","sl","de"}) {
                        Lang.Code=locale;
                        ui.Input("SpeciesInput").Text=ui.catalog.FruitLabel("Apple");
                        ui.Input("VarietyInput").Text=ui.catalog.VarietyLabel("Apple","Beli\u010dnik");
                        ui.Gallery(true);
                        var catalogTile=gallery().Children.OfType<Grid>().SingleOrDefault(g=>Equals(g.Tag,"catalog-photo"));
                        Check(catalogTile!=null && catalogTile.Children.Count==1 && catalogTile.Children[0] is Button &&
                            ui.draftCatalogPhoto[2]=="belicnik.jpg" &&
                            System.Windows.Automation.AutomationProperties.GetName((Button)catalogTile.Children[0])==Lang.T("Cultivar photo") &&
                            ((Button)catalogTile.Children[0]).ToolTip.ToString().Contains("National Fruit Collection") &&
                            ui.paths.SequenceEqual(files),"unsaved read-only cultivar photograph with credit "+locale);
                        remove(1); undo(1);
                        Check(ui.paths.SequenceEqual(files) && gallery().Children.OfType<Grid>().Count(g=>Equals(g.Tag,"catalog-photo"))==1,
                            "personal photo undo preserves the separate cultivar photo "+locale);
                        ui.Input("VarietyInput").Text=ui.catalog.VarietyLabel("Apple","Boskopski kosma\u010d");
                        Check(ui.draftCatalogPhoto!=null && ui.draftCatalogPhoto[2]=="boskoop.jpg" &&
                            gallery().Children.OfType<Grid>().Count(g=>Equals(g.Tag,"catalog-photo"))==1,
                            "changing cultivar refreshes the draft photograph "+locale);
                        ui.Input("VarietyInput").Text="No cultivar photo test value";
                        Check(ui.draftCatalogPhoto==null && !gallery().Children.OfType<Grid>().Any(g=>Equals(g.Tag,"catalog-photo")) &&
                            ui.paths.SequenceEqual(files),"unknown cultivar clears only its catalog photograph "+locale);
                    }
                    Lang.Code=beforePhotoLanguage;
                    ui.Mode(false);
                    ui.Refresh(apple().Id);
                    remove(0); remove(1);
                    ui.EndPhotoUndo();
                    Check(File.Exists(store.Photo(names[0])) && !File.Exists(store.Photo(names[1])),
                        "cleanup preserves a photo shared with another plant");
                }
                Check(apple().Photos.Count==1 && File.ReadAllBytes(store.Photo(apple().Photos.Single())).SequenceEqual(File.ReadAllBytes(files[2])) &&
                    apple().Notes=="Test notes" && pear().Photos.Count==1 && store.Trees.Count==2,
                    create?"other photos and plant records preserved":"removed photos stay removed after restart");
                Check(files.All(f=>File.ReadAllBytes(f).SequenceEqual(File.ReadAllBytes(Path.Combine(@"..\references\fruit-icons",Path.GetFileName(f))))),
                    "original imported files unchanged");
            }
        }

        [DllImport("user32.dll")] static extern IntPtr GetWindowDpiAwarenessContext(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool AreDpiAwarenessContextsEqual(IntPtr a,IntPtr b);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);

        // Only move the non-activating, transparent fixture. Finish on the primary
        // display so that a round trip catches stale DPI and cumulative scaling.
        static void CheckMonitorScaling(App ui)
        {
            var hwnd=new System.Windows.Interop.WindowInteropHelper(ui.win).Handle;
            var header=ui.UI<Border>("Header");
            const uint noSizeOrZOrderOrActivation=0x0001|0x0004|0x0010;
            var primary=Screen.PrimaryScreen;
            var route=new[]{primary}.Concat(Screen.AllScreens.Where(s=>!s.Primary)).Concat(new[]{primary});
            double width=ui.win.ActualWidth;
            foreach(var screen in route) {
                var area=screen.WorkingArea;
                Check(SetWindowPos(hwnd,IntPtr.Zero,area.Left+8,area.Top+8,0,0,noSizeOrZOrderOrActivation),
                    "move DPI fixture to "+screen.DeviceName);
                ui.win.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                ui.win.UpdateLayout();
                var dpi=GetDpiForWindow(hwnd);
                var logical=Dialogs.AvailableSize(ui.win);
                Check(Screen.FromHandle(hwnd).DeviceName==screen.DeviceName &&
                    AreDpiAwarenessContextsEqual(GetWindowDpiAwarenessContext(hwnd),new IntPtr(-4)) &&
                    Math.Abs(VisualTreeHelper.GetDpi(header).PixelsPerInchX-dpi)<.01 &&
                    Math.Abs(logical.Width*dpi/96-area.Width)<1 && Math.Abs(logical.Height*dpi/96-area.Height)<1 &&
                    header.TranslatePoint(new Point(),ui.win).Y==0 && header.BorderThickness.Top==0 &&
                    Math.Abs(ui.win.ActualWidth-width)<3,
                    "PerMonitorV2 "+screen.DeviceName+" Windows "+dpi+" WPF "+VisualTreeHelper.GetDpi(header).PixelsPerInchX+
                    " logical width "+ui.win.ActualWidth+" work area "+logical);
                var viewer=Dialogs.PhotoFrame(ui.win,Lang.T("Cultivar photo"),
                    new Image{Source=ui.CatalogImage("Variety.belicnik.jpg"),Stretch=Stretch.Uniform},ui.win.Resources);
                viewer.ShowActivated=false;
                viewer.Opacity=0;
                try {
                    viewer.Show();
                    viewer.UpdateLayout();
                    viewer.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                    var close=MenuElements<Button>(viewer).Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==Lang.T("Close"));
                    var tl=viewer.PointToScreen(new Point());
                    var br=viewer.PointToScreen(new Point(viewer.ActualWidth,viewer.ActualHeight));
                    var closeTl=close.PointToScreen(new Point());
                    var closeBr=close.PointToScreen(new Point(close.ActualWidth,close.ActualHeight));
                    Check(tl.X>=area.Left && tl.Y>=area.Top && br.X<=area.Right+1 && br.Y<=area.Bottom+1 &&
                        closeTl.X>=area.Left && closeTl.Y>=area.Top && closeBr.X<=area.Right+1 && closeBr.Y<=area.Bottom+1,
                        "photo viewer and close button fit monitor "+screen.DeviceName);
                    close.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(!viewer.IsVisible,"photo viewer close works "+screen.DeviceName);
                } finally { if(viewer.IsVisible)viewer.Close(); }
            }
        }

        static void CheckMapDpiStability(App ui)
        {
            // Exercise the real map image lifecycle without requesting any tiles.
            bool prefer=ui.preferOnline;
            ui.preferOnline=true;
            try {
                ui.SelectMap(true);
                ui.win.UpdateLayout();
                ui.settle.Stop();
                foreach(var tile in ui.visibleTiles.Values) tile.Source=Art.Logo;
                ui.FinishTiles();
                var prior=ui.UI<Canvas>("PriorMap");
                var image=prior.Children[0];
                // Bound the wait even if Loaded work keeps queuing more Loaded work.
                var frame=new System.Windows.Threading.DispatcherFrame();
                var timer=new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Send)
                    {Interval=TimeSpan.FromMilliseconds(200)};
                timer.Tick+=(s,e)=>frame.Continue=false;
                timer.Start();
                try { System.Windows.Threading.Dispatcher.PushFrame(frame); }
                finally { timer.Stop(); }
                Check(!ui.dpiRefreshPending && !ui.settle.IsEnabled && prior.Children.Count>0 &&
                    ReferenceEquals(image,prior.Children[0]),"map snapshots do not trigger recursive DPI refresh");
                var layerAnchor=ui.Btn("MapLayers");
                var layerPopup=ui.UI<System.Windows.Controls.Primitives.Popup>("LayerPopup");
                var layerPanel=ui.UI<Border>("LayerPanel");
                layerAnchor.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(ui.layerMotion.IsOpen && layerPopup.IsOpen,"Layer menu opens from map toolbar");
                MapWait(()=>layerPopup.IsOpen && Math.Abs(((ScaleTransform)layerPanel.RenderTransform).ScaleX-1)<.001 &&
                    Math.Abs(((ScaleTransform)layerPanel.RenderTransform).ScaleY-1)<.001,"layer menu animation");
                var toolbar=ui.UI<StackPanel>("MapTopRight");
                var rightButton=toolbar.PointToScreen(new Point(toolbar.ActualWidth,toolbar.ActualHeight));
                var leftButton=toolbar.PointToScreen(new Point());
                var rightPanel=layerPanel.PointToScreen(new Point(layerPanel.ActualWidth,0));
                var leftPanel=layerPanel.PointToScreen(new Point());
                Check(Math.Abs(rightButton.X-rightPanel.X)<=2.0 && Math.Abs(leftButton.X-leftPanel.X)<=2.0 && rightPanel.Y>=rightButton.Y,
                    "Layer menu visual edges align with complete map toolbar");
                foreach(Layer layerType in Enum.GetValues(typeof(Layer))) {
                    var row=(Grid)ui.Btn("Layer"+layerType).Content;
                    var picture=(Border)row.Children[0];
                    var labels=(StackPanel)row.Children[1];
                    var labelOffset=labels.TranslatePoint(new Point(),row).X;
                    Check(Math.Abs(labelOffset-row.ActualWidth*.59)<=1 && picture.ActualWidth>=labelOffset-9 && picture.ActualWidth<=labelOffset-7 &&
                          labels.Children.OfType<TextBlock>().All(t=>t.ActualWidth<=row.ActualWidth-labelOffset+1),
                          "Layer row uses shared boundary and expanded image "+layerType+" row="+row.ActualWidth+" labels="+labelOffset+" image="+picture.ActualWidth+" labelWidth="+labels.ActualWidth);
                }
                layerAnchor.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(!ui.layerMotion.IsOpen && !layerPanel.IsHitTestVisible,"Layer menu closes logically immediately");
                MapWait(()=>!layerPopup.IsOpen,"layer menu exit");
                layerAnchor.Focus();
                layerAnchor.ApplyTemplate();
                var layerEdge=(Border)layerAnchor.Template.FindName("Box",layerAnchor);
                Check((string)layerAnchor.Tag=="MapMenuClosed" && ((SolidColorBrush)layerEdge.BorderBrush).Color==((SolidColorBrush)layerAnchor.BorderBrush).Color,
                    "Closing layer menu clears orange focus border while retaining keyboard focus");
                var bookmarkAnchor=ui.Btn("OpenBookmarks");
                bookmarkAnchor.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check((string)bookmarkAnchor.Tag=="MapMenuOpen","Bookmark menu marks only its open state");
                bookmarkAnchor.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                MapWait(()=>!ui.UI<System.Windows.Controls.Primitives.Popup>("BookmarkPopup").IsOpen,"bookmark menu exit");
                bookmarkAnchor.ApplyTemplate();
                var bookmarkEdge=(Border)bookmarkAnchor.Template.FindName("Box",bookmarkAnchor);
                Check((string)bookmarkAnchor.Tag=="MapMenuClosed" && ((SolidColorBrush)bookmarkEdge.BorderBrush).Color==((SolidColorBrush)bookmarkAnchor.BorderBrush).Color,
                    "Closing bookmark menu clears orange focus border");
            } finally {
                ui.SelectMap(false);
                ui.preferOnline=prefer;
            }
        }

        static void CheckPlantToolbar(App ui,Action<string> click,string code)
        {
            var search=ui.Input("Search");
            var species=ui.Input("SpeciesFilter");
            var shell=ui.UI<Border>("SearchShell");
            var sort=ui.UI<ComboBox>("PlantSort");
            var origin=sort.TranslatePoint(new Point(),ui.win);
            var first=ui.list.TranslatePoint(new Point(),ui.win);
            var face=ui.UI<Grid>("NewFace");
            string count=ui.Text("Count").Text;
            ui.Text("Count").Text="103";
            ui.win.UpdateLayout();
            var label=ui.Text("Count");
            Check(label.TranslatePoint(new Point(label.ActualWidth,0),ui.win).X<ui.Btn("New").TranslatePoint(new Point(),ui.win).X &&
                face.ActualWidth>=94 && face.Children[0] is PlantSplitSurface && !face.IsHitTestVisible &&
                PlantSplitSurface.SplitMs==390 && SearchExpandMs==345,"plant heading and split button at minimum width "+code);
            ui.Text("Count").Text=count;
            species.Text=Lang.Fruit("Apple");
            click("ExpandSearch");
            ui.win.UpdateLayout();
            Check(ui.plantSearchOpen && search.IsVisible && !species.IsEnabled &&
                search.Tag.ToString().Contains(species.Text) && (double)shell.GetAnimationBaseValue(FrameworkElement.WidthProperty)==ui.UI<Grid>("SearchTrack").ActualWidth &&
                sort.TranslatePoint(new Point(),ui.win)==origin && ui.list.TranslatePoint(new Point(),ui.win)==first,
                "expand search keeps filter, sort position and list height "+code);
            search.Text="Gala";
            Action escape=()=>ui.win.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(ui.win),Environment.TickCount,System.Windows.Input.Key.Escape)
                {RoutedEvent=System.Windows.Input.Keyboard.PreviewKeyDownEvent});
            escape();
            Check(ui.plantSearchOpen && search.Text=="" && species.Text==Lang.Fruit("Apple"),
                "first Escape clears text only "+code);
            escape();
            Check(!ui.plantSearchOpen && species.IsEnabled && species.Text==Lang.Fruit("Apple") &&
                (double)shell.GetAnimationBaseValue(FrameworkElement.WidthProperty)==40,"second Escape restores the dropdown "+code);
            click("ExpandSearch"); click("ClearSearch"); click("ExpandSearch");
            search.Text="Gala";
            click("ClearSearch");
            Check(ui.plantSearchOpen && search.Text=="" && ui.list.Items.Count==1,"rapid search reversal and clear "+code);
            click("ClearSearch");
            click("ClearSpecies");
        }

        static void CheckSelectionGlides(string root)
        {
            string language=Lang.Code;
            using(var store=new Store(Path.Combine(root,"glide"))) {
                var ui=new App(store);
                ui.win.ShowActivated=false;
                ui.win.ShowInTaskbar=false;
                ui.win.Opacity=0;
                Action<string> click=name=>ui.Btn(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Action<string,string> check=(group,name)=>{
                    ui.win.UpdateLayout();
                    var pill=ui.UI<Border>(group+"Glide");
                    var button=ui.UI<Control>(name);
                    var origin=button.TranslatePoint(new Point(),(Canvas)pill.Parent);
                    Check(pill.IsVisible && pill.Opacity==1 && !pill.IsHitTestVisible &&
                        button.ActualWidth>0 && button.ActualHeight>0 &&
                        Math.Abs(Canvas.GetLeft(pill)-origin.X)<.01 && Math.Abs(Canvas.GetTop(pill)-origin.Y)<.01 &&
                        pill.Width==button.ActualWidth && pill.Height==button.ActualHeight,
                        "glide target and hit testing "+group+" / "+name);
                };
                try {
                    ui.win.WindowState=WindowState.Normal;
                    ui.win.Width=900;
                    ui.win.Show();
                    CheckMonitorScaling(ui);
                    CheckMapDpiStability(ui);
                    click("HomeTab");
                    check("Tab","HomeTab");
                    Check(ui.OnHome&&!ui.OnGarden&&!ui.OnHarvest&&ui.UI<Grid>("TreePage").Visibility==Visibility.Collapsed,
                        "Home opens independently of orchard, garden and calendar");
                    Check(ui.forecastHost.Children.Count==1&&!ui.fetching&&ui.forecast==null,"Home works without network or location");
                    var originalPlaces=ui.db.Bookmarks.ToList();
                    ui.db.Bookmarks.Add(new MapBookmark{Name="Zora",Latitude=46.123456,Longitude=15,Zoom=15});
                    ui.db.Bookmarks.Add(new MapBookmark{Name="Breg",Latitude=45.5,Longitude=14.1,Zoom=12});
                    ui.win.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(()=>{
                        var dialog=ui.win.OwnedWindows.Cast<Window>().Single();
                        try {
                            var choices=MenuElements<ComboBox>(dialog).Single(c=>c.Name=="ForecastBookmarks");
                            Check((string)choices.SelectedItem=="Zora","weather location shows matching bookmark");
                            choices.IsDropDownOpen=true;
                            ui.win.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                            var popup=(System.Windows.Controls.Primitives.Popup)choices.Template.FindName("PART_Popup",choices);
                            Check(popup.IsOpen && popup.Child.IsVisible && MenuElements<TextBlock>(popup.Child).Any(t=>t.IsVisible && t.Text=="Breg"),
                                "weather bookmark popup displays map names");
                            choices.SelectedItem="Breg";
                            choices.IsDropDownOpen=false;
                            var fields=MenuElements<TextBox>(dialog).ToDictionary(t=>t.Name);
                            Point picked;
                            Check(WeatherCoord(fields["ForecastLatitude"].Text+"|"+fields["ForecastLongitude"].Text,out picked) &&
                                picked==new Point(14.1,45.5),"sorted weather bookmark selects correct coordinates");
                            fields["ForecastLatitude"].Text="44";
                            Check(choices.SelectedIndex==-1,"manual coordinates clear stale bookmark selection");
                            var enable=MenuElements<Button>(dialog).Single(b=>b.Name=="EnableWeather");
                            var info=MenuElements<Border>((StackPanel)enable.Content).Single();
                            var circle=(Border)info.Child;
                            Check(circle.Name=="WeatherLocationInfo" && circle.Width==10 && circle.Height==10 &&
                                ((StackPanel)enable.Content).Children[1]==info,"half-size info beside weather action caption");
                            Check(((TextBlock)((ToolTip)info.ToolTip).Content).Text.Contains("Open-Meteo") &&
                                !MenuElements<TextBlock>(dialog).Any(t=>t.Text.Contains("Open-Meteo")),"weather location disclosure only in tooltip");
                        } finally {dialog.Close();}
                    }));
                    ui.WeatherLocation(new Point(15,46.123456));
                    ui.db.Bookmarks.Clear();
                    ui.db.Bookmarks.AddRange(originalPlaces);
                    // Forecast source is a separate hover target, not a row or part of the day card button.
                    string weatherLang=Lang.Code;
                    ui.weatherKey="46.41|14.14";
                    var samples=Enumerable.Repeat((double?)1,HomeForecast.ForecastDays+1).ToArray();
                    var dates=Enumerable.Repeat("2027-01-01T07:47",HomeForecast.ForecastDays+1).ToArray();
                    ui.forecast=new HomeForecast{current=new HomeForecast.Current{time="2027-01-01T18:15",temperature_2m=1.4,weather_code=3,is_day=1},
                        timezone="Europe/Ljubljana",daily=new HomeForecast.Days{sunrise=dates,sunset=dates,daylight_duration=samples,
                        precipitation_sum=samples,weather_code=samples,temperature_2m_min=samples,temperature_2m_max=samples,wind_speed_10m_max=samples}};
                    foreach(string weatherLanguage in new[]{"sl","en","de"}){
                        Lang.Code=weatherLanguage;
                        ui.PaintForecast();
                        ui.win.UpdateLayout();
                        var forecastRow=(DockPanel)ui.forecastHost.Children[0];
                        var todayGrid=(Grid)forecastRow.Children[1];
                        var credit=(Border)todayGrid.Children[1];
                        string tip=(string)credit.ToolTip;
                        Check(ui.forecastHost.Children.Count==1 && todayGrid.Children[0] is Button &&
                            credit.Name=="WeatherSourceInfo" && ((TextBlock)credit.Child).Text=="i" &&
                            credit.HorizontalAlignment==HorizontalAlignment.Right && credit.VerticalAlignment==VerticalAlignment.Bottom &&
                            Math.Abs(credit.ActualWidth-14.4)<1 && Math.Abs(credit.ActualHeight-14.4)<1 && ((TextBlock)credit.Child).FontSize==9.6 && credit.IsHitTestVisible &&
                            tip.Contains("Open-Meteo · CC BY 4.0") && tip.Contains("46.41, 14.14") &&
                            tip.Contains("18:15 Europe/Ljubljana") && tip.StartsWith(H("Weather data source","Vir vremenskih podatkov","Quelle der Wetterdaten")),
                            "Weather source circle and localized hover credit "+weatherLanguage+" size="+credit.ActualWidth+"x"+credit.ActualHeight+" / "+tip);
                    }
                    ui.weatherFailed=true;
                    ui.PaintForecast();
                    Check(ui.forecastHost.Children.Count==2 && ((TextBlock)ui.forecastHost.Children[1]).Text==H("Last available forecast","Zadnja dosegljiva napoved","Letzte verfügbare Vorhersage"),
                        "Stale forecast warning stays visible");
                    Lang.Code=weatherLang;ui.forecast=null;ui.weatherKey="";ui.weatherFailed=false;ui.PaintForecast();
                    Check(NextStart(RipeningPeriod.Week(1,3),new DateTime(2026,12,31))==new DateTime(2027,1,3),
                        "Home ripening crosses year boundary");
                    Check(HomeForecast.Phase(new DateTime(2026,9,4),7200)==3&&HomeForecast.Phase(new DateTime(2026,9,5),7200)==-1,
                        "Home moon milestones only");
                    System.Windows.Point wp;
                    Check(WeatherCoord("46,06|14,51",out wp)&&CoordKey(wp)=="46.06|14.51"&&!WeatherCoord("NaN|14",out wp),
                        "Home weather location validation");
                    Check(!RadarAvailable("")&&!RadarAvailable(null)&&!RadarAvailable("invalid")&&
                        !RadarAvailable("45.65|13.78")&&!RadarAvailable("45.94|13.62")&&
                        !RadarAvailable("45.81|15.98")&&!RadarAvailable("46.62|14.31")&&
                        !RadarAvailable("46.52|16.59"),"Hide radar without a location and outside Slovenia");
                    Check(RadarAvailable("46.06|14.51")&&RadarAvailable("46.56|15.65")&&
                        RadarAvailable("45.55|13.73")&&RadarAvailable("45.96|13.65")&&
                        RadarAvailable(LocalWeatherKey(new System.Windows.Point(13.56833,45.52833))),
                        "Radar available in Ljubljana, Maribor, Koper, Nova Gorica and Piran");
                    Check(DropCount(4.99)==1 && DropCount(5)==2 && DropCount(19.99)==2 && DropCount(20)==3,
                        "Weather drop thresholds");
                    Check(WindTo(0,5)==180 && WindTo(90,5)==270 && WindTo(180,5)==0 && WindTo(270,5)==90 &&
                        WindTo(360,5)==180 && WindTo(0,0)==null && WindTo(null,5)==null,"Wind arrows point downwind");
                    foreach(int code in new[]{0,1,2,3,45,48,51,61,71,77,80,82,85,95,99})
                        foreach(bool night in new[]{true,false})
                            Check(ui.WeatherIcon(code,20,35,night) is Viewbox,"Weather icon "+code+" night="+night);
                    Check(new[]{"46.06|14.51","48.86|2.35","51.51|-0.13","64.14|-21.94","52.52|13.40","45.65|13.78","55.75|37.62","35.17|33.36"}.All(EuropeanForecast),
                        "Anomaly map covers European locations");
                    Check(!new[]{"","46|NaN","40.71|-74.01","35.68|139.69","30.04|31.24","39.93|32.86","55.01|82.92"}.Any(EuropeanForecast),
                        "Anomaly map hidden outside Europe or without a location");
                    string chartUrl=AnomalyUrl(new System.Windows.Point(14.511,46.059));
                    Check(chartUrl.Contains("element=2mtemp_anom") && chartUrl.Contains("lat=46.06&lon=14.51") && !chartUrl.Contains("dtg=") && !chartUrl.Contains("&run="),
                        "WXCharts uses latest run and rounded coordinates");
                    var scans=new[]{DateTime.Today,DateTime.Today.AddMinutes(5),DateTime.Today.AddMinutes(10)};
                    Check(RadarIndex(scans,null)==2 && RadarIndex(scans,scans[1])==1 &&
                        RadarIndex(scans,scans[0].AddMinutes(-5))==0,"Radar follows latest or retains historical selection");
                    Check(RadarWorld(14.51,46.06).X<RadarWorld(15.65,46.56).X &&
                        RadarWorld(14.51,46.06).Y>RadarWorld(15.65,46.56).Y,"Radar aligns with street map axes");
                    RadarMap.CheckExtent(Check);
                    CheckRadarBackup(ui);
                    click("TreesTab");
                    check("Tab","TreesTab");
                    click("GardenTab");
                    check("Tab","GardenTab");
                    var gardenWip=MenuElements<System.Windows.Shapes.Path>(ui.Btn("GardenTab")).SingleOrDefault(tb=>Object.Equals(tb.Tag,"GardenWip"));
                    Check(gardenWip!=null && gardenWip.Opacity==1 && gardenWip.RenderTransform is RotateTransform &&
                          ((RotateTransform)gardenWip.RenderTransform).Angle==-35 && !gardenWip.IsHitTestVisible &&
                          ((SolidColorBrush)gardenWip.Fill).Color==Color.FromRgb(255,53,53) && ((SolidColorBrush)gardenWip.Stroke).Color==Colors.Black && gardenWip.StrokeThickness==.8 &&
                          MenuElements<TextBlock>(ui.Btn("GardenTab")).Any(tb=>tb.Text==(string)ui.Btn("GardenTab").Content),
                          "Garden WIP opaque red with black outline, diagonal, not hit-testable; localized label preserved");
                    Check(ui.OnGarden && ui.UI<Grid>("TreePage").Visibility==Visibility.Collapsed &&
                        ui.db.Gardens.Count==0,"sample garden stays out of the journal");
                    ui.garden.CheckEditor(Check);
                    ui.garden.CheckSeedPanel(Check,root);
                    Check(ui.db.Gardens.Count==0,"garden editor gestures do not persist a sample");
                    click("TreesTab");
                    check("Tab","TreesTab");
                    check("Filter","All");
                    click("Archived");
                    check("Filter","Archived");
                    var indicator=ui.UI<Border>("FilterGlide");
                    var scale=(ScaleTransform)((TransformGroup)indicator.RenderTransform).Children[0];
                    Check(scale.HasAnimatedProperties==SystemParameters.ClientAreaAnimation,
                        "glide follows Windows animation preference");
                    click("Planted"); click("Planned");
                    check("Filter","Planned");
                    ui.win.Width=1300;
                    check("Filter","Planned");
                    click("All");
                    store.Upsert(new Tree{Species="Apple",Variety="Gala"},new string[0]);
                    double initialHeight=ui.win.Height;
                    ui.win.Width=ui.win.MinWidth;
                    ui.win.Height=ui.win.MinHeight;
                    ui.Refresh(null,true);
                    foreach(var code in new[]{"sl","de","en"}) {
                        ui.ChangeLanguage(code);
                        ui.win.UpdateLayout();
                        var first=(ListBoxItem)ui.list.ItemContainerGenerator.ContainerFromIndex(0);
                        Check(first!=null && first.ActualHeight>=46 && ui.list.ActualHeight>=first.ActualHeight &&
                            ((Row)ui.list.Items[0]).StatusLabel==Lang.Status("Planted"),
                            "minimum window fits a complete plant row and localized status "+code);
                        CheckPlantToolbar(ui,click,code);
                    }
                    ui.win.Width=1300;
                    ui.win.Height=initialHeight;
                    ui.win.UpdateLayout();
                    Check(ui.UI<Grid>("TreePage").Margin.Top==24,"normal plant view spacing returns after resize");
                    for(int i=0;i<18;i++)
                        store.Upsert(new Tree{Species="Pear",Status="Planned",Ripening=RipeningPeriod.Week(8,1)},new string[0]);
                    click("HarvestTab");
                    check("Tab","HarvestTab");
                    var planned=ui.UI<CheckBox>("ShowPlannedHarvest");
                    var knob=(FrameworkElement)planned.Template.FindName("Knob",planned);
                    var track=(Border)planned.Template.FindName("ActiveTrack",planned);
                    Check(SquashFrames(0,1,2,3,4,5).Duration.TimeSpan.TotalMilliseconds==450,"toggle squash duration");
                    foreach(var palette in new[]{ColorPalette.MossyMidnight,ColorPalette.CharcoalGrove,ColorPalette.DaylightBlaze}) {
                        ui.theme.Apply(palette);
                        ui.win.UpdateLayout();
                        var fixedPosition=planned.TranslatePoint(new Point(),ui.win);
                        var fields=new[]{"HarvestPrefix","HarvestDated","HarvestOf","HarvestTotal","HarvestEntries"};
                        Func<Point[]> positions=()=>fields.Select(name=>ui.Text(name).TranslatePoint(new Point(),ui.win)).ToArray();
                        var fixedFields=positions();
                        foreach(bool on in new[]{false,true}) {
                            planned.IsChecked=on;
                            ui.win.UpdateLayout();
                            Check(fixedFields.SequenceEqual(positions()),"fixed harvest counter fields "+palette+" "+on);
                            Check(planned.TranslatePoint(new Point(),ui.win)==fixedPosition &&
                                ui.HarvestCountText().Contains(on?"18 of 19":"0 of 1"),
                                "stationary calendar switch across count and scrollbar changes "+palette+" "+on+" "+fixedPosition+" to "+planned.TranslatePoint(new Point(),ui.win)+" "+ui.HarvestCountText());
                            Check(track.ActualWidth==52 && knob.ActualWidth==22 &&
                                knob.HorizontalAlignment==(on?HorizontalAlignment.Right:HorizontalAlignment.Left) &&
                                (double)track.GetAnimationBaseValue(UIElement.OpacityProperty)==(on?1:0) &&
                                (knob.RenderTransform is TransformGroup)==SystemParameters.ClientAreaAnimation &&
                                ((SolidColorBrush)track.Background).Color==ui.theme["HarvestSwitchOn"].Color,
                                "planned toggle "+palette+" "+on);
                        }
                    }
                    click("GroupHarvest");
                    check("Harvest","GroupHarvest");
                    click("AllHarvest");
                    check("Harvest","AllHarvest");
                    click("TreesTab");
                    click("Settings");
                    foreach(string name in new[]{"Slovenian","German","English"}) {
                        click(name);
                        check("Language",name);
                    }
                    foreach(string name in new[]{"MossyMidnight","CharcoalGrove","DaylightBlaze"}) {
                        ui.UI<RadioButton>(name).IsChecked=true;
                        check("Palette",name);
                    }
                    click("CloseSettings");
                    click("New");
                    Check(ui.newPlantSurface.SplitTarget && !ui.Btn("New").IsEnabled && ui.Btn("New").Opacity==1,
                        "new plant keeps the split visible without enabling a second editor");
                    check("Status","SetPlanted");
                    click("SetPlanned");
                    check("Status","SetPlanned");
                    click("SetPlanted");
                    check("Status","SetPlanted");
                    ui.Cancel();
                    Check(!ui.editing && !ui.newPlantSurface.SplitTarget,"cancel rejoins the add button");
                    ui.Edit(store.Trees[0]);
                    Check(!ui.newPlantSurface.SplitTarget,"editing an existing plant does not split Add plant");
                } finally {
                    ui.Mode(false);
                    ui.win.Close();
                    Lang.Code=language;
                }
            }
        }

        static void CheckPaletteWithFlowerSymbol(string root)
        {
            using(var data=new Store(Path.Combine(root,"flower-palette"))) {
                var kaki=new Tree{Species="Persimmon",Variety="Cioccolatino"};
                var berry=new Tree{Species="Haskap",Variety="Kuchi"};
                data.Upsert(kaki,new string[0]);
                data.Upsert(berry,new string[0]);
                data.SavePalette(ColorPalette.CharcoalGrove);
                var ui=new App(data);
                ui.win.ShowActivated=false;
                ui.win.ShowInTaskbar=false;
                ui.win.Opacity=0;
                try {
                    ui.win.Show();
                    ui.Refresh(berry.Id,true);
                    ui.win.UpdateLayout();
                    Check(ui.current.Id==berry.Id && ui.list.Items.Cast<Row>().Any(r=>r.Data.Id==kaki.Id && r.Sex=="B"),
                        "Kuchi card with a two-color Cioccolatino symbol in the list");
                    ui.Btn("Settings").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    foreach(var color in new[]{ColorPalette.DaylightBlaze,ColorPalette.MossyMidnight,ColorPalette.CharcoalGrove}) {
                        var old=(LinearGradientBrush)ui.win.FindResource("BothSex");
                        old.Freeze();
                        ui.UI<RadioButton>(color.ToString()).IsChecked=true;
                        ui.win.UpdateLayout();
                        var brush=(LinearGradientBrush)ui.win.FindResource("BothSex");
                        Check(brush!=old && brush.IsFrozen && brush.GradientStops.Count==4 &&
                            brush.GradientStops[0].Color==ui.theme["FemaleSex"].Color &&
                            brush.GradientStops[3].Color==ui.theme["MaleSex"].Color &&
                            data.LoadPalette()==color && ui.current.Id==berry.Id &&
                            ui.UI<StackPanel>("SavedVarietySourcePanel").Children.OfType<DockPanel>().Count()==2 &&
                            ui.UI<StackPanel>("SavedVarietySourcePanel").Visibility==Visibility.Collapsed,
                            "switch palette with frozen list gradient "+color);
                    }
                    ui.CloseSettings();
                    ui.Refresh(kaki.Id,true);
                    var symbol=ui.Text("Kind").Inlines.OfType<System.Windows.Documents.Run>()
                        .Single(r=>r.Text.Contains("\u26A5"));
                    ui.UI<RadioButton>("DaylightBlaze").IsChecked=true;
                    Check(symbol.Foreground==ui.win.FindResource("BothSex"),"visible card updates the two-color symbol");
                } finally {ui.win.Close();}
            }
        }

        static void CheckSettings(string root,bool create)
        {
            if(create) CheckPaletteWithFlowerSymbol(root);
            foreach(ColorPalette palette in Enum.GetValues(typeof(ColorPalette))) {
                using(var data=new Store(Path.Combine(root,"saved-"+palette))) {
                    if(create) {
                        Check(data.LastPage(2022)==1,"new reference starts on the first page");
                        data.SavePage(2022,82);
                        data.SavePage(202202,3);
                    } else Check(data.LastPage(2022)==82 && data.LastPage(202202)==3,"independent reading positions for both 2022 PDFs");
                    if(create) {
                        var ui=new App(data);
                        ui.UI<RadioButton>("MossyMidnight").IsChecked=true;
                        ui.UI<RadioButton>(palette.ToString()).IsChecked=true;
                    } else {
                        var ui=new App(data);
                        Check(ui.UI<RadioButton>(palette.ToString()).IsChecked==true &&
                            data.LoadPalette()==palette,"restart with "+palette);
                    }
                }
            }
            string folder=Path.Combine(root,"theme");
            using(var store=new Store(folder)) {
                if(create) Check(store.LoadPalette()==ColorPalette.DaylightBlaze,"default palette");
                var path=Path.Combine(folder,"theme.txt");
                foreach(var old in new[]{"Light","Dark"}) {
                    File.WriteAllText(path,old);
                    var migrated=new App(store);
                    var name=old=="Light"?"DaylightBlaze":"MossyMidnight";
                    Check(migrated.UI<RadioButton>(name).IsChecked==true &&
                        migrated.win.Background.ToString()==(old=="Light"?"#FFF5F6F0":"#FF101B16") &&
                        File.ReadAllText(path)==old,"legacy "+old+" without rewriting settings");
                }
                var app=new App(store);
                Action<string> click=name=>app.Btn(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                click("Settings");
                var cards=app.UI<StackPanel>("PaletteChoices").Children.Cast<RadioButton>().ToArray();
                Check(cards.Length==3 && app.win.FindName("DarkMode")==null &&
                    app.UI<Grid>("SettingsPanel").Visibility==Visibility.Visible &&
                    app.Btn("English").IsEnabled && app.Btn("Slovenian").IsEnabled,"three palettes, language selection");
                var live=app.theme["Text"];
                foreach(var card in cards) {
                    card.IsChecked=true;
                    var preview=(SolidColorBrush[])card.Tag;
                    var brushes=new[]{"CanvasBase","Paper","Text","Green"}.Select(k=>app.theme[k].Color);
                    Check(cards.Count(c=>c.IsChecked==true)==1 && preview.Length==4 &&
                        preview.Select(b=>b.Color).SequenceEqual(brushes) && live.Color==preview[2].Color &&
                        app.win.Background.ToString()==preview[0].ToString() && store.LoadPalette().ToString()==card.Name,
                        "live UI and matching four swatches for "+card.Name);
                }
                click("CloseSettings");
                click("New");
                Check(app.editing && app.Text("EditTitle").Text=="Add plant" && app.UI<Grid>("Workspace").IsEnabled,
                    "sidebar Add plant opens editor");
            }
        }

        static void CheckGerman(string root,bool create)
        {
            string folder=Path.Combine(root,"german");
            using(var store=new Store(folder)) {
                if(create) store.Upsert(new Tree{Species="Apple",Variety="Beličnik",Notes="Planned",Location="Apple",
                    Rootstock="M9",Year="2025",PlantingMonth=7,PlantingDay=13,Ripening=RipeningPeriod.Week(7,13)},new string[0]);
                string file=Path.Combine(folder,"orchard.json");
                var originalBytes=File.ReadAllBytes(file);
                var ui=new App(store);
                Action<string> click=name=>ui.Btn(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(create) {
                    ui.Input("SpeciesFilter").Text="Apple";
                    click("Settings"); click("German");
                    Check(ui.Input("SpeciesFilter").Text=="Apfel","German species filter");
                    click("CloseSettings");
                }
                Check(Lang.Code=="de" && store.LoadLanguage()=="de" && (string)ui.Btn("German").Tag=="active" &&
                    ui.Text("Language").Text=="Sprache" && (string)ui.Btn("TreesTab").Content=="Obstgarten" &&
                    (string)ui.Btn("Settings").ToolTip=="Einstellungen",create?"German live":"German restart");
                var fruits=ui.boxes[1].Suggestions("");
                Check(fruits.Count==107 && fruits.Select(x=>x.DisplayName).Distinct().Count()==107 &&
                    fruits.All(x=>ui.catalog.StoredFruit(x.DisplayName)==x.Name &&
                        ui.catalog.Icon(x.DisplayName)==ui.catalog.Icon(x.Name) &&
                        ui.catalog.ShowsRootstock(x.Name)==ui.catalog.ShowsRootstock(x.DisplayName)),
                    "German 107 species, stable keys, icons and rootstock rules");
                var summaries=new[]{@"..\Catalog\descriptions.tsv",@"..\Catalog\variety-details.tsv"}
                    .SelectMany(path=>File.ReadLines(path).Skip(1)).Select(line=>line.Split('\t').Last()).Distinct().ToList();
                Check(summaries.Count>0 && summaries.All(s=>Lang.Summary(s)!=s && !String.IsNullOrWhiteSpace(Lang.Summary(s))) &&
                    Lang.Summary("Private description")=="Private description","German descriptions including Saskatoon");
                Check(CatalogProse(ui.UI<StackPanel>("SavedVariety")).Any(x=>x.Text.StartsWith("Reift 55 Tage")) &&
                    ui.Text("Title").Text=="Apfel" && ui.Text("Notes").Text=="Planned" && ui.Text("Status").Text=="Gepflanzt" &&
                    ui.catalog.Matches(ui.current,"apfel") && ui.boxes[0].Suggestions("").First().DisplayName=="Alle Obstarten",
                    "German card, search and filter");
                click("Edit");
                Check(ui.Input("SpeciesInput").Text=="Apfel" && ui.Draft().Species=="Apple" &&
                    ui.boxes[2].Suggestions("belicnik").Any(n=>n.Name=="Beličnik") && ui.Draft().Location=="Apple",
                    "German editor, canonical species and original variety");
                click("PickRipening");
                Check(ui.Text("SecondMonth").Text=="Juli" && ui.Text("RipenLength").Text=="7 Tage","German calendar");
                click("RipenCancel");
                ui.boxes[3].Accept(ui.boxes[3].Suggestions("unveredelt").Single());
                Check(ui.Draft().Rootstock=="Lastne korenine","German own roots selection on edit");
                ui.ChangeLanguage("sl");
                Check(ui.Input("RootInput").Text=="Lastne korenine (necepljena)" && ui.Draft().Rootstock=="Lastne korenine","own roots draft language change");
                ui.ChangeLanguage("de");
                ui.Input("NotesInput").Text="Eigene Notiz";
                ui.boxes[2].Accept(ui.boxes[2].Suggestions("zufallssamling").Single());
                Check(ui.Input("RootInput").Text=="Zufallssämling" && ui.Draft().AutomaticSeedlingRootstock,"German seedling");
                ui.ChangeLanguage("sl");
                Check(ui.Input("SpeciesInput").Text=="Jablana" && ui.Input("RootInput").Text=="Naključni sejanec","German to Slovenian");
                ui.ChangeLanguage("en");
                Check(ui.Draft().Notes=="Eigene Notiz" && ui.Draft().Species=="Apple" &&
                    ui.Draft().Rootstock=="Chance seedling" && ui.Draft().AutomaticSeedlingRootstock,"English draft preserved");
                ui.ChangeLanguage("de");
                ui.Mode(false);
                ui.ShowHarvest();
                Check(ui.HarvestCountText().Contains("1 von 1 Eintrag") && Lang.Plants(2)=="2 Pflanzen","German harvest");
                ui.Edit(null);
                ui.boxes[1].Accept(fruits.Single(x=>x.Name=="Saskatoon"));
                Check(ui.Input("RootInput").Text=="","own roots not preselected for Saskatoon");
                ui.boxes[3].Accept(ui.boxes[3].Suggestions("").First());
                Check(ui.Draft().Rootstock==Lang.OwnRoots,"Saskatoon own roots in Add plant");
                ui.boxes[1].Accept(fruits.Single(x=>x.Name=="Black currant"));
                Check(ui.Draft().Species=="Black currant" && ui.Input("SpeciesInput").Text=="Schwarze Johannisbeere" &&
                    ui.UI<StackPanel>("RootstockSection").Visibility==Visibility.Collapsed,"German Add plant and currant");
                ui.boxes[1].Accept(fruits.Single(x=>x.Name=="Pear"));
                ui.boxes[3].Accept(ui.boxes[3].Suggestions("pear seedling").Single(x=>x.Name=="Sejanec hruške"));
                Check(ui.Input("RootInput").Text=="Birnensämling" && ui.Draft().Rootstock=="Sejanec hruške","translated rootstock in Add plant");
                ui.Edit(new Tree{Species="Medlar",Rootstock="Kutina BA 29"});
                Check(ui.Input("RootInput").Text=="Quitte BA 29","translated rootstock in Edit plant");
                ui.ChangeLanguage("en");
                Check(ui.Input("RootInput").Text=="Quince BA 29" && ui.Draft().Rootstock=="Kutina BA 29","translated rootstock keeps saved value");
                ui.Input("RootInput").Text="My custom BA 29";
                ui.ChangeLanguage("sl");
                Check(ui.Draft().Rootstock=="My custom BA 29","manual rootstock preserved");
                ui.ChangeLanguage("de");
                Check(File.ReadAllBytes(file).SequenceEqual(originalBytes),"German preserves original records");
            }
            Lang.Code="en";
        }

        static void CheckLayerLanguage(App ui,string code) {
            var names=code=="sl"?new[]{"Podlage","Samodejno","Najboljši razpoložljivi posnetek","Samo Slovenija","Satelitski posnetek","Ulični zemljevid"}:
                code=="de"?new[]{"Karten","Automatisch","Beste verfügbare Aufnahme","Nur Slowenien","Satellitenbild","Straßenkarte"}:
                new[]{"Layers","Automatic","Best available imagery","Slovenia only","Satellite imagery","Street map"};
            Func<string,int,string> label=(l,i)=>((TextBlock)((StackPanel)((Grid)ui.Btn("Layer"+l).Content).Children[1]).Children[i]).Text;
            Check(ui.Text("LayerTitle").Text==names[0] && label("Auto",0)==names[1] && label("Auto",1)==names[2]+"\nGURS" &&
                label("Slovenia",0)=="DOF25" && label("Slovenia",1)==names[3]+"\nGURS" &&
                label("Satellite",0)==names[4] && label("Satellite",1)=="Sentinel-2\nEOX" &&
                label("Streets",0)==names[5] && label("Streets",1).Contains("OpenStreetMap contributors"),
                "Map layer labels and line breaks translated "+code);
            var bookmarkLabel=ui.Text("BookmarkLabel");
            var full=new FormattedText(Lang.T("Bookmarks"),Lang.Culture,bookmarkLabel.FlowDirection,
                new Typeface(bookmarkLabel.FontFamily,bookmarkLabel.FontStyle,bookmarkLabel.FontWeight,bookmarkLabel.FontStretch),bookmarkLabel.FontSize,Brushes.Black,VisualTreeHelper.GetDpi(bookmarkLabel).PixelsPerDip);
            Check(ui.UI<Grid>("BookmarkButtonGrid").Width-37>=full.WidthIncludingTrailingWhitespace &&
                Math.Abs(ui.UI<System.Windows.Controls.Primitives.Popup>("BookmarkPopup").HorizontalOffset-
                (ui.Btn("OpenBookmarks").Width-ui.UI<Border>("BookmarkSurface").Width))<.01,
                "Entire localized bookmark caption fits and popup stays aligned "+code);
        }
        static void CheckLanguage(string root,bool create)
        {
            string folder=Path.Combine(root,"language");
            using(var store=new Store(folder)) {
                if(create) store.Upsert(new Tree{Species="Apple",Variety="Beličnik",Notes="Planned",Location="Apple",
                    Rootstock="M9",Year="2025",PlantingMonth=7,PlantingDay=13,Ripening=RipeningPeriod.Week(7,13)},new string[0]);
                var file=Path.Combine(folder,"orchard.json");
                var originalBytes=File.ReadAllBytes(file);
                var ui=new App(store);
                Action<string> click=name=>ui.Btn(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(create) {
                    Check(Lang.Code=="en" && (string)ui.Btn("SetPlanted").Content=="Planted","English default");
                    ui.Input("SpeciesFilter").Text="Apple";
                    click("Settings"); click("Slovenian");
                    CheckLayerLanguage(ui,"sl");
                }
                Check(Lang.Code=="sl" && store.LoadLanguage()=="sl" && (string)ui.Btn("TreesTab").Content=="Sadovnjak" &&
                    ui.Text("Language").Text=="Jezik" && (string)ui.Btn("Settings").ToolTip=="Nastavitve" &&
                    (string)ui.Btn("SetPlanted").Content=="Posajena",create?"live Slovenian switch":"Slovenian after process restart");
                if(create) {
                    Check(ui.Input("SpeciesFilter").Text=="Jablana","translate active filter");
                    click("CloseSettings");
                }
                var catalogText=new[]{@"..\Catalog\descriptions.tsv",@"..\Catalog\variety-details.tsv"}
                    .SelectMany(path=>File.ReadLines(path).Skip(1)).Select(line=>line.Split('\t').Last()).Distinct().ToList();
                Check(catalogText.Count>0 && catalogText.All(s=>Lang.Summary(s)!=s && !String.IsNullOrWhiteSpace(Lang.Summary(s))) &&
                    Lang.Summary("Private description")=="Private description","all bundled descriptions translated, custom text unchanged");
                Check(CatalogProse(ui.UI<StackPanel>("SavedVariety")).Any(x=>x.Text.StartsWith("Zori 55 dni")),"Slovenian Beličnik card");
                Check(ui.Text("Title").Text=="Jablana" && ui.Text("Kind").Text=="Beličnik" &&
                    ui.Text("Notes").Text=="Planned" && ui.Text("Status").Text=="Posajena" &&
                    ui.boxes[0].Suggestions("").First().DisplayName=="Vse sadne vrste","localized card and filter, literal notes");
                var fruits=ui.boxes[1].Suggestions("");
                Check(fruits.Count==107 && fruits.All(x=>ui.catalog.StoredFruit(x.DisplayName)==x.Name &&
                    ui.catalog.Icon(x.DisplayName)==ui.catalog.Icon(x.Name) && ui.catalog.ShowsRootstock(x.Name)==ui.catalog.ShowsRootstock(x.DisplayName)),
                    "107 translated species map back to original catalog");
                click("Edit");
                Check(ui.Draft().Species=="Apple" && ui.Draft().Location=="Apple" && ui.Draft().Variety=="Beličnik" &&
                    ui.Input("SpeciesInput").Text=="Jablana" && ui.Text("EditTitle").Text=="Uredi rastlino" &&
                    ui.boxes[2].Suggestions("belicnik").Any(n=>n.Name=="Beličnik"),"Slovenian editor and variety lookup");
                Check(ui.UI<Border>("DraftImage").Visibility==Visibility.Visible && ui.Text("DraftCaption").Text.EndsWith("Beličnik"),"localized draft header Beličnik");
                click("PickRipening");
                Check(ui.Text("SecondMonth").Text=="julij" && ui.Text("RipenLength").Text=="7 dni","translated month and range");
                click("RipenCancel");
                ui.Input("NotesInput").Text="Neshranjeni zapiski";
                click("Settings"); click("English");
                CheckLayerLanguage(ui,"en");
                Check(Lang.Code=="en" && ui.Text("EditTitle").Text=="Edit plant" && ui.Input("SpeciesInput").Text=="Apple" &&
                    ui.Draft().Notes=="Neshranjeni zapiski" && ui.Draft().Date.ToString()=="13 Jul 2025" &&
                    ui.Draft().Ripening.ToString()=="13–19 Jul","live English switch preserves draft and dates");
                Check(ui.Input("VarietyInput").Text=="White Transparent" && ui.Draft().Variety=="Beličnik","English draft retains cultivar identity");
                Check(ui.UI<Border>("DraftImage").Visibility==Visibility.Visible && ui.Text("DraftCaption").Text.EndsWith("White Transparent"),"localized draft header White Transparent");
                click("German");
                CheckLayerLanguage(ui,"de");
                Check(ui.Input("VarietyInput").Text=="Klarapfel" && ui.Draft().Variety=="Beličnik","German draft retains cultivar identity");
                Check(ui.UI<Border>("DraftImage").Visibility==Visibility.Visible && ui.Text("DraftCaption").Text.EndsWith("Klarapfel"),"localized draft header Klarapfel");
                click("Slovenian"); click("CloseSettings");
                ui.Mode(false);
                ui.ShowHarvest();
                Check(ui.HarvestCountText().Contains("1 od 1 vnosa") && (string)ui.Btn("AllHarvest").Content=="Združi vse","Slovenian harvest");
                ui.Edit(null);
                ui.boxes[1].Accept(fruits.Single(x=>x.Name=="Apple"));
                ui.boxes[2].Accept(ui.boxes[2].Suggestions("nakljucni").First(x=>x.Name==SuggestBox.ChanceSeedling));
                Check(ui.Input("RootInput").Text=="Naključni sejanec" && ui.Draft().Species=="Apple" &&
                    ui.Draft().Variety=="Chance seedling" && ui.Draft().Rootstock=="Chance seedling" &&
                    ui.Draft().AutomaticSeedlingRootstock,"Slovenian seedling maps to stable data");
                ui.boxes[1].Accept(fruits.Single(x=>x.Name=="Black currant"));
                Check(ui.Draft().Rootstock=="" && ui.Input("SpeciesInput").Text=="Črni ribez","translated currant hides rootstock");
                ui.Input("VarietyInput").Text="  Moja sorta ";
                ui.Input("SpeciesInput").Text="Moja vrsta";
                ui.Input("RootInput").Text="  Moj izbor ";
                ui.ChangeLanguage("en");
                Check(ui.Input("VarietyInput").Text=="  Moja sorta " && ui.Input("SpeciesInput").Text=="Moja vrsta" &&
                    ui.Input("RootInput").Text=="  Moj izbor ","manual draft text preserved exactly");
                ui.ChangeLanguage("sl");
                Check(File.ReadAllBytes(file).SequenceEqual(originalBytes),"language switching leaves saved orchard untouched");
                if(!create) {
                    ui.ChangeLanguage("en");
                    Check(new App(store).db.LoadLanguage()=="en","return to English persists");
                }
            }
            Lang.Code="en";
        }

        static void CheckRipeningPicker(string root,bool create)
        {
            using(var store=new Store(Path.Combine(root,"picker-limit"))) {
                if(create) {
                    store.Upsert(new Tree{Species="Pear",Ripening=RipeningPeriod.Week(7,20)},new string[0]);
                    store.Upsert(new Tree{Species="Plum",Ripening=new RipeningPeriod{StartMonth=8,StartDay=1,EndMonth=12,EndDay=1}},new string[0]);
                }
                var ui=new App(store);
                Action<string> click=name=>ui.Btn(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Func<string,int,Button> cell=(key,day)=>(Button)ui.UI<Panel>(key+"Days").Children[day-1];
                Action<string,int> pick=(key,day)=>cell(key,day).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(create) {
                    ui.Edit(null);
                    ui.Input("SpeciesInput").Text="Apple";
                    click("PickRipening");
                    Action<int> selectMonth=m=>((Button)ui.UI<Panel>("RipenMonths").Children[m-1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    for(int m=1;m<=12;m++) {
                        selectMonth(m);
                        Check(ui.Text("SecondMonth").Text==System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(m),
                            "month button centers month "+m);
                    }
                    Check(ui.Text("FirstMonth").Text=="November" && ui.Text("ThirdMonth").Text=="January","December centered across year boundary");
                    pick("Second",29);
                    selectMonth(1);
                    Check(ui.Text("FirstMonth").Text=="December" && ui.Text("SecondMonth").Text=="January" &&
                        ui.Text("ThirdMonth").Text=="February" && cell("Third",29)!=null,"three consecutive months across New Year");
                    pick("Third",8);
                    Check(ui.pendingRipening.ToString()=="29 Dec – 8 Feb" && !ui.ripeningSwapped &&
                        cell("Second",31).Background==ui.theme["DateRange"],"third month selectable and intervening month highlighted");
                    click("RipenNext");
                    Check(ui.Text("FirstMonth").Text=="January" && ui.Text("ThirdMonth").Text=="March","advance one month");
                    click("RipenPrev");
                    Check(ui.Text("FirstMonth").Text=="December","return one month");
                    click("RipenStart");
                    ui.RenderRipening(5);
                    pick("Second",1);
                    ui.PickRipeningDay(8,8);
                    Check(ui.pendingRipening.Value.Length==100 && ui.Btn("RipenConfirm").IsEnabled && !ui.ripeningSwapped,"100 days accepted");
                    ui.PickRipeningDay(8,9);
                    Check(ui.pendingRipening.Value.Length>100 && !ui.Btn("RipenConfirm").IsEnabled &&
                        ui.Text("RipenHint").Text.Contains("100"),"101 days too long in both directions");
                    ui.CloseRipening(true);
                    Check(!ui.Draft().Ripening.HasValue && ui.UI<Grid>("RipeningPanel").Visibility==Visibility.Visible,"invalid range cannot reach draft");
                    click("RipenStart");
                    ui.RenderRipening(7);
                    pick("Second",26);
                    pick("Second",13);
                    Check(ui.pendingRipening.ToString()=="13–26 Jul" && ui.Text("RipenHint").Text.Contains("swapped") &&
                        cell("Second",13).Tag as string=="active" && cell("Second",25).Background==ui.theme["DateRange"] &&
                        cell("Second",26).Tag as string=="active","correct reversed dates, highlight and notify immediately");
                    click("RipenConfirm");
                    store.Upsert(ui.Draft(),ui.paths);
                    ui.Mode(false);
                }
                Check(store.Trees.Single(t=>t.Species=="Plum").Ripening.Value.Length==123,"legacy range retained");
                ui.UI<ComboBox>("PlantSort").SelectedValue="Ripening";
                ui.Refresh(store.Trees.Single(t=>t.Species=="Apple").Id);
                Check(ui.list.Items.Cast<Row>().Select(r=>r.Data.Species).SequenceEqual(new[]{"Apple","Pear","Plum"}),"Ripening time uses corrected start");
                ui.ShowHarvest();
                var first=ui.UI<Panel>("HarvestRows").Children.OfType<Grid>().First(r=>r.Tag is Tree);
                Check(((Tree)first.Tag).Species=="Apple" && first.Children.OfType<TextBlock>().Any(t=>t.Text=="13–26 Jul"),"Harvest Overview shows corrected dates in order");
                ui.Edit((Tree)first.Tag);
                click("PickRipening");
                Check(ui.pendingRipening.ToString()=="13–26 Jul" && !ui.ripeningSwapped && ui.Text("SecondMonth").Text=="July","Edit reopens corrected range without swapping");
                click("RipenCancel");
            }
        }

        static void CheckMapNavigation(string root,bool create) {
            var folder=Path.Combine(root,"map-navigation");
            var zip=Path.Combine(root,"map-navigation.zip");
            using(var store=new Store(folder)) {
                if(create) store.Upsert(new Tree{Species="Apple",Latitude=46.03,Longitude=14.52},new string[0]);
                var ui=new App(store);
                ui.DisplayMap(true);
                ui.mapView.Measure(new Size(900,510));
                ui.mapView.Arrange(new Rect(0,0,900,510));
                Action<string> click=k=>ui.Btn(k).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Action<string> search=q=>{ui.Input("GoLocation").Text=q;click("GoCenter");};
                // The live map action brushes must switch with all three themes.
                var pointActions=ui.UI<Grid>("PointActions");
                var pointDiscs=pointActions.Children.OfType<System.Windows.Shapes.Ellipse>().ToArray();
                var pointBridge=ui.UI<System.Windows.Shapes.Path>("PointBridge");
                var pointPlus=ui.UI<System.Windows.Shapes.Path>("PointPlus");
                var pointBookmark=(System.Windows.Shapes.Path)ui.Btn("BookmarkHere").Content;
                var pointPlant=(System.Windows.Shapes.Path)((Grid)((Viewbox)ui.Btn("AddHere").Content).Child).Children[0];
                var mapPalettes=new[]{ColorPalette.DaylightBlaze,ColorPalette.MossyMidnight,ColorPalette.CharcoalGrove,ColorPalette.DaylightBlaze};
                var mapFills=new[]{"FFFFFF","1B2C25","414141","FFFFFF"};
                var mapEdges=new[]{"D6DFD6","416151","414141","D6DFD6"};
                var mapPlus=new[]{"A6600C","FFD396","FFA139","A6600C"};
                var mapBookmark=new[]{"2474A9","99CAFF","A6CBFF","2474A9"};
                var mapPlant=new[]{"21563E","B4DBAF","B4DBAF","21563E"};
                var mapHoverFill=new[]{"ECF4E8","294C3A","20FFFFFF","ECF4E8"};
                var mapHoverEdge=new[]{"79A783","77CF9E","00000000","79A783"};
                Func<Brush,string,bool> hasColour=(brush,hex)=>brush is SolidColorBrush && ((SolidColorBrush)brush).Color==Art.Ink(hex).Color;
                for(int n=0;n<mapPalettes.Length;n++) {
                    ui.theme.Apply(mapPalettes[n]);
                    ui.win.UpdateLayout();
                    Check(pointDiscs.Length==3 && pointDiscs.All(d=>d.Width==32 && hasColour(d.Fill,mapFills[n]) && hasColour(d.Stroke,mapEdges[n])) &&
                        hasColour(pointBridge.Fill,mapFills[n]),"map gooey discs and bridge "+mapPalettes[n]);
                    Check(hasColour(pointPlus.Stroke,mapPlus[n]) && hasColour(pointBookmark.Stroke,mapBookmark[n]) &&
                        hasColour(pointPlant.Stroke,mapPlant[n]),"map gooey action icon colours "+mapPalettes[n]);
                    Check(hasColour(ui.theme["PointActionHoverFill"],mapHoverFill[n]) &&
                        hasColour(ui.theme["PointActionHoverEdge"],mapHoverEdge[n]),"map gooey hover palette "+mapPalettes[n]);
                }
                // Recreate the shrinking-width bug: closed width must not undershoot the 32-DIP disc.
                var closeAction=PointActionWidthAnimation(false);
                var openAction=PointActionWidthAnimation(true);
                Check((double)PointActionWidthAnimation(true,true).To==112 && (double)closeAction.To==32 && (double)openAction.To==72 && pointActions.MinWidth==32 &&
                    pointDiscs.All(d=>d.Width==32 && d.Height==32 && d.Stretch==Stretch.Uniform),
                    "gooey actions retain a square 32-DIP disc");
                Check(Enumerable.Range(0,101).All(i=>72+(32-72)*closeAction.EasingFunction.Ease(i/100.0)>=32-0.00001),
                    "gooey close never undershoots the disc diameter");
                Check(Enumerable.Range(0,101).All(i=>32+(72-32)*openAction.EasingFunction.Ease(i/100.0)>=32-0.00001),
                    "gooey opening never clips the circle");
                Check(pointBridge.Visibility==Visibility.Collapsed,"gooey bridge hidden at rest");
                ui.theme.Apply(store.LoadPalette());
                Func<double,double,bool> centered=(lat,lon)=>(ui.FromScreen(ui.Mid)-new Point(lon,lat)).Length<1e-7;
                if(create) {
                    search("46.057908, 14.503194");
                    Check(centered(46.057908,14.503194),"decimal GPS latitude then longitude");
                    search("46°03'41.0\"N 14°30'35.0\"E");
                    Check(centered(46.06138889,14.50972222),"ASCII DMS seconds distinct from decimal example");
                    search(" 46° 03′ 41,0″ s, 14°30’35.0” w ");
                    Check(centered(-46.06138889,-14.50972222),"typographic DMS west and south");
                    search("46d03'41.0\"N 14d30'35.0\"E");
                    Check(centered(46.06138889,14.50972222),"ASCII-only DMS");
                    search("46,057908; 14,503194");
                    Check(centered(46.057908,14.503194),"semicolon-separated decimal commas");
                    search("-46.057908, -14.503194");
                    Check(centered(-46.057908,-14.503194),"negative decimal GPS");
                    foreach(var text in new[]{"460000.25, 100000.50","E = 460000.25 N = 100000.50","D96/TM E 460000.25, N 100000.50","E 460000,25 N 100000,50"}) {
                        search(text);
                        Check(ui.clickedPoint.HasValue && ui.clickedPoint.Value.Grid==new Point(460000.25,100000.50) &&
                            (MapProjection.Ground(ui.ViewCenter())-new Point(460000.25,100000.50)).Length<.01,"D96 projection "+text);
                    }
                    var previous=ui.mapCenter;
                    int zoom=ui.level;
                    foreach(var q in new[]{"46°60'0\"N 14°5'35\"E","46°25'60\"N 14°5'35\"E","46°03'41\"E 14°30'35\"N",
                        "46°03'41\"N 14°30'35\"N","90°0'1\"N 14°0'0\"E","46°0'0\"N 180°0'1\"E","90, 14","-91, 14","14, 181",
                        "100000.50, 460000.25","E 999999 N 999999","460000,100000,50","46°03'41N 14°30'35E"}) {
                        search(q);
                        Check(ui.mapCenter==previous && ui.level==zoom && !ui.clickedPoint.HasValue &&
                            ui.Text("Coordinates").Text.Length>0,"invalid coordinate does not move map "+q);
                    }
                    search("46.057908, 14.503194");
                    ui.SetView(new Point(15,46),16);
                    click("OpenBookmarks");
                    Check(ui.UI<TextBlock>("NoBookmarks").Visibility==Visibility.Visible,"bookmark list starts empty");
                    click("NewBookmark");
                    ui.Input("BookmarkName").Text="  Grič  ";
                    click("SaveBookmark");
                    Check(store.Bookmarks.Single().Name=="Grič" && Math.Abs(store.Bookmarks[0].Longitude-15)<1e-8,
                        "bookmark saves center rather than selected point");
                    Check(ui.Text("BookmarkLabel").Text=="Grič","current bookmark visible beside search");
                    click("NewBookmark");
                    ui.Input("BookmarkName").Text="grič";
                    click("SaveBookmark");
                    Check(store.Bookmarks.Count==1 && ui.Text("BookmarkError").Visibility==Visibility.Visible,"reject duplicate bookmark");
                    click("CloseBookmarks");
                    ui.SetView(new Point(14,45.8),12);
                    Check(ui.Text("BookmarkLabel").Text==Lang.T("Bookmarks"),"moving away clears the bookmark label");
                    click("OpenBookmarks");
                    ui.EditBookmark(store.Bookmarks.Single());
                    ui.Input("BookmarkName").Text="Hrib";
                    click("SaveBookmark");
                    Check(store.Bookmarks.Single().Name=="Hrib" && store.Bookmarks[0].Zoom==16,"rename retains original zoom");
                    ui.EditBookmark(store.Bookmarks.Single());
                    ui.UI<CheckBox>("BookmarkMove").IsChecked=true;
                    click("SaveBookmark");
                    store.Save(store.Trees);
                    store.Export(zip);
                } else {
                    click("OpenBookmarks");
                    var row=(DockPanel)ui.UI<StackPanel>("BookmarkRows").Children[0];
                    ((Button)row.Children[2]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(centered(45.8,14) && ui.level==12 && !ui.clickedPoint.HasValue && !ui.adjustOverview,
                        "bookmark click centers at updated zoom after restart without selecting a trunk");
                    Check(ui.Text("BookmarkLabel").Text=="Hrib","saved bookmark visible after restart");
                    ui.DeleteBookmark(store.Bookmarks.Single());
                    Check(store.Bookmarks.Count==0,"bookmark deletion");
                    ui.ReadCoordinates(ui.Mid+new Vector(35,12));
                    var chosenGeo=ui.clickedPoint.Value.Geo;
                    var previousKey=ui.weatherKey;
                    ui.weatherKey="";
                    ui.PositionMapTools();
                    Check(ui.Btn("WeatherHere").Visibility==Visibility.Visible && ui.Btn("AddHere").HorizontalAlignment==HorizontalAlignment.Center,"weather option offered without saved forecast");
                    ui.weatherKey="46.05|14.51";
                    ui.PositionMapTools();
                    Check(ui.Btn("WeatherHere").Visibility==Visibility.Collapsed && ui.Btn("AddHere").HorizontalAlignment==HorizontalAlignment.Right,"weather option hidden for configured forecast");
                    Point? weatherResult=null;
                    ui.weatherPick=point=>weatherResult=point;
                    ui.ReadCoordinates(ui.Mid+new Vector(17,9));
                    ui.ReadCoordinates(ui.Mid+new Vector(35,12));
                    Check(!weatherResult.HasValue && ui.UI<Grid>("PointActions").Visibility==Visibility.Visible &&
                        ui.Btn("BookmarkHere").Visibility==Visibility.Visible && ui.Btn("WeatherHere").Visibility==Visibility.Visible &&
                        ui.Btn("AddHere").Visibility==Visibility.Collapsed && ui.UI<FrameworkElement>("PointMiddleDisc").Visibility==Visibility.Collapsed,
                        "weather picker waits at two-action menu even with saved forecast");
                    click("WeatherHere");
                    Check(weatherResult.HasValue && weatherResult.Value==chosenGeo,"weather action returns latest point");
                    ui.weatherPick=null;
                    ui.PositionMapTools();
                    Check(ui.Btn("AddHere").Visibility==Visibility.Visible && ui.Btn("WeatherHere").Visibility==Visibility.Collapsed,
                        "ordinary map restores plant action after weather picker");
                    ui.weatherKey=previousKey;
                    ui.PositionMapTools();
                    click("BookmarkHere");
                    ui.Input("BookmarkName").Text="Point test";
                    click("SaveBookmark");
                    var fromPoint=store.Bookmarks.Single();
                    Check(Math.Abs(fromPoint.Longitude-chosenGeo.X)<1e-8 && Math.Abs(fromPoint.Latitude-chosenGeo.Y)<1e-8 &&
                        (chosenGeo-ui.ViewCenter()).Length>1e-7,"split bookmark saves selected point away from center");
                    ui.DeleteBookmark(fromPoint);
                    store.Restore(zip);
                    Check(store.Bookmarks.Single().Name=="Hrib" && store.Bookmarks[0].Zoom==12 &&
                        Math.Abs(store.Bookmarks[0].Latitude-45.8)<1e-7,"ZIP restores bookmark name, center and zoom");
                    string legacy=Path.Combine(root,"legacy-navigation.zip");
                    using(var f=File.Create(legacy))
                    using(var z=new ZipArchive(f,ZipArchiveMode.Create))
                    using(var w=new StreamWriter(z.CreateEntry("orchard.json").Open())) w.Write("{\"Version\":1,\"Trees\":[]}");
                    string prior=store.Restore(legacy);
                    Check(store.Bookmarks.Count==0 && !store.NeedsRecovery,"old ZIP without bookmarks");
                    store.Restore(prior);
                }
                Check(store.Trees.Single().Latitude==46.03 && store.Trees.Single().Longitude==14.52,"navigation preserves plant coordinates");
                ui.SelectMap(true);
                if(create) {
                    ui.SwitchLayer(Layer.Satellite);
                    ui.SetView(new Point(-122.41,37.77),18,true);
                    ui.SelectMap(false);
                    ui.Edit(null);
                    ui.BeginPick();
                    ui.SwitchLayer(Layer.Auto);
                    ui.SetView(new Point(14.51,46.05),19);
                    ui.FinishPick(false);
                    ui.Mode(false);
                    ui.SelectMap(true);
                    Check(ui.satellite && centered(37.77,-122.41) && ui.level==18 && !ui.fitted,
                        "temporary picker does not overwrite the Location tab");
                    ui.SetView(new Point(14.37,46.12),16,true);
                    ui.RememberLocation();
                } else {
                    Check(ui.satellite && centered(46.12,14.37) && ui.level==16 && !ui.clickedPoint.HasValue,
                        "center, zoom and layer survive restart and backup restore");
                    ui.FitOnline();
                    Check(ui.fitted && centered(46.03,14.52),"Fit overrides the restored view");
                }
                ui.SelectMap(false);
                Check(new[]{"","1|Auto|NaN|46|19|0","1|Auto|15|90|19|0","1|Streets|0|0|23|0",
                        "1|Unknown|15|46|12|0","1|Slovenia|15|46|0|0","1|Auto|15|46|19|Infinity"}
                    .All(v=>SavedMap.Parse(v)==null),"invalid map preferences ignored");
            }
        }

        static void CheckHarvestFilter(string root,bool create)
        {
            string folder=Path.Combine(root,"calendar-filter");
            using(var store=new Store(folder)) {
                if(create) {
                    store.Upsert(new Tree{Species="Apple",Variety="Gala",Ripening=RipeningPeriod.Week(7,1)},new string[0]);
                    store.Upsert(new Tree{Species="Apple",Variety="Alba",Status="Planned",Ripening=RipeningPeriod.Week(7,4)},new string[0]);
                    store.Upsert(new Tree{Species="Pear",Status="Planned",Ripening=RipeningPeriod.Week(8,1)},new string[0]);
                    store.Upsert(new Tree{Species="Plum"},new string[0]);
                    store.Upsert(new Tree{Species="Pear",Status="Planned"},new string[0]);
                }
                var path=Path.Combine(folder,"orchard.json");
                var original=File.ReadAllBytes(path);
                var ui=new App(store);
                ui.ShowHarvest();
                var toggle=ui.UI<CheckBox>("ShowPlannedHarvest");
                Check(toggle.IsChecked==create && ui.inspectedHarvest.Plants.Length==(create?3:1),
                    create?"planned visible by default":"planted-only calendar after restart");
                if(!create) Check(ui.harvestMode==HarvestMode.Everything && ui.TableDayPinned,
                    "saved filter coexists with selected view and pinned day");
                foreach(HarvestMode mode in Enum.GetValues(typeof(HarvestMode))) {
                    ui.ChangeHarvestMode(mode);
                    toggle.IsChecked=true;
                    Check(ui.inspectedHarvest.Plants.Length==3 && ui.inspectedHarvest.Overlap.Any(v=>v) &&
                        ui.Text("UndatedCount").Text=="2" && ui.Text("HarvestPlannedLabel").Visibility==Visibility.Visible,
                        "planned plants return "+mode);
                    toggle.IsChecked=false;
                    ui.InspectDay(RipeningPeriod.Index(7,5),true);
                    Check(ui.inspectedHarvest.Plants.Single().Variety=="Gala" && !ui.inspectedHarvest.Planned.Any(v=>v) &&
                        ui.UI<WrapPanel>("SummaryPlants").Children.Count==1 && ui.HarvestCountText().Contains("1 of 2") &&
                        ui.Text("UndatedCount").Text=="1" && ui.Text("HarvestPlannedLabel").Visibility==Visibility.Collapsed,
                        "calendar filters bands, selection, legend, and undated records "+mode);
                    var rows=ui.UI<Panel>("HarvestRows").Children;
                    if(mode==HarvestMode.Individual)
                        Check(rows.OfType<Grid>().Count(r=>r.Tag is Tree)==1,"one planted row");
                    if(mode==HarvestMode.Species)
                        Check(((HarvestGroup)rows.OfType<System.Windows.Controls.Primitives.ToggleButton>().Single().Tag).Plants.Length==1,
                            "planned-only species removed and mixed species filtered");
                    if(mode==HarvestMode.Everything)
                        Check(ui.Text("SummaryCounts").Text.StartsWith("1 plant "),"combined count only includes planted plants");
                }
                ui.ChangeHarvestMode(HarvestMode.Everything);
                foreach(var language in new[]{"sl","de","en"}) {
                    ui.ChangeLanguage(language);
                    var heading=(DockPanel)toggle.Parent;
                    heading.Measure(new Size(Double.PositiveInfinity,Double.PositiveInfinity));
                    Check((string)toggle.Content==Lang.T("Show planned plants") && toggle.IsChecked==false && heading.DesiredSize.Width<=750,
                        "localized harvest filter fits "+language+" "+heading.DesiredSize.Width);
                }
                Check(original.SequenceEqual(File.ReadAllBytes(path)) && store.ActivePlants.Count()==5,
                    "calendar filter leaves all plant records intact");
                if(!create) {
                    toggle.IsChecked=true;
                    Check(!store.LoadHarvestView().HidePlanned,"turning planned plants back on persists");
                }
            }
        }

        static void CheckHarvestView(string root,bool create)
        {
            using(var legacy=new Store(Path.Combine(root,"legacy-view"))) {
                File.WriteAllText(Path.Combine(root,"legacy-view","harvest-view.json"),"{\"Grouped\":true,\"Expanded\":[\"id:apple\"]}");
                var old=legacy.LoadHarvestView();
                Check(!old.HidePlanned && old.SelectedMode==HarvestMode.Species && old.Expanded.Single()=="id:apple","legacy species preferences load");
            }
            foreach(HarvestMode mode in Enum.GetValues(typeof(HarvestMode))) {
                string folder=Path.Combine(root,"harvest-view-"+mode);
                using(var store=new Store(folder)) {
                    if(create) {
                        foreach(string species in new[]{"Apple","Pear","Plum"})
                            store.Upsert(new Tree{Species=species,Ripening=RipeningPeriod.Week(7,1)},new string[0]);
                    }
                    var before=File.ReadAllBytes(Path.Combine(folder,"orchard.json"));
                    var ui=new App(store);
                    ui.ShowHarvest();
                    if(create) Check(ui.harvestMode==HarvestMode.Individual,"first harvest visit defaults to chronological order");
                    else Check(ui.harvestMode==mode && ui.pinnedDay==0 && ui.TableDayPinned,
                        "harvest mode, pinned day and table lock after restart: "+mode);
                    ui.ChangeHarvestMode(HarvestMode.Species);
                    var headers=ui.UI<Panel>("HarvestRows").Children.OfType<System.Windows.Controls.Primitives.ToggleButton>().ToArray();
                    if(create) {
                        headers[0].IsChecked=true;
                        headers[1].IsChecked=true;
                        headers[2].IsChecked=true;
                        headers[1].IsChecked=false;
                        ui.ChangeHarvestMode(mode);
                        ui.InspectDay(0,true);
                        ui.ChangeHarvestMode(mode==HarvestMode.Everything?HarvestMode.Species:HarvestMode.Everything);
                        Check(ui.TableDayPinned && ui.selectedDay==0 && ui.UI<FrameworkElement>("HarvestPin").Visibility==Visibility.Visible,
                            "pinned day stays visible when switching views from "+mode);
                        ui.ChangeHarvestMode(mode);
                    } else {
                        Check(headers.Length==3 && headers[0].IsChecked==true && headers[1].IsChecked==false &&
                            headers[2].IsChecked==true,"individual expanded and collapsed species survive restart: "+mode);
                    }
                    Check(File.ReadAllBytes(Path.Combine(folder,"orchard.json")).SequenceEqual(before),
                        "harvest view changes leave plant records intact");
                }
            }
        }

        static void CheckHarvest(string root,bool create)
        {
            string folder=Path.Combine(root,"harvest");
            using(var store=new Store(folder)) {
                var ui=new App(store);
                Action<Button> press=b=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Action<string> click=name=>press(ui.Btn(name));
                Action<string,int> pick=(grid,index)=>press((Button)ui.UI<Panel>(grid).Children[index-1]);
                Action save=()=>{ store.Upsert(ui.Draft(),ui.paths); ui.Mode(false); };
                Func<string,Grid[]> rows=name=>ui.UI<Panel>(name).Children.Cast<Grid>().Where(r=>r.Tag is Tree).ToArray();
                Action<Grid> edit=row=>press(row.Children.OfType<Button>().Single());
                if(create) {
                    for(int i=0;i<366;i++) {
                        var date=new DateTime(2000,1,1).AddDays(i);
                        var week=RipeningPeriod.Week(date.Month,date.Day);
                        if(week.Length!=7 || week.Start!=i || week.End!=(i+6)%366 || !week.IsValid)
                            throw new Exception("Invalid week for "+date);
                    }
                    Check(!new RipeningPeriod{StartMonth=2,StartDay=30,EndMonth=3,EndDay=8}.IsValid,
                        "all annual week starts and invalid February date");
                    ui.Edit(null);
                    ui.Input("SpeciesInput").Text="Apple";
                    ui.Input("VarietyInput").Text="Gala";
                    ui.SetDraftDate(new PlantingDate{Year="2020",Month=11});
                    click("PickRipening");
                    pick("RipenMonths",7);
                    pick("SecondDays",13);
                    Check(ui.pendingRipening.ToString()=="13–19 Jul" && ui.Draft().Ripening==null,"seven inclusive days in the picker only");
                    pick("SecondDays",26);
                    Check(ui.pendingRipening.Value.Length==14 && ui.Text("RipenLength").Text=="14 days","extend period to 26 July");
                    click("RipenConfirm");
                    Check(ui.Draft().Date.ToString()=="Nov 2020" && ui.Draft().Ripening.ToString()=="13–26 Jul","planting date stays independent");
                    save();
                    foreach(var plant in new[]{
                        new Tree{Species="Pear",Variety="Conference",Ripening=RipeningPeriod.Week(7,13)},
                        new Tree{Species="Apple",Variety="Alba",Ripening=RipeningPeriod.Week(7,13)},
                        new Tree{Species="Plum",Variety="Winter",Ripening=RipeningPeriod.Week(1,2)},
                        new Tree{Species="Mulberry",Status="Planned",Latitude=46.02,Longitude=14.52},new Tree{Species="Medlar"}})
                        store.Upsert(plant,new string[0]);
                    ui.Input("Search").Text="Gala";
                    click("HarvestTab");
                    Check(rows("HarvestRows").Select(r=>((Tree)r.Tag).Variety).SequenceEqual(new[]{"Winter","Alba","Gala","Conference"}) &&
                        rows("UndatedRows").Length==2,"overview sorts ties by species and variety and ignores plant filters");
                    edit(rows("UndatedRows")[1]);
                    Check(ui.original.Species=="Mulberry" && !ui.Draft().Ripening.HasValue,"edit correct planned plant without a date");
                    click("PickRipening");
                    pick("RipenMonths",12);
                    pick("SecondDays",29);
                    Check(ui.pendingRipening.ToString()=="29 Dec – 4 Jan","seven days across New Year");
                    pick("ThirdDays",12);
                    click("RipenConfirm");
                    save();
                    Check(ui.OnHarvest && rows("HarvestRows").Length==5 && rows("UndatedRows").Length==1,"saved range moves into overview");
                    edit(rows("UndatedRows")[0]);
                    click("PickRipening");
                    pick("RipenMonths",4);
                    pick("SecondDays",29);
                    click("RipenConfirm");
                    Check(ui.Draft().Ripening.ToString()=="29 Apr – 5 May","month boundary");
                    save();
                    store.Export(Path.Combine(root,"harvest.zip"));
                    return;
                }
                click("HarvestTab");
                ui.mapPath=TestMap(root);
                click("MapTab");
                Check(!ui.OnHarvest && ui.mapImage.Source!=null && ui.Btn("MapTab").Tag as string=="active","Harvest to Garden Map");
                click("HarvestTab");
                Check(ui.OnHarvest && ui.UI<Border>("MapPage").Visibility==Visibility.Collapsed && !ui.online,"Garden Map to Harvest");
                var dated=rows("HarvestRows");
                Check(dated.Length==6 && !rows("UndatedRows").Any(),"every saved plant present on restart");
                var last=dated.Last();
                var period=((Tree)last.Tag).Ripening.Value;
                Check(((Tree)last.Tag).Latitude==46.02 && ((Tree)last.Tag).Longitude==14.52 && !((Tree)last.Tag).E.HasValue,
                    "editing ripening preserves original coordinates");
                Check(period.ToString()=="29 Dec – 12 Jan" && period.Length==15 && period.Contains(0) && !period.Contains(12),
                    "extended New Year period after restart");
                var winter=last.Children.OfType<HarvestTimeline>().Single();
                var july=dated[3].Children.OfType<HarvestTimeline>().Single();
                foreach(int width in new[]{300,976}) {
                    foreach(var timeline in new[]{winter,july}) {
                        timeline.Measure(new Size(width,42));
                        timeline.Arrange(new Rect(0,0,width,42));
                        timeline.UpdateLayout();
                    }
                    Func<HarvestTimeline,int,bool> hit=(timeline,index)=>
                        VisualTreeHelper.HitTest(timeline,new Point((index+.5)*width/366,21))!=null;
                    Check(Enumerable.Range(0,366).All(i=>hit(winter,i)==(i<12 || i>=363)) &&
                        Enumerable.Range(0,366).All(i=>hit(july,i)==(i>=194 && i<208)),
                        "weekly grid keeps exact day hit targets across New Year and July at width "+width);
                    Check(VisualTreeHelper.HitTest(july,new Point(200.5*width/366,4))==null,
                        "no tooltip above the green band at width "+width);
                }
                Check((string)winter.ToolTip=="29 Dec – 12 Jan · 15 days" && (string)july.ToolTip=="13 Jul – 26 Jul · 14 days",
                    "harvest tooltips show both dates and inclusive duration");
                CheckHarvestGroups(ui);
                edit(rows("HarvestRows")[3]);
                click("PickRipening");
                Check(ui.pendingRipening.ToString()=="13–26 Jul" && ui.draftDate.ToString()=="Nov 2020","reopen extended range without altering planting month");
                pick("SecondDays",31);
                click("RipenCancel");
                Check(ui.Draft().Ripening.ToString()=="13–26 Jul","cancel preserves saved range");
                click("PickLocation");
                click("CancelPick");
                Check(ui.editing && !ui.picking && ui.Draft().Ripening.ToString()=="13–26 Jul" &&
                    ui.Draft().Date.ToString()=="Nov 2020","map cancel preserves both dates in Harvest edit");
                click("PickRipening");
                Check(ui.UI<Grid>("RipeningPanel").FindName("RipenClear")==null,"calendar has no redundant Clear button");
                click("RipenStart");
                pick("SecondDays",20);
                pick("SecondDays",28);
                Check(ui.pendingRipening.HasValue && ui.pendingRipening.Value.StartMonth==7 && ui.pendingRipening.Value.StartDay==20 && ui.pendingRipening.Value.EndMonth==7 && ui.pendingRipening.Value.EndDay==28 && ui.Draft().Ripening.HasValue && ui.Draft().Ripening.Value.StartDay==13 && ui.Draft().Ripening.Value.EndDay==26,
                    "new selection replaces the old range in the open calendar without modifying the draft (pending "+ui.pendingRipening+", draft "+ui.Draft().Ripening+", month "+ui.Text("SecondMonth").Text+")");
                click("RipenConfirm");
                Check(ui.Draft().Ripening.HasValue && ui.Draft().Ripening.Value.StartDay==20 && ui.Draft().Ripening.Value.EndDay==28,"confirm applies replacement range");
                var remove=ui.Btn("ClearRipeningPeriod");
                Check(remove.IsEnabled && remove.Visibility==Visibility.Visible &&
                    ui.Btn("PickRipening").ContextMenu==null,"header X can remove an existing ripening period");
                click("ClearRipeningPeriod");
                Check(!ui.Draft().Ripening.HasValue && remove.Visibility==Visibility.Collapsed &&
                    ui.Draft().Date.Year=="2020" && ui.UI<Grid>("RipeningPanel").Visibility!=Visibility.Visible,
                    "header X clears only ripening without opening calendar");
                save();
                ui.ChangeHarvestMode(HarvestMode.Species);
                var remaining=ui.UI<Panel>("HarvestRows").Children.OfType<System.Windows.Controls.Primitives.ToggleButton>()
                    .Select(b=>(HarvestGroup)b.Tag).Single(g=>g.Species=="Apple");
                Check(remaining.Range.ToString()=="13–19 Jul" && remaining.Plants.Length==1 && rows("UndatedRows").Length==1,
                    "undated plant excluded from its species range");
                ui.ChangeHarvestMode(HarvestMode.Individual);
                Check(ui.OnHarvest && rows("HarvestRows").Length==5 && ((Tree)rows("UndatedRows").Single().Tag).Variety=="Gala",
                    "clear moves plant back to missing dates");
                click("TreesTab");
                Check(!ui.OnHarvest && ui.list.Items.Count==6,"Plants tab remains available");
            }
            if(!create) using(var reopened=new Store(folder)) {
                Check(!reopened.Trees.Single(t=>t.Variety=="Gala").Ripening.HasValue,"cleared range stays empty on disk");
                reopened.Restore(Path.Combine(root,"harvest.zip"));
                Check(reopened.Trees.Single(t=>t.Variety=="Gala").Ripening.ToString()=="13–26 Jul","backup restores full range");
            }
        }

        static void CheckPlantingDates(string root,bool create)
        {
            string folder=Path.Combine(root,"planting-dates");
            string backup=Path.Combine(root,"planting-dates.zip");
            var expected=new[]{"","2026","Nov 2026","15 Nov 2026"};
            using(var store=new Store(folder)) {
                var ui=new App(store);
                Action<string> click=name=>ui.Btn(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var years=ui.UI<ListBox>("DateYears");
                Func<string,Button[]> buttons=name=>ui.UI<Panel>(name).Children.Cast<Button>().ToArray();
                if(create) {
                    for(int i=0;i<expected.Length;i++) {
                        ui.Edit(null);
                        ui.Input("SpeciesInput").Text="Apple";
                        ui.Input("PlaceInput").Text=i.ToString();
                        click("PickDate");
                        Check(years.SelectedItem==null && !ui.Btn("DateConfirm").IsEnabled,"empty picker has no default year");
                        if(i==0) click("DateCancel");
                        else {
                            years.SelectedItem=2026;
                            if(i>=2) buttons("DateMonths")[10].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            if(i==3) buttons("DateDays")[14].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            click("DateConfirm");
                        }
                        var tree=ui.Draft();
                        Check(tree.Date.ToString()==expected[i] && tree.Year==(i==0?"":"2026") &&
                            tree.PlantingMonth==(i>=2?(int?)11:null) && tree.PlantingDay==(i==3?(int?)15:null),
                            "draft stores only selected components: "+expected[i]);
                        store.Upsert(tree,ui.paths);
                        ui.Mode(false);
                    }
                    store.Export(backup);
                    return;
                }
                Check(!store.NeedsRecovery && store.Trees.Count==4,"four planting precisions loaded after restart");
                foreach(var tree in store.Trees) {
                    ui.Refresh(tree.Id,true);
                    Check(ui.UI<Border>("RootstockFact").Visibility==Visibility.Collapsed,"empty rootstock hidden in card header");
                    string label=expected[Int32.Parse(tree.Location)];
                    Check(ui.Text("PlantingValue").Text==label &&
                        (ui.UI<Border>("PlantingFact").Visibility==Visibility.Visible)==(label!="") &&
                        ui.Text("LocationValue").Text==tree.Location && ui.UI<Border>("LocationFact").BorderThickness.Left==(label==""?0:1),
                        "restored planting date and location separator on card: "+label);
                    ui.Edit(tree);
                    Check((string)ui.Btn("PickDate").Content==label && ui.MayDiscard(),"edit retains date: "+label);
                    ui.Mode(false);
                }
                ui.Edit(store.Trees.Single(t=>t.PlantingDay.HasValue));
                click("PickDate");
                years.SelectedItem=2024;
                buttons("DateMonths")[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(buttons("DateDays").Length==29 && ui.pendingDate.Day==null,"leap February without an assumed day");
                buttons("DateDays")[28].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                years.SelectedItem=2025;
                Check(ui.pendingDate.ToString()=="2025","changing year resets finer selections");
                click("DateCancel");
                Check(ui.Draft().Date.ToString()=="15 Nov 2026","cancel preserves original date");
                click("PickDate");
                click("DateMonthOnly");
                Check(ui.pendingDate.ToString()=="Nov 2026","remove only the day");
                click("DateYearOnly");
                Check(ui.pendingDate.ToString()=="2026","remove only the month");
                Check(ui.UI<Grid>("DatePickerPanel").FindName("DateClear")==null,"planting calendar has no redundant Clear button");
                click("DateConfirm");
                Check(ui.Draft().Date.Year=="2026" && ui.Btn("ClearPlantingDate").Visibility==Visibility.Visible,
                    "confirmed year exposes header X");
                ui.SetRipening(RipeningPeriod.Week(7,13));
                click("ClearPlantingDate");
                Check(ui.Draft().Date.ToString()=="" && ui.Draft().Ripening.HasValue &&
                    ui.Btn("ClearPlantingDate").Visibility==Visibility.Collapsed &&
                    ui.UI<Grid>("DatePickerPanel").Visibility!=Visibility.Visible,"header X clears all planting date components only");
                Check(!new PlantingDate{Year="2025",Month=2,Day=29}.IsValid &&
                    !new PlantingDate{Year="",Month=3}.IsValid && !new PlantingDate{Year="2026",Day=1}.IsValid,
                    "reject impossible dates and missing parent components");
                store.Save(new System.Collections.Generic.List<Tree>());
                store.Restore(backup);
                Check(store.Trees.OrderBy(t=>t.Location).Select(t=>t.Date.ToString()).SequenceEqual(expected),
                    "backup restores every date precision");
            }
        }
        static void CheckChanceSeedling(string root,bool create)
        {
            using(var store=new Store(Path.Combine(root,"seedlings"))) {
                var ui=new App(store);
                var species=ui.Input("SpeciesInput");
                var variety=ui.boxes[2];
                var stock=ui.Input("RootInput");
                var section=ui.UI<StackPanel>("RootstockSection");
                const string seed="Chance seedling";
                Action<SuggestBox,string> pick=(box,name)=>box.Accept(box.Suggestions(name).Single(x=>x.Name==name));
                if(create) {
                    ui.Edit(null);
                    Check(ui.catalog.Search("","S","").All(fruit=>{
                        species.Text=fruit.Name;
                        return variety.Suggestions("").Count(x=>x.Name==seed)==1 &&
                            !ui.catalog.Search(fruit.Name,"V",seed).Any(x=>x.Name==seed);
                    }),"Chance seedling appears once per species, outside the cultivar catalog");
                    ui.Mode(false);
                    foreach(string test in new[]{"automatic","manual","retyped","currant"}) {
                        ui.Edit(null);
                        ui.Input("PlaceInput").Text=test;
                        species.Text=test=="currant"?"Red currant":"Apple";
                        variety.Accept(variety.Suggestions("seedl").Single(x=>x.Name==seed));
                        if(test=="currant") {
                            Check(section.Visibility==Visibility.Collapsed && stock.Text=="","currant seedling has no rootstock input");
                        } else {
                            Check(stock.Text==seed && ui.Draft().AutomaticSeedlingRootstock,"apple seedling sets rootstock");
                            if(test=="manual") pick(ui.boxes[3],"M9");
                            if(test=="retyped") { stock.Clear(); stock.Text=seed; }
                        }
                        store.Upsert(ui.Draft(),ui.paths);
                        ui.Mode(false);
                    }
                    return;
                }
                Check(store.Trees.Count==4,"seedlings restored after restart");
                foreach(var tree in store.Trees.ToArray()) {
                    ui.Edit(tree);
                    bool currant=tree.Location=="currant";
                    string expected=currant?"":tree.Location=="manual"?"M9":seed;
                    Check(tree.Variety==seed && ui.Input("VarietyInput").Text==seed && tree.Rootstock==expected &&
                        stock.Text==expected && tree.AutomaticSeedlingRootstock==(tree.Location=="automatic") &&
                        section.Visibility==(currant?Visibility.Collapsed:Visibility.Visible),"reopened seedling: "+tree.Location);
                    string named=currant?"Rovada":"Gala";
                    pick(variety,named);
                    Check(stock.Text==(tree.Location=="automatic"?"":expected) && !ui.Draft().AutomaticSeedlingRootstock,
                        "changing variety clears only automatic rootstock: "+tree.Location);
                    pick(variety,seed);
                    Check(currant ? section.Visibility==Visibility.Collapsed && ui.Draft().Rootstock=="" :
                        stock.Text==seed,"select seedling again in Edit plant: "+tree.Location);
                    ui.Mode(false);
                }
            }
        }
        static string[][] PilotRows(string name)
        {
            using(var reader=new StreamReader(typeof(Catalog).Assembly.GetManifestResourceStream(name)))
                return reader.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
                    .Skip(1).Select(line=>line.Split('\t')).ToArray();
        }

        static System.Collections.Generic.IEnumerable<TextBlock> CatalogProse(StackPanel panel)
        {
            var fold=panel.Children.OfType<Expander>().FirstOrDefault(e=>Equals(e.Tag,"CatalogSummaryDetails"));
            return fold==null?panel.Children.OfType<TextBlock>():((StackPanel)fold.Content).Children.OfType<TextBlock>();
        }

        static void CheckUniversalTraits(string root)
        {
            string before=Lang.Code;
            try {
                using(var store=new Store(Path.Combine(root,"all-traits-journal"))) {
                    var app=new App(store);
                    var cat=store.Catalog;
                    Lang.Code="en";
                    int count=0, filled=0, observations=0;
                    foreach(var fruit in cat.Search("","S",""))
                        foreach(var cultivar in cat.Search(fruit.Name,"V","").Where(x=>x.Name!="Chance seedling")) {
                            count++;
                            var notes=cat.Describe(fruit.Name,cultivar.Name).ToList();
                            var values=cat.ExistingTraitsFor(fruit.Name,cultivar.Name,notes);
                            if(values.Count>0)filled++;
                            observations+=values.Count;
                            if(values.Any(v=>v.Source==null || String.IsNullOrWhiteSpace(v.Source.Citation) ||
                                String.IsNullOrWhiteSpace(v.Text) || !traitLabels.ContainsKey(v.Field)))
                                throw new Exception("Invalid existing catalog trait: "+fruit.Name+"/"+cultivar.Name);
                        }
                    Check(count>6000 && filled>1000 && observations>2500,
                        "catalog-wide existing structured observations: "+count+" cultivars, "+filled+" with existing fields, "+observations+" observations");
                    foreach(var language in new[]{"en","sl","de"}) {
                        Lang.Code=language;
                        foreach(var target in new[]{"SavedVariety","DraftVariety"}) {
                            app.ShowDetails(target,"Fig","3 N Prato");
                            var panel=app.UI<StackPanel>(target);
                            var table=panel.Children.OfType<StackPanel>().Single(x=>Equals(x.Tag,"ResearchTraitsTable"));
                            Func<string,string[]> values=field=>((StackPanel)((Grid)table.Children.OfType<Border>()
                                .Single(x=>Equals(x.Tag,field)).Child).Children[2]).Children.OfType<TextBlock>().Select(x=>x.Text).ToArray();
                            Check(table.Children.OfType<Border>().Count(x=>x.Tag is string)==15 &&
                                values("Origin").Single()==(language=="sl"?"Portugalska":language=="de"?"Portugal":"Portugal") &&
                                values("FruitColour").Single()==(language=="sl"?"zelenkasto rumena":language=="de"?"grünlich-gelb":"greenish-yellow") &&
                                values("Flesh").Single()==(language=="sl"?"rožnato":language=="de"?"rosafarben":"rose") &&
                                values("Growth").Single()=="-" &&
                                panel.Children.OfType<Expander>().Any(x=>Equals(x.Tag,"ResearchSummaryDetails") && !x.IsExpanded) && panel.Children.OfType<TextBlock>().Any(x=>!String.IsNullOrWhiteSpace(x.Text)),
                                "legacy Pomology fields remain sourced alongside new research "+target+" "+language);
                            var refs=app.UI<StackPanel>(target+"SourcePanel");
                            Check(refs.Visibility==Visibility.Collapsed && refs.Children.OfType<DockPanel>().Any(x=>
                                x.Children.OfType<Button>().Any(b=>b.ToolTip.ToString().Contains("pomology.eu/varieties/3-n-prato"))),
                                "existing catalog source retained "+target+" "+language);
                            app.ShowDetails(target,"Nashi","Kosui");
                            var kosui=cat.ResearchFor("Nashi","Kosui");
                            Check(kosui!=null && kosui.Traits.Count>=10 && app.UI<StackPanel>(target+"SourcePanel").Children.OfType<DockPanel>().Any(), "Kosui has verified NARO traits and sources "+target+" "+language);
                            app.ShowDetails(target,"Nashi","Unlisted test cultivar");
                            var missing=panel.Children.OfType<StackPanel>().Single(x=>Equals(x.Tag,"ResearchTraitsTable"));
                            Check(missing.Children.OfType<Border>().Count(x=>x.Tag is string)==15 &&
                                panel.Children.OfType<TextBlock>().Last().Text==Lang.T("No description available in the references"),
                                "unresearched cultivar uses same empty table without fabricated facts "+target+" "+language);
                            Check(missing.Children.OfType<Border>().Where(b=>b.Tag is string).All(b=>
                                ((StackPanel)((Grid)b.Child).Children[2]).Children.OfType<TextBlock>().Single().Text=="-"),
                                "unverified cells display a single dash "+target+" "+language);
                            app.ShowDetails(target,"Kiwi","Tomuri");
                            var tomuri=panel.Children.OfType<StackPanel>().Single(x=>Equals(x.Tag,"ResearchTraitsTable"));
                            var pollination=((StackPanel)((Grid)tomuri.Children.OfType<Border>()
                                .Single(x=>Equals(x.Tag,"Pollination")).Child).Children[2]).Children.OfType<TextBlock>().Single().Text;
                            string concise=language=="sl"?"Moški opraševalec, brez užitnih plodov.":
                                language=="de"?"Männlicher Pollenspender, keine essbaren Früchte.":"Male pollinizer, no edible fruit.";
                            Check(pollination==concise && !pollination.Contains("USDA"),"concise Tomuri pollination "+target+" "+language);
                            var contextPanel=app.UI<StackPanel>(target+"SourcePanel");
                            var details=contextPanel.Children.OfType<Expander>().Single(x=>Equals(x.Tag,"ResearchObservationDetails"));
                            Check(contextPanel.Visibility==Visibility.Collapsed && ((StackPanel)details.Content).Children.OfType<TextBlock>()
                                .Any(x=>x.Text.Contains("USDA Davis collection")),"research context retained behind source icon "+target+" "+language);
                        }
                    }
                }
            } finally { Lang.Code=before; }
        }
        static string PublicationPrefixHash(System.Collections.Generic.IEnumerable<string[]> rows)
        {
            using(var sha=System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(
                    String.Join("\n",rows.Select(r=>String.Join("\t",r)))))).Replace("-","").ToLowerInvariant();
        }

        static void CheckAllPublishedResearch(Catalog catalog,App app,string[][] descriptions,string[][] refs,string[][] traits)
        {
            var keys=descriptions.Where(r=>r[1]=="short").ToDictionary(r=>r[0],StringComparer.Ordinal);
            var species=catalog.Search("","S","",null).ToDictionary(s=>catalog.HarvestSpeciesKey(s.Name).Substring(3),s=>s.Name,StringComparer.Ordinal);
            var sourceIds=new System.Collections.Generic.HashSet<string>(refs.Select(r=>r[0]),StringComparer.Ordinal);
            var byKey=traits.GroupBy(r=>r[0]).ToDictionary(g=>g.Key,g=>g.ToArray(),StringComparer.Ordinal);
            Check(catalog.ResearchError==null && catalog.UnmatchedResearchCount==0 && catalog.ResearchCount==keys.Count,
                "every published research short summary binds an exact current cultivar");
            Check(refs.Select(r=>r[0]).Distinct(StringComparer.Ordinal).Count()==refs.Length &&
                traits.Select(r=>r[1]).Distinct(StringComparer.Ordinal).Count()==traits.Length &&
                descriptions.All(r=>r[6]=="YES" && r[5].Split('|').All(sourceIds.Contains) && keys.ContainsKey(r[0])) &&
                traits.All(r=>r[8]=="YES" && r[7].Split('|').All(sourceIds.Contains) && keys.ContainsKey(r[0]) &&
                    traitLabels.ContainsKey(r[2])),"all published observations have valid source IDs, keys and unique evidence IDs");
            string previous=Lang.Code;
            try {
                foreach(var pair in keys) {
                    var r=pair.Value;int slash=r[0].IndexOf('/');
                    string spec=species[r[0].Substring(0,slash)],variety=r[0].Substring(slash+1);
                    var profile=catalog.ResearchFor(spec,variety);
                    string[][] expected;
                    if(!byKey.TryGetValue(r[0],out expected))expected=new string[0][];
                    Check(profile!=null && profile.CatalogKey==r[0] && profile.Traits.Count==expected.Length &&
                        profile.Summary.Sources.Select(s=>s.Id).SequenceEqual(r[5].Split('|')),
                        "published exact key and trait sources "+r[0]);
                    for(int i=0;i<3;i++) {
                        Lang.Code=new[]{"en","sl","de"}[i];
                        if(profile.Summary.DisplayText!=r[2+i] ||
                           profile.Traits.Where((v,j)=>v.EvidenceId!=expected[j][1] || v.Field!=expected[j][2] ||
                               v.Region!=expected[j][3] || v.Value.DisplayText!=expected[j][4+i] ||
                               !v.Value.Sources.Select(s=>s.Id).SequenceEqual(expected[j][7].Split('|'))).Any())
                            throw new Exception("Research language/evidence mismatch: "+r[0]+" "+Lang.Code);
                    }
                }
                // Exercise full UI for one new profile from each species.
                foreach(var row in descriptions.Skip(61).Where(r=>r[1]=="short").GroupBy(r=>r[0].Split('/')[0]).Select(g=>g.First())) {
                    int slash=row[0].IndexOf('/');string spec=species[row[0].Substring(0,slash)],variety=row[0].Substring(slash+1);
                    foreach(var lang in new[]{"en","sl","de"}) {
                        Lang.Code=lang;
                        foreach(var target in new[]{"SavedVariety","DraftVariety"}) {
                            app.ShowDetails(target,spec,variety);
                            var panel=app.UI<StackPanel>(target);
                            Check(panel.Children.OfType<StackPanel>().Any(x=>Equals(x.Tag,"ResearchTraitsTable")) &&
                                panel.Children.OfType<Expander>().Any(x=>Equals(x.Tag,"ResearchSummaryDetails")) &&
                                app.UI<StackPanel>(target+"SourcePanel").Children.OfType<DockPanel>().Any(),
                                "mass import UI and source links "+row[0]+" "+target+" "+lang);
                        }
                    }
                }
            } finally { Lang.Code=previous; }
        }
        static void CheckPilot(string root)
        {
            var allTexts=PilotRows("ResearchDescriptions.tsv");
            var allSources=PilotRows("ResearchSources.tsv");
            var allTraits=PilotRows("ResearchTraits.tsv");
            var texts=allTexts.Take(61).ToArray();
            var sources=allSources.Take(57).ToDictionary(r=>r[0]);
            var allSourceById=allSources.ToDictionary(r=>r[0]);
            var fruit=new System.Collections.Generic.Dictionary<string,string> {
                {"apple","Apple"},{"sweet-cherry","Cherry"},{"haskap","Haskap"},
                {"medlar","Medlar"},{"nectarine","Nectarine"}
            };
            var pilotTraits=allTraits.Take(284).ToArray();
            // Final identity audit: original prefix hashes verified before migration.
            // All 284 evidence rows preserve every non-key byte; all 61 original summaries
            // and their sources survive on the verified primary, with only four changed summaries.
            Check(PublicationPrefixHash(texts)=="1dbc1d35475ad5ad773628abc04c91f711abe39f6fda01c7d77e022711c7f767" &&
                PublicationPrefixHash(allSources.Take(57))=="d135381f928be47a8b63fefdfab34c77a80ea37066c7e13325d0b172c84ae9b2" &&
                PublicationPrefixHash(pilotTraits)=="2056d6d4f407cb397fea929950eebe35ab94c2c94ddac8572c0190b81390ecf4",
                "0.9.7 pilot source, text and observation rows preserved after verified identity links");
            Check(texts.Length==61 && sources.Count==57 && pilotTraits.Length==284 &&
                pilotTraits.Select(r=>r[0]).Distinct().Count()==61 &&
                pilotTraits.Count(r=>r[0]=="apple/Christmas Pearmain" && r[7]=="NFC-1106-2000026" && r[8]=="YES")==9 &&
                pilotTraits.All(r=>r[8]=="YES" && texts.Any(d=>d[0]==r[0] && r[7].Split('|').All(id=>d[5].Split('|').Contains(id)))) &&
                sources.Keys.All(id=>texts.Any(r=>r[5].Split('|').Contains(id))),"pilot counts and all fields use already approved summary references");
            var folder=Path.Combine(root,"pilot-journal");
            var tree=new Tree{Species="Haskap",Variety="Kuchi",Notes="Existing journal"};
            using(var seed=new Store(folder)) seed.Upsert(tree,new string[0]);
            string before=Lang.Code;
            try {
                using(var store=new Store(folder)) {
                    var app=new App(store);
                    var catalog=store.Catalog;
                    Check(catalog.ResearchError==null && catalog.ResearchCount==allTexts.Count(r=>r[1]=="short") &&
                        catalog.UnmatchedResearchCount==0,"pilot exact keys in active catalog");
                    CheckAllPublishedResearch(catalog,app,allTexts,allSources,allTraits);
                    // The abbreviated cultivar name in older saved plants must retain its profile.
                    var schoenbrunner=catalog.ResearchFor("Cornelian cherry","Schönbrunner Gourmet Dirndl");
                    Check(schoenbrunner!=null && catalog.ResearchFor("Cornelian cherry","Schönbrunner")==schoenbrunner &&
                        schoenbrunner.Traits.Select(t=>t.Field).Distinct().Count()==15 &&
                        schoenbrunner.Traits.Count(t=>t.Field=="Parentage")==1,"Schönbrunner exact old name resolves 15 properties including selection with unknown pedigree");
                    foreach(var lang in new[]{"en","sl","de"}) {
                        Lang.Code=lang;
                        foreach(var target in new[]{"SavedVariety","DraftVariety"}) {
                            app.ShowDetails(target,Lang.Fruit("Cornelian cherry"),"Schönbrunner");
                            var panel=app.UI<StackPanel>(target);
                            var table=panel.Children.OfType<StackPanel>().Single(x=>Equals(x.Tag,"ResearchTraitsTable"));
                            var fields=table.Children.OfType<Border>().Where(x=>x.Tag is string).ToArray();
                            Check(fields.Length==15 && fields.All(row=>{
                                var values=((StackPanel)((Grid)row.Child).Children[2]).Children.OfType<TextBlock>().Select(v=>v.Text).ToArray();
                                return values.Length>0 && !values.Contains("-") && (!Equals(row.Tag,"Parentage") || values.SequenceEqual(new[]{ConciseTraitText(schoenbrunner.Traits.Single(t=>t.Field=="Parentage"))}));
                            }),"Schönbrunner saved short spelling displays 15 fields with qualified pedigree "+lang+" "+target);
                        }
                    }
                    foreach(var name in new[]{"Rdeči štetinec","Zeleni štetinec","Beličnik"})
                        Check(!texts.Any(r=>r[0]=="apple/"+name),"no pilot text for "+name);
                    foreach(var row in texts) {
                        int split=row[0].IndexOf('/');
                        string species=fruit[row[0].Substring(0,split)], name=row[0].Substring(split+1);
                        var profile=catalog.ResearchFor(species,name);
                        var ids=row[5].Split('|');
                        bool structured=true;
                        Check(profile!=null && profile.CatalogKey==row[0] && profile.Traits.Count==allTraits.Count(r=>r[0]==row[0]) && pilotTraits.Where(r=>r[0]==row[0]).All(r=>profile.Traits.Any(t=>t.EvidenceId==r[1])) && profile.Traits.Count>0 &&
                            profile.Extended==null && row[1]=="short" && row[6]=="YES" &&
                            (!catalog.Describe(species,name).Any() || catalog.Search(species,"V",name).Any(o=>o.Name==name && o.RelatedNames.Count>0)) &&
                            profile.Summary.Sources.Select(s=>s.Id).SequenceEqual(ids), "pilot observations preserved and additions allowed "+row[0]);
                        foreach(var lang in new[]{"en","sl","de"}) {
                            Lang.Code=lang;
                            string expected=row[lang=="en"?2:lang=="sl"?3:4];
                            foreach(var target in new[]{"SavedVariety","DraftVariety"}) {
                                app.ShowDetails(target,Lang.Fruit(species),name);
                                var panel=app.UI<StackPanel>(target);
                                var body=(StackPanel)panel.Children.OfType<Expander>().Single(x=>Equals(x.Tag,"ResearchSummaryDetails")).Content;
                                Check(panel.Children[0] is StackPanel && Equals(((StackPanel)panel.Children[0]).Tag,"ResearchTraitsTable"),
                                    "every pilot cultivar has the comparable view "+row[0]+" "+target+" "+lang);
                                if(structured) {
                                    var table=panel.Children.OfType<StackPanel>().Single(x=>Equals(x.Tag,"ResearchTraitsTable"));
                                    var rows=table.Children.OfType<Border>().Where(x=>x.Tag is string).ToArray();
                                    Check(rows.Length==15 && rows.Select(x=>(string)x.Tag).SequenceEqual(traitGroups.SelectMany(g=>g.Skip(1))) &&
                                        !panel.Children.OfType<Expander>().Single(x=>Equals(x.Tag,"ResearchSummaryDetails")).IsExpanded,
                                        "approved 15-row layout and collapsed prose "+target+" "+lang);
                                    foreach(var property in rows) {
                                        var grid=(Grid)property.Child;
                                        var icon=(Canvas)grid.Children[0];
                                        var label=(TextBlock)grid.Children[1];
                                        var values=(StackPanel)grid.Children[2];
                                        string field=(string)property.Tag;
                                        var wanted=profile.Traits.Where(t=>t.Field==field)
                                            .Select(ConciseTraitText).Distinct().ToArray();
                                        if(wanted.Length==0)wanted=catalog.ExistingTraitsFor(species,name,catalog.Describe(species,name))
                                            .Where(t=>t.Field==field).Select(t=>t.Text).Distinct().ToArray();
                                        if(wanted.Length==0)wanted=new[]{"-"};
                                        Check(icon.Width==24 && icon.Height==24 && icon.Children.OfType<System.Windows.Shapes.Path>().First().StrokeThickness==1.5 &&
                                            label.Text==Lang.T(traitLabels[field]) && values.Children.OfType<TextBlock>().Select(t=>t.Text).SequenceEqual(wanted),
                                            "localized trait, uniform icon and unknown handling "+field+" "+target+" "+lang);
                                    }
                                    foreach(double width in new[]{350.0,720.0}) {
                                        table.Measure(new Size(width,Double.PositiveInfinity));
                                        table.Arrange(new Rect(0,0,width,table.DesiredSize.Height));
                                        Check(table.DesiredSize.Width<=width+1 && rows.All(r=>r.ActualHeight>=33),
                                            "wrapped structured table at width "+width+" "+target+" "+lang);
                                    }
                                }
                                var refs=app.UI<StackPanel>(target+"SourcePanel");
                                var links=refs.Children.OfType<DockPanel>().ToArray();
                                bool initiallyHidden=refs.Visibility==Visibility.Collapsed &&
                                    app.Btn(target+"Sources").Visibility==Visibility.Visible;
                                app.Btn(target+"Sources").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                bool opened=refs.Visibility==Visibility.Visible;
                                app.Btn(target+"Sources").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                Check(panel.Children[0] is StackPanel &&
                                    ((TextBlock)body.Children[0]).Text==expected && body.Children.Count==1 &&
                                    initiallyHidden && opened && refs.Visibility==Visibility.Collapsed && links.Length>=ids.Length &&
                                    links.Take(ids.Length).Select((link,i)=>{
                                        var source=allSourceById[ids[i]];
                                        return link.Children.OfType<TextBlock>().Single().Text==source[1]+" · "+source[2] &&
                                            link.Children.OfType<Button>().Single().ToolTip.ToString()==new Uri(source[3]).AbsoluteUri;
                                    }).All(ok=>ok),"pilot offline "+target+" "+lang+" "+row[0]);
                            }
                        }
                    }
                    var saved=store.Trees.Single();
                    var kuchi=catalog.ResearchFor("Haskap","Kuchi").Summary;
                    Check(kuchi.Sources.Select(s=>s.Id).SequenceEqual(new[]{"USPP28622","CFIA27-KUC"}),
                        "Kuchi includes the separate Canadian observation");
                    foreach(var lang in new[]{"en","sl","de"}) {
                        Lang.Code=lang;
                        app.Refresh(saved.Id,true);
                        app.Edit(saved);
                        Check(new[]{"SavedVariety","DraftVariety"}.All(target=>app.UI<StackPanel>(target)
                            .Children.OfType<Expander>().Any(p=>Equals(p.Tag,"ResearchSummaryDetails") &&
                                ((StackPanel)p.Content).Children.OfType<TextBlock>().Any(b=>b.Text==kuchi.DisplayText))) &&
                            String.IsNullOrEmpty(app.Draft().VarietyDescription),"existing Kuchi plant "+lang);
                        app.Mode(false);
                    }
                }
                using(var reopened=new Store(folder)) {
                    var saved=reopened.Trees.Single();
                    Check(saved.Id==tree.Id && saved.Species=="Haskap" && saved.Variety=="Kuchi" &&
                        saved.Notes==tree.Notes && String.IsNullOrEmpty(saved.VarietyDescription),
                        "language changes leave the existing journal intact");
                }
            } finally { Lang.Code=before; }
        }

        static void CheckResearchDescriptions(string root)
        {
            CheckPilot(root);
            CheckUniversalTraits(root);
            using(var store=new Store(Path.Combine(root,"synthetic-research"))) {
                var app=new App(store);
                var catalog=store.Catalog;
                var original=catalog.Describe("Apple","Beličnik").ToList();
                var pages=original.Select(n=>n.Citation+"|"+n.PdfPage).ToList();
                var links=catalog.Describe("Table grape","Rebula").ToList();
                var options=catalog.Search("Apple","V","").Select(o=>o.Name).ToList();
                var sources=new[]{
                    "SourceID\tCitation\tLocator\tURL",
                    "a\tSynthetic trial A\tp. 7\thttps://example.invalid/a",
                    "b\tSynthetic trial B\t\thttps://example.invalid/b",
                    "c\tSynthetic book\tvol. 2, p. 8\t"
                };
                var texts=new[]{
                    "CatalogKey\tKind\tEN\tSL\tDE\tSourceIDs\tApproved",
                    "apple/Beličnik\tshort\tSample\tVzorec\tBeispiel\tb|a|c\tYES",
                    "apple/Beličnik\textended\tLong\tDaljše\tLang\tc\tYES",
                    "apple/Fuji\tshort\tSample\tDrug vzorec\tAnderes Beispiel\ta\tYES",
                    "grape/Rebula\tshort\tTest\tTest\tTest\tb\tYES",
                    "apple/Anhalter\tshort\tOnly\tSamo\tNur\ta\tYES"
                };
                var traits=new[]{
                    "CatalogKey\tEvidenceID\tField\tRegion\tEN\tSL\tDE\tSourceIDs\tApproved",
                    "apple/Beličnik\tone\tRipening\tR1\tEarly\tZgodaj\tFrüh\ta|b\tYES",
                    "apple/Beličnik\ttwo\tRipening\tR2\tLate\tPozno\tSpät\tc\tYES"
                };
                catalog.LoadResearch(sources,texts,traits);
                Check(catalog.ResearchCount==4 && catalog.UnmatchedResearchCount==0,"bind exact catalog keys only");
                var profile=catalog.ResearchFor("Apple","Beličnik");
                Check(profile!=null && profile.Traits.Count==2 && profile.Traits[0].Region=="R1" &&
                    profile.Traits[0].Value.Sources.Count==2 && profile.Traits[1].Region=="R2" &&
                    profile.Traits[1].Value.Sources.Single().Id=="c","retain separate trait evidence by region");
                Check(catalog.ResearchFor("Apple","White Transparent")==profile &&
                    catalog.ResearchFor("Apple","Klarapfel")==profile &&
                    catalog.ResearchFor("Apple","Belicnik")==null && catalog.ResearchFor("Apple","Belič")==null &&
                    catalog.ResearchFor("Pear","Beličnik")==null && catalog.ResearchFor("Persimmon","Fuji")==null &&
                    catalog.ResearchFor("Apple","My own cultivar")==null,"research aliases never use fuzzy or cross-species matches");
                Check(original.Count==7 && original.SequenceEqual(catalog.Describe("Apple","Beličnik")) &&
                    pages.SequenceEqual(original.Select(n=>n.Citation+"|"+n.PdfPage)) &&
                    links.Any(n=>n.AppendixYear==202202 && n.PdfPage>0 && n.SourceUrl!=null) &&
                    links.SequenceEqual(catalog.Describe("Table grape","Rebula")) &&
                    options.SequenceEqual(catalog.Search("Apple","V","").Select(o=>o.Name)),
                    "research leaves editions, appendix, URLs, PDF pages and picker intact");
                string before=Lang.Code;
                try {
                    foreach(var lang in new[]{"en","sl","de","en"}) {
                        Lang.Code=lang;
                        string name=lang=="en"?"White Transparent":lang=="sl"?"Beličnik":"Klarapfel";
                        string shortText=lang=="en"?"Sample":lang=="sl"?"Vzorec":"Beispiel";
                        string longText=lang=="en"?"Long":lang=="sl"?"Daljše":"Lang";
                        Check(catalog.ResearchFor(Lang.Fruit("Apple"),name)==profile &&
                            profile.Traits[0].Value.DisplayText==(lang=="en"?"Early":lang=="sl"?"Zgodaj":"Früh") &&
                            catalog.ResearchFor("Apple","Fuji").Summary.DisplayText==(lang=="en"?"Sample":lang=="sl"?"Drug vzorec":"Anderes Beispiel"),
                            "research translations keyed by identity, not English text "+lang);
                        foreach(var target in new[]{"DraftVariety","SavedVariety"}) {
                            app.ShowDetails(target,Lang.Fruit("Apple"),name);
                            var panel=app.UI<StackPanel>(target);
                            var traitTable=panel.Children.OfType<StackPanel>().Single(x=>Equals(x.Tag,"ResearchTraitsTable"));
                            var block=(StackPanel)panel.Children.OfType<Expander>().Single(x=>Equals(x.Tag,"ResearchSummaryDetails")).Content;
                            var ripening=(Grid)traitTable.Children.OfType<Border>().Single(x=>Equals(x.Tag,"Ripening")).Child;
                            var regionalValues=((StackPanel)ripening.Children[2]).Children.OfType<TextBlock>().Select(b=>b.Text).ToArray();
                            Check(traitTable.Children.OfType<Border>().Count(x=>x.Tag is string)==15 &&
                                regionalValues.SequenceEqual(profile.Traits.Select(ConciseTraitText).Distinct()),
                                "multiple regional findings preserved separately "+target+" "+lang);
                            var phaseDetails=app.UI<StackPanel>(target+"SourcePanel").Children.OfType<Expander>()
                                .Single(x=>Equals(x.Tag,"ResearchObservationDetails"));
                            Check(profile.Traits.All(t=>((StackPanel)phaseDetails.Content).Children.OfType<TextBlock>()
                                .Any(b=>b.Text.Contains(t.Value.DisplayText) && b.Text.Contains(t.Region))),
                                "full regional findings available behind source icon "+target+" "+lang);
                            var refs=app.UI<StackPanel>(target+"SourcePanel");
                            var citations=refs.Children.OfType<DockPanel>().Take(3).ToArray();
                            bool initiallyHidden=refs.Visibility==Visibility.Collapsed;
                            app.Btn(target+"Sources").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            var buttons=citations.SelectMany(d=>d.Children.OfType<Button>()).ToArray();
                            var expanders=panel.Children.OfType<Expander>().ToArray();
                            Check(panel.Children[0]==traitTable && !expanders[0].IsExpanded &&
                                ((TextBlock)block.Children[0]).Text==shortText &&
                                block.Children.Count==1 && initiallyHidden && refs.Visibility==Visibility.Visible &&
                                citations.Length==3 && buttons.Length==2 &&
                                buttons[0].ToolTip.ToString()=="https://example.invalid/b" &&
                                buttons[1].ToolTip.ToString()=="https://example.invalid/a" &&
                                citations[2].Children.OfType<TextBlock>().Single().Text.Contains("vol. 2, p. 8") &&
                                expanders.Length==3 && ((TextBlock)((StackPanel)expanders[1].Content).Children[0]).Text==longText &&
                                !panel.Children.OfType<DockPanel>().Any() &&
                                refs.Children.OfType<DockPanel>().Any(d=>d.Children.OfType<Button>().Any(b=>b.Content.ToString()==Lang.T("Open PDF"))),
                                "offline research block, multiple links, locator and historic PDF "+target+" "+lang);
                        }
                    }
                } finally { Lang.Code=before; }
                app.ShowDetails("SavedVariety","Apple","Anhalter");
                Check(!catalog.Describe("Apple","Anhalter").Any() &&
                    app.UI<StackPanel>("SavedVariety").Children.Count==2,"standalone research omits missing-description message");
                app.ShowDetails("SavedVariety","Apple","Beličnik","Private text");
                Check(app.UI<StackPanel>("SavedVariety").Children.OfType<TextBlock>().Last().Text=="Private text",
                    "personal description keeps priority");
                app.Edit(null);
                app.Input("SpeciesInput").Text="Apple";
                app.Input("VarietyInput").Text="Beličnik";
                app.Btn("ToggleDescription").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(!app.Input("DescriptionInput").Text.Contains("Sample") && app.Draft().VarietyDescription=="" &&
                    app.Draft().Variety=="Beličnik","no research text copied into journal or editor");
                app.Mode(false);
                Action<string[],string[],string[],string> reject=(s,t,f,label)=>{
                    bool rejected=false;
                    try {catalog.LoadResearch(s,t,f);} catch(InvalidDataException) {rejected=true;}
                    Check(rejected && catalog.ResearchFor("Apple","Beličnik")==profile,"reject batch atomically: "+label);
                };
                reject(sources.Concat(new[]{sources[1]}).ToArray(),texts,traits,"duplicate source");
                string encoded="https://example.invalid/l%27%C3%A9t%C3%A9%2C_%28a%29.pdf#page=12";
                Check(new ResearchSource(new[]{"proof","Test","p.12",encoded}).Url==encoded,"encoded punctuation in UTF-8 research PDF URL");
                foreach(string escapedPath in new[]{
                    "https://example.invalid/dam/jcr%3A03e811f5/Blaufr%C3%A4nkisch.pdf",
                    "https://example.invalid/T%C3%89CNICAS%2B%2B%27Agr%C3%A0ria%2304%2C.pdf?t=1725966846118#page=5"})
                    Check(new ResearchSource(new[]{"proof","Test","p.5",escapedPath}).Url==escapedPath,
                        "escaped colon, plus and hash remain unchanged within HTTPS PDF path");
                foreach(string invalid in new[]{encoded+" bad",encoded.Replace("https://","https://user@"),encoded.Replace("https://","http://"),encoded.Replace("%27","%27%ZZ")})
                    reject(sources.Select(s=>s.Replace("https://example.invalid/a",invalid)).ToArray(),texts,traits,"invalid escaped URL");
                reject(sources.Select(s=>s.Replace("https://example.invalid/a","file:///private.txt")).ToArray(),texts,traits,"file URL");
                reject(sources,texts.Concat(new[]{texts[1]}).ToArray(),traits,"repeated summary");
                reject(sources,texts.Select(t=>t.Replace("Vzorec","")).ToArray(),traits,"missing language");
                reject(sources,texts.Select(t=>t.Replace("b|a|c","b|unknown")).ToArray(),traits,"unknown source");
                reject(sources,texts.Select(t=>t.Replace("b|a|c","a|a")).ToArray(),traits,"duplicate link");
                reject(sources,texts.Select(t=>t.Replace("YES","NO")).ToArray(),traits,"unapproved proposals");
                reject(sources,texts.Where(t=>t!=texts[1]).ToArray(),traits,"extended without short");
                reject(sources,texts,traits.Select(t=>t.Replace("apple/Beličnik","pear/Fuji")).ToArray(),"orphan trait");
                reject(sources,texts,traits.Select(t=>t.Replace("Ripening","Unknown")).ToArray(),"unsupported field");
                reject(sources,texts,traits.Select(t=>t.Replace("\ttwo\t","\tone\t")).ToArray(),"duplicate evidence");
                var drift=new[]{"kiwi/Issai","kiwi/Ananasnaya","apple/Golden Delicious","apple/beličnik","apple/Belicnik","apple/Klarapfel"};
                catalog.LoadResearch(sources,texts.Concat(drift.Select(k=>texts[1].Replace("apple/Beličnik",k))),traits);
                Check(catalog.UnmatchedResearchCount==drift.Length && catalog.ResearchCount==4 &&
                    catalog.ResearchFor("Kiwiberry","Issai")==null && catalog.ResearchFor("Apple","Zlati delišes")==null,
                    "quarantine retired kiwi, linked, case-only, accent-only and translated keys");
            }
        }

        static void CheckDescription(string root,bool create)
        {
            string folder=Path.Combine(root,"plant-description"), backup=folder+".zip";
            const string text="Čvrst plod · süß\r\n\r\nDrugi odstavek <b> & 🍎";
            using(var store=new Store(folder)) {
                var app=new App(store);
                if(create) {
                    app.Edit(null);
                    app.Input("SpeciesInput").Text="Apple";
                    app.Input("VarietyInput").Text="Beličnik";
                    Check(app.UI<StackPanel>("DescriptionEditor").Visibility==Visibility.Collapsed,"description hidden on Add");
                    app.Btn("ToggleDescription").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(app.UI<StackPanel>("DescriptionEditor").Visibility==Visibility.Visible && app.Input("DescriptionInput").Tag==null,"pencil opens description without hint");
                    Check(app.Input("DescriptionInput").Text.Contains("55 days") && app.Draft().VarietyDescription=="","reference prefilled without manual override");
                    app.Btn("ToggleDescription").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(app.Draft().VarietyDescription=="" && app.UI<StackPanel>("DraftVarietySourcePanel").Children.OfType<DockPanel>().Any(),"untouched description retains references");
                    app.Btn("ToggleDescription").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    app.Input("VarietyInput").Text="Unlisted apple";
                    Check(app.Input("DescriptionInput").Text=="","unknown variety clears unedited reference");
                    app.Input("VarietyInput").Text="Beličnik";
                    Check(app.Input("DescriptionInput").Text.Contains("55 days"),"prefill follows variety");
                    app.Input("DescriptionInput").Text=text;
                    app.Btn("ToggleDescription").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(app.Draft().VarietyDescription==text,"hiding description preserves draft");
                    var preview=app.UI<StackPanel>("DraftVariety");
                    Check(preview.Visibility==Visibility.Visible && preview.Children.OfType<TextBlock>().Last().Text==text,"first close previews unsaved description");
                    app.Input("NotesInput").Text="Separate notes";
                    store.Upsert(app.Draft(),app.paths);
                    app.Mode(false);
                    app.Edit(null);
                    Check(app.Input("DescriptionInput").Text=="","new plant starts without a manual description");
                    store.Upsert(new Tree{Species="Apple",Variety="Beličnik"},new string[0]);
                    app.Mode(false);
                    store.Export(backup);
                }
                var mine=store.Trees.Single(t=>t.Notes=="Separate notes");
                var other=store.Trees.Single(t=>t.Id!=mine.Id);
                Func<string[]> visible=()=>CatalogProse(app.UI<StackPanel>("SavedVariety")).Select(x=>x.Text).ToArray();
                app.Refresh(mine.Id,true);
                Check(mine.VarietyDescription==text && visible().Last()==text && app.Text("Notes").Text==mine.Notes,
                    create?"plain text and paragraphs on card":"description and notes after restart");
                foreach(var lang in new[]{"sl","de","en"}) {
                    app.ChangeLanguage(lang);
                    Check(visible().First().Contains(Lang.T("Added by user")) && visible().Last()==text,"local description unmodified "+lang);
                }
                app.Refresh(other.Id,true);
                Check(other.VarietyDescription=="" && visible().Any(v=>v.Contains("55 days")),"same cultivar on another plant uses catalog");
                app.Edit(mine);
                Check(app.UI<StackPanel>("DescriptionEditor").Visibility==Visibility.Collapsed && app.Draft().VarietyDescription==text,"hidden description retained on Edit");
                app.Btn("ToggleDescription").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(app.Input("DescriptionInput").Text==text && app.Input("DescriptionInput").AcceptsReturn,"multiline description reopens");
                app.Input("DescriptionInput").Clear();
                Check(app.UI<StackPanel>("DraftVariety").Visibility==Visibility.Visible,"clearing shows catalog in editor");
                app.Btn("ToggleDescription").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var draftPanel=app.UI<StackPanel>("DraftVariety");
                Check(draftPanel.Visibility==Visibility.Visible && CatalogProse(draftPanel).Any(x=>x.Text.Contains("55 days")),"close empty editor restores source");
                app.Btn("ToggleDescription").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                app.Input("DescriptionInput").Text=text+" changed";
                app.Btn("ToggleDescription").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(draftPanel.Visibility==Visibility.Visible && draftPanel.Children.OfType<TextBlock>().Last().Text==text+" changed","close previews edited description before save");
                app.Input("DescriptionInput").Clear();
                if(!create) {
                    store.Upsert(app.Draft(),app.paths);
                    app.Mode(false);
                    app.Refresh(mine.Id,true);
                    Check(visible().Any(v=>v.Contains("55 days")) && app.Text("Notes").Text=="Separate notes","clear restores catalog without changing notes");
                    store.Restore(backup);
                    app.Refresh(mine.Id,true);
                    Check(store.Trees.Count==2 && visible().Last()==text && app.Text("Notes").Text=="Separate notes" &&
                        store.Trees.Single(t=>t.Id==other.Id).VarietyDescription=="","restore per-plant description and paragraphs from ZIP");
                }
            }
        }

        static void CheckUserOptions(string root)
        {
            string folder=Path.Combine(root,"options-"+Guid.NewGuid().ToString("N"));
            string zip=folder+".zip";
            string legacy=folder+"-legacy.zip";
            using(var z=new ZipArchive(File.Create(legacy),ZipArchiveMode.Create))
            using(var output=z.CreateEntry("orchard.json").Open())
                new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(OrchardFile)).WriteObject(output,
                    new OrchardFile{Trees={new Tree{Species="Apple",Variety="Legacy cultivar 77",Rootstock="M9"}}});
            using(var old=new Store(folder+"-old")) {
                old.Restore(legacy);
                Check(old.UserOptions.Single().Name=="Legacy cultivar 77" && old.Trees.Single().Rootstock=="M9","recover custom choices from legacy plants");
            }
            using(var store=new Store(folder)) {
                var app=new App(store);
                app.Edit(null);
                app.Input("SpeciesInput").Text="Apple";
                app.Input("VarietyInput").Text="Cancelled 118";
                app.Mode(false);
                Check(!app.boxes[2].Suggestions("Cancelled 118").Any() && store.UserOptions.Count==0,"discarded draft adds no choice");
                bool failed=false;
                try {store.Upsert(new Tree{Species="Apple",Variety="Bad save",Year="abc"},new string[0]);}
                catch(InvalidDataException) {failed=true;}
                Check(failed && store.UserOptions.Count==0,"failed save adds no choice");
                app.Edit(null);
                app.Input("SpeciesInput").Text="Apple";
                app.Input("VarietyInput").Text="  Orchard   Žarek 77  ";
                app.Input("RootInput").Text="Custom stock 77";
                store.Upsert(app.Draft(),app.paths);
                app.Mode(false);
                var apple=store.Trees.Single();
                app.Edit(apple);
                Check(app.boxes[2].Suggestions("zarek 77").Single().Subtitle=="User added" &&
                    app.boxes[3].Suggestions("stock77").Single().Subtitle=="User added","edit finds saved custom choices");
                app.Mode(false);
                store.Upsert(new Tree{Species="Jablana",Variety="ORCHARD ŽAREK  77",Rootstock="CUSTOM   STOCK 77"},new string[0]);
                store.Upsert(new Tree{Species="Apple",Variety="  gALA ",Rootstock="m 9"},new string[0]);
                store.Upsert(new Tree{Species="Apple",Variety=SuggestBox.ChanceSeedling,Rootstock=SuggestBox.ChanceSeedling},new string[0]);
                store.Upsert(new Tree{Species="Apple",Variety="Beličnik",Rootstock="Unknown"},new string[0]);
                store.Upsert(new Tree{Species="Apple",Variety="Naključni sejanec",Rootstock="Unbekannt"},new string[0]);
                Check(store.UserOptions.Count==2,"no duplicate user, catalog or special choices");
                store.Upsert(new Tree{Species="Local fruit 77",Variety="Local cultivar 77"},new string[0]);
                store.Save(new System.Collections.Generic.List<Tree>());
                store.Export(zip);
            }
            foreach(bool restore in new[]{false,true}) using(var store=new Store(restore?folder+"-restored":folder)) {
                var app=new App(store);
                if(restore) store.Restore(zip);
                app.Refresh(null,true);
                app.Edit(null);
                app.Input("SpeciesInput").Text="Apple";
                var choice=app.boxes[2].Suggestions("zarek 77").Single();
                app.boxes[2].Accept(choice);
                app.boxes[3].Accept(app.boxes[3].Suggestions("stock 77").Single());
                Check(store.Trees.Count==0 && choice.Subtitle=="User added" && app.Draft().Variety=="Orchard Žarek 77" &&
                    app.Draft().Rootstock=="Custom stock 77","select plain names after deletion and "+(restore?"restore":"restart"));
                app.Input("SpeciesInput").Text="Pear";
                Check(!app.boxes[2].Suggestions("zarek 77").Any() && !app.boxes[3].Suggestions("stock 77").Any(),"no apple choices for pear");
                app.Input("SpeciesInput").Text="Black currant";
                Check(!app.boxes[3].Suggestions("").Any(),"hidden rootstock has no suggestions");
                var custom=app.boxes[1].Suggestions("local fruit 77").Single();
                app.boxes[1].Accept(custom);
                Check(custom.DisplayAliases=="User added" && app.boxes[2].Suggestions("local cultivar 77").Single().UserAdded &&
                    app.boxes[0].Suggestions("").Count==1,"remembered species stays out of empty orchard filter");
                foreach(string code in new[]{"sl","de","en"}) {
                    Lang.Code=code;
                    Check(choice.Subtitle==(code=="sl"?"Dodal uporabnik":code=="de"?"Vom Nutzer hinzugefügt":"User added"),"localized user label "+code);
                }
            }
        }

        static void CheckRemovedOptions(string root)
        {
            string folder=Path.Combine(root,"remove-"+Guid.NewGuid().ToString("N"));
            string backup=folder+".zip";
            using(var store=new Store(folder)) {
                var app=new App(store);
                var apple=new Tree{Species="Apple",Variety="Typo 339",Rootstock="Root 339"};
                var custom=new Tree{Species="Local fruit 339"};
                store.Upsert(apple,new string[0]);
                store.Upsert(custom,new string[0]);
                store.Upsert(new Tree{Species="Pear",Variety=apple.Variety},new string[0]);
                app.Refresh(apple.Id,true);
                app.Edit(apple);
                var variety=app.boxes[2];
                var stock=app.boxes[3];
                Check(!store.RemoveSuggestion(variety.Suggestions("Gala").First(x=>x.Name=="Gala")) &&
                    !stock.Suggestions("").Any(x=>!x.UserAdded && x.CanRemove) &&
                    !app.boxes[1].Suggestions("Apple").Any(x=>x.CanRemove),"built-in suggestions protected");
                var choice=variety.Suggestions("Typo 339").Single();
                Check(store.RemoveSuggestion(choice) && !store.RemoveSuggestion(choice) &&
                    !variety.Suggestions("Typo 339").Any() && stock.Suggestions("Root 339").Single().CanRemove,
                    "remove only the selected option");
                Check(store.RemoveSuggestion(stock.Suggestions("Root 339").Single()) &&
                    store.RemoveSuggestion(app.boxes[1].Suggestions("Local fruit 339").Single()) &&
                    !app.boxes[1].Suggestions("Local fruit 339").Any() &&
                    !app.boxes[0].Suggestions("Local fruit 339").Single().CanRemove,"removed species stays in orchard filter only");
                Check(app.Draft().Variety==apple.Variety && app.Draft().Rootstock==apple.Rootstock &&
                    app.Draft().Variety=="Typo 339" && app.Draft().Rootstock=="Root 339","remove preserves saved and draft values");
                app.Input("NotesInput").Text="Unrelated change";
                store.Upsert(app.Draft(),app.paths);
                store.Upsert(custom,new string[0]);
                store.Export(backup);
            }
            foreach(bool restore in new[]{false,true}) using(var store=new Store(restore?folder+"-copy":folder)) {
                if(restore) store.Restore(backup);
                var app=new App(store);
                app.Edit(store.Trees.Single(x=>x.Species=="Apple"));
                Check(!app.boxes[2].Suggestions("Typo 339").Any() && !app.boxes[3].Suggestions("Root 339").Any() &&
                    !app.boxes[1].Suggestions("Local fruit 339").Any() && app.Draft().Variety=="Typo 339" &&
                    app.Draft().Rootstock=="Root 339","removed choices stay gone after edit and "+(restore?"restore":"restart"));
                app.Input("SpeciesInput").Text="Pear";
                Check(app.boxes[2].Suggestions("Typo 339").Single().CanRemove,"same name on another species survives");
                store.Upsert(new Tree{Species="Apple",Variety="Typo 339"},new string[0]);
                app.Input("SpeciesInput").Text="Apple";
                Check(app.boxes[2].Suggestions("Typo 339").Single().CanRemove,"deliberate new entry can reinstate suggestion");
            }
        }

        static void CheckRootstock(App ui,string root)
        {
            var section=ui.UI<StackPanel>("RootstockSection");
            var year=ui.UI<StackPanel>("YearSection");
            var species=ui.Input("SpeciesInput");
            var input=ui.Input("RootInput");
            Func<bool> hidden=()=>section.Visibility==Visibility.Collapsed &&
                Grid.GetColumn(year)==0 && Grid.GetColumnSpan(year)==3 && ui.Draft().Rootstock=="";
            Func<bool> shown=()=>section.Visibility==Visibility.Visible &&
                Grid.GetColumn(year)==2 && Grid.GetColumnSpan(year)==1;
            var apple=new Tree{Species="Apple",Rootstock="M9"};
            string folder=Path.Combine(root,"rootstock-"+Guid.NewGuid().ToString("N"));
            using(var store=new Store(folder)) {
                store.Upsert(apple,new string[0]);
                foreach(var source in new Tree[]{null,apple}) {
                    string mode=source==null?"Add plant":"Edit plant";
                    ui.Edit(source);
                    Check(shown(),mode+" initial rootstock layout");
                    species.Text="Apple";
                    input.Text="M9";
                    Check(shown() && ui.Draft().Rootstock=="M9",mode+" apple rootstock");
                    species.Text="Red currant";
                    Check(hidden(),mode+" currant hides rootstock and expands year");
                    species.Text="Jablana";
                    Check(shown() && ui.Draft().Rootstock=="M9",mode+" apple restores rootstock");
                    foreach(string fruit in new[]{"Black currant","Beli ribez","Cranberry","Brusnica","Lingonberry"}) {
                        species.Text=fruit;
                        Check(hidden(),mode+" hidden for "+fruit);
                    }
                    species.Text="Apple";
                    species.Text="Red currant";
                    store.Upsert(ui.Draft(),ui.paths);
                    ui.Mode(false);
                }
            }
            using(var saved=new Store(folder)) {
                Check(saved.Trees.Count==2 && saved.Trees.All(t=>t.Species=="Red currant" && t.Rootstock==""),
                    "new and edited currants persisted without apple rootstock");
                ui.Edit(saved.Trees.First());
                Check(hidden(),"reopened currant hides rootstock");
                ui.Edit(new Tree{Species="Cranberry",Rootstock="Unknown"});
                Check(hidden() && ui.MayDiscard(),"legacy cranberry opens without a false change");
                species.Text="Hazelnut";
                Check(shown(),"hazelnut keeps rootstock");
                species.Text="Custom test species";
                Check(shown(),"unlisted species keeps rootstock");
                ui.Mode(false);
            }
        }
        static int CheckWebViewDataBridge(string folder,bool expectedEmbedded=false)
        {
            var app=new Application();
            var dispatcher=System.Windows.Threading.Dispatcher.CurrentDispatcher;
            var frame=new System.Windows.Threading.DispatcherFrame();
            Exception failure=null;
            dispatcher.BeginInvoke(new Action(async ()=>{
                Window host=null;
                Microsoft.Web.WebView2.Core.CoreWebView2Controller controller=null;
                try {
                    var env=await ClssViewer.CreateEnvironment(folder);
                    host=new Window{ShowInTaskbar=false,ShowActivated=false,WindowStyle=WindowStyle.None,Opacity=0,Width=100,Height=100};
                    host.Show();
                    controller=await env.CreateCoreWebView2ControllerAsync(new System.Windows.Interop.WindowInteropHelper(host).Handle);
                    controller.Bounds=new System.Drawing.Rectangle(0,0,100,100);
                    var web=controller.CoreWebView2;
                    ClssViewer.HideBrowserChrome(web);
                    Check(!web.Settings.IsStatusBarEnabled,"CLSS browser status bar disabled on actual WebView2 controller");
                    var completed=new System.Threading.Tasks.TaskCompletionSource<bool>();
                    web.NavigationCompleted+=(sender,e)=>completed.TrySetResult(e.IsSuccess);
                    web.NavigateToString("<html><head><title>OrchardBridgeTest</title></head><body>Offline test</body></html>");
                    var result=await System.Threading.Tasks.Task.WhenAny(completed.Task,System.Threading.Tasks.Task.Delay(15000));
                    if(result!=completed.Task||!completed.Task.Result)throw new IOException("WebView2 local HTML did not load.");
                    string title=await web.ExecuteScriptAsync("document.title");
                    string data=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Data");
                    string managed=typeof(Microsoft.Web.WebView2.Core.CoreWebView2Environment).Assembly.Location;
                    var native=System.Diagnostics.Process.GetCurrentProcess().Modules.Cast<System.Diagnostics.ProcessModule>().Where(m=>String.Equals(m.ModuleName,BridgeResources.Native,StringComparison.OrdinalIgnoreCase)).ToArray();
                    string dataNative=Path.Combine(data,BridgeResources.Native),transportNative=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,BridgeResources.Native);
                    // The SDK may also probe the verified root transport file on the initial launch.
                    bool loaderPaths=native.Any(m=>String.Equals(m.FileName,dataNative,StringComparison.OrdinalIgnoreCase))&&
                        native.All(m=>String.Equals(m.FileName,dataNative,StringComparison.OrdinalIgnoreCase)||
                            (expectedEmbedded&&String.Equals(m.FileName,transportNative,StringComparison.OrdinalIgnoreCase)));
                    Console.WriteLine("WebView test: embedded="+BridgeResources.LoadedFromEmbedded+" managed="+managed+" native="+String.Join(" | ",native.Select(m=>m.FileName)));
                    Check(title=="\"OrchardBridgeTest\""&&BridgeResources.LoadedFromEmbedded==expectedEmbedded&&
                        (expectedEmbedded?(String.IsNullOrEmpty(managed)||String.Equals(managed,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,BridgeResources.Managed),StringComparison.OrdinalIgnoreCase)):String.Equals(managed,Path.Combine(data,BridgeResources.Managed),StringComparison.OrdinalIgnoreCase))&&
                        loaderPaths,
                        expectedEmbedded?"download-marked WebView2 loads local HTML using verified embedded SDK and native Data loader":"actual WebView2 controller loads local HTML using both DLLs from Data");
                }catch(Exception e){failure=e;}
                finally {if(controller!=null)controller.Close();if(host!=null)host.Close();frame.Continue=false;}
            }));
            var deadline=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(45)};
            deadline.Tick+=(s,e)=>{deadline.Stop();failure=new TimeoutException("WebView2 smoke-test timeout.");frame.Continue=false;};
            deadline.Start();System.Windows.Threading.Dispatcher.PushFrame(frame);deadline.Stop();
            if(failure!=null)throw failure;
            return 0;
        }
        static void CheckPeachMigration(string root)
        {
            string folder=Path.Combine(root,"peach-"+Guid.NewGuid().ToString("N"));
            string zip=folder+".zip";
            var legacy=new Tree{Species="Flat peach",Variety="Plane Gold",Rootstock="GF 677",Year="2014",
                Location="South",Notes="Test čšž",VarietyDescription="Own notes",E=OrchardCenter.X,N=OrchardCenter.Y,
                Ripening=new RipeningPeriod{StartMonth=8,StartDay=1,EndMonth=8,EndDay=12}};
            var custom=new Tree{Species="Ploščata breskev",Variety="Own flat 17",Rootstock="Own stock 17"};
            using(var old=new Store(folder)) {
                old.Upsert(legacy,new[]{@"..\Catalog\species-photos\flat-peach.jpg"});
                old.Upsert(custom,new string[0]);
                // Legacy option keys are retained even when reconstructed from a plant.
                Check(old.UserOptions.Count==2 && old.UserOptions.All(x=>x.SpeciesId=="flat-peach"),"legacy options preserve old keys");
                old.Export(zip);
            }
            using(var restored=new Store(folder+"-restored")) {
                restored.Restore(zip);
                var ui=new App(restored);
                var c=ui.catalog;
                var tree=restored.Trees.Single(t=>t.Id==legacy.Id);
                var own=restored.Trees.Single(t=>t.Id==custom.Id);
                Check(tree.Species=="Flat peach" && tree.Variety==legacy.Variety && tree.Rootstock==legacy.Rootstock &&
                    tree.Notes==legacy.Notes && tree.VarietyDescription==legacy.VarietyDescription && tree.Location==legacy.Location &&
                    tree.E==legacy.E && tree.N==legacy.N && tree.Date.Equals(legacy.Date) && tree.Ripening.Equals(legacy.Ripening) &&
                    tree.Photos.SequenceEqual(legacy.Photos) && File.Exists(restored.Photo(tree.Photos.Single())),
                    "legacy flat peach backup restores the complete journal entry and photo");
                Check(restored.UserOptions.Count==2 && restored.UserOptions.All(x=>x.SpeciesId=="flat-peach") &&
                    c.Search("Peach","V","Own flat",restored.UserOptions).Single().CanRemove &&
                    c.Search("Peach","R","Own stock",restored.UserOptions).Single().CanRemove &&
                    !c.Search("Nectarine","V","Own flat",restored.UserOptions).Any(),
                    "legacy custom cultivars and rootstocks stay scoped and retain their original IDs");
                Check(c.Describe("Peach","Plane Gold").Any() && c.Describe("Peach","Plane Gold")
                    .SequenceEqual(c.Describe("Flat peach","Plane Gold")) && c.Describe("Peach","Saturn").Any() &&
                    c.Search("Peach","R","GF 677").Count(x=>x.Name=="GF 677")==1 &&
                    c.Search("Peach","R","Krymsk 86").Any(),"flat peach references and unique merged rootstocks");
                var evidence=File.ReadLines(@"..\Catalog\peach-shapes.tsv").Skip(1).Select(line=>line.Split('\t')).ToList();
                foreach(string parent in new[]{"Peach","Nectarine"}) {
                    var records=evidence.Where(r=>r[0]==parent).ToList();
                    var menu=c.Search(parent,"V","",new System.Collections.Generic.List<UserOption>());
                    var rawOptions=c.Search(parent,"V","");
                    var resolved=records.Select(r=>new {Record=r,Option=rawOptions.Single(x=>x.Name==r[1])}).ToList();
                    var shapes=resolved.GroupBy(x=>(x.Option.SameCultivar??x.Option).Name).ToList();
                    Check(menu.Count==shapes.Count && menu.Select(o=>o.Name).Distinct().Count()==menu.Count,
                        "shape coverage and no duplicate choices "+parent+" "+menu.Count);
                    foreach(var group in shapes) {
                        var known=group.Select(x=>x.Record[2]).Where(s=>s!="?").Distinct().ToArray();
                        Check(known.Length<=1 && menu.Single(x=>x.Name==group.Key).Shape==(known.Length==0?"":known[0]),
                            "reviewed shape after verified identity links "+parent+" / "+group.Key);
                        foreach(var rec in group)Check(rec.Record.Length==5 && rec.Record[3]!="" && rec.Record[4]!="",
                            "reviewed shape evidence "+parent+" / "+rec.Record[1]);
                    }
                }
                Check(!c.Search("","S","").Any(x=>x.Name=="Flat peach") &&
                    new[]{"ploscata breskev","Kitajska breskev","Plattpfirsich","donut peach","Peento"}.All(q=>
                        c.Search("","S",q).First().Name=="Peach" && c.Filter(tree,q) && !c.Filter(new Tree{Species="Peach",Variety="Redhaven"},q)) &&
                    new[]{"Platerina","Flat nectarine","Plattnektarine","ploscata nektarina"}.All(q=>
                        c.Search("","S",q).First().Name=="Nectarine" && c.Matches(new Tree{Species="Nectarine",Variety="Cookie"},q)),
                        "flat queries route to the correct parent and exclude classic plants");
                var modern=new Tree{Species="Peach",Variety="Plane Gold"};
                Check(c.HarvestSpeciesKey(tree.Species)==c.HarvestSpeciesKey("Peach") &&
                    c.HarvestVarietyKey(tree)==c.HarvestVarietyKey(modern) &&
                    c.HarvestSpeciesKey("Peach")!=c.HarvestSpeciesKey("Nectarine"),"calendar groups by parent while preserving cultivar identity");
                var journal=Path.Combine(folder+"-restored","orchard.json");
                byte[] before=File.ReadAllBytes(journal);
                ui.Refresh(tree.Id,true);
                ui.Edit(tree);
                foreach(var code in new[]{"sl","de","en"}) {
                    ui.ChangeLanguage(code);
                    string peach=Lang.Fruit("Peach");
                    var draft=ui.Draft();
                    Check(ui.Input("SpeciesInput").Text==peach && ui.ShapeFilter=="A" &&
                        draft.Species=="Flat peach" && draft.Variety==tree.Variety && draft.Id==tree.Id &&
                        ui.UI<Border>("DraftImage").Tag as string=="flat-peach" &&
                        c.PlantRow(tree).Species==peach && c.PlantRow(tree).Icon=="flat-peach" &&
                        c.PlantRow(own).Icon=="flat-peach" && c.SpeciesSortName(own.Species)==peach,
                        "legacy editor, preview and plant rows in "+code);
                }
                ui.Mode(false);
                ui.Refresh(tree.Id,true);
                Check(ui.Text("Title").Text=="Peach" && ui.headerSpeciesId=="flat-peach" &&
                    c.OrchardSpecies("").Single().Name=="Peach","legacy card and orchard species filter");
                ui.markers.Children.Clear();
                ui.AddMarker(TreePoint(tree).Value,tree,false);
                var marker=((Canvas)ui.markers.Children[0]).Children.OfType<Button>().Single();
                Check((string)marker.ToolTip=="Peach · Plane Gold" && ((Image)marker.Content).Source==Art.Fruit("flat-peach"),
                    "map shows parent name and flat artwork");
                Check(before.SequenceEqual(File.ReadAllBytes(journal)),"opening and translating a legacy journal never rewrites it");
                ui.Edit(own);
                ui.Input("NotesInput").Text="Updated";
                restored.Upsert(ui.Draft(),ui.paths);
                Check(restored.UserOptions.Count==2 && restored.Trees.Single(x=>x.Id==own.Id).Species==custom.Species,
                    "editing a note preserves legacy spelling and avoids duplicate custom suggestions");
                ui.Mode(false);
            }
        }

        static void CheckPhotoRecovery(string root)
        {
            string folder=Path.Combine(root,"recovery-"+Guid.NewGuid().ToString("N"));
            using(var data=new Store(folder)) {
                string incoming=Path.Combine(folder,"clean.zip");
                data.Upsert(new Tree{Species="Apple",Variety="Original"},new string[0]);
                data.Export(incoming);
                data.Upsert(new Tree{Species="Apple",Variety="Gala",Notes="Test čšž"},
                    new[]{@"..\Catalog\species-photos\apple.jpg",@"..\Catalog\species-photos\pear.jpg",
                        @"..\Catalog\species-photos\plum.jpg"});
                string same=Path.Combine(folder,"with-photos.zip");
                data.Export(same);
                var names=data.Trees.Last().Photos.ToArray();
                string journal=Path.Combine(folder,"orchard.json");
                byte[] original=File.ReadAllBytes(journal);
                File.Delete(data.Photo(names[0]));
                File.WriteAllText(data.Photo(names[1]),"damaged");
                bool refused=false;
                try { data.Export(Path.Combine(folder,"strict.zip")); } catch(InvalidDataException) { refused=true; }
                Check(refused,"manual exports remain strict when a local photo is missing");
                bool cancelled=false;
                try { data.Restore(same,()=>false); } catch(OperationCanceledException) { cancelled=true; }
                Check(cancelled && original.SequenceEqual(File.ReadAllBytes(journal)) &&
                    !File.Exists(data.Photo(names[0])) && File.ReadAllText(data.Photo(names[1]))=="damaged" &&
                    File.Exists(data.Photo(names[2])) && !Directory.GetFiles(Path.Combine(folder,"Photos"),"*.tmp").Any(),
                    "cancel recovery without changing the open garden or its photos");
                int prompts=0;
                string safety=data.Restore(incoming,()=>{prompts++;return true;});
                Check(prompts==1 && data.Trees.Single().Variety=="Original","confirm once for missing and damaged photos");
                using(var stream=File.OpenRead(safety)) using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)) {
                    Check(archive.GetEntry("Recovery/original-orchard.json")!=null &&
                        archive.GetEntry("Recovery/Photos/"+names[1])!=null,"keep previous photo links and damaged bytes separately");
                }
                data.Restore(safety);
                Check(data.Trees.Count==2 && data.Trees.Last().Notes=="Test čšž" &&
                    data.Trees.Last().Photos.Single()==names[2] && File.Exists(data.Photo(names[2])),
                    "recovery backup restores every plant and all available photos");
            }
        }

        static System.Collections.Generic.IEnumerable<T> MenuElements<T>(DependencyObject parent) where T:FrameworkElement
        {
            var label=parent as T;
            if(label!=null){yield return label;yield break;}
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)
                foreach(var child in MenuElements<T>(VisualTreeHelper.GetChild(parent,i)))yield return child;
        }
        static System.Collections.Generic.IEnumerable<TextBlock> SpeciesLabels(DependencyObject parent)
        {
            return MenuElements<TextBlock>(parent);
        }
        static void CheckPlaceMenu(App ui,Action pump)
        {
            // Exercise the local place index without loading map imagery.
            ui.Show("TreePage",false);
            ui.Show("MapPage",true);
            ui.Show("OnlineCenter",true);
            pump();
            var input=ui.Input("GoLocation");
            input.Focus();
            int openings=0;
            ui.placePopup.Opened+=(s,e)=>openings++;
            foreach(string text in new[]{"ljublja","ljubljana"}) {
                // Run the change on the WPF dispatcher so the asynchronous
                // lookup resumes on the UI thread, as with a real keystroke.
                ui.win.Dispatcher.BeginInvoke(new Action(()=>input.Text=text));
                pump();
                Check(!ui.CurrentPlaces,"old results cannot be accepted during place lookup");
                var elapsed=System.Diagnostics.Stopwatch.StartNew();
                while(!ui.CurrentPlaces && elapsed.ElapsedMilliseconds<5000) {
                    System.Threading.Thread.Sleep(10);
                    pump();
                }
                Check(ui.CurrentPlaces && openings==1 && ui.placeMenu.IsVisible &&
                    ((Place)ui.placeMenu.SelectedItem).Name=="Ljubljana","reuse place suggestions for "+text);
            }
            input.Text="46.05, 14.51";
            Check(!ui.placeMotion.IsOpen,"coordinate entry dismisses place suggestions");
            ui.Show("MapPage",false);
            Check(!ui.placePopup.IsOpen,"hidden map removes popup immediately");
        }
        static void CheckOriginMenus(App ui,Action pump)
        {
            var species=ui.Input("SpeciesInput");
            foreach(string name in new[]{"GrapeUsageFilter","FruitShapeFilter"}) {
                species.Text=Lang.Fruit(name=="GrapeUsageFilter"?"Table grape":"Peach");
                ui.CloseSuggestions();
                pump();
                var combo=ui.UI<ComboBox>(name);
                combo.IsDropDownOpen=true;
                pump();
                var popup=(System.Windows.Controls.Primitives.Popup)combo.Template.FindName("PART_Popup",combo);
                var surface=(Border)combo.Template.FindName("SortSurface",combo);
                var selected=(ComboBoxItem)combo.SelectedItem;
                Check(popup.IsOpen && surface.IsVisible && surface.RenderTransform is ScaleTransform &&
                    ((FrameworkElement)selected.Template.FindName("UsageCheck",selected)).IsVisible,name+" opens with current choice marked");
                combo.IsDropDownOpen=false;
                combo.IsDropDownOpen=true;
                pump();
                Check(popup.IsOpen && surface.IsHitTestVisible && combo.SelectedItem==selected,name+" quick reopen preserves selection");
                combo.IsDropDownOpen=false;
            }
            species.Text=Lang.Fruit("Apple");
            ui.CloseSuggestions();
            pump();
            foreach(var picker in ui.boxes.Skip(1)) {
                picker.ToggleBrowse();
                pump();
                Check(picker.Visible && picker.TestMenu.IsVisible,"editor suggestions open for "+picker.TestMenu.Items.Count+" results");
                picker.Close();
                Check(!picker.Visible,"editor suggestions dismiss immediately");
            }
            species.Clear();
            ui.CloseSuggestions();
        }

        static int CheckTypingDropdown(string root)
        {
            var application=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var dispatch=System.Windows.Threading.Dispatcher.CurrentDispatcher;
            Action pump=()=>dispatch.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            using(var data=new Store(root)) {
                var ui=new App(data);
                // A synthetic, transparent test window, never the user's saved garden.
                ui.win.ShowInTaskbar=false;
                ui.win.Opacity=0;
                ui.win.ShowActivated=true;
                try {
                    ui.win.Show();
                    ui.win.Dispatcher.BeginInvoke(new Action(()=>{
                        var prompt=ui.win.OwnedWindows.Cast<Window>().Single();
                        var panel=(FrameworkElement)prompt.Content;
                        ((Button)panel.FindName("CloseDiscard")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }));
                    ui.Message("Long error: "+new string('a',3000),true);
                    Check(ui.win.IsVisible,"warning closes without closing owner");
                    ui.Edit(null);
                    var preview=ui.UI<Border>("DraftImage");
                    var heading=ui.UI<Grid>("EditorHeading");
                    var caption=ui.Text("DraftCaption");
                    Check(preview.Visibility==Visibility.Collapsed && double.IsNaN(heading.Height),"new plant has compact heading");
                    ui.Input("SpeciesInput").Text="Apple";
                    ui.Input("VarietyInput").Text="Gala";
                    pump();
                    var apple=preview.Background;
                    Check(preview.IsVisible && apple!=null && caption.Text=="Apple  ·  Gala","live plant preview and variety");
                    var illustration=(ImageBrush)apple;
                    Check(illustration.Stretch==Stretch.UniformToFill && preview.Width<=heading.ActualHeight*2.15 &&
                        ui.UI<Border>("DraftBackdrop").Width>=preview.Width &&
                        preview.HorizontalAlignment==HorizontalAlignment.Right,"plant preview limits crop and extends backdrop");
                    var fadeLayer=ui.UI<Border>("DraftFade");
                    var fadeBitmap=(BitmapSource)((ImageBrush)fadeLayer.Background).ImageSource;
                    Check(fadeBitmap.PixelWidth==Math.Round(fadeLayer.ActualWidth*VisualTreeHelper.GetDpi(fadeLayer).DpiScaleX)
                        && fadeBitmap.PixelHeight>1,"editor uses display-resolution dithered fade");
                    double y=heading.TranslatePoint(new Point(),ui.win).Y;
                    ui.UI<ScrollViewer>("EditScroll").ScrollToBottom();
                    pump();
                    Check(preview.IsVisible && heading.TranslatePoint(new Point(),ui.win).Y==y,"editor preview remains fixed while scrolling");
                    double oldWidth=ui.win.Width,oldHeight=ui.win.Height;
                    ui.win.WindowState=WindowState.Normal;
                    ui.win.Width=1900; ui.win.Height=900; pump();
                    var headerFields=ui.UI<StackPanel>("DraftEntryFields");
                    var headerHost=ui.UI<StackPanel>("DraftEntryHeaderHost");
                    var statusSection=ui.UI<StackPanel>("DraftStatusSection");
                    Check(ReferenceEquals(headerFields.Parent,headerHost) && headerHost.IsVisible,
                        "wide editor keeps entry fields in the header");
                    ui.Input("RootInput").Text="M9";
                    ui.Input("PlaceInput").Text="Layout test";
                    ui.SetStatus("Planned");
                    ui.SetDraftDate(new PlantingDate{Year="2026",Month=11,Day=15});
                    ui.SetRipening(new RipeningPeriod{StartMonth=12,StartDay=29,EndMonth=1,EndDay=12});
                    pump();
                    var draftFields=new[]{"SpeciesInput","VarietyInput","RootInput","PickDate","PlaceInput","SetPlanned","SetPlanted","PickRipening"};
                    foreach(string field in draftFields) {
                        var element=ui.UI<FrameworkElement>(field);
                        Point p=element.TranslatePoint(new Point(),heading);
                        Check(p.X>=0 && p.Y>=0 && p.X+element.ActualWidth<=heading.ActualWidth+1 &&
                            p.Y+element.ActualHeight<=heading.ActualHeight+1 && element.ActualWidth>40,
                            "wide editor field fully inside header "+field);
                    }
                    double imageLeft=preview.TranslatePoint(new Point(),heading).X;
                    double groupRight=headerHost.TranslatePoint(new Point(headerHost.ActualWidth,0),heading).X;
                    Check(groupRight<=imageLeft-12 && headerHost.ActualWidth<=434,
                        "wide entry fields end before photograph");
                    var planting=ui.Btn("PickDate"); var ripening=ui.Btn("PickRipening");
                    Check(planting.ActualWidth<=155 && ripening.ActualWidth<=155 &&
                        Math.Abs(planting.ActualWidth-ripening.ActualWidth)<=1,
                        "wide date fields have matching compact widths");
                    foreach(var dateField in new[]{planting,ripening}) {
                        dateField.ApplyTemplate();
                        var dateBorder=(Border)dateField.Template.FindName("DateBox",dateField);
                        var edge=dateBorder.TranslatePoint(new Point(dateBorder.ActualWidth,0),headerHost);
                        Check(headerHost.ActualWidth-edge.X>=1 && dateBorder.SnapsToDevicePixels &&
                            Math.Abs(dateField.ActualWidth-dateBorder.ActualWidth)<=1,
                            "date border stays inside header "+dateField.Name);
                    }
                    Check(ui.Input("RootInput").ActualWidth<=267 &&
                        statusSection.ActualWidth<=205,
                        "wide rootstock and status fields are compact");
                    Check(ReferenceEquals(statusSection.Parent,ui.UI<StackPanel>("DraftHeadingText")),
                        "status directly below species and variety");
                    double statusBottom=statusSection.TranslatePoint(new Point(0,statusSection.ActualHeight),heading).Y;
                    foreach(string field in new[]{"PlaceInput","PickRipening"}) {
                        var input=ui.UI<FrameworkElement>(field);
                        Check(Math.Abs(input.TranslatePoint(new Point(0,input.ActualHeight),heading).Y-statusBottom)<=1,
                            "status aligns to lower field "+field);
                    }
                    var form=ui.UI<Grid>("DraftForm");
                    Func<string,Rect> bounds=name=>{
                        var element=ui.UI<FrameworkElement>(name);
                        return new Rect(element.TranslatePoint(new Point(),heading),element.RenderSize);
                    };
                    foreach(int width in new[]{1900,1250,970,1150,1900}) {
                        ui.win.Width=width;
                        pump();
                        bool wide=width==1900,narrow=width==970;
                        var kindBox=bounds("SpeciesInput");
                        var cultivarBox=bounds("VarietyInput");
                        var rootBox=bounds("RootInput");
                        foreach(var pair in new[]{new[]{"PickDate","ClearPlantingDate"},new[]{"PickRipening","ClearRipeningPeriod"}}) {
                            var field=bounds(pair[0]); var clear=bounds(pair[1]);
                            var btn=ui.Btn(pair[0]); btn.ApplyTemplate();
                            var glyph=(TextBlock)btn.Template.FindName("CalendarGlyph",btn);
                            Check(ui.Btn(pair[1]).IsVisible && glyph.Opacity==0 &&
                                clear.Left>=field.Left && clear.Right<=field.Right+1 &&
                                clear.Top>=field.Top && clear.Bottom<=field.Bottom+1,
                                "clear X fits date field without additional width "+pair[0]+" "+width);
                        }
                        Check(Grid.GetRow(form)==(wide?0:1) && Grid.GetRow(headerHost)==(narrow?1:0) &&
                            (wide?bounds("PickDate").Right+12<=bounds("DraftImage").Left:
                                bounds("DraftImage").Bottom<=kindBox.Top) &&
                            (narrow?kindBox.Right< cultivarBox.Left && cultivarBox.Bottom<rootBox.Top:
                                kindBox.Right<rootBox.Left && Math.Abs(kindBox.Top-rootBox.Top)<=2 &&
                                Math.Abs(cultivarBox.Top-bounds("PlaceInput").Top)<=2) &&
                            kindBox.Width<=275 && Math.Abs(cultivarBox.Width-kindBox.Width)<=1 &&
                            ui.Input("VarietyInput").Text=="Gala" && ui.Input("RootInput").Text=="M9" &&
                            ui.Input("PlaceInput").Text=="Layout test" && ui.draftStatus=="Planned",
                            "responsive header layout and draft preservation "+width);
                        ui.UI<ScrollViewer>("EditScroll").ScrollToBottom();
                        pump();
                        Check(bounds("SpeciesInput")==kindBox && bounds("VarietyInput")==cultivarBox &&
                            heading.IsAncestorOf(ui.Input("VarietyInput")) && heading.IsAncestorOf(ui.Input("SpeciesInput")),
                            "pickers remain fixed when scrolling "+width);
                    }
                    // Full draft captions must be visible at ordinary desktop sizes, even
                    // when a long cultivar needs more than one line.
                    ui.Input("SpeciesInput").Text="Grapevine";
                    foreach(int width in new[]{1900,1540,1250,970}) {
                        ui.win.Width=width; ui.win.Height=900;
                        foreach(string cultivarName in new[]{"Crimson Seedless",new string('x',105)}) {
                            ui.Input("VarietyInput").Text=cultivarName; pump();
                            var c=ui.Text("DraftCaption");
                            var measure=new FormattedText(c.Text,Lang.Culture,FlowDirection.LeftToRight,
                                new Typeface(c.FontFamily,c.FontStyle,c.FontWeight,c.FontStretch),c.FontSize,Brushes.Black,
                                VisualTreeHelper.GetDpi(c).PixelsPerDip){MaxTextWidth=Math.Max(1,c.ActualWidth)};
                            Check(c.IsVisible && c.Text.EndsWith(cultivarName) && c.TextTrimming==TextTrimming.None &&
                                c.TextWrapping==TextWrapping.Wrap && c.ActualHeight+1>=measure.Height &&
                                bounds("DraftCaption").Right<=bounds("DraftImage").Left+1 &&
                                bounds("DraftCaption").Bottom<=bounds("DraftStatusSection").Top+1 &&
                                bounds("DraftStatusSection").Bottom<=heading.ActualHeight+1,
                                "full draft cultivar caption fits "+width+" / "+cultivarName.Length);
                        }
                    }
                    ui.Input("SpeciesInput").Text="Apple";ui.Input("VarietyInput").Text="Gala";
                    ui.win.Width=ui.win.MinWidth; ui.win.Height=ui.win.MinHeight; pump();
                    Check(ReferenceEquals(headerFields.Parent,headerHost) && headerHost.IsVisible &&
                        Grid.GetRow(headerHost)==1 && ui.Input("RootInput").Text=="M9" &&
                        ui.Input("PlaceInput").Text=="Layout test" && ui.draftStatus=="Planned",
                        "minimum editor keeps all fields at top and preserves unsaved values");
                    foreach(string field in draftFields) {
                        var element=ui.UI<FrameworkElement>(field);
                        Point p=element.TranslatePoint(new Point(),heading);
                        Check(p.X>=0 && p.Y>=0 && p.X+element.ActualWidth<=heading.ActualWidth+1 &&
                            p.Y+element.ActualHeight<=heading.ActualHeight+1 && element.ActualWidth>40,
                            "minimum editor field fully inside header "+field);
                    }
                    Check(ui.UI<ScrollViewer>("EditScroll").ActualHeight>30,"minimum editor leaves usable scroll area");
                    string longName=new string('x',145);
                    ui.Input("VarietyInput").Text=longName;
                    pump();
                    Check((string)ui.Input("VarietyInput").ToolTip==longName &&
                        bounds("SpeciesInput").Right<bounds("VarietyInput").Left &&
                        bounds("VarietyInput").Right<=heading.ActualWidth,
                        "long cultivar tooltip keeps the complete draft name in narrow mode");
                    ui.Input("VarietyInput").Text="Gala";
                    foreach(string language in new[]{"sl","de","en"}) {
                        ui.ChangeLanguage(language);
                        pump();
                        var rootField=ui.Input("RootInput");
                        var editorTitle=ui.Text("EditTitle");
                        var titleSize=new FormattedText(editorTitle.Text,Lang.Culture,FlowDirection.LeftToRight,
                            new Typeface(editorTitle.FontFamily,editorTitle.FontStyle,editorTitle.FontWeight,editorTitle.FontStretch),
                            editorTitle.FontSize,Brushes.Black,VisualTreeHelper.GetDpi(editorTitle).PixelsPerDip);
                        Check(titleSize.Width<=editorTitle.MaxWidth && bounds("DraftStatusSection").Right<bounds("DraftImage").Left,
                            "compact header title and status fit before artwork "+language);
                        string[] clearLabels={"Clear fruit species","Clear variety","Clear rootstock"};
                        for(int i=1;i<=3;i++) {
                            var clear=ui.boxes[i].TestClear;
                            string label=Lang.T(clearLabels[i-1]);
                            Check(clear.Style==ui.Btn("ClearSpecies").Style && (string)clear.ToolTip==label &&
                                (language=="en" || label!=clearLabels[i-1]) &&
                                System.Windows.Automation.AutomationProperties.GetName(clear)==label,
                                "shared clear style and accessible label "+language+" "+i);
                        }
                        string ownRoots=Lang.T("Own roots")+" "+Lang.T("(ungrafted)");
                        var ownRootsText=new FormattedText(ownRoots,Lang.Culture,FlowDirection.LeftToRight,
                            new Typeface(rootField.FontFamily,rootField.FontStyle,rootField.FontWeight,rootField.FontStretch),
                            rootField.FontSize,Brushes.Black,VisualTreeHelper.GetDpi(rootField).PixelsPerDip);
                        Check(ownRootsText.Width+rootField.Padding.Left+rootField.Padding.Right+2<=rootField.ActualWidth+1,
                            "own roots label fits in minimum editor "+language);
                        foreach(string name in new[]{"SetPlanned","SetPlanted"}) {
                            var button=ui.Btn(name);
                            var text=new FormattedText((string)button.Content,Lang.Culture,FlowDirection.LeftToRight,
                                new Typeface(button.FontFamily,button.FontStyle,button.FontWeight,button.FontStretch),
                                button.FontSize,Brushes.Black,VisualTreeHelper.GetDpi(button).PixelsPerDip);
                            Check(text.Width+button.Padding.Left+button.Padding.Right+2<=button.ActualWidth+1,
                                "status label fits at minimum window "+language+" "+name);
                        }
                    }
                    ui.win.Width=oldWidth; ui.win.Height=oldHeight; pump();
                    ui.Input("RootInput").Clear(); ui.Input("PlaceInput").Clear(); ui.SetStatus("Planted");
                    ui.Input("SpeciesInput").Text="Pear";
                    Check(preview.Background!=null && preview.Background!=apple,"species changes preview");
                    ui.Input("SpeciesInput").Clear();
                    ui.Input("VarietyInput").Clear();
                    Check(preview.Visibility==Visibility.Collapsed && caption.Text=="" && double.IsNaN(heading.Height),"clear species restores compact header");
                    ui.Input("NotesInput").Text="Draft";
                    foreach(string action in new[]{"KeepEditing","CloseDiscard","DiscardChanges"}) {
                        ui.win.Dispatcher.BeginInvoke(new Action(()=>{
                            var prompt=ui.win.OwnedWindows.Cast<Window>().Single();
                            var panel=(FrameworkElement)prompt.Content;
                            ((Button)panel.FindName(action)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        }));
                        if(action=="KeepEditing")ui.win.Close();
                        else ui.Cancel();
                        Check(ui.win.IsVisible && (action=="DiscardChanges" ? !ui.editing :
                            ui.editing && ui.Draft().Notes=="Draft"),"unsaved plant dialog "+action);
                        Check(ui.newPlantSurface.SplitTarget==(action!="DiscardChanges"),"split follows draft after "+action);
                    }
                    ui.Edit(null);
                    ui.win.Activate();
                    CheckOriginMenus(ui,pump);
                    var species=ui.Input("SpeciesInput");
                    System.Windows.Input.Keyboard.Focus(species);
                    pump();
                    Check(species.IsKeyboardFocusWithin,"Synthetic Add plant window has keyboard focus");
                    species.Clear();
                    ui.boxes[1].Close();
                    Action<ListBox,string,string> checkApple=(box,context,expectedAlias)=>{
                        pump();
                        box.UpdateLayout();
                        var lines=SpeciesLabels(box).Where(el=>el.DataContext is Suggestion &&
                            ((Suggestion)el.DataContext).Name=="Apple").ToList();
                        var synonym=lines.Single(el=>el.Name=="Other");
                        Check(lines.Any(el=>el.IsVisible && el.ActualHeight>0 && el.Text==Lang.Fruit("Apple")) &&
                            lines.Any(el=>el.Name=="Scientific" && el.Text=="Malus domestica" &&
                                el.IsVisible && el.ActualHeight>0 && el.FontStyle==FontStyles.Italic) &&
                            (expectedAlias==""?synonym.Visibility==Visibility.Collapsed && synonym.Text=="":
                                synonym.IsVisible && synonym.ActualHeight>0 && synonym.Text==expectedAlias &&
                                synonym.Inlines.OfType<System.Windows.Documents.Run>().Any(run=>run.TextDecorations.Count>0)),
                            "species name, italic taxon and matching alias only "+context+" "+Lang.Code);
                    };
                    ui.theme.Apply(ColorPalette.CharcoalGrove);
                    ui.ChangeLanguage("sl"); pump();
                    species.Focus();
                    ui.boxes[1].ToggleBrowse();
                    checkApple(ui.boxes[1].TestMenu,"grouped","");
                    var speciesPicker=ui.boxes[1];
                    speciesPicker.Accept(speciesPicker.Suggestions("Bavarski kivi").Single(o=>o.Name=="Kiwiberry"));
                    speciesPicker.ToggleBrowse();
                    pump();
                    Check(species.Text=="Bavarski kivi" && speciesPicker.ActiveQuery==species.Text &&
                        speciesPicker.VisibleResultCount==1 && ((Suggestion)speciesPicker.TestMenu.Items[0]).Name=="Kiwiberry",
                        "reopening the Slovenian picker keeps only Bavarski kivi");
                    speciesPicker.TestClear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    pump();
                    Check(species.Text=="" && species.IsKeyboardFocusWithin && !speciesPicker.TestClear.IsVisible &&
                        speciesPicker.Visible && speciesPicker.VisibleResultCount==107,"clearing Bavarski kivi restores grouped species");
                    species.Text="jab";
                    checkApple(ui.boxes[1].TestMenu,"typed","");
                    species.Text="jabol";
                    checkApple(ui.boxes[1].TestMenu,"partial alias","Jabolko");
                    species.Text="jablane";
                    checkApple(ui.boxes[1].TestMenu,"exact alias","Jablane");
                    species.Text="jablana";
                    checkApple(ui.boxes[1].TestMenu,"back to primary","");
                    ui.boxes[1].Close();
                    ui.ChangeLanguage("de"); pump();
                    species.Focus();
                    species.Text="Malus domestica";
                    checkApple(ui.boxes[1].TestMenu,"botanical","");
                    species.Text="jabolko";
                    checkApple(ui.boxes[1].TestMenu,"foreign alias","Jabolko");
                    ui.boxes[1].Close();
                    ui.ChangeLanguage("en");
                    species.Focus();
                    species.Clear();
                    ui.boxes[1].Close();
                    pump();
                    foreach(char ch in "passiflora") {
                        species.CaretIndex=species.Text.Length;
                        species.SelectedText=ch.ToString();
                        pump();
                        Check(ui.boxes[1].Visible && ui.boxes[1].ActiveQuery==species.Text &&
                            ui.boxes[1].VisibleResultCount==ui.boxes[1].Suggestions(species.Text).Count,
                            "Species suggestions opened and filtered automatically after typing "+species.Text+
                            " (focus="+species.IsKeyboardFocusWithin+", open="+ui.boxes[1].Visible+", query="+ui.boxes[1].ActiveQuery+")");
                    }
                    Check(ui.boxes[1].VisibleResultCount==1 &&
                        ui.boxes[1].Suggestions(species.Text).Single().Name=="Passionfruit","Live Passiflora typing yields one species");
                    var labels=SpeciesLabels(ui.boxes[1].TestMenu).ToList();
                    Check(labels.Any(x=>x.Text=="Passionfruit") &&
                        labels.Any(x=>x.Text=="Passiflora edulis" && x.IsVisible && x.ActualHeight>0 && x.Inlines.OfType<System.Windows.Documents.Run>()
                            .Any(run=>run.Text=="Passiflora" && run.TextDecorations.Count>0)),"actual species popup highlights botanical query");
                    foreach(var example in new[]{"Češnja|ces|Češ","Süßkirsche|suss|Süß"}) {
                        var parts=example.Split('|');
                        var sampleLabel=new TextBlock{Tag=parts[0]};
                        SuggestBox.HighlightSpecies(sampleLabel,parts[1]);
                        Check(sampleLabel.Text==parts[0] && sampleLabel.Inlines.OfType<System.Windows.Documents.Run>()
                            .Any(run=>run.Text==parts[2] && run.TextDecorations.Count>0),"folded highlight "+parts[0]);
                    }
                    ui.boxes[1].Accept(ui.boxes[1].Suggestions(species.Text).Single());
                    Check(!ui.boxes[1].Visible,"Accepting species closes suggestions");
                    var variety=ui.Input("VarietyInput");
                    System.Windows.Input.Keyboard.Focus(variety);
                    pump();
                    variety.Clear();
                    ui.boxes[2].Close();
                    foreach(char ch in "freder") {
                        variety.CaretIndex=variety.Text.Length;
                        variety.SelectedText=ch.ToString();
                        pump();
                        Check(ui.boxes[2].Visible && ui.boxes[2].ActiveQuery==variety.Text &&
                            ui.boxes[2].VisibleResultCount==ui.boxes[2].Suggestions(variety.Text).Count,
                            "Variety suggestions open and filter while editing "+variety.Text+
                            " (focus="+variety.IsKeyboardFocusWithin+", open="+ui.boxes[2].Visible+", query="+ui.boxes[2].ActiveQuery+")");
                    }
                    Check(ui.boxes[2].Suggestions(variety.Text).Any(o=>o.Name=="Frederick"),
                        "Live variety typing includes Frederick");
                    ui.boxes[2].Close();
                    ui.boxes[1].Accept(ui.boxes[1].Suggestions("Grapevine").Single(o=>o.Name=="Table grape"));
                    pump();
                    var grapeUsage=ui.UI<ComboBox>("GrapeUsageFilter");
                    Check(grapeUsage.IsVisible && ui.UI<StackPanel>("GrapeUsageSection").Parent==ui.UI<DockPanel>("VarietyHeader"),
                        "Compact grape-use selector is beside the Variety heading, not below the field");
                    grapeUsage.IsDropDownOpen=true;
                    pump();
                    Check(grapeUsage.IsDropDownOpen && grapeUsage.Items.Count==4,"Compact selector opens its four choices");
                    grapeUsage.SelectedValue="W";
                    grapeUsage.IsDropDownOpen=false;
                    pump();
                    Check(ui.grapeFilter=="W" && ui.boxes[2].Suggestions("").Any(o=>o.Name=="Cabernet Sauvignon") &&
                        !ui.boxes[2].Suggestions("").Any(o=>o.Name=="Cardinal"),"Selecting Wine filters the variety list");
                    grapeUsage.SelectedValue="B";
                    Check(ui.grapeFilter=="B" && ui.boxes[2].Suggestions("").Count==11,"Selecting Both lists eleven dual-use varieties");
                    ui.Input("SpeciesInput").Text="Apple";
                    Check(!grapeUsage.IsVisible && Equals(grapeUsage.SelectedValue,"A"),"Leaving grapevine hides and resets compact filter");
                    var shape=ui.UI<ComboBox>("FruitShapeFilter");
                    foreach(string test in new[]{"sl|Vse|Klasične|Ploščate|ploscata breskev|ploscata nektarina",
                        "de|Alle|Klassisch|Flach|Tellerpfirsich|Plattnektarine","en|All|Classic|Flat|donut peach|flat nectarine"}) {
                        var fields=test.Split('|');
                        ui.ChangeLanguage(fields[0]);
                        species.Focus();
                        species.Text=fields[4];
                        pump();
                        Check(SpeciesLabels(ui.boxes[1].TestMenu).Any(x=>x.Name=="Other" && x.IsVisible &&
                            Catalog.Fold(x.Text)==Catalog.Fold(fields[4])),"matching flat peach search term before choosing the parent "+fields[0]);
                        ui.boxes[1].Accept(ui.boxes[1].Suggestions(species.Text).Single());
                        pump();
                        Check(shape.IsVisible && !grapeUsage.IsVisible && ui.ShapeFilter=="F" &&
                            species.Text==Lang.Fruit("Peach") && shape.Items.Cast<ComboBoxItem>().Select(x=>x.Content as string)
                            .SequenceEqual(fields.Skip(1).Take(3)),"flat peach query activates localized shape selector "+fields[0]);
                        shape.IsDropDownOpen=true;
                        pump();
                        Check(shape.IsDropDownOpen && ui.boxes[2].Suggestions("").Any(x=>x.Name=="Saturn") &&
                            ui.boxes[2].Suggestions("").All(x=>x.Shape=="F"),"flat peach picker "+fields[0]);
                        shape.IsDropDownOpen=false;
                        ui.boxes[2].Accept(ui.boxes[2].Suggestions("Plane Gold").Single());
                        Check(ui.UI<Border>("DraftImage").Tag as string=="flat-peach" && ui.Draft().Species=="Peach",
                            "new flat peach uses parent ID and flat illustration "+fields[0]);
                        shape.SelectedValue="C";
                        Check(ui.boxes[2].Suggestions("").Count==51 && ui.boxes[2].Suggestions("").All(x=>x.Shape=="C") && variety.Text=="Plane Gold",
                            "classic filter does not overwrite the selected cultivar "+fields[0]);
                        ui.boxes[2].Accept(ui.boxes[2].Suggestions("Redhaven").Single(x=>x.Name=="Redhaven"));
                        Check(ui.UI<Border>("DraftImage").Tag as string=="peach","classic selection restores regular artwork "+fields[0]);
                        species.Text=Lang.Fruit("Nectarine");
                        Check(ui.ShapeFilter=="A" && ui.boxes[2].Suggestions("").Any(x=>x.Name=="Cookie"),
                            "changing parent resets the shape filter "+fields[0]);
                        shape.SelectedValue="C";
                        Check(ui.boxes[2].Suggestions("").Count==57 && ui.boxes[2].Suggestions("").All(x=>x.Shape=="C"),
                            "classic nectarine list "+fields[0]);
                        species.Text=fields[5];
                        ui.boxes[1].Accept(ui.boxes[1].Suggestions(species.Text).Single());
                        Check(ui.ShapeFilter=="F" && ui.boxes[2].Suggestions("CN591").Single().Name=="Canoppe" &&
                            !ui.boxes[2].Suggestions("Saturn").Any(),"flat nectarine picker "+fields[0]);
                        species.Text=Lang.Fruit("Autumn olive");
                        variety.Clear();
                        Check((string)preview.Tag=="autumn-olive","default red autumn olive "+fields[0]);
                        ui.boxes[2].Accept(ui.boxes[2].Suggestions("Pointilla Fortunella").Single());
                        Check((string)preview.Tag=="autumn-olive-yellow" && ui.Draft().Species=="Autumn olive",
                            "Fortunella synonym selects yellow artwork without changing species "+fields[0]);
                        variety.Text="Amoroso";
                        Check((string)preview.Tag=="autumn-olive","red selection restores red artwork "+fields[0]);
                        variety.Text="Amber";
                        Check((string)preview.Tag=="autumn-olive-yellow","Amber live artwork "+fields[0]);
                        variety.Clear();
                        Check((string)preview.Tag=="autumn-olive","clear yellow cultivar restores red artwork "+fields[0]);
                        species.Text=Lang.Fruit("Cornelian cherry");
                        variety.Text="Yantarniy";
                        Check((string)preview.Tag=="cornelian-cherry-yellow","yellow cornelian cherry by alias "+fields[0]);
                        variety.Text="Jolico";
                        Check((string)preview.Tag=="cornelian-cherry","red cornelian cherry "+fields[0]);
                        species.Text=Lang.Fruit("Table grape");
                        foreach(var example in new[]{"Rebula|white","Sivi pinot|pink","Modri pinot|blue"}) {
                            var parts=example.Split('|');
                            variety.Text=ui.catalog.VarietyLabel("Table grape",parts[0]);
                            Check((string)preview.Tag=="grape-"+parts[1] && ui.Draft().Variety==parts[0],
                                "live grape artwork keeps cultivar identity "+fields[0]+" "+variety.Text);
                        }
                        variety.Clear();
                        Check((string)preview.Tag=="grape","clearing cultivar restores original grape "+fields[0]);
                        species.Text=Lang.Fruit("Fig");
                        Check(ui.boxes[2].Suggestions("bornholm").Single().Name=="Bornholms Diamant" &&
                            !ui.boxes[2].Suggestions("Brown Turkey").Any(o=>o.Name=="Bornholms Diamant"),
                            "separate Bornholm and Brown Turkey in the variety picker "+fields[0]);
                        foreach(var sampleArt in new[]{"Plum|Zelena renkloda|plum-green","Plum|Nancyška mirabelka|plum-yellow",
                            "Plum|Victoria|plum-red","Plum|Stanley|plum","Cherry|Denisenova rumena|sweet-cherry-yellow",
                            "Cherry|Napoleonova|sweet-cherry-bicolor","Cherry|Kordia|sweet-cherry-dark",
                            "Cherry|Rock Heart|sweet-cherry-bicolor","Cherry|Unknown 917|sweet-cherry",
                            "Blueberry|Pink Lemonade|blueberry-pink","Blueberry|Duke|blueberry",
                            "Raspberry|Golden Queen|raspberry-gold","Raspberry|Sucré de Metz|raspberry-gold","Raspberry|Polka|raspberry",
                            "Gooseberry|Captivator|gooseberry-red","Gooseberry|Leveller|gooseberry-gold","Gooseberry|Invicta|gooseberry",
                            "Cherry plum|Ariadna|cherry-plum-red","Cherry plum|Mara|cherry-plum-gold",
                            "Cherry plum|Andromeda|cherry-plum-purple","Cherry plum|Gek|cherry-plum",
                            "Fig|Zelenka|fig-green","Fig|Goutte de Miel|fig-gold","Fig|Brown Turkey|fig-brown","Fig|Violetta|fig",
                            "Fig|Bornholms Diamant|fig-brown",
                            "Kiwiberry|Issai|kiwiberry","Kiwiberry|Bingo|kiwiberry-blush","Kiwiberry|Hardy Red|kiwiberry-red",
                            "Kiwiberry|Weiki F|kiwiberry-blush","Kiwiberry|Weiki M|kiwiberry-male","Kiwiberry|Mirzan|kiwiberry-red",
                            "Kiwiberry||kiwiberry",
                            "Kiwi|Hayward|kiwi","Kiwi|Tomuri|kiwi-male","Kiwi|ZESY002|kiwi-gold","Kiwi|Hongyang|kiwi-red",
                            "Kiwi|SunGold|kiwi-gold","Kiwi|Red Sun No. 1|kiwi-red","Kiwi||kiwi",
                            "Arctic kiwi|Adam|arctic-kiwi-male","Arctic kiwi|Vitakola|arctic-kiwi",
                            "Arctic kiwi|Komandir|arctic-kiwi-male","Arctic kiwi|Teterev|arctic-kiwi-male","Arctic kiwi||arctic-kiwi",
                            "Nanking cherry|Belaya|nanking-cherry-white","Nanking cherry|White Ninja|nanking-cherry-white",
                            "Nanking cherry|Leucocarpa|nanking-cherry-white","Nanking cherry|Tsarevna|nanking-cherry"}) {
                            var parts=sampleArt.Split('|');
                            species.Text=Lang.Fruit(parts[0]);
                            variety.Text=ui.catalog.VarietyLabel(parts[0],parts[1]);
                            Check((string)preview.Tag==parts[2],"live fruit color "+fields[0]+" "+variety.Text);
                        }
                        variety.Clear();
                        species.Text=Lang.Fruit("Apple");
                        Check(!shape.IsVisible && ui.ShapeFilter=="A","other species hide and clear the shape selector "+fields[0]);
                    }
                    foreach(var example in new[]{"sl|Beličnik|Petrovača|petrovaca","de|Klarapfel|Weisser Klarapfel|weisser","en|White Transparent|Yellow Transparent|yellow transparent"}) {
                        var v=example.Split('|');
                        ui.ChangeLanguage(v[0]);
                        variety.Focus();
                        variety.Text=v[3];
                        pump();
                        var live=SpeciesLabels(ui.boxes[2].TestMenu).Where(x=>x.IsVisible &&
                            x.DataContext is Suggestion && ((Suggestion)x.DataContext).Name=="Beličnik").ToList();
                        Check(live.Any(x=>x.Name=="VarietyTitle" && x.Text==v[1]) &&
                            live.Any(x=>x.Name=="VarietyTaxon" && x.Text=="Malus domestica" && x.FontStyle==FontStyles.Italic) &&
                            live.Any(x=>x.Name=="VarietyAliases" && x.Text.Contains(v[2]) &&
                                x.Inlines.OfType<System.Windows.Documents.Run>().Any(run=>run.TextDecorations.Count>0)),
                            "localized cultivar popup, italic taxon and alias highlight "+v[0]);
                        variety.Text="Malus domestica "+v[1];
                        pump();
                        var combined=SpeciesLabels(ui.boxes[2].TestMenu).Where(x=>x.IsVisible &&
                            x.Inlines.OfType<System.Windows.Documents.Run>().Any(run=>run.TextDecorations.Count>0)).ToList();
                        Check(combined.Any(x=>x.Name=="VarietyTitle") && combined.Any(x=>x.Name=="VarietyTaxon"),
                            "combined cultivar and botanical highlight "+v[0]);
                        ui.boxes[2].Accept(ui.boxes[2].Suggestions("petrovaca").Single(x=>x.Name=="Beličnik"));
                        Check(ui.Draft().Variety=="Beličnik","same cultivar identifier after selecting a synonym "+v[0]);
                    }
                    ui.Mode(false);
                    data.Trees.Add(new Tree{Species="Apple",Variety="Beličnik"});
                    data.Trees.Add(new Tree{Species="Apple",Variety="Gala"});
                    data.Trees.Add(new Tree{Species="Apple",Variety="A Gala test"});
                    ui.Input("Search").Text="Gala";
                    pump();
                    Check(ui.list.Items.Count==2 && ((Row)ui.list.Items[0]).VarietyLabel=="Gala" &&
                        SpeciesLabels(ui.list).Any(x=>x.IsVisible && x.Name=="ResultVariety" && x.Text=="Gala" &&
                            x.Inlines.OfType<System.Windows.Documents.Run>().Any(run=>run.TextDecorations.Count>0)),
                        "plant list prefers and highlights exact cultivar");
                    ui.Input("Search").Text="Malus petrovaca";
                    pump();
                    Check(ui.list.Items.Count==1 && ((Row)ui.list.Items[0]).VarietyLabel=="White Transparent" &&
                        SpeciesLabels(ui.list).Any(x=>x.IsVisible && x.Text=="Yellow Transparent"),
                        "plant filter searches foreign alias and displays local name and synonym");
                    ui.Input("Search").Clear();
                    ui.Input("SpeciesFilter").Focus();
                    ui.boxes[0].Close();
                    ui.boxes[0].ToggleBrowse();
                    checkApple(ui.boxes[0].TestMenu,"filter","");
                    var filterMenu=ui.boxes[0].TestMenu;
                    Func<string> marked=()=>MenuElements<System.Windows.Shapes.Path>(filterMenu)
                        .Where(x=>x.Name=="CurrentSpecies" && x.IsVisible)
                        .Select(x=>((Suggestion)x.DataContext).Name).SingleOrDefault();
                    Check(marked()=="All fruit species","empty filter marks all fruit species");
                    ui.boxes[0].Accept(ui.boxes[0].Suggestions("Apple").Single(x=>x.Name=="Apple"));
                    ui.boxes[0].ToggleBrowse();
                    pump();
                    filterMenu.SelectedIndex=0;
                    Check(marked()=="Apple","species check stays with applied filter while browsing");
                    Check(ui.boxes[0].ActiveQuery=="Apple" && filterMenu.Items.Count==1,
                        "reopening an applied species filter keeps the visible query");
                    ui.Input("SpeciesFilter").Text="apple tr";
                    checkApple(ui.boxes[0].TestMenu,"filter alias","Apple tree");
                    Check(marked()==null,"partial species query has no misleading selection mark");
                    ui.Input("SpeciesFilter").Clear();
                    ui.boxes[0].Close();
                    ui.Edit(data.Trees[0]);
                    pump();
                    species.Focus();
                    ui.boxes[1].Close();
                    ui.boxes[1].ToggleBrowse();
                    checkApple(ui.boxes[1].TestMenu,"edit","");
                    Check(ui.boxes[1].ActiveQuery==species.Text && ui.boxes[1].VisibleResultCount<107,
                        "reopening a saved species keeps its filter");
                    foreach(var index in new[]{2,3}) {
                        ui.CloseSuggestions();
                        var box=ui.boxes[index];
                        var input=ui.Input(index==2?"VarietyInput":"RootInput");
                        string term=index==2?"Gala":"M9";
                        box.Accept(box.Suggestions(term).First(x=>x.DisplayName==term));
                        box.ToggleBrowse();
                        pump();
                        Check(box.ActiveQuery==term && input.Text==term && box.VisibleResultCount>0 &&
                            box.VisibleResultCount<box.Suggestions("").Count &&
                            box.TestMenu.Items.Cast<Suggestion>().Select(x=>x.Name).SequenceEqual(box.Suggestions(term).Select(x=>x.Name)),
                            "accepted value stays filtered when reopened "+term);
                    }
                    ui.CloseSuggestions();
                    foreach(var index in new[]{3,2,1}) {
                        var box=ui.boxes[index];
                        var input=ui.Input(index==3?"RootInput":index==2?"VarietyInput":"SpeciesInput");
                        Check(box.TestClear.IsVisible && input.Padding.Right>=60,"clear button reserves space "+input.Name);
                        box.TestClear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        pump();
                        Check(input.Text=="" && input.IsKeyboardFocusWithin && !box.TestClear.IsVisible &&
                            box.ActiveQuery=="" && box.VisibleResultCount==box.Suggestions("").Count &&
                            (index==1 || species.Text=="Apple") && (index!=3 || variety.Text=="Gala") &&
                            data.Trees[0].Variety=="Beličnik","clear only the draft field "+input.Name);
                        ui.CloseSuggestions();
                    }
                    species.Text="Kiwi";
                    variety.Text="Jenny";
                    pump();
                    var varietyBox=ui.boxes[2];
                    Check(varietyBox.TestClear.IsVisible && varietyBox.ParthenoBadge.IsVisible && varietyBox.SexBadge.IsVisible &&
                        varietyBox.ParthenoBadge.TranslatePoint(new Point(varietyBox.ParthenoBadge.ActualWidth,0),varietyBox.TestClear).X<=0,
                        "variety badges do not overlap clear button");
                    varietyBox.TestClear.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    pump();
                    Check(!varietyBox.ParthenoBadge.IsVisible && !varietyBox.SexBadge.IsVisible && !varietyBox.TestClear.IsVisible,
                        "clear variety hides both badges");
                    ui.CloseSuggestions();
                    ui.Mode(false);
                    CheckPlaceMenu(ui,pump);
                    return 0;
                } finally {
                    ui.CloseSuggestions();
                    ui.Mode(false);
                    ui.win.Close();
                }
            }
        }
        [STAThread] public static int Main(string[] args)
        {
            try {
                BridgeResources.Initialize(AppDomain.CurrentDomain.BaseDirectory,true); if(args.Length==2&&args[0]=="--typing-dropdown-smoke")return CheckTypingDropdown(args[1]); if(args.Length==2&&args[0]=="--webview-bridge-smoke")return CheckWebViewDataBridge(args[1]); if(args.Length==2&&args[0]=="--webview-marked-bridge-smoke")return CheckWebViewDataBridge(args[1],true); if(args.Length==1 && args[0]=="--check-update-live") {
                    var release=OrchardUpdater.CheckAsync().GetAwaiter().GetResult();
                    OrchardUpdater.Asset(release,release.ZipName,1024L*1024*1024);
                    OrchardUpdater.Asset(release,"SHA256SUMS.txt",16384);
                    Console.WriteLine("GitHub latest: "+release.Tag+"; installed: "+ReleaseVersion+"; update available: "+OrchardUpdater.IsNewer(release,ReleaseVersion));
                    return 0;
                }
                var app=new Application();
                string root=args[1];
                Console.WriteLine("Process "+System.Diagnostics.Process.GetCurrentProcess().Id+" in "+root);
                string source=Path.Combine(root,"sample.png");
                string zip=Path.Combine(root,"backup.zip");
                using(var data=new Store(Path.Combine(root,"Data"))) {
                    // A legacy opt-in must never authorize a transfer in the manual-only build.
                    if(args[0]=="create") File.WriteAllText(Path.Combine(root,"Data","auto-pof16.txt"),"on");
                    var ui=new App(data);
                    Check(ui.requests==null && !ui.online && !ui.settle.IsEnabled,"no map requests at application startup");
                    CheckPof(ui,root,args[0]=="create");
                    CheckSeeds(root,args[0]=="create");
                    if(args[0]=="create") {CheckGardenPlans(root);CheckMapLoading(ui,root);}
                    var reference=new Point(15,46);
                    Check((MapProjection.Ground(reference)-new Point(500000,95576.318)).Length<.002,"D96 central meridian");
                    foreach(var geo in new[]{new Point(13.6,45.55),new Point(16.5,46.8),reference})
                        Check((MapProjection.Geographic(MapProjection.Ground(geo))-geo).Length<1e-8,"map coordinate round trip");
                    // This fixture tests first-use local map fitting in both processes.
                    ui.lastMap=null;
                    ui.mapPath=TestMap(root);
                    ui.SelectMap(true);
                    Check(ui.mapImage.Source!=null,"local GeoTIFF loaded");
                    ui.mapView.Measure(new Size(800,500));
                    ui.mapView.Arrange(new Rect(0,0,800,500));
                    ui.mapView.UpdateLayout();
                    var northWest=new Point(Math.Round(OrchardCenter.X)-128,Math.Round(OrchardCenter.Y*2)/2+128);
                    var fit=ui.mapImage.RenderTransform.Value;
                    var bounds=new Rect(0,0,ui.mapImage.Width,ui.mapImage.Height);
                    bounds.Transform(fit);
                    Check(bounds.Height>499 && bounds.Top>=-0.001 && bounds.Bottom<=500.001 &&
                          bounds.Left>=0 && bounds.Right<=800,"orthophoto fully visible");
                    ui.ReadCoordinates(new Point(400,250));
                    Check(ui.Text("Coordinates").Text==ExpectedCoordinates(OrchardCenter),"orchard center");
                    Check(ui.pixelToGround.Transform(new Point(0,0))==northWest,"northwest corner");
                    Check(ui.pixelToGround.Transform(new Point(1024,1024))==(northWest+new Vector(256,-256)),"southeast corner");
                    var anchor=new Point(300,175);
                    var cursor=fit.Transform(anchor);
                    ui.ZoomMap(cursor,120);
                    var zoom=ui.mapImage.RenderTransform.Value;
                    Check(zoom.M11>fit.M11 && (zoom.Transform(anchor)-cursor).Length<.001,"zoom at cursor");
                    ui.PanMap(new Vector(50,60));
                    ui.ReadCoordinates(cursor+new Vector(50,60));
                    Check(ui.Text("Coordinates").Text==ExpectedCoordinates(northWest+new Vector(75,-43.75)),"coordinates after zoom and pan");
                    ui.PanMap(new Vector(-50,-60));
                    ui.ZoomMap(cursor,-120);
                    Check(Math.Abs(ui.mapImage.RenderTransform.Value.M11-fit.M11)<.001,"zoom out");
                    var drag=new Vector(71,-42);
                    ui.PanMap(drag);
                    Check((ui.mapImage.RenderTransform.Transform(anchor)-cursor-drag).Length<.001,"map drag");
                    var localCenter=ui.ViewCenter();
                    ui.SelectMap(false);
                    ui.SelectMap(true);
                    Check(!ui.online && !ui.fitted && (ui.ViewCenter()-localCenter).Length<1e-7 &&
                        Math.Abs(ui.mapImage.RenderTransform.Value.M11-fit.M11)<.001,"local GeoTIFF view survives reopening");
                    ui.FitMap();
                    Check(ui.mapImage.RenderTransform.Value==fit,"Fit to view resets map");
                    ui.SelectMap(false);
                    ui.mapPath=Path.Combine(root,"missing.tif");
                    for(int i=0;i<2;i++) {
                        if(i==1) File.WriteAllText(ui.mapPath,"invalid");
                        ui.Btn("MapTab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.automatic && ui.online && ui.requests!=null && ui.UI<DockPanel>("MapContent").Visibility==Visibility.Visible &&
                              ui.visibleTiles.Count>0 && ui.win.FindName("LoadOnline")==null && ui.win.FindName("MapSetup")==null,
                              "one click opens Satellite Auto directly without a setup screen");
                        Check(new[]{"UseLocal","UseOnline","UseSatellite","UseAerial","UseAuto"}.All(name=>ui.win.FindName(name)==null)
                            && ui.Input("GoLocation").Visibility==Visibility.Visible,"search available without any layer buttons");
                        ui.ChooseMap(false);
                        Check(ui.mapImage.Source==null && ui.UI<DockPanel>("MapContent").Visibility==Visibility.Collapsed &&
                              ui.Text("MapUnavailable").Visibility==Visibility.Visible && ui.Text("MapUnavailable").Text=="Garden map unavailable",
                              i==0?"missing map":"corrupt map");
                        ui.SelectMap(false);
                    }
                    File.Delete(ui.mapPath);
                    ui.mapPath=TestMap(root);
                    var catalog=ui.catalog;
                    Check(!catalog.UsingFallback,"catalog loaded without errors");
                    var expandedCultivars=new System.Collections.Generic.Dictionary<string,int>{
                        {"Kiwiberry",29},{"Jujube",33},{"Japanese quince",11},{"Autumn olive",15},{"Cornelian cherry",42},{"Loquat",25},{"Rowan",19},{"Service tree",13},{"Cherry plum",66},{"Nanking cherry",28},{"Sloe",6},{"Pecan",80},{"Pistachio",117},{"Akebia",36},{"Schisandra",24},{"Boysenberry",13},{"Cranberry",76},{"Goji",46},{"Sea buckthorn",80},{"Japanese rose hip",25},{"Carob",141},{"Feijoa",80},{"Grapefruit",57},{"Guava",187},{"Kumquat",26},{"Lemon",109},{"Lime",34},{"Lingonberry",36},{"Loganberry",5},{"Mandarin",229},{"Orange",177},{"Passionfruit",82},{"Pomegranate",163},{"Rose hip",21},{"Strawberry tree",32}
                    };
                    Check(catalog.Search("Japanese rose hip","V","Frau Dagmar Hartopp").Single().Name=="Fru Dagmar Hastrup" &&
                        catalog.Search("Japanese rose hip","V","Jubilee").Single().Name=="Yubileyniy" &&
                        catalog.Describe("Japanese rose hip","Besshipnyj").Single().Summary.Contains("R. webbiana") &&
                        !catalog.Describe("Rose hip","Nektar").Any(), "Japanese rose hip cultivar aliases, hybrid ancestry and species identity");
                    var pomologyAdds=File.ReadLines(@"..\Catalog\pomology.tsv").Skip(1).Select(line=>line.Split('\t')).Where(r=>r[11]=="New").GroupBy(r=>r[0]).ToDictionary(g=>g.Key,g=>g.Count());
                    foreach(var fruit in expandedCultivars) {
                        var options=catalog.Search(fruit.Key,"V","");
                        int expected=fruit.Value+(pomologyAdds.ContainsKey(fruit.Key)?pomologyAdds[fruit.Key]:0);
                        Check(options.Count==expected && options.Select(o=>Catalog.Fold(o.Name)).Distinct().Count()==expected,
                            "Distinct sourced cultivars for "+fruit.Key+" ("+options.Count+")");
                        foreach(var cultivar in options) {
                            var notes=catalog.Describe(fruit.Key,cultivar.Name).ToList();
                            // Each original sourced option retains its note after explicit identity links.
                            int expectedNotes=1+(cultivar.SameCultivar??cultivar).RelatedNames.Distinct(StringComparer.OrdinalIgnoreCase).Count();
                            Check(!String.IsNullOrWhiteSpace(cultivar.Source) && notes.Count(n=>!n.IsParentage)==expectedNotes &&
                                notes.All(n=>!String.IsNullOrWhiteSpace(n.Summary) && n.SourceUrl.StartsWith("https://")),
                                "Sourced cultivar description and link: "+fruit.Key+" / "+cultivar.Name);
                        }
                    }
                    // All new sourced summaries resolve in both supported translations.
                    var remainingSpecies=new[]{"Carob","Feijoa","Grapefruit","Guava","Kumquat","Lemon","Lime","Lingonberry","Loganberry","Mandarin","Orange","Passionfruit","Pomegranate","Rose hip","Strawberry tree"};
                    var originalLanguage=Lang.Code;
                    foreach(var fruit in remainingSpecies) {
                        foreach(var cultivar in catalog.Search(fruit,"V","")) {
                            foreach(var note in catalog.Describe(fruit,cultivar.Name)) {
                                var english=note.Summary;
                                Lang.Code="sl"; Check(Lang.Summary(english)!=english,"Slovenian summary "+fruit+" / "+cultivar.Name);
                                Lang.Code="de"; Check(Lang.Summary(english)!=english,"German summary "+fruit+" / "+cultivar.Name);
                            }
                        }
                    }
                    Lang.Code=originalLanguage;
                    Check(catalog.Search("Japanese wineberry","V","").Count==0,"No unverified Japanese wineberry cultivars");
                    Check(catalog.Describe("Passionfruit","Bountiful Beauty").SequenceEqual(catalog.Describe("Passionfruit","Frederick")) && catalog.Describe("Lingonberry","Koralle").Any(),"Imported verified cultivar aliases and source");
                    Check(catalog.Search("Kiwiberry","V","Weiki").Select(x=>x.Name).OrderBy(n=>n)
                        .SequenceEqual(new[]{"Weiki F","Weiki M"}) &&
                        catalog.Search("Kiwiberry","V","Meader").Select(x=>x.Name).OrderBy(n=>n)
                        .SequenceEqual(new[]{"Meader F","Meader M"}),"Distinct male and fruiting kiwi forms");
                    Check(catalog.Describe("Kiwiberry","Mirzan").SequenceEqual(catalog.Describe("Kiwiberry","Scarlet September Kiwi")) &&
                        catalog.Describe("Jujube","Fengmiguan").SequenceEqual(catalog.Describe("Jujube","Honey Jar")) &&
                        catalog.Describe("Cornelian cherry","Yantarniy").SequenceEqual(catalog.Describe("Cornelian cherry","Jantarnyj")) &&
                        catalog.Describe("Autumn olive","Pointilla Fortunella").SequenceEqual(catalog.Describe("Autumn olive","Fortunella")) &&
                        !catalog.Describe("Japanese quince","Fortunella").Any(),"Verified aliases remain species-specific");
                    foreach(string fruit in new[]{"Autumn olive","Kobulasta oljčica","Doldige Ölweide"}) {
                        foreach(string name in new[]{"Amber","Fortunella","Pointilla Fortunella","pointilla fortunella"}) {
                            var plant=new Tree{Species=fruit,Variety=name};
                            Check(catalog.PlantRow(plant).Icon=="autumn-olive-yellow" &&
                                catalog.SpeciesPhotoFor(fruit,name)[2]=="autumn-olive-yellow.jpg" &&
                                catalog.PhotoFor(plant)==null,"yellow autumn olive artwork for "+fruit+" / "+name);
                        }
                        Check(new[]{"","Amber seedling","Fortun","Amoroso","Garnet","Silver Bird"}.All(name=>
                            catalog.Icon(fruit,name)=="autumn-olive" && catalog.SpeciesPhotoFor(fruit,name)[2]=="autumn-olive.jpg"),
                            "only confirmed yellow cultivars switch artwork "+fruit);
                    }
                    Check(catalog.Icon("Apple","Amber")=="apple" && catalog.Icon("Japanese quince","Fortunella")=="japanese-quince",
                        "yellow artwork stays within autumn olive");
                    var artworkRows=File.ReadLines("CultivarArtwork.tsv").Skip(1).Select(line=>line.Split('\t')).ToArray();
                    Check(artworkRows.Length==1503 && artworkRows.Select(r=>r[0]+"/"+r[1]).Distinct().Count()==artworkRows.Length &&
                        artworkRows.Count(r=>r[0]=="Apple")==769 &&
                        artworkRows.Count(r=>r[2]=="sweet-cherry-dark")==119 &&
                        artworkRows.Count(r=>r[2]=="sweet-cherry-bicolor")==28 &&
                        artworkRows.Count(r=>r[2]=="kiwi-gold")==7 && artworkRows.Count(r=>r[2]=="kiwi-red")==1 &&
                        artworkRows.Count(r=>r[2]=="kiwiberry-blush")==6 && artworkRows.Count(r=>r[2]=="kiwiberry-red")==3 &&
                        artworkRows.Count(r=>r[2]=="cherry-plum-gold")==8 &&
                        artworkRows.Count(r=>r[2]=="cherry-plum-purple")==21 &&
                        artworkRows.Count(r=>r[2]=="cherry-plum-red")==12 &&
                        artworkRows.Count(r=>r[2]=="fig-brown")==29 &&
                        artworkRows.Count(r=>r[2]=="fig-gold")==54 &&
                        artworkRows.Count(r=>r[2]=="fig-green")==157 &&
                        artworkRows.Count(r=>r[2]=="gooseberry-gold")==3 &&
                        artworkRows.Count(r=>r[2]=="gooseberry-red")==6 &&
                        artworkRows.Count(r=>r[2]=="blueberry-pink")==1 && artworkRows.Count(r=>r[2]=="raspberry-gold")==2 &&
                        artworkRows.Count(r=>r[2]=="nanking-cherry-white")==3 &&
                        artworkRows.Count(r=>r[2]=="grape-white")==99 && artworkRows.Count(r=>r[2]=="grape-pink")==17 &&
                        artworkRows.Count(r=>r[2]=="grape-blue")==70 && artworkRows.Count(r=>r[2]=="cornelian-cherry-yellow")==4,
                        "one artwork per mapped cultivar");
                    var colourReview101=File.ReadLines("ColourReview101.tsv").Skip(1).Select(line=>line.Split('\t')).ToArray();
                    Check(colourReview101.Length==314 && colourReview101.Select(r=>r[0]+"/"+r[1]).Distinct().Count()==314,
                        "314 evidence-backed artwork adjustments");
                    foreach(var colour in colourReview101)
                        Check(catalog.Icon(colour[0],colour[1])==colour[2] &&
                              catalog.SpeciesPhotoFor(colour[0],colour[1])[3]==colour[2] &&
                              Art.Fruit(colour[2]) is BitmapImage,
                              "reviewed 1.0.1 icon and header "+colour[0]+" / "+colour[1]);
                    foreach(var alias in new[]{"Sumtare","PA1UNIBO","PA2UNIBO","PA7UNIBO"})
                        Check(catalog.Icon("Cherry",alias)=="sweet-cherry-dark" &&
                              catalog.SpeciesPhotoFor("Cherry",alias)[2]=="sweet-cherry-dark.jpg",
                              "dark cherry artwork by synonym "+alias);
                    foreach(var alias in new[]{"Bebera Branca","White Fiorone","Figo Lampo de Torres Novas"})
                        Check(catalog.Icon("Fig",alias)=="fig-green" && catalog.SpeciesPhotoFor("Fig",alias)[2]=="fig-green.jpg",
                              "green fig artwork by synonym "+alias);
                    Check(catalog.Icon("Lychee","Sweetheart")=="lychee" && catalog.Icon("Cherry","Sweet")=="sweet-cherry",
                          "artwork never crosses species or partial cultivar names");
                    Check(new[]{"Bornholm","Bornholms Diamant","Bornholm Diamond","Brown Turkey"}.All(name=>
                        catalog.Icon("Fig",name)=="fig-brown" && catalog.SpeciesPhotoFor("Fig",name)[2]=="fig-brown.jpg"),
                        "Bornholm and Bornholms Diamant use Brown Turkey artwork");
                    var bornholmPlant=new Tree{Species="Fig",Variety="Bornholm"};
                    var turkeyPlant=new Tree{Species="Fig",Variety="Brown Turkey"};
                    Check(catalog.Matches(bornholmPlant,"Bornholms Diamant") &&
                        !catalog.Matches(bornholmPlant,"Brown Turkey") && !catalog.Matches(turkeyPlant,"Bornholm") &&
                        catalog.Matches(turkeyPlant,"Braune Türkische") && bornholmPlant.Variety=="Bornholm",
                        "saved Bornholm and Brown Turkey plants keep separate search terms");
                    Check(catalog.ResearchError==null,"research tables loaded before cherry artwork checks "+catalog.ResearchError);
                    foreach(var name in new[]{"Alba Heart","Early Birchenhayes","Goodnestone Black","Ham Green Black",
                        "Moserkirsche","Mumford's","Thurn Taxis","Rock Heart"}) {
                        var plant=new Tree{Species="Cherry",Variety=name};
                        string expected=name=="Rock Heart"?"sweet-cherry-bicolor":"sweet-cherry-dark";
                        Check(catalog.PlantRow(plant).Icon==expected && catalog.SpeciesPhotoFor("Cherry",name)[2]==expected+".jpg" &&
                            catalog.ResearchFor("Cherry",name).CatalogKey=="sweet-cherry/"+name,
                            "pilot cherry skin color and research identity "+name);
                    }
                    Check(catalog.PhotoFor(new Tree{Species="Cherry",Variety="Rock Heart"})[2]=="nfc-2002124-7882.jpg" &&
                        catalog.Icon("Cherry","Rock")=="sweet-cherry" && catalog.Icon("Apple","Rock Heart")=="apple",
                        "Rock Heart keeps the accession photo and uses only exact cherry matches");
                    foreach(var art in artworkRows) {
                        var plant=new Tree{Species=art[0],Variety=art[1]};
                        Check(catalog.PlantRow(plant).Icon==art[2] && catalog.SpeciesPhotoFor(art[0],art[1])[2]==art[2]+".jpg",
                            "matching list icon and header for "+art[0]+" / "+art[1]);
                    }
                    Check(new[]{"Anna","Ananasnaja","Weiki female","Bayern Kiwi female"}.All(n=>catalog.Icon("Bavarski kivi",n)=="kiwiberry-blush") &&
                        new[]{"Kens Red","Mirzan"}.All(n=>catalog.Icon("Kiwiberry",n)=="kiwiberry-red") &&
                        new[]{"Weiki","Weiki M test","Meader F","Issai","Red seedling",""}.All(n=>catalog.Icon("Kiwiberry",n)=="kiwiberry") &&
                        catalog.Icon("Kiwi","Mirzan")=="kiwi","kiwiberry aliases, pollinizers and species boundaries");
                    Check(new[]{"SunGold","Gold3","G3","Zespri SunGold","AC 1536","Zespri Gold"}.All(n=>
                            catalog.Icon("Kivi",n)=="kiwi-gold" && catalog.SpeciesPhotoFor("Kivi",n)[3]=="kiwi-gold") &&
                        catalog.Icon("Kiwi","Red Sun No. 1")=="kiwi-red" && catalog.SpeciesPhotoFor("Kiwi","Red Sun No. 1")[3]=="kiwi-red" &&
                        catalog.Icon("Kiwiberry","Hongyang")=="kiwiberry" && catalog.SpeciesPhotoFor("Kiwiberry","Hongyang")[3]=="kiwiberry" &&
                        new[]{"Hayward","Tomuri seedling","Red seedling",""}.All(n=>
                            catalog.Icon("Kiwi",n)=="kiwi" && catalog.SpeciesPhotoFor("Kiwi",n)[3]=="kiwi"),
                        "kiwi flesh icons and headers resolve aliases and keep species boundaries");
                    Check(new[]{"Matua","Tomuri","Belén","Belen","Atlas","Chieftain"}.All(n=>
                            catalog.Icon("Kiwi",n)=="kiwi-male" && catalog.SpeciesPhotoFor("Kiwi",n)[3]=="kiwi-male") &&
                        new[]{"Weiki M","Weiki male","Bayern Kiwi male","Meader M","Meader male","74-52 M","74-52 male","Audrey"}.All(n=>
                            catalog.Icon("Kiwiberry",n)=="kiwiberry-male" && catalog.SpeciesPhotoFor("Kiwiberry",n)[3]=="kiwiberry-male") &&
                        catalog.Icon("Kiwi","Weiki M")=="kiwi" && catalog.Icon("Kiwiberry","Tomuri")=="kiwiberry" &&
                        new[]{"Adam","Komandir","Командир","Teterev","Тетерев"}.All(n=>
                            catalog.PlantRow(new Tree{Species="Arctic kiwi",Variety=n}).Icon=="arctic-kiwi-male" &&
                            catalog.SpeciesPhotoFor("Arctic kiwi",n)[3]=="arctic-kiwi-male") &&
                        new[]{"Tomuri","Adam test","Vitakola",""}.All(n=>catalog.Icon("Arctic kiwi",n)=="arctic-kiwi"),
                        "male flower pairs respect cultivar and species identity");
                    foreach(var pair in new[]{"Granny Smith|apple-green","White Transparent|apple-yellow","Klarapfel|apple-yellow",
                        "Golden Delicious|apple-yellow","Royal Gala|apple-bicolor","Gala|apple-bicolor","Red Delicious|apple-dark",
                        "Arkansas Black|apple-dark","Gala private seedling|apple","|apple",
                        "Bright Future|apple-bicolor","Queen of the Realm|apple-dark","Raxao|apple-bicolor",
                        "Verdialona|apple-yellow","štajerski mašancgar|apple-yellow","muškatna reneta|apple-bicolor"}) {
                        var parts=pair.Split('|');
                        foreach(var speciesName in new[]{"Apple","Jablana","Apfel"})
                            Check(catalog.Icon(speciesName,parts[0])==parts[1] && catalog.SpeciesPhotoFor(speciesName,parts[0])[3]==parts[1],
                                "apple artwork by exact cultivar or synonym "+speciesName+" / "+parts[0]);
                    }
                    foreach(var appleArtChoice in catalog.Search("Apple","V","")) {
                        string appleId=catalog.Icon("Apple",appleArtChoice.Name);
                        Check(new[]{"apple","apple-bicolor","apple-green","apple-yellow","apple-dark"}.Contains(appleId) &&
                            catalog.SpeciesPhotoFor("Apple",appleArtChoice.Name)[3]==appleId,"apple artwork pair "+appleArtChoice.Name);
                    }
                    foreach(var fruit in new[]{"Blueberry","Raspberry","Nanking cherry","Gooseberry","Cherry plum","Fig","Kiwiberry","Kiwi","Arctic kiwi"}) {
                        var variants=artworkRows.Where(r=>r[0]==fruit).ToDictionary(r=>r[1],r=>r[2]);
                        foreach(var choice in catalog.Search(fruit,"V","")) {
                            string id;
                            if((fruit=="Kiwi" || fruit=="Kiwiberry" || fruit=="Arctic kiwi") && choice.MalePollinator) id=catalog.Icon(fruit)+"-male";
                            else if(!variants.TryGetValue(choice.Name,out id)) id=catalog.Icon(fruit);
                            Check(catalog.Icon(fruit,choice.Name)==id && catalog.SpeciesPhotoFor(fruit,choice.Name)[3]==id,
                                "fruit color and fallback "+fruit+" / "+choice.Name);
                        }
                    }
                    Check(catalog.Icon("Ameriška borovnica","Pink Lemonade")=="blueberry-pink" &&
                        catalog.Icon("Lemon","Pink Lemonade")=="lemon" && catalog.Icon("Blueberry","Pink")=="blueberry" &&
                        catalog.Icon("Black raspberry","Jewel")=="black-raspberry" &&
                        catalog.Icon("Malina","Sucree de Metz")=="raspberry-gold" &&
                        catalog.Icon("Raspberry","Golden Queen raspberry")=="raspberry-gold" &&
                        new[]{"Belaja","Bialy Ninja","White Nanking Cherry"}.All(n=>catalog.Icon("Korejska češnja",n)=="nanking-cherry-white") &&
                        new[]{"Red Ninja","Damanka","Unknown",""}.All(n=>catalog.Icon("Nanking cherry",n)=="nanking-cherry"),
                        "fruit color aliases, accents and species boundaries");
                    foreach(string fruit in new[]{"Cornelian cherry","Rumeni dren","Kornelkirsche"})
                        Check(new[]{"Alesha","Yantarny","nieznyj","Flava","Amber","Gelbe Kornelkirsche"}.All(n=>catalog.Icon(fruit,n)=="cornelian-cherry-yellow") &&
                            new[]{"Pervenets","Flav","Jolico","Fortunella","Flava seedling",""}.All(n=>catalog.Icon(fruit,n)=="cornelian-cherry"),
                            "exact yellow cornelian cherry cultivar aliases "+fruit);
                    foreach(string fruit in new[]{"Grapevine","Vinska trta","Weinrebe"})
                        Check(catalog.Icon(fruit,"Ribolla Gialla")=="grape-white" && catalog.Icon(fruit,"Roter Gutedel")=="grape-pink" &&
                            catalog.Icon(fruit,"Blaufrankisch")=="grape-blue" &&
                            new[]{"","Pinot","My Merlot","Flava","Uva di Puglia IGP","Uva da Tavola di Mazzarrone IGP",
                                "Uva de mesa embolsada del Vinalopó"}.All(n=>catalog.Icon(fruit,n)=="grape" && catalog.SpeciesPhotoFor(fruit,n)[3]=="grape"),
                            "grape aliases and default artwork "+fruit);
                    Check(catalog.Search("Autumn olive","V","Sweet n Sour").Single().Name=="Sweet’n’Sour" &&
                        catalog.Describe("Autumn olive","Pointilla Sweet'n'Sour").SequenceEqual(catalog.Describe("Autumn olive","Sweet’n’Sour")) &&
                        catalog.Describe("Autumn olive","Sweet’n’Sour").Single().SourceUrl.Contains("lubera.com") &&
                        !catalog.IsMalePollinator("Autumn olive","Sweet’n’Sour"),"Sweet’n’Sour verified breeder reference, aliases and fruiting role");
                    Check(catalog.Describe("Akebia","Leucantha").SequenceEqual(catalog.Describe("Akebia","White Chocolate")) &&
                        catalog.Describe("Schisandra","Sadovy-1").SequenceEqual(catalog.Describe("Schisandra","Sadova No. 1")) &&
                        catalog.Describe("Schisandra","Дебют").SequenceEqual(catalog.Describe("Schisandra","Debyut")) &&
                        catalog.Describe("Akebia","Purple Incense").Single().Summary.Contains("A. quinata × A. trifoliata") &&
                        !catalog.IsMalePollinator("Akebia","Mukagata No. 2"),
                        "Akebia and Schisandra aliases, hybrid ancestry and cross-pollination distinguished from male-only role");
                    Check(new[]{"Aley","Gnom","Pollmix 1","Pollmix 3","Pollmix 4","Svenne","Tarmo","Lord","Star","Gustoj Tuman","Krasavchik","Pollmix 2"}.All(v=>catalog.IsMalePollinator("Sea buckthorn",v)) &&
                        catalog.IsMalePollinator("Sea buckthorn","Pollmix II") &&
                        catalog.IsMalePollinator("Sea buckthorn","Alej") &&
                        !catalog.IsMalePollinator("Sea buckthorn","Leikora") &&
                        !catalog.IsMalePollinator("Goji","Ningqi 5"),
                        "Sea buckthorn documented male clones are pollinators; male-sterile fruiting goji is not");
                    Check(catalog.Describe("Boysenberry","Boysenberry").SequenceEqual(catalog.Describe("Boysenberry","Boysen")) &&
                        catalog.Describe("Cranberry","GH-1").SequenceEqual(catalog.Describe("Cranberry","Grygleski 1")) &&
                        catalog.Describe("Goji","Ningqi-5").SequenceEqual(catalog.Describe("Goji","Ningqi 5")) &&
                        catalog.Search("Bilberry","V","").Count==0,
                        "Berry cultivar aliases resolve and wild bilberry has no unverified cultivars");
                    Check(catalog.Search("European crabapple","V","").Count==0,"European crabapple has no unverified named cultivars");
                    Check(catalog.Search("Rowan","V","Edulis").Single().Name=="Moravica" &&
                        catalog.Search("Loquat","V","Golden Nugget").Single().Name=="Gold Nugget" &&
                        catalog.Search("Service tree","V","MU-04").Single().Name=="Speierling aus Murten (MU-04)",
                        "Pome fruit aliases resolve uniquely");
                    foreach(string name in new[]{"Burka","Likernaja","Granatnaja","Rubinovaja","Alaja Krupnaja"}) {
                        var note=catalog.Describe("Rowan",name).Single();
                        Check(note.Summary.StartsWith("Interspecific hybrid:") && note.Summary.Contains("Sorbus aucuparia") &&
                            note.Summary.Contains("×") && !catalog.IsMalePollinator("Rowan",name),
                            "Rowan hybrid parentage documented and fruit-bearing: "+name);
                    }
                    Check(catalog.Search("Cherry plum","V","Kuban Comet").Single().Name=="Kubanskaya Kometa" &&
                        catalog.Search("Nanking cherry","V","Wostocznaja").Single().Name=="Vostochnaya",
                        "Stone fruit cultivar transliteration aliases resolve uniquely");
                    Check(catalog.Describe("Cherry plum","Pionerka").Single().Summary!=catalog.Describe("Nanking cherry","Pionerka").Single().Summary,
                        "Pionerka homonyms stay species-specific");
                    Check(catalog.Describe("Cherry plum","Kubanskaya Kometa").Single().Summary.StartsWith("Interspecific hybrid:") &&
                        catalog.Describe("Nanking cherry","Leto").Single().Summary.Contains("P. pumila") &&
                        catalog.Describe("Sloe","Wienerwald").Single().Summary.Contains("not confirmed") &&
                        !catalog.IsMalePollinator("Cherry plum","Globus"),
                        "Stone fruit hybrid ancestry and uncertainty are explicit; Globus remains fruit-bearing");
                    var summaries=File.ReadAllLines(@"..\Catalog\descriptions.tsv").Skip(1).Select(x=>x.Split('\t')).ToList();
                    var missing=summaries.Where(r=>!catalog.Describe(r[0],r[1]).Any(n=>n.Summary==r[6] && n.Edition.ToString()==r[2])).ToList();
                    Check(missing.Count==0,"all summaries linked to existing varieties "+String.Join(", ",missing.Select(r=>r[1])));
                    Check(catalog.Describe("Apple","Beličnik").Count()==7 &&
                        catalog.Describe("Apple","Petrovača").SequenceEqual(catalog.Describe("Apple","Beličnik")),"Beličnik and Petrovača");
                    Check(catalog.Describe("Apple","Jonathan").Any(n=>n.Edition==1928 && n.Citation.Contains("Jonathan")) &&
                        catalog.Describe("Apple","Jonathan").SequenceEqual(catalog.Describe("Apple","Jonatan")),"verified 1928 synonym Jonathan");
                    Check(!catalog.Describe("Pear","Beličnik").Any() && !catalog.Describe("Apple","Belič").Any() &&
                        catalog.Describe("Persimmon","Fuji").First().Summary!=catalog.Describe("Apple","Fuji").First().Summary,"no partial or cross-species description");
                    ui.Edit(ui.current);
                    ui.Input("NotesInput").Text="Personal notes";
                    ui.Input("SpeciesInput").Text="Apple";
                    ui.Input("VarietyInput").Text="Beličnik";
                    var section=ui.UI<StackPanel>("DraftVariety");
                    Check(CatalogProse(section).Any(x=>x.Text.Contains("July")) &&
                        ui.UI<StackPanel>("DraftVarietySourcePanel").Children.OfType<DockPanel>().Any(x=>x.Children.OfType<Button>().Any(b=>b.ToolTip.ToString().Contains("2026 · p. 33"))),"form shows summary and local PDF link");
                    var earlierPanel=(StackPanel)section.Children.OfType<Expander>().Single(x=>Equals(x.Tag,"EarlierDescriptions")).Content;
                    Check(!earlierPanel.Children.OfType<DockPanel>().Any() &&
                        ui.UI<StackPanel>("DraftVarietySourcePanel").Children.OfType<DockPanel>().SelectMany(r=>r.Children.OfType<Button>()).Any(b=>b.ToolTip.ToString().Contains("2018") && b.ToolTip.ToString().Contains("p. 35")) &&
                        ui.UI<StackPanel>("DraftVarietySourcePanel").Children.OfType<DockPanel>().SelectMany(r=>r.Children.OfType<Button>()).Any(b=>b.ToolTip.ToString().Contains("2010") && b.ToolTip.ToString().Contains("p. 14")) &&
                        earlierPanel.Children.OfType<TextBlock>().Count(x=>x.Text.Contains("55 days before Zlati"))==1,"shared summary keeps both source links");
                    ui.Input("VarietyInput").Text="Jonathan";
                    Check(CatalogProse(section).Any(x=>x.Text.Contains("red flush")),"live synonym update");
                    ui.Input("SpeciesInput").Text="Nashi";
                    ui.Input("VarietyInput").Text="Kosui";
                    Check(catalog.ResearchFor("Nashi","Kosui")!=null && ui.Btn("DraftVarietySources").Visibility==Visibility.Visible, "Kosui NARO description and source button now available");
                    ui.Input("VarietyInput").Text="Pung";
                    Check(catalog.ResearchFor("Nashi","Pung")!=null &&
                        section.Children.OfType<Expander>().Any(e=>Equals(e.Tag,"ResearchSummaryDetails")) &&
                        ui.Btn("DraftVarietySources").Visibility==Visibility.Visible &&
                        ui.UI<StackPanel>("DraftVarietySourcePanel").Visibility==Visibility.Collapsed,
                        "Pung has imported description and a collapsed source panel");
                    ui.Input("VarietyInput").Text="Unlisted apple";
                    Check(section.Children.OfType<TextBlock>().Last().Text=="No description available in the references" &&
                        ui.Input("NotesInput").Text=="Personal notes","instant fallback and unchanged notes");
                    ui.Mode(false);
                    ui.Refresh(null,true);
                    Check(catalog.Search("Češnja","V","urlat").First().Name=="Burlat","partial Burlat");
                    Check(catalog.Search("Sweet cherry","R","Colt").Single().Name=="Colt","cherry Colt");
                    Check(new[]{"Kutina MA","Kutina BA","Kutina MC","Kutina BA 29","Kutina E (Elise)","Glog","Sejanec divje hruške","Lastne korenine"}.All(name=>catalog.Search("Nešplja","R",name).Count(x=>x.Name==name && x.Source.Length>0)==1) &&
                        catalog.Search("Medlar","R","BA29").Single().Name=="Kutina BA 29" && catalog.Search("Medlar","R","hawthorn").Select(x=>x.Name).SequenceEqual(new[]{"Glog","Beli glog"}) &&
                        catalog.Search("Medlar","R","Crataegus monogyna").Single().Name=="Beli glog","medlar rootstock names, sources and aliases");
                    var stockSpecies=File.ReadLines(@"..\Catalog\species.tsv").Skip(1).Select(line=>line.Split('\t'))
                        .Where(row=>row[6]=="true").Select(row=>row[0]).ToList();
                    var additions=File.ReadLines(@"..\Catalog\entries.tsv").Skip(1).Select(line=>line.Split('\t'))
                        .Where(row=>row[1]=="R" && row[4].StartsWith("R6")).ToList();
                    Check(additions.Select(row=>row[0]).Distinct().Count()==20 && additions.Count==165 &&
                        additions.All(row=>catalog.Search(row[0],"R",row[2]).Count(x=>x.Name==row[2] && x.Source.Length>0)==1),
                        "rootstock additions searchable by species with source");
                    int sourcedCount=stockSpecies.Sum(f=>catalog.Search(f,"R","").Count(x=>x.Name!="Unknown" && x.Source.Length>0));
                    Check(sourcedCount==384,"sourced rootstock totals "+sourcedCount);
                    Check(new[]{"Grapefruit","Kumquat","Mandarin","Lemon","Orange","Bergamot"}.All(f=>
                        catalog.Search(f,"R","sibirska limona").Any(o=>o.Name=="Trolistna divja pomaran\u010da") &&
                        catalog.Search(f,"R","Trilistni citronovec").Any(o=>o.Name=="Trolistna divja pomaran\u010da")),
                        "trifoliate orange rootstock aliases preserve stable stored value");
                    Check(catalog.Search("","S","Trilistni citronovec").Any(o=>o.Name=="Trifoliate orange") &&
                        catalog.Search("","S","sibirska limona").Any(o=>o.Name=="Trifoliate orange") &&
                        catalog.Icon("Trifoliate orange")=="trifoliate-orange" &&
                        catalog.Icon("Bitter orange")=="bitter-orange",
                        "trifoliate orange separate from bitter orange and searchable by Slovene synonyms");
                    Check(new[]{"Flying Dragon","Rubidoux","Pomeroy","Rich 16-6","English Dwarf","Benecke","Webber-Fawcett #22"}.All(v=>
                        catalog.Search("Trifoliate orange","V",v).Any(o=>o.Name==v && o.Source.Length>0)),
                        "seven independently sourced trifoliate orange cultivars");
                    Check(catalog.Search("","S","\u010Crna malina").Any(o=>o.Name=="Black raspberry") &&
                        catalog.Search("","S","Rubus occidentalis").Any(o=>o.Name=="Black raspberry") &&
                        catalog.Icon("Black raspberry")=="black-raspberry" && !catalog.ShowsRootstock("Black raspberry"),
                        "Black raspberry is a separate searchable species with its own icon and no rootstock");
                    Check(new[]{"Cumberland","Jewel","Purple Royalty"}.All(v=>
                        catalog.Search("Black raspberry","V",v).Any(o=>o.Name==v && o.Source.Contains("Pomology.eu"))) &&
                        catalog.Search("Raspberry","V","Malling Jewel").Any(o=>o.Name=="Malling Jewel") &&
                        catalog.Search("Cranberry","V","Cumberland").Any(o=>o.Name=="Cumberland"),
                        "Three independently attributed black raspberry varieties, distinct from red raspberry and cranberry");
                    Check(catalog.Search("","S","Psidium cattleyanum").Any(o=>o.Name=="Strawberry guava") &&
                        catalog.Search("","S","Kostari\u0161ka guava").Any(o=>o.Name=="Cas guava") &&
                        catalog.Icon("Strawberry guava")=="strawberry-guava" && catalog.Icon("Cas guava")=="cas-guava" &&
                        catalog.Icon("Guava")=="guava","Guavas are separate species with dedicated icons");
                    Check(catalog.Search("Strawberry guava","V","").Count==2 &&
                        catalog.Search("Strawberry guava","V","rumena jagodna guava").Any(o=>o.Name=="Lemon Guava") &&
                        catalog.Search("Strawberry guava","V","Cattley Guava (Red)").Any(o=>o.Name=="Cattley Guava (Red)") &&
                        catalog.Search("Cas guava","V","").Count==0,
                        "Two strawberry guava forms; Cas species profile is not a fabricated cultivar");

                    foreach(var lang in new[]{"en","sl","de"}) {
                        Lang.Code=lang;
                        Lang.Apply(ui.win);
                        Check(new[]{"Daylight Blaze","Mossy Midnight","Charcoal Grove"}.All(p=>
                            (string)ui.UI<RadioButton>(p.Replace(" ","")).Content==p),"English palette names "+lang);
                        string label=lang=="sl"?"Lastne korenine (necepljena)":lang=="de"?"Wurzelecht (unveredelt)":"Own roots (ungrafted)";
                        Check(stockSpecies.All(f=>{
                            var options=catalog.Search(f,"R","");
                            var own=options.First();
                            return own.ChoiceTitle+" "+own.Subtitle==label && own.Subtitle.StartsWith("(") &&
                                own.DisplayName==label && options.Count(x=>x.Name==Lang.OwnRoots)==1 &&
                                catalog.Search(f,"R",label).Single().Name==Lang.OwnRoots;
                        }) && catalog.Search("Medlar","R","").First().Source.Length>0 &&
                            !catalog.Search("Black currant","R","").Any(x=>x.IsOwnRoots),
                            "one localized own-roots choice per visible rootstock picker "+lang);
                        Check(stockSpecies.All(f=>{
                            var options=catalog.Search(f,"R","");
                            return options.Select(x=>x.DisplayName).Distinct().Count()==options.Count &&
                                options.All(x=>!String.IsNullOrWhiteSpace(x.DisplayName) &&
                                    catalog.RootstockLabel(f,x.Name)==x.DisplayName &&
                                    catalog.StoredRootstock(f,x.DisplayName)==x.Name &&
                                    catalog.Search(f,"R",x.DisplayName).Contains(x));
                        }),"localized rootstock labels, unique choices and storage "+lang);
                        Check(catalog.RootstockLabel("Apple","M9")=="M9" &&
                            catalog.RootstockLabel("Pear","Sejanec hruške")==(lang=="sl"?"Sejanec hruške":lang=="de"?"Birnensämling":"Pear seedling") &&
                            catalog.RootstockLabel("Apple","Sejanec hruške")=="Sejanec hruške" &&
                            new[]{"birnensamling","pear seedling","sejanec hruske"}.All(q=>
                                catalog.Search("Pear","R",q).Any(x=>x.Name=="Sejanec hruške") &&
                                catalog.Matches(new Tree{Species="Pear",Rootstock="Sejanec hruške"},q)),
                            "rootstock translations and multilingual search "+lang);
                    }
                    Lang.Code="en";
                    Lang.Apply(ui.win);
                    Check(stockSpecies.All(f=>catalog.ShowsRootstock(f) &&
                        catalog.Search(f,"R","").Any(x=>x.Name!="Unknown" && x.Source.Length>0)),
                        "all rootstock pickers have sourced catalog options");
                    Check(catalog.Search("Pistachio","R","UCB1").Single().Name=="UCB-1" &&
                        catalog.Search("Kiwi","R","Bounty71").Single().Name=="Bounty" &&
                        catalog.Search("Kiwiberry","R","Bounty71").Count==0 &&
                        catalog.Search("Saskatoon","R","Weissdorn").Single().Name=="Glog" &&
                        catalog.Search("Japonska kutina","R","Own roots").Single().Name=="Lastne korenine" &&
                        catalog.Search("Loquat","R","Quince").Single().Name=="Kutina",
                        "rootstock aliases, species isolation and own roots");
                    var pawpaws=catalog.Search("Asimina","V","");
                    Check(pawpaws.Count==31 && pawpaws.All(x=>!x.Selection && x.Source.Length>0 &&
                        catalog.Search("Pawpaw","V",x.Name).First().Name==x.Name),"31 distinct sourced pawpaw varieties offline");
                    Check(catalog.Search("Asimina triloba","V","1216").Single().Name=="Prima 1216" &&
                        catalog.Search("Asimina","V","NC1").First().Name=="NC-1" &&
                        catalog.Search("Pawpaw","V","Sunflower").Single().Source.Contains("Bilje") &&
                        !catalog.Search("Apple","V","Shenandoah").Any(x=>x.Name=="Shenandoah"),"pawpaw aliases, sources and species filter");
                    Check(catalog.Search("Apple","V","Gloster").First().Name=="Gloster","apple Gloster");
                    Check(catalog.Search("jablana","R","M 7").First().Name=="M7","apple M7");
                    Check(catalog.Search("Apple","V","cigancica").Single().Name=="Rdeči jesenski kalvil","unaccented synonym");
                    Check(catalog.Search("apple","V","Rdeči jesenski kalvil").First().Aliases.Contains("Cigančica"),"reverse synonym");
                    Check(catalog.Search("Apple","R","Colt").Count==0 && catalog.Search("Cherry","R","M7").Count==0,"no species leakage");
                    Check(catalog.Search("Cherry","V","Burlat").Count(x=>x.Name=="Burlat")==1,"one result for multiple sources");
                    Check(catalog.Search("Apple","V","Burlat").All(x=>x.Name!="Burlat"),"cherry variety not offered for apple");
                    Check(catalog.Search("Custom","R","").Any(x=>x.Name=="Unknown"),"Unknown with unlisted species");
                    Check(catalog.Search("Cesnja","V","marysa").Any(x=>x.Name=="Marysa" && x.Source.Contains("SI 2026") && !x.Source.Contains("SI 2022")),"2026-only selection");
                    Check(catalog.Search("marelica","R","torinel").Single().Source=="SI 2022","2022-only rootstock");
                    Check(catalog.Search("Namizno grozdje","V","matilda").Single().Source.Contains("SI 2022"),"table-only name");
                    Check(catalog.Search("Jablana","V","galA").First().Source.Contains("SI 2026") && catalog.Search("Apple","V","Gala").First().Source.Contains("SI 2022"),"both edition references");
                    Check(catalog.Search("Pear","V","Bartlett").Any(x=>x.Name=="Viljamovka"),"pear synonyms");
                    var boskop=catalog.Search("Apple","V","Boskopski kosmač").Single();
                    const string oldBoskop="Boskoopski kosmač";
                    Check(boskop.Name=="Boskopski kosmač" && catalog.Search("Jablana","V","boskoopski kosmac").Single()==boskop &&
                        new[]{"SI 1928","SI 2010","SI 2014","SI 2018","SI 2022","SI 2026","Historical reference"}.All(boskop.Source.Contains),
                        "one Boskop suggestion with historical and modern citations");
                    var legacyBoskop=new Tree{Species="Apple",Variety=oldBoskop};
                    Check(catalog.PhotoFor(legacyBoskop)[2]=="boskoop.jpg" && catalog.Matches(legacyBoskop,boskop.Name) &&
                        catalog.Describe("Apple",oldBoskop).Any() &&
                        catalog.Describe("Apple",oldBoskop).SequenceEqual(catalog.Describe("Apple",boskop.Name)) &&
                        legacyBoskop.Variety==oldBoskop,"legacy Boskop tree resolves photo, descriptions and search without rewriting");
                    var history=File.ReadAllLines(@"..\Catalog\Humek1923.tsv").Skip(1).Select(s=>s.Split('\t')).ToList();
                    Check(history.Count>0 && history.All(r=>catalog.Search(r[0],"V",r[1]).Any(x=>
                        (String.Equals(x.Name,r[1],StringComparison.OrdinalIgnoreCase) || x.Aliases.Contains(r[1])) && x.Source.Contains("Historical reference") &&
                        x.Detail.Contains(r[7]+" · printed p. "+r[3]+" · PDF p. "+r[4]+" · "+r[5]))),"all historical citations searchable by species with print and scan pages");
                    Check(catalog.Search("jablana","V","dunajka").Any(x=>x.Name=="štajerski mašancgar" && x.HistoricalPage=="22"),"historical synonym dunajka");
                    Check(catalog.Search("Apple","V","zmika").Any(x=>x.Name=="Dolenjska trdika" && x.Detail.Contains("printed p. 39")) &&
                        !catalog.Search("Apple","V","zmika").Any(x=>x.Name=="štajerski mašancgar"),"distinct local apples");
                    Check(catalog.Search("Hruška","V","klerzo").Any(x=>x.Source=="Historical reference" && x.Detail.Contains("printed p. 46")) &&
                        !catalog.Search("Apple","V","klerzo").Any(x=>x.Source=="Historical reference"),"historical pear with unaccented alias");
                    Check(catalog.Search("Apple","V","cellini").Count(x=>x.Source=="Historical reference")==2,"distinct printed spellings after search folding");
                    Check(catalog.Matches(new Tree{Species="Apple",Variety="Dolenjska trdika"},"zmika"),"saved tree by historical synonym");
                    Check(catalog.Search("Kosmulja","V","Maurerjev").Any(x=>x.Name=="Maurerjev samosevec"),"scan-only table");
                    Check(ui.Btn("Open1923")!=null && OrchardUpdater.DistributionFiles().Count()==30 &&
                        !OrchardUpdater.Allowed("references/Trsni izbor 2022.pdf"),"portable file list stays compatible with the 0.9.5 updater");
                    var appendixImage=System.Threading.Tasks.Task.Run(async ()=>{
                        var doc=await LoadPdfDocument(null);
                        return await ReadPageImage(doc,3,320);
                    }).GetAwaiter().GetResult();
                    Check(appendixImage.PixelHeight>0 && SearchPage.Read(202202,null,4)[3].Key.Contains("vert"),
                        "packed grape appendix renders and searches without a loose reference PDF");
                    const int artworkPairCount=141;
                    var heavyNames=typeof(App).Assembly.GetManifestResourceNames();
#if LEGACY_ASSETS
                    Check(heavyNames.Contains("OrchardPanorama.png")&&heavyNames.Contains("places.tsv.gz")&&heavyNames.Any(n=>n.StartsWith("Variety.")),"legacy build still embeds all required assets");
#else
                    Check(!heavyNames.Any(n=>n.StartsWith("Variety.")||n.StartsWith("Species.")||n.StartsWith("Fruit.")||n.StartsWith("pdf-search-")||n=="places.tsv.gz"||n=="OrchardPanorama.png"),"large assets removed from executable");
                    string packPath=AssetResources.InstalledPackPath(AppDomain.CurrentDomain.BaseDirectory);
                    using(var packFile=File.OpenRead(packPath))using(var packZip=new ZipArchive(packFile,ZipArchiveMode.Read)){
                        var cropIds=File.ReadAllLines(@"..\Catalog\vegetable-artwork.tsv").Skip(1).Select(line=>line.Split('\t')[0]).ToArray();
                        Check(cropIds.All(id=>packZip.GetEntry("Vegetable.Photo."+id+".jpg")!=null &&
                            packZip.GetEntry("Vegetable.Icon."+id+".png")!=null),"pack contains each registered vegetable photo and icon");
                        Check(packZip.Entries.Count==2*(artworkPairCount+cropIds.Length)+File.ReadAllLines(@"..\Catalog\variety-photos.tsv").Skip(1).Select(line=>line.Split('\t')[2]).Distinct().Count()+8+3,"pack contains every species, cultivar, icon, panorama, appendix and search index");
                        Check(packZip.Entries.All(e=>e.Length>0)&&packZip.Entries.Select(e=>e.FullName).Distinct().Count()==packZip.Entries.Count,"pack has unique populated asset entries");
                    }
                    bool missingAssetPack=false;
                    try{AssetResources.OpenFromPack(Path.Combine(root,"missing-assets.zip"),"OrchardPanorama.png");}catch(FileNotFoundException e){missingAssetPack=e.Message==AssetResources.MissingPack;}
                    Check(missingAssetPack,"missing asset pack gives a direct recovery message");
                    string relocation=Path.Combine(root,"asset-relocation-"+Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(relocation);
                    string staged=Path.Combine(relocation,AssetResources.PackName);
                    File.WriteAllText(staged,"first fixture");
                    AssetResources.RelocatePack(relocation);
                    string located=AssetResources.InstalledPackPath(relocation);
                    Check(!File.Exists(staged)&&located==Path.Combine(relocation,"Data",AssetResources.PackName)&&File.ReadAllText(located)=="first fixture","move first assets into Data after startup");
                    File.WriteAllText(staged,"second fixture");
                    Check(AssetResources.InstalledPackPath(relocation)==staged&&File.ReadAllText(located)=="first fixture","staged update leaves previous pack available for rollback");
                    AssetResources.RelocatePack(relocation);
                    Check(!File.Exists(staged)&&File.ReadAllText(located)=="second fixture","successful update replaces Data asset pack");
                    using(var backupStore=new Store(Path.Combine(relocation,"Data"))){
                        string backup=Path.Combine(relocation,"test-backup.zip");backupStore.Export(backup);
                        using(var bf=File.OpenRead(backup))using(var bz=new ZipArchive(bf,ZipArchiveMode.Read))
                            Check(!bz.Entries.Any(e=>e.FullName.Contains(AssetResources.PackName)),"bundled assets excluded from journal backups");
                    }
#endif
                    var earlier=File.ReadAllLines(@"..\Catalog\selection.tsv").Skip(1).Select(s=>s.Split('\t')).ToList();
                    foreach(var r in earlier) {
                        if(!r[9].StartsWith("https://") || !catalog.Search(r[0],r[1],r[2]).Any(x=>
                            (String.Equals(x.Name,r[2],StringComparison.OrdinalIgnoreCase) || x.Aliases.Contains(r[2])) && x.Source.Contains("SI "+r[5]) && x.Detail.Contains("printed p. "+r[6]+" · PDF p. "+r[7]+" · "+r[8])))
                            throw new Exception("Missing citation "+String.Join(" ",r));
                    }
                    Console.WriteLine("PASS  "+earlier.Count+" earlier edition names and page citations");
                    Check(catalog.Search("Apple","V","gala").Count(x=>x.Name=="Gala")==1 && catalog.Search("Apple","V","gala").First().Source.Contains("SI 2010"),"existing Gala has an added citation");
                    Check(catalog.Search("Pear","V","trevuška").Any(x=>x.Source.Contains("SI 2010") && !x.Source.Contains("SI 2026")),"earlier fruit selection kept separate");
                    Check(catalog.Search("Apple","V","Gloster").First().Name=="Gloster" && catalog.Search("Apple","V","Cigančica").First().Name=="Rdeči jesenski kalvil","exact name and synonym before partial");
                    var abc=StringComparer.Create(Lang.Culture,true);
                    foreach(var q in new[]{"","a","re","gold"}) {
                        var options=catalog.Search("Apple","V",q);
                        Check(options.SequenceEqual(options.OrderBy(x=>q==""?0:Catalog.Fold(x.DisplayName)==q?0:x.Rank(q)<=1?1:Catalog.Fold(x.DisplayName).StartsWith(q,StringComparison.Ordinal)?2:Catalog.Fold(x.DisplayName).Contains(q)?3:x.Rank(q)<=3?4:5).ThenBy(x=>x.DisplayName,abc)),"localized alphabetical order: "+q);
                    }
                    string previousSearchLanguage=Lang.Code;
                    try {
                        Lang.Code="sl";
                        var pears=catalog.Search("Hruška","V","vilj",new List<UserOption>()).Select(x=>x.DisplayName).ToArray();
                        Check(pears.Length>=3 && pears[0]=="Viljamovka" &&
                            Array.IndexOf(pears,"Rdeča viljamovka")<Array.IndexOf(pears,"Pakhamova"),
                            "visible prefix before visible substring before alias match for vilj");
                        Check(catalog.Search("Hruška","V","viljamovka",new List<UserOption>()).First().DisplayName=="Viljamovka",
                            "exact visible cultivar name first");
                        Lang.Code="en";
                        Check(catalog.Search("Pear","V","Bartlett",new List<UserOption>()).First().Name=="Viljamovka",
                            "exact English name still first");
                        Lang.Code="de";
                        Check(catalog.Search("Pear","V","Williams Christbirne",new List<UserOption>()).First().Name=="Viljamovka",
                            "exact German name still first");
                    } finally { Lang.Code=previousSearchLanguage; }
                    CheckDescription(root,args[0]=="create");
                    if(args[0]=="create") CheckResearchDescriptions(root);
                    CheckRootstock(ui,root);
                    CheckUserOptions(root);
                    CheckRemovedOptions(root);
                    CheckChanceSeedling(root,args[0]=="create");
                    CheckPlantingDates(root,args[0]=="create");
                    CheckArchive(root,args[0]=="create");
                    if(args[0]=="create") { CheckPlannedBands(root); CheckMalePollinators(root); CheckPeachMigration(root); CheckKiwiMigration(root); }
                    CheckHarvest(root,args[0]=="create");
                    CheckRipeningPicker(root,args[0]=="create");
                    Check(VarietyNote.DocumentPage(1923,"11")==19 && VarietyNote.DocumentPage(1928,"8–9")==12 &&
                        VarietyNote.DocumentPage(2010,"14")==8 && VarietyNote.DocumentPage(2010,"15")==8 &&
                        VarietyNote.DocumentPage(2014,"21")==22 && VarietyNote.DocumentPage(2018,"35")==36 &&
                        VarietyNote.DocumentPage(2022,"33")==33 && VarietyNote.DocumentPage(2026,"33")==35,
                        "citation pages in seven local PDF editions");
                    CheckMapNavigation(root,args[0]=="create");
                    if(args[0]=="create") { CheckUpdater(root); CheckPhotoRecovery(root); CheckJournalBoundaries(root); }
                    CheckHarvestFilter(root,args[0]=="create");
                    CheckHarvestView(root,args[0]=="create");
                    CheckSettings(root,args[0]=="create");
                    if(args[0]=="create") CheckSelectionGlides(root);
                    CheckLanguage(root,args[0]=="create");
                    CheckGerman(root,args[0]=="create");
                    CheckPhotoUndo(root,args[0]=="create");
                    CheckPlantSort(root);
                    CheckCultivarCapitalization(root);
                    var types=catalog.Search("","S","");
                    string pickerLanguage=Lang.Code;
                    foreach(string locale in new[]{"en","sl","de"}) {
                        Lang.Code=locale;
                        string expected=locale=="en"?"White Transparent":locale=="sl"?"Beličnik":"Klarapfel";
                        var savedOptions=new System.Collections.Generic.List<UserOption>();
                        var tree=new Tree{Species="Apple",Variety="Beličnik",Ripening=RipeningPeriod.Week(7,12)};
                        var originalPhoto=catalog.PhotoFor(tree);
                        var timeline=new HarvestGroup(catalog,"Apple",new[]{tree});
                        Check(catalog.PlantRow(tree).VarietyLabel==expected && timeline.Hint(tree.Ripening.Value.Start).Contains(expected),
                            "localized list and harvest "+locale);
                        foreach(var line in File.ReadLines(@"CultivarNames.tsv").Skip(1)) {
                            var r=line.Split('\t');
                            var label=r[locale=="sl"?3:locale=="de"?4:2];
                            if(label=="")label=Lang.InitialCapital(r[1]);
                            var rawNames=catalog.Search(r[0],"V","").Where(o=>o.Name==r[1]).ToList();
                            var original=rawNames.FirstOrDefault(o=>o.SameCultivar==null)??rawNames.First();
                            var primary=original.SameCultivar??original;
                            if(original!=primary || (r[locale=="sl"?3:locale=="de"?4:2]=="" && primary.RelatedNames.Count>0))label=primary.DisplayName;
                            Check(catalog.VarietyLabel(r[0],r[1])==label && r.Skip(2).Take(3).Where(x=>x!="").All(x=>
                                catalog.Search(r[0],"V",Catalog.Fold(x),savedOptions).Any(o=>o.Name==primary.Name && o.DisplayName==label)),
                                "translated and searchable "+locale+" "+r[0]+" "+r[1]);
                        }
                        var clarita=catalog.Search("Raspberry","V",Catalog.Fold("Clarita"),savedOptions).Single();
                        var rastwo=catalog.Search("Raspberry","V",Catalog.Fold("BT RASTWO"),savedOptions).Single();
                        Check(clarita.Name==rastwo.Name && catalog.Matches(new Tree{Species="Raspberry",Variety="Clarita"},Catalog.Fold("BT RASTWO")) &&
                            catalog.Matches(new Tree{Species="Raspberry",Variety="BT RASTWO"},Catalog.Fold("Clarita")),
                            "Clarita and BT RASTWO match a single raspberry and both saved labels "+locale);
                        foreach(var line in File.ReadLines("CultivarAliases.tsv").Skip(1)) {
                            var r=line.Split('	');
                            if(r[2]!=locale)continue;
                            var rawOptions=catalog.Search(r[0],"V","").Where(o=>o.Name==r[1]).ToList();
                            var rawOption=rawOptions.FirstOrDefault(o=>o.SameCultivar==null)??rawOptions.First();
                            var option=rawOption.SameCultivar??rawOption;
                            Check(r[3].Split('|').All(a=>Catalog.Fold(a)==Catalog.Fold(option.DisplayName) ||
                                option.DisplayAliases.Split(new[]{" · "},StringSplitOptions.RemoveEmptyEntries).Any(b=>Catalog.Fold(a)==Catalog.Fold(b))) &&
                                r[3].Split('|').All(a=>catalog.Search(r[0],"V",Catalog.Fold(a),savedOptions).Contains(option) &&
                                    catalog.Matches(new Tree{Species=r[0],Variety=r[1]},Catalog.Fold(a))),
                                "local aliases and plant search "+locale+" "+r[0]+" "+r[1]);
                        }
                        foreach(var parent in types) {
                            var list=catalog.Search(parent.Name,"V","",savedOptions);
                            Check(list.All(x=>{
                                var plant=new Tree{Species=parent.Name,Variety=x.Name};
                                return x.Aliases.All(a=>catalog.Matches(plant,a) && catalog.Matches(plant,Catalog.Fold(a)));
                            }),"plant filter includes every cultivar synonym "+locale+" "+parent.Name);
                            Check(list.All(x=>x.VarietyBotanical==parent.ScientificName) &&
                                list.SequenceEqual(list.OrderBy(x=>x.DisplayName,StringComparer.Create(Lang.Culture,true))) &&
                                catalog.Search(parent.Name,"V",parent.ScientificName,savedOptions).Count==list.Count,
                                "variety taxon and order "+locale+" "+parent.Name);
                        }
                        Check(catalog.Search("Apple","V","Malus domestica "+expected,savedOptions).First().Name=="Beličnik" &&
                            catalog.Search("Apple","V","Gala",savedOptions).First().Name=="Gala" &&
                            !catalog.Search("Apple","V","Klarapfel",savedOptions).First().DisplayAliases.Contains("White Transparent"),
                            "exact and combined cultivar lookup "+locale);
                        var catillac=new Tree{Species="Pear",Variety="Catillac",Ripening=RipeningPeriod.Week(7,12)};
                        var catillacLabel=locale=="de"?"Großer Katzenkopf":"Catillac";
                        var catillacHits=catalog.Search("Pear","V","grosser katzenkopf",savedOptions);
                        Check(catillacHits.Count(x=>x.Name=="Catillac")==1 &&
                            catillacHits.Single(x=>x.Name=="Catillac").DisplayName==catillacLabel &&
                            catalog.PlantRow(catillac).VarietyLabel==catillacLabel &&
                            catalog.StoredVariety("Pear","Großer Katzenkopf")=="Catillac" &&
                            catalog.Matches(catillac,"grosser katzenkopf") &&
                            catillac.Variety=="Catillac",
                            "reviewed pear alias and stable record "+locale);
                        var gage=new Tree{Species="Plum",Variety="Denniston's Superb"};
                        Check(catalog.StoredVariety("Plum","Imperial Gage")==gage.Variety &&
                            catalog.VarietyLabel("Plum",gage.Variety)==(locale=="en"?"Imperial Gage":gage.Variety) &&
                            catalog.Matches(gage,"imperial gage") &&
                            catalog.HarvestVarietyKey(gage)==catalog.HarvestVarietyKey(new Tree{Species="Plum",Variety="Imperial Gage"}),
                            "reviewed plum alias and stable harvest identity "+locale);
                        var fig=new Tree{Species="Fig",Variety="Dottato"};
                        Check(catalog.StoredVariety("Fig","Kadota")==fig.Variety &&
                            catalog.VarietyLabel("Fig",fig.Variety)==(locale=="en"?"Kadota":fig.Variety) &&
                            catalog.Matches(fig,"kadota"),"reviewed fig alias and original identity "+locale);
                        var grape=new Tree{Species="Table grape",Variety="Reine des Vignes"};
                        Check(catalog.StoredVariety("Table grape","Queen of the Vineyards")==grape.Variety &&
                            catalog.VarietyLabel("Table grape",grape.Variety)==(locale=="en"?"Queen of the Vineyards":locale=="de"?"Königin der Weingärten":grape.Variety),
                            "reviewed grape names preserve canonical record "+locale);
                        Check(catalog.StoredVariety("Apple","Roter Bellefleur")!="Siebenschläfer",
                            "do not collapse historical homonymous apples "+locale);
                        foreach(var query in new[]{"belicnik","White Transparent","Klarapfel","Petrovaca"}) {
                            var hit=catalog.Search("Apple","V",query,savedOptions).Single(o=>o.Name=="Beličnik");
                            Check(hit.DisplayName==expected && hit.Subtitle==(locale=="sl"?"Petrovača · Žitnica":locale=="de"?"Weisser Klarapfel":"Yellow Transparent") &&
                                catalog.Matches(tree,query) && catalog.StoredVariety("Apple",expected)=="Beličnik" &&
                                catalog.Describe("Apple",expected).SequenceEqual(catalog.Describe("Apple","Beličnik")) &&
                                catalog.PhotoFor(new Tree{Species="Apple",Variety=expected})[2]==originalPhoto[2],"localized apple "+locale+" "+query);
                        }
                        Check(catalog.PhotoFor(new Tree{Species="Apple",Variety="Golden Delicious"})[2]==catalog.PhotoFor(new Tree{Species="Apple",Variety="Zlati delišes"})[2] &&
                            catalog.HarvestVarietyKey(new Tree{Species="Apple",Variety="Zlati delišes"})==catalog.HarvestVarietyKey(new Tree{Species="Apple",Variety="Golden Delicious"}),
                            "paired names share photo and harvest identity "+locale);
                        var all=catalog.Search("Apple","V","",savedOptions);
                        Check(all.SequenceEqual(all.OrderBy(x=>x.DisplayName,StringComparer.Create(Lang.Culture,true))) &&
                            catalog.Search("Apple","V","Golden Delicious",savedOptions).Count(x=>x.Name=="Zlati delišes" || x.Name=="Golden Delicious")==1 &&
                            catalog.VarietyLabel("Pear","Beličnik")=="Beličnik" && tree.Variety=="Beličnik","localized order and identity "+locale);
                    }
                    Lang.Code=pickerLanguage;
                    foreach(string locale in new[]{"en","sl","de"}) {
                        Lang.Code=locale;
                        var categories=catalog.Search("","S","").GroupBy(o=>o.DisplayCategory).ToList();
                        var localApple=types.Single(o=>o.Name=="Apple");
                        Check(localApple.DisplayAliases==(locale=="en"?"Apple tree":locale=="sl"?"Jabolko · Jablane":"") &&
                            new[]{"Apple","Jabolko","Apfel","Malus domestica"}.All(q=>catalog.Search("","S",q).First()==localApple),
                            "localized apple aliases and cross-language exact priority "+locale);
                        foreach(var item in types) {
                            var visible=item.DisplayAliases.Split(new[]{" · "},StringSplitOptions.RemoveEmptyEntries);
                            var unique=new System.Collections.Generic.HashSet<string>{Catalog.Fold(item.DisplayPicker),Catalog.Fold(item.ScientificName)};
                            Check(visible.All(x=>unique.Add(Catalog.Fold(x))) &&
                                catalog.Search("","S",item.DisplayPicker).First()==item &&
                                catalog.Search("","S",item.ScientificName.Split('·')[0]).Contains(item) &&
                                item.Aliases.Concat(new[]{Lang.SlovenianFruit(item.Name),Lang.GermanFruit(item.Name)})
                                    .All(alias=>item.Rank(Catalog.Fold(alias))<=1),
                                "species display and folded search "+locale+" "+item.Name);
                        }
                        foreach(var line in File.ReadLines("SpeciesAliases.tsv").Skip(1)) {
                            var fields=line.Split('\t');
                            if(fields[1]==locale)Check(types.Single(x=>x.Name==fields[0]).DisplayAliases==fields[2].Replace("|"," · "),
                                "reviewed common names "+locale+" "+fields[0]);
                        }
                        Check(new[]{"Kousa dogwood","Japonski dren","Japanischer Blumenhartriegel","Cornus kousa"}.All(q=>
                            catalog.Search("","S",q).First().Name=="Kousa dogwood") &&
                            catalog.Search("Kousa dogwood","V","").Count==155 &&
                            catalog.Search("Kousa dogwood","V","Mandarin Jewel").Single().Name=="Madi-II",
                            "Kousa dogwood localized search, count and trade name "+locale);
                        Check(new[]{"Arctic kiwi","Sibirski kivi","Buntblattriger Strahlengriffel","Actinidia kolomikta"}.All(q=>
                            catalog.Search("","S",q).First().Name=="Arctic kiwi") &&
                            catalog.Search("Arctic kiwi","V","").Count==43 &&
                            catalog.Search("Arctic kiwi","V","Paukstes Sakarva").Single().Name=="Paukštės Šakarva" &&
                            catalog.SexFor("Arctic kiwi","Vitakola")=="F" &&
                            new[]{"Adam","Komandir","Teterev"}.All(n=>catalog.IsMalePollinator("Arctic kiwi",n)),
                            "Arctic kiwi localized search, unique choices and pollinizers "+locale);
                        Check(categories.Select(g=>g.Count()).SequenceEqual(new[]{11,11,27,6,7,12,9,3,7,14}) &&
                            categories.All(g=>locale=="en" || g.Key!=g.First().Category),"ten localized species groups "+locale);
                        Check(categories.All(g=>g.SequenceEqual(g.OrderBy(o=>o.DisplayPicker,StringComparer.Create(Lang.Culture,true)))),
                            "alphabetical species labels "+locale);
                        Check(catalog.Search("","S","sisandra").Any(o=>o.Name=="Schisandra" && o.Category=="Fruit vines") &&
                            catalog.Search("","S","apple").Select(o=>o.Category).Distinct().Count()>=2,"search across species groups "+locale);
                    }
                    Lang.Code=pickerLanguage;
                    Check(catalog.PlantRow(new Tree{Species="Saskatoon"}).ScientificSuffix.Trim()=="Amelanchier spp." &&
                        catalog.PlantRow(new Tree{Species="Šmarna hrušica"}).ScientificSuffix.Trim()=="Amelanchier spp." &&
                        catalog.PlantRow(new Tree{Species="Apple"}).ScientificSuffix.Trim()=="Malus domestica",
                        "compact botanical names in Plants only");
                    Check(types.Single(x=>x.Name=="Saskatoon").ScientificName=="Amelanchier alnifolia · Amelanchier × lamarckii (hybrid) · Amelanchier laevis" &&
                        catalog.Search("","S","Amelanchier laevis").Single().Name=="Saskatoon",
                        "three botanical names visible in the single Saskatoon choice");
                    Check(types.All(x=>!String.IsNullOrWhiteSpace(x.ScientificName)) &&
                        types.Select(x=>x.PickerName).Distinct().Count()==107,"one labeled picker row per catalog species");
                    Check(types.Single(x=>x.Name=="Japanese rose hip").ScientificName=="Rosa rugosa" && catalog.Search("","S","Rosa rugosa").Single().Name=="Japanese rose hip" && !catalog.ShowsRootstock("Japanese rose hip") && catalog.Known("Rose hip"),"separate Japanese rose hip species and botanical alias");
                    Check(catalog.Search("","S","passiflora").Any(o=>o.Name=="Passionfruit") &&
                        catalog.Search("","S","Passiflora edulis").Any(o=>o.Name=="Passionfruit"),
                        "Passionfruit searchable by Latin genus and binomial in Add plant");
                    var searchPicker=ui.boxes[1];
                    string previousSpeciesInput=ui.Input("SpeciesInput").Text;
                    ui.Input("SpeciesInput").Text="passiflora";
                    searchPicker.Close();
                    searchPicker.ToggleBrowse();
                    Check(searchPicker.ActiveQuery=="passiflora" && searchPicker.VisibleResultCount==1 &&
                        searchPicker.Suggestions(searchPicker.ActiveQuery).Single().Name=="Passionfruit",
                        "Opening the species dropdown preserves the typed Latin query");
                    ui.UpdateGrapeUseFilter();
                    Check(searchPicker.Visible && searchPicker.ActiveQuery=="passiflora" &&
                        searchPicker.VisibleResultCount==1,"Grape filter refresh does not close an active species search");
                    searchPicker.ToggleBrowse();
                    searchPicker.ToggleBrowse();
                    Check(searchPicker.ActiveQuery=="passiflora" && searchPicker.VisibleResultCount==1,
                        "Reopening the dropdown does not reset a partial search to all species");
                    searchPicker.Close();
                    ui.Input("SpeciesInput").Clear();
                    searchPicker.Close();
                    searchPicker.ToggleBrowse();
                    Check(searchPicker.ActiveQuery=="" && searchPicker.VisibleResultCount==types.Count,
                        "Empty input still browses the entire species catalogue");
                    searchPicker.Close();
                    searchPicker.Accept(searchPicker.Suggestions("Apple").Single(o=>o.Name=="Apple"));
                    searchPicker.ToggleBrowse();
                    Check(searchPicker.ActiveQuery==ui.Input("SpeciesInput").Text &&
                        searchPicker.VisibleResultCount==searchPicker.Suggestions(searchPicker.ActiveQuery).Count &&
                        searchPicker.VisibleResultCount<types.Count,
                        "An accepted species keeps filtering the dropdown until cleared");
                    searchPicker.Close();
                    ui.Input("SpeciesInput").Text=previousSpeciesInput;
                    searchPicker.Close();
                    var appleChoice=types.Single(x=>x.Name=="Apple");
                    Check(appleChoice.ScientificName=="Malus domestica" && appleChoice.OtherNames=="Jablana · Jabolko · Jablane · Apple tree" &&
                        catalog.Search("","S","Malus x domestica").Contains(appleChoice),"scientific variants stay searchable without repeating in other names");
                    var pawpawChoice=types.Single(x=>x.Name=="Pawpaw (Asimina triloba)");
                    Check(pawpawChoice.PickerName=="Pawpaw" && pawpawChoice.ScientificName=="Asimina triloba" &&
                        pawpawChoice.OtherNames=="Asimina","pawpaw picker separates scientific name from saved name");
                    Check(types.Single(x=>x.Name=="Guava").OtherNames=="" &&
                        catalog.Search("","S","Psidium guajava").First().Name=="Guava","botanical search without redundant display aliases");
                    var images=Directory.GetFiles(@"..\references\fruit-icons","*.png");
                    var artSamples=artworkRows.GroupBy(r=>r[2]).ToDictionary(g=>g.Key,g=>g.First()[1]);
                    artSamples.Add("kiwi-male","Tomuri");
                    artSamples.Add("kiwiberry-male","Weiki M");
                    artSamples.Add("arctic-kiwi-male","Adam");
                    Check(types.Count==107 && types.Select(x=>x.Category).Distinct().Count()==10 && images.Length==artworkPairCount &&
                        images.All(path=>types.Select(x=>catalog.Icon(x.Name)).Concat(new[]{catalog.Icon("Peach","Saturn")}).Concat(artSamples.Keys)
                            .Count(id=>id==Path.GetFileNameWithoutExtension(path))==1 &&
                        Art.Fruit(Path.GetFileNameWithoutExtension(path)) is BitmapImage &&
                        SameFile(path,"Fruit."+Path.GetFileName(path))),"all embedded PNGs match the supplied set, 107 choices in ten groups");
                    Check(catalog.Icon("Japanese rose hip")=="japanese-rosehip" && catalog.Icon("Rose hip")=="rosehip" && !Object.ReferenceEquals(Art.Fruit("japanese-rosehip"),Art.Fruit("rosehip")),"distinct Japanese and ordinary rose hip icons");
                    Check(catalog.Icon("asimina")=="pawpaw" && catalog.Icon("josta")=="jostaberry" &&
                        catalog.Icon("lesnika")=="crabapple" && catalog.Icon("leska")=="hazelnut" &&
                        catalog.Icon("japonska nešplja")=="loquat" && catalog.Icon("japonska kutina")=="japanese-quince" &&
                        catalog.Icon("kobulasta oljčica")=="autumn-olive" && catalog.Icon("mirabolana")=="cherry-plum" &&
                        catalog.Icon("papaya")=="papaya" && catalog.Icon("My apple hybrid")=="-","species identity, no guessed thumbnails");
                    Check(new[]{"korejska cesnja","mongolska češnja","Prunus tomentosa"}.All(q=>
                        catalog.Search("","S",q).Single().Name=="Nanking cherry" && catalog.Filter("Nanking cherry",q)) &&
                        !catalog.Known("mongolska češnja") && catalog.Search("","S","Prunus fruticosa").Count==0,"Nanking cherry, search-only ambiguous term");
                    Check(new[]{"ameriška borovnica","gozdna borovnica","sibirska borovnica","aronija","brusnica","ameriška brusnica"}.Select(x=>catalog.Icon(x)).Distinct().Count()==6,"six distinct berries");
                    Check(catalog.Matches(new Tree{Species="Apple",Variety="Rdeči jesenski kalvil"},"jablana cigancica"),"search saved tree by synonym and translated species");
                    var selection=File.ReadAllLines(@"..\Catalog\entries.tsv").Skip(1).Select(s=>s.Split('\t')).Where(r=>r[4]=="SI22" || r[4]=="SI26").ToList();
                    Check(selection.Select(r=>r[0]).Distinct().Count()==27 && selection.All(r=>catalog.Search(r[0],r[1],r[2]).Any(x=>x.Name==r[2] && x.Source.Contains(r[4]=="SI22"?"SI 2022":"SI 2026"))),"all Slovenian selection entries searchable by species and edition");
                    if(args[0]=="create") {
                        Check(data.Trees.Count==0,"empty orchard");
                        ui.Btn("Archived").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.Text("Greeting").Text=="No archived plants." && ui.Btn("Start").Visibility==Visibility.Collapsed,
                            "new orchard shows empty archive instead of welcome");
                        var sourcePhoto=(System.Windows.Media.Imaging.BitmapSource)ui.scene.ImageSource;
                        Check(sourcePhoto.PixelWidth==2172 && sourcePhoto.PixelHeight==724 && ui.orchardHeader==sourcePhoto &&
                            ui.scene.Stretch==Stretch.UniformToFill,"full-resolution orchard panorama shared with fallback header");
                        foreach(ColorPalette palette in Enum.GetValues(typeof(ColorPalette))) {
                            ui.UI<RadioButton>(palette.ToString()).IsChecked=true;
                            foreach(string status in new[]{"All","Planned","Archived","Planted"}) {
                                ui.Btn(status).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                                Check(ui.UI<Border>("Banner").Background==ui.scene,"orchard panorama "+status+" "+palette);
                            }
                        }
                        ui.UI<RadioButton>("DaylightBlaze").IsChecked=true;
                        ui.Btn("Planned").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.Text("Greeting").Text=="No planned plants.","planned empty state in a new orchard");
                        ui.Btn("Start").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.editing && ui.Draft().Status=="Planned" && ui.MayDiscard(),"quick add starts planned without unsaved changes");
                        ui.Cancel();
                        ui.Refresh(null,true);
                        var picker=ui.boxes[0];
                        Func<string[]> orchardOptions=()=>picker.Suggestions("").Select(x=>x.Name).ToArray();
                        Check(orchardOptions().SequenceEqual(new[]{"All fruit species"}),"only All in empty orchard");
                        var onlyPlanned=new Tree{Species="Apple",Variety="Fixture",Status="Planned"};
                        data.Trees.Add(onlyPlanned);
                        ui.Btn("Planted").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        ui.Input("Search").Text="zzz-filter";
                        foreach(var language in new[]{"sl|Ni posajenih rastlin.","de|Keine gepflanzten Pflanzen.","en|No planted plants."}) {
                            var parts=language.Split('|');
                            ui.ChangeLanguage(parts[0]);
                            Check(ui.list.Items.Count==0 && ui.Text("Greeting").Text==parts[1] && ui.Text("ListEmpty").Text==parts[1] &&
                                ui.Text("Prompt").Text==Lang.T("Add plants to your garden.") && (string)ui.Btn("Start").Content=="+   "+Lang.T("Add plants"),
                                "empty planted status shows localized message "+parts[0]);
                        }
                        ui.Btn("Start").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.editing && ui.Draft().Status=="Planted" && ui.MayDiscard(),"quick add starts planted");
                        ui.Cancel();
                        onlyPlanned.Archived=true;
                        ui.Btn("All").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        foreach(var language in new[]{"sl|Ni aktivnih rastlin.","de|Keine aktiven Pflanzen.","en|No active plants."}) {
                            var parts=language.Split('|');
                            ui.ChangeLanguage(parts[0]);
                            Check(ui.list.Items.Count==0 && ui.Text("Greeting").Text==parts[1] && ui.Text("ListEmpty").Text==parts[1],
                                "archive-only orchard shows localized active-empty message "+parts[0]);
                        }
                        data.Trees.Remove(onlyPlanned);
                        ui.Refresh(null,true);
                        data.Trees.Add(new Tree{Species="Apple",Variety="Gala"});
                        ui.Btn("Planned").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.NoPlannedPlants && ui.Btn("Start").Content.ToString().Contains("Add plants"),"quick add when only planted records exist");
                        foreach(var language in new[]{"sl|Ni načrtovanih rastlin.","de|Keine geplanten Pflanzen.","en|No planned plants."}) {
                            var parts=language.Split('|');
                            ui.ChangeLanguage(parts[0]);
                            Check(ui.list.Items.Count==0 && ui.Text("Greeting").Text==parts[1] && ui.Text("ListEmpty").Text==parts[1],
                                "empty planned status shows localized message "+parts[0]);
                        }
                        data.Trees.Add(new Tree{Species="Jablana",Variety="Jazz",Status="Planned"});
                        ui.Input("Search").Text="zzz-no-such-variety";
                        Check(!ui.NoPlannedPlants && (string)ui.Btn("Start").Content=="Clear filters","planned search mismatch offers clear filters");
                        ui.Refresh(null,true);
                        ui.Refresh(null);
                        Check(orchardOptions().SequenceEqual(new[]{"All fruit species","Apple"}) &&
                            ui.boxes[1].Suggestions("").Any(x=>x.Name=="Aronia"),"two apple aliases, no Aronia, full editor catalog");
                        var berry=new Tree{Species="Aronia",Status="Planned"};
                        data.Trees.Add(berry);
                        ui.Refresh(null);
                        ui.filter="Planted";
                        ui.Input("Search").Text="Gala";
                        picker.Accept(picker.Suggestions("Jablana").Single());
                        Check(ui.list.Items.Count==1 && orchardOptions().Length==3 && orchardOptions().Contains("Aronia"),
                            "first planned Aronia remains available under search, status and species filters");
                        picker.Accept(picker.Suggestions("Aronia").Single());
                        data.Trees.Remove(berry);
                        ui.Refresh(null);
                        Check(ui.Input("SpeciesFilter").Text=="" && ui.Input("Search").Text=="Gala" && ui.filter=="Planted" &&
                            ui.list.Items.Count==1 && !orchardOptions().Contains("Aronia"),"last Aronia deleted, only species filter clears");
                        picker.Accept(picker.Suggestions("Apple").Single());
                        ui.Input("Search").Clear();
                        ui.filter="All";
                        data.Trees[1].Species="Pear";
                        ui.Refresh(null,saved:data.Trees[1]);
                        Check(orchardOptions().Contains("Pear") && ui.Input("SpeciesFilter").Text=="Apple" &&
                            ui.list.Items.Count==1,"edited species appears, remaining apple stays selected");
                        picker.Accept(picker.Suggestions("Apple").Single());
                        data.Trees[0].Species="Pear";
                        ui.Refresh(null,saved:data.Trees[0]);
                        Check(ui.Input("SpeciesFilter").Text=="" && orchardOptions().SequenceEqual(new[]{"All fruit species","Pear"}),"last apple edited");
                        picker.Accept(picker.Suggestions("Pear").Single());
                        picker.Accept(picker.Suggestions("")[0]);
                        Check(ui.Input("SpeciesFilter").Text=="" && ui.list.Items.Count==2,"All fruit species clears selection");
                        data.Trees.Clear(); ui.Refresh(null,true);
                        foreach(string name in new[]{"Nanking cherry","Apple","Pawpaw (Asimina triloba)","Cherry","Pear","Plum","Jostaberry","My own fruit"})
                            data.Trees.Add(new Tree{Species=name});
                        ui.filter="Planted"; ui.Refresh(null);
                        Check(ui.list.Items.Count==8 && ui.list.Items.Cast<Row>().All(x=>((ImageBrush)x.Preview).ImageSource==Art.Fruit(catalog.Icon(x.Data.Species))),"previews in planted list");
                        ui.Input("SpeciesFilter").Text="asimina";
                        Check(ui.list.Items.Count==1 && ui.current.Species.StartsWith("Pawpaw"),"filter planted trees by Slovenian name");
                        Check(ui.Text("Title").Text==ui.current.Species && ui.Text("Kind").Visibility==Visibility.Collapsed,"species-only detail header");
                        ui.current.Variety="Test variety"; ui.Display();
                        Check(ui.Text("Kind").Visibility==Visibility.Visible && ui.Text("Kind").Text=="Test variety","variety line returns when supplied");
                        ui.Input("SpeciesFilter").Text="mongolska češnja";
                        Check(ui.list.Items.Count==1 && ui.current.Species=="Nanking cherry" && catalog.Search("","S","My own fruit").Count==1,"search-only filter and user choice");
                        if(Directory.Exists(@"..\tmp")) PreviewSheet(types,catalog);
                        data.Trees.Clear(); ui.Refresh(null,true);
                        int checkedPhotos=0;
                        var primary=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        var saskatoonNames=new[]{"Beaverlodge","Bluff","Buffalo","Elizabeth","Forestburg","Gypsy","Idaho Giant","JB30","Killarney","Lee #3","Moonlake","Nelson","Pearson II","Sturgeon","Thiessen RS","Timm","Altaglow","Honeywood","Pembina","Thiessen","Martin","Smoky","Northline","Greatberry Aroma","Obelisk","Lee #8","Amela","Sleyt","Krasnojarskaja","Saskablue","Saskalate","Rubescens","Ballerina","Carleton","Cumulus","Flambeau","Majestic","Prince Charles","R.J. Hilton","Rogers","JFS-Arb","Snowflakes","Grandette","Slastena","Zvezdnaya Noch","Mandam"};
                        foreach(var savedPlant in new Tree[]{null,new Tree{Species="Saskatoon",Variety="Old local selection"}}) {
                            ui.Edit(savedPlant);
                            var chooser=ui.boxes[2];
                            Check(ui.boxes[1].Suggestions("").Count==types.Count() && orchardOptions().Length==1,
                                "full catalog independent of empty orchard in "+ui.Text("EditTitle").Text);
                            if(savedPlant==null) ui.Input("SpeciesInput").Text="Saskatoon";
                            else Check(ui.Input("VarietyInput").Text=="Old local selection","custom Saskatoon retained");
                            var choices=chooser.Suggestions("").Where(v=>v.Name!="Chance seedling").ToList();
                            Check(choices.Count==saskatoonNames.Length && saskatoonNames.All(n=>choices.Count(v=>v.Name==n)==1),
                                "all unique Saskatoon cultivars in "+ui.Text("EditTitle").Text);
                            foreach(var n in saskatoonNames) {
                                chooser.Accept(chooser.Suggestions(n).Single(v=>v.Name==n));
                                if(ui.Input("VarietyInput").Text!=n) throw new Exception(n);
                                var detail=ui.catalog.Describe("Saskatoon",n).Single();
                                if(!CatalogProse(ui.UI<StackPanel>("DraftVariety")).Any(label=>label.Text==detail.Summary) ||
                                   String.IsNullOrEmpty(detail.SourceUrl)) throw new Exception("Missing description: "+n);
                            }
                            Check(chooser.Suggestions("Lustre").Single().Name=="Rogers" &&
                                chooser.Suggestions("Spring Flurry").Single().Name=="JFS-Arb" &&
                                chooser.Suggestions("Snowcloud").Single().Name=="Majestic" &&
                                ui.catalog.Describe("Saskatoon","Lustre").Single()==ui.catalog.Describe("Saskatoon","Rogers").Single(),"Saskatoon trade names and descriptions");
                            Check(chooser.Suggestions("Quaker").Single().Name=="JB30" &&
                                chooser.Suggestions("Pasture").Single().Name=="Elizabeth" &&
                                chooser.Suggestions("Standing Ovation").Single().Name=="Obelisk" &&
                                chooser.Suggestions("Greatberry Fruity").Single().Name=="Martin","Saskatoon aliases");
                            ui.Mode(false);
                        }
                        Check(SameFile(@"..\Catalog\variety-photos\red-delicious.png","Variety."+catalog.PhotoFor(new Tree{Species="Apple",Variety="Rdeči delišes"})[2]),"Red Delicious photo");
                        foreach(var line in File.ReadLines(@"..\Catalog\variety-photos.tsv").Skip(1)) {
                            var fields=line.Split('\t');
                            var entry=catalog.PhotoFor(new Tree{Species=fields[0],Variety=fields[1]});
                            if(entry==null || (primary.Add(fields[0]+"/"+fields[1]) && !entry.SequenceEqual(fields)) || fields.Any(String.IsNullOrWhiteSpace))
                                throw new Exception("Invalid photo link: "+fields[0]+" "+fields[1]);
                            using(var stream=AssetResources.Open("Variety."+fields[2])) {
                                var bitmap=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                                if(bitmap.PixelWidth<1 || bitmap.PixelHeight<1) throw new Exception(entry[2]);
                            }
                            checkedPhotos++;
                        }
                        Check(checkedPhotos>2,"all "+checkedPhotos+" photos linked and decoded offline");
                        Check(catalog.PhotoFor(new Tree{Species="Pear",Variety="Conference"})[1]=="Konferans",
                            "confirmed synonym selects Konferans photo");
                        Check(catalog.PhotoFor(new Tree{Species="Apple",Variety="Cigančica"})[1]=="Rdeči jesenski kalvil",
                            "Cigančica uses Roter Herbstkalvill photo");
                        var sample=new Tree{Species="Apple",Variety="Beličnik"};
                        data.Trees.Add(sample);
                        ui.Refresh(sample.Id);
                        var appleHeader=ui.headerImage;
                        var cultivarImage=ui.UI<Image>("CultivarImage");
                        var white=cultivarImage.Source;
                        Check(white is BitmapFrame && SameFile(@"..\Catalog\variety-photos\belicnik.jpg","Variety.belicnik.jpg"),"Beličnik photo");
                        sample.Variety="Boskopski kosmač";
                        ui.Display();
                        Check(ui.headerImage!=appleHeader && ui.headerImage is BitmapFrame &&
                            catalog.Icon(sample.Species,sample.Variety)=="apple-bicolor" && cultivarImage.Source is BitmapFrame && cultivarImage.Source!=white &&
                            SameFile(@"..\Catalog\variety-photos\boskoop.jpg","Variety.boskoop.jpg"),"changed variety updates Boskoop photo");
                        var photoIds=File.ReadLines(@"..\Catalog\species.tsv").Skip(1).Select(l=>l.Split('\t')).ToDictionary(r=>r[0],r=>r[5]);
                        photoIds.Add("Flat peach","flat-peach"); // illustration variant, no separate picker row
                        var seenImages=new System.Collections.Generic.HashSet<string>();
                        foreach(var line in File.ReadLines(@"..\Catalog\species-photos.tsv").Skip(1)) {
                            var fields=line.Split('\t');
                            sample.Species=fields[0];
                            bool variant=artSamples.ContainsKey(fields[3]);
                            sample.Variety=variant?artSamples[fields[3]]:"";
                            ui.Display();
                            var speciesImage=ui.headerImage;
                            var row=catalog.SpeciesPhotoFor(sample.Species,sample.Variety);
                            var bitmap=speciesImage as BitmapFrame;
                            if(fields[3]=="kousa-dogwood" || fields[3]=="arctic-kiwi") {
                                var crop=BackdropSample(fields[3]);
                                var pixels=new CroppedBitmap(bitmap,new Int32Rect((int)(crop.X*bitmap.PixelWidth),
                                    (int)(crop.Y*bitmap.PixelHeight),(int)(crop.Width*bitmap.PixelWidth),(int)(crop.Height*bitmap.PixelHeight)));
                                var gray=new FormatConvertedBitmap(pixels,PixelFormats.Gray8,null,0);
                                var levels=new byte[gray.PixelWidth*gray.PixelHeight];
                                gray.CopyPixels(levels,gray.PixelWidth,0);
                                Check(levels.Max()-levels.Min()<45,"soft header background without sharp leaf edges "+fields[0]);
                            }
                            int expectedWidth=fields[3]=="kousa-dogwood"?1680:fields[3]=="arctic-kiwi"?1210:1536;
                            int expectedHeight=fields[3]=="kousa-dogwood"?724:fields[3]=="arctic-kiwi"?493:1024;
                            Check(bitmap!=null && bitmap.PixelWidth==expectedWidth && bitmap.PixelHeight==expectedHeight &&
                                row.SequenceEqual(fields) && (variant?row[3].StartsWith(photoIds[fields[0]]+"-"):row[3]==photoIds[fields[0]]) && row[2]==row[3]+".jpg" &&
                                row[4]=="AI-generated illustration (ChatGPT)" && row[5]=="2026-12" &&
                                seenImages.Add(row[3]) && SameFile(@"..\Catalog\species-photos\"+row[2],"Species."+row[2]) &&
                                ui.UI<Border>("Banner").ToolTip.ToString().Contains("ChatGPT") &&
                                (cultivarImage.Source!=null)==(catalog.PhotoFor(sample)!=null) &&
                                (ui.UI<StackPanel>("CultivarPanel").Visibility==Visibility.Visible)==(catalog.PhotoFor(sample)!=null),
                                "species ID, JPEG and AI source for "+fields[0]);
                            var banner=ui.UI<Border>("Banner");
                            banner.Height=205;
                            banner.Measure(new Size(810,205));
                            banner.Arrange(new Rect(0,0,810,205));
                            ui.PaintHeader();
                            var drawing=(DrawingGroup)((DrawingBrush)banner.Background).Drawing;
                            var layer=drawing.Children.OfType<DrawingGroup>().Single();
                            var rect=layer.Children.OfType<ImageDrawing>().Single().Rect;
                            double expectedRatio=(double)expectedWidth/expectedHeight;
                            Check(Math.Abs(rect.Width/rect.Height-expectedRatio)<0.00001 && layer.OpacityMask!=null &&
                                Math.Abs(rect.Width-Math.Max(banner.ActualWidth*.405,banner.ActualHeight*expectedRatio))<.001 && rect.Top<=.001 &&
                                Math.Abs(rect.Right-banner.ActualWidth)<0.001 && rect.Bottom>=banner.ActualHeight-.001,
                                "aspect-preserving blended species header "+fields[0]);
                            if(fields[3]=="japanese-rosehip") {
                                banner.Height=296;
                                banner.Measure(new Size(1592,296));
                                banner.Arrange(new Rect(0,0,1592,296));
                                ui.PaintHeader();
                                var wide=(DrawingGroup)((DrawingBrush)banner.Background).Drawing;
                                var wideLayer=wide.Children.OfType<DrawingGroup>().Single();
                                var wideRect=wideLayer.Children.OfType<ImageDrawing>().Single().Rect;
                                Check(Math.Abs(wideRect.Top)<.001 && Math.Abs(wideRect.Width-296*1.8)<.001 &&
                                    296/wideRect.Height>=.83 && wideLayer.OpacityMask!=null,
                                    "rugosa panoramic plant card retains flower, bud and fruit");
                                banner.Height=205;
                            }
                            sample.Variety="Unlisted test cultivar 917";
                            ui.Display();
                            Check(ui.headerSpeciesId==photoIds[fields[0]] && (ui.headerImage!=speciesImage)==variant && catalog.PhotoFor(sample)==null,
                                "unmatched cultivar keeps species photo for "+fields[0]);
                        }
                        Check(seenImages.Count==artworkPairCount && seenImages.Count==photoIds.Count+artSamples.Count,"all species illustrations linked");
                        sample.Species="Persimmon"; sample.Variety="Hachiya";
                        ui.Display();
                        Check(catalog.PhotoFor(sample)[1]=="Hachiya" && ui.headerImage is BitmapFrame &&
                            ui.UI<Border>("Banner").ToolTip.ToString().Contains("ChatGPT") &&
                            cultivarImage.Source is BitmapFrame && cultivarImage.ToolTip.ToString().Contains("Hachiya") &&
                            ui.UI<StackPanel>("CultivarPanel").Visibility==Visibility.Visible &&
                            cultivarImage.Stretch==Stretch.Uniform,"Hachiya cultivar photograph separate from species");
                        Check(catalog.SpeciesPhotoFor("Japonska nešplja")[2]=="loquat.jpg" &&
                            catalog.SpeciesPhotoFor("Nešplja")[2]=="medlar.jpg" &&
                            catalog.SpeciesPhotoFor("Ploščata breskev")[2]=="flat-peach.jpg" && catalog.Icon("Flat peach")=="flat-peach" && catalog.Icon("Peach")=="peach",
                            "unambiguous species aliases, including distinct flat peach and ordinary peach icons");
                        sample.Species="Unlisted test fruit";
                        ui.Display();
                        Check(ui.headerImage==ui.orchardHeader && ui.UI<Border>("Banner").ToolTip==null && cultivarImage.Source==null && cultivarImage.ToolTip==null,
                            "unlisted species clears previous header and credit");
                        sample.Species="Pear"; sample.Variety="Boskopski kosmač";
                        ui.Display();
                        Check(catalog.PhotoFor(sample)==null && ui.UI<Border>("Banner").ToolTip.ToString().Contains("Pyrus communis"),
                            "wrong cultivar uses the correct species");
                        sample.Species="Apple";
                        foreach(string variety in new[]{"Petrovača","Boskop","Elstar","Unknown test cultivar 917"}) {
                            sample.Variety=variety;
                            ui.Display();
                            Check(ui.headerImage is BitmapFrame && ui.UI<Border>("Banner").ToolTip.ToString().Contains("ChatGPT") &&
                                (cultivarImage.Source==null)==(variety=="Unknown test cultivar 917"),"header and separate variety "+variety);
                            var host=ui.UI<Border>("Banner");
                            foreach(var size in new[]{new Size(500,180),new Size(715,218),new Size(1560,295),new Size(2400,295)}) {
                                host.Height=size.Height;
                                host.Measure(size);
                                host.Arrange(new Rect(size));
                                ui.PaintHeader();
                                var group=(DrawingGroup)((DrawingBrush)host.Background).Drawing;
                                var image=group.Children.OfType<DrawingGroup>().Single().Children.OfType<ImageDrawing>().Single();
                                var fade=(GeometryDrawing)group.Children.Last();
                                double start=fade.Bounds.Left;
                                Check(start>=Math.Min(600,host.ActualWidth*.595)-.01 &&
                                    (size.Width<1500 || (start<=host.ActualWidth*.41 && image.Rect.Width<=host.ActualHeight*2.15+.01)),
                                    "header protects text and limits crop "+size.Width);
                                var tile=(BitmapSource)((ImageBrush)fade.Brush).ImageSource;
                                var pixels=new byte[tile.PixelWidth*4*tile.PixelHeight];
                                tile.CopyPixels(pixels,tile.PixelWidth*4,0);
                                int stride=tile.PixelWidth*4;
                                Check(Enumerable.Range(0,tile.PixelHeight).All(y=>pixels[y*stride+3]==255 && pixels[(y+1)*stride-1]==0) &&
                                    Enumerable.Range(0,tile.PixelHeight).Select(y=>pixels[y*stride+tile.PixelWidth/2*4]).Distinct().Count()>1,
                                    "dithered header fades from opaque to transparent "+size.Width);
                                Check(Math.Abs(host.ActualWidth-size.Width)<1 && Math.Abs(image.Rect.Right-host.ActualWidth)<0.001 &&
                                    Math.Abs(image.Rect.Width/image.Rect.Height-ui.headerImage.Width/ui.headerImage.Height)<0.00001,
                                    "header aspect ratio and right edge "+size.Width);
                            }
                        }
                        data.Trees.Clear(); ui.Refresh(null,true);
                        ui.Edit(null);
                        ui.Input("SpeciesInput").Text="Apple";
                        ui.Input("VarietyInput").Text="Elstar";
                        var elstar=ui.Draft();
                        ui.Mode(false);
                        data.Trees.Add(elstar);
                        ui.Refresh(elstar.Id,true);
                        Check(ui.headerImage is BitmapFrame && cultivarImage.Source is BitmapFrame && catalog.PhotoFor(elstar)[3].Contains("Elstar"),"new Elstar tree uses catalog photo");
                        data.Trees.Clear(); ui.Refresh(null,true);
                        ui.SelectMap(true);
                        var found=Place.Find("ljubljana").GetAwaiter().GetResult();
                        Check(found.Length>0 && found[0].Name=="Ljubljana" && found[0].Subtitle.Contains("Slovenia"),"Ljubljana in local place index");
                        Check(Place.Find("skofja loka").GetAwaiter().GetResult().First().Name=="Škofja Loka","place search ignores accents");
                        Check(Place.Find("sydney, australia").GetAwaiter().GetResult().First().Geo.X>150,"country-qualified place lookup");
                        Check(Place.Find("zzzznonexistent").GetAwaiter().GetResult().Length==0,"missing place has no invented result");
                        ui.Input("GoLocation").Text="ljubljana";
                        ui.Btn("GoCenter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.automatic && ui.requests!=null && ui.Btn("MapLayers").Visibility==Visibility.Visible,
                              "search from a local map opens automatic imagery");
                        Check((ui.FromScreen(ui.Mid)-found[0].Geo).Length<1e-8 && ui.level==15 && ui.detail==Detail.Slovenia &&
                              !ui.clickedPoint.HasValue && !ui.Btn("AddHere").IsEnabled,"search zooms to Ljubljana without placing a tree");
                        foreach(string name in new[]{"100 Mile House","108 Mile Ranch"}) {
                            var match=Place.Find(name).GetAwaiter().GetResult().First();
                            ui.Input("GoLocation").Text=name;
                            ui.Btn("GoCenter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            Check((ui.FromScreen(ui.Mid)-match.Geo).Length<1e-8 && !ui.clickedPoint.HasValue,
                                "numeric place name reaches the correct town: "+name);
                        }
                        var alternate=Place.Find("springfield, massachusetts").GetAwaiter().GetResult().First();
                        ui.VisitPlace(alternate);
                        ui.Btn("GoCenter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check((ui.FromScreen(ui.Mid)-alternate.Geo).Length<1e-8,"repeat search preserves the chosen town");
                        ui.VisitPlace(found[0]);
                        ui.Input("GoLocation").Text="zzzznonexistent";
                        ui.Btn("GoCenter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check((ui.FromScreen(ui.Mid)-found[0].Geo).Length<1e-8 && ui.Text("Coordinates").Text.Contains("not found"),
                            "no match leaves the map in place");
                        ui.FitOnline();
                        Check(ui.detail==Detail.None && ui.visibleTiles.Keys.All(k=>k.StartsWith("EOX2016/")),"overview uses EOX only");
                        var lj=new Point(14.51,46.05);
                        ui.SetView(lj,19);
                        Check(ui.detail==Detail.Slovenia && ui.visibleTiles.Keys.Any(k=>k.StartsWith("DOF025/")) &&
                            !ui.visibleTiles.Keys.Any(k=>k.StartsWith("EOX2016/")),"Auto Ljubljana requests native GURS without a redundant world mosaic");
                        var centerGrid=MapProjection.Ground(lj);
                        int matrix=matrixAtLevel[12];
                        double step=256*metres[matrix];
                        double fx=(centerGrid.X-370000)/step,fy=(196500-centerGrid.Y)/step;
                        var sourceTile=ui.visibleTiles["DOF025/"+matrix+"/"+(int)fx+"/"+(int)fy+".png"];
                        Point where=sourceTile.RenderTransform.Transform(new Point(256*(fx-(int)fx),256*(fy-(int)fy)));
                        Check((where+new Vector(Canvas.GetLeft(sourceTile),Canvas.GetTop(sourceTile))-ui.Mid).Length<1.1,
                            "GURS native image projected within a screen pixel at orchard zoom");
                        ui.SetView(new Point(16.3738,48.2082),19);
                        Check(ui.detail==Detail.Austria && ui.visibleTiles.Keys.Any(k=>k.StartsWith("AT/")) &&
                            !ui.visibleTiles.Keys.Any(k=>k.StartsWith("DOF025/")),"Auto Vienna clears previous layer");
                        ui.SetView(new Point(7.4474,46.9480),19);
                        Check(ui.detail==Detail.Switzerland && ui.visibleTiles.Keys.Any(k=>k.StartsWith("CH/")),"Auto Bern");
                        Check(DetailAt(new Point(13.77,45.65),19)==Detail.OpenAerialMap &&
                              DetailAt(new Point(14.31,46.62),19)==Detail.Austria,"Trieste and Klagenfurt are outside Slovenia");
                        Check(MapTiles.DetailUrl("AT/19/286020/181985.jpeg").EndsWith("/19/181985/286020.jpeg") &&
                              MapTiles.DetailUrl("CH/19/272999/184400.jpeg").EndsWith("/19/272999/184400.jpeg"),"different WMTS axis orders");
                        var abroad=new Point(-116.5953,34.4272);
                        ui.SetView(abroad,19);
                        Check(ui.detail==Detail.OpenAerialMap && ui.visibleTiles.Keys.Any(k=>k.StartsWith("OAM/")) &&
                            !ui.visibleTiles.Keys.Any(k=>k.StartsWith("EOX2016/")),"Auto California tries OpenAerialMap before requesting EOX");
                        var blankPixels=new int[256*256];
                        var noData=BitmapFrame.Create(BitmapSource.Create(256,256,96,96,PixelFormats.Bgra32,null,blankPixels,1024));
                        Check(MapTiles.Coverage(noData)==MapTiles.Empty,"empty OpenAerialMap tile leaves base visible");
                        foreach(var item in ui.visibleTiles.Values) item.Source=Panel.GetZIndex(item)==0?noData:MapTiles.Empty;
                        ui.RequestTiles();
                        Check(ui.level==14 && !ui.HasDetail() && ui.visibleTiles.Keys.All(k=>k.StartsWith("EOX2016/")),
                            "no local coverage returns to readable satellite scale");
                        Check(ui.AutoStatus(false,false).Contains("No local detail"),"explain reduced zoom after empty OAM response");
                        ui.ZoomMap(ui.Mid,120);
                        Check(ui.level==15 && !ui.adjustOverview,"manual zoom retained after overview");
                        ui.SelectGround(MapLocation.FromGeo(new Point(-116.595,34.427)));
                        Check(ui.win.FindName("GoogleSatellite")==null && data.Trees.Count==0,"map selection stays local");
                        ui.ClearSelection();
                        ui.SwitchLayer(Layer.Satellite);
                        ui.Input("GoLocation").Text="-33.8688, 151.2093";
                        ui.Btn("GoCenter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        var sydney=new Point(151.2093,-33.8688);
                        Check(ui.satellite && ui.clickedPoint.Value.Geo==sydney && (ui.FromScreen(ui.Mid)-sydney).Length<1e-8,"exact coordinates in Sydney");
                        Check(ui.visibleTiles.Keys.All(k=>k.StartsWith("EOX2016/14/")) && ui.visibleTiles.Count>0 &&
                            MapTiles.SatelliteUrl("EOX2016/14/15073/9831.jpg").EndsWith("/g/14/9831/15073.jpg"),"world tiles use row then column");
                        ui.ReadCoordinates(ui.Mid);
                        Check(!ui.clickedPoint.Value.Grid.HasValue && (ui.clickedPoint.Value.Geo-sydney).Length<1e-8,"satellite click outside Slovenia");
                        ui.SwitchLayer(Layer.Streets);
                        Check((ui.FromScreen(ui.Mid)-sydney).Length<1e-8 && ui.clickedPoint.HasValue,"world layers preserve selection");
                        ui.SwitchLayer(Layer.Slovenia);
                        Check(ui.markers.Children.Count==0 && !ui.Btn("AddHere").IsEnabled,"GURS hides overseas selection");
                        ui.SwitchLayer(Layer.Satellite);
                        Check((ui.FromScreen(ui.Mid)-sydney).Length<1e-8,"return to overseas selection from GURS");
                        ui.Input("GoLocation").Text="90, 190";
                        ui.Btn("GoCenter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(!ui.clickedPoint.HasValue && !ui.Btn("AddHere").IsEnabled,"reject out-of-bounds point without stale selection");
                        ui.Input("GoLocation").Text="-33.8688, 151.2093";
                        ui.Btn("GoCenter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        ui.Btn("AddHere").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        ui.Input("SpeciesInput").Text="Apple";
                        var overseas=ui.Draft();
                        Check(overseas.Latitude==sydney.Y && overseas.Longitude==sydney.X && !overseas.E.HasValue && !overseas.N.HasValue,"foreign draft uses WGS84");
                        using(var world=new Store(Path.Combine(root,"world"))) {
                            world.Save(new System.Collections.Generic.List<Tree>{overseas,new Tree{Species="Pear",E=OrchardCenter.X,N=OrchardCenter.Y}});
                            world.Export(Path.Combine(root,"world.zip"));
                            bool invalid=false;
                            try { world.Save(new System.Collections.Generic.List<Tree>{new Tree{Species="Apple",Latitude=23,Longitude=-182}}); }
                            catch(InvalidDataException) { invalid=true; }
                            Check(invalid,"invalid longitude refused");
                        }
                        ui.Mode(false);
                        ui.SelectMap(true);
                        ui.SwitchLayer(Layer.Streets);
                        ui.SetView(reference,8);
                        ui.ReadCoordinates(ui.ToScreen(reference));
                        var oldCenter=ui.FromScreen(ui.Mid);
                        var oldLevel=ui.level;
                        ui.SwitchLayer(Layer.Slovenia);
                        Check(ui.aerial && (ui.FromScreen(ui.Mid)-oldCenter).Length<1e-8 && ui.level==oldLevel && ui.clickedPoint.HasValue,
                            "GURS switch keeps map center, zoom and Add plant here location");
                        ui.SetView(MapProjection.Geographic(new Point(462000,101000)),19);
                        Check(ui.visibleTiles.ContainsKey("DOF025/15/2566/2664.png") && ui.visibleTiles.Keys.All(k=>k.StartsWith("DOF025/")),
                            "GURS WMTS column and row at Ljubljana control point");
                        Check((ui.AerialGround(ui.Mid)-new Point(462000,101000)).Length<.001,"GURS D96 grid center");
                        var cursorPoint=ui.Mid+new Vector(42,-30);
                        Point groundUnderCursor=ui.AerialGround(cursorPoint);
                        ui.ZoomMap(cursorPoint,120);
                        Check((ui.AerialGround(cursorPoint)-groundUnderCursor).Length<.001,"GURS zoom around cursor");
                        ui.PanMap(new Vector(61,14));
                        Check((ui.AerialGround(cursorPoint+new Vector(61,14))-groundUnderCursor).Length<.001,"GURS drag keeps ground point");
                        ui.SetView(reference,19);
                        ui.ReadCoordinates(ui.Mid);
                        ui.Btn("ClearMapPoint").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(!ui.clickedPoint.HasValue && !ui.Btn("AddHere").IsEnabled && !ui.editing,"clear map point without adding a plant");
                        ui.ReadCoordinates(ui.Mid);
                        ui.Btn("AddHere").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.editing && ui.draftPoint.HasValue && (ui.draftPoint.Value.Grid.Value-MapProjection.Ground(reference)).Length<.01 && data.Trees.Count==0,"Add plant here opens unsaved geolocated form");
                        ui.Mode(false);
                        ui.SwitchLayer(Layer.Streets);
                        ui.ChooseMap(false);
                        ui.Edit(null);
                        ui.Input("SpeciesInput").Text="Apple";
                        ui.Input("VarietyInput").Text="Gala";
                        ui.SetDraftDate(new PlantingDate{Year="2027"});
                        ui.Input("RootInput").Text="M9";
                        ui.Input("PlaceInput").Text="Južni vrt";
                        ui.Input("NotesInput").Text="Test\nČebele";
                        ui.SetStatus("Planned");
                        File.WriteAllBytes(source,Art.Png(Art.Logo,128));
                        ui.paths.Add(source);
                        ui.Btn("PickLocation").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        ui.ReadCoordinates(new Point(400,250));
                        Check(ui.picking && ui.markers.Children.Count==1 && ui.Draft().E==null,"temporary pin in Add tree");
                        ui.Btn("CancelPick").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.editing && !ui.picking && ui.Draft().E==null && ui.paths.Single()==source &&
                              ui.Draft().Notes.Contains("Čebele") && ui.Draft().Location=="Južni vrt","cancel preserves Add tree form and photo");
                        ui.mapPath=Path.Combine(root,"missing.tif");
                        ui.Btn("PickLocation").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.picking && ui.requests!=null && ui.UI<DockPanel>("MapContent").Visibility==Visibility.Visible &&
                              ui.Btn("CancelPick").Visibility==Visibility.Visible,"picker opens online immediately");
                        ui.Input("GoLocation").Text="Ljubljana";
                        ui.Btn("GoCenter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.picking && !ui.candidate.HasValue && !ui.Btn("ConfirmPick").IsEnabled && ui.Draft().Notes.Contains("Čebele"),
                            "place search preserves tree draft without confirming a location");
                        ui.mapPath=TestMap(root);
                        ui.ChooseMap(true);
                        ui.SetView(reference,18);
                        var zoomAnchor=new Point(245,182);
                        Point beforeZoom=ui.FromScreen(zoomAnchor);
                        ui.ZoomMap(zoomAnchor,120);
                        Check((ui.FromScreen(zoomAnchor)-beforeZoom).Length<1e-8 && ui.level==19,"OSM cursor zoom");
                        ui.PanMap(new Vector(42,-50));
                        Check((ui.ToScreen(beforeZoom)-zoomAnchor-new Vector(42,-50)).Length<.001,"OSM drag");
                        ui.ReadCoordinates(ui.ToScreen(reference));
                        Check(ui.candidate.HasValue && !ui.Draft().E.HasValue && ui.Btn("ConfirmPick").IsEnabled,"OSM changes candidate only");
                        ui.ReadCoordinates(ui.ToScreen(new Point(18,46)));
                        Check(ui.candidate.HasValue && !ui.candidate.Value.Grid.HasValue && ui.Btn("ConfirmPick").IsEnabled,"OSM accepts foreign coordinates");
                        ui.ReadCoordinates(ui.ToScreen(reference));
                        ui.FinishPick(false);
                        Check(!ui.Draft().E.HasValue && ui.Draft().Notes.Contains("Čebele") && ui.paths.Single()==source,"cancel OSM pick preserves draft");
                        Check(ui.UI<FrameworkElement>("LocationPinHead").Visibility==Visibility.Collapsed,"location text and cancelled point leave pin unfilled");
                        ui.BeginPick();
                        ui.ReadCoordinates(ui.ToScreen(reference));
                        ui.SwitchLayer(Layer.Slovenia);
                        Check(ui.candidate.HasValue && ui.Btn("ConfirmPick").IsEnabled && ui.markers.Children.Count==1,"GURS keeps draft marker on layer switch");
                        ui.ReadCoordinates(ui.ToScreen(reference));
                        ui.FinishPick(true);
                        Check(ui.UI<FrameworkElement>("LocationPinHead").Visibility==Visibility.Visible,"confirmed location shows red pin head before save");
                        Check((TreePoint(ui.Draft()).Value.Grid.Value-MapProjection.Ground(reference)).Length<.001 && data.Trees.Count==0,"OSM confirm waits for save");
                        ui.BeginPick();
                        ui.ChooseMap(false);
                        ui.ReadCoordinates(new Point(400,250));
                        ui.Btn("ConfirmPick").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check((TreePoint(ui.Draft()).Value.Grid.Value-OrchardCenter).Length<.00001 && data.Trees.Count==0,"confirm changes only draft");
                        var draft=ui.Draft();
                        System.Threading.Tasks.Task.Run(()=>data.Upsert(draft,ui.paths)).GetAwaiter().GetResult();
                        File.Delete(source);
                        Check(File.Exists(data.Photo(data.Trees.Single().Photos.Single())),"saved managed copy without original");
                    } else {
                        using(var world=new Store(Path.Combine(root,"world"))) {
                            var overseas=world.Trees.First();
                            Check(overseas.Latitude==-33.8688 && overseas.Longitude==151.2093,"world coordinates survive restart");
                            world.Save(new System.Collections.Generic.List<Tree>());
                            world.Restore(Path.Combine(root,"world.zip"));
                            Check(world.Trees.First().Latitude==overseas.Latitude && world.Trees.First().Longitude==overseas.Longitude &&
                                TreePoint(world.Trees.Last()).Value.Grid==OrchardCenter,"mixed world and D96 backup");
                            data.Trees.Add(overseas);
                            ui.SelectMap(true);
                            ui.SwitchLayer(Layer.Satellite);
                            Check(ui.requests!=null,"online map opens directly after restart");
                            ui.FitOnline();
                            Check(ui.level<6 && ui.markers.Children.Count==2,"fit on multiple continents");
                            ui.SelectMap(false);
                            ui.Edit(overseas);
                            ui.BeginPick();
                            Check((ui.FromScreen(ui.Mid)-new Point(151.2093,-33.8688)).Length<1e-8,"edit opens on overseas tree");
                            ui.SetView(new Point(-122.4,37.7),15);
                            ui.ReadCoordinates(ui.Mid);
                            ui.FinishPick(true);
                            Check(Math.Abs(ui.Draft().Longitude.Value+122.4)<1e-8 && overseas.Longitude==151.2093,"relocation waits for save");
                            ui.Mode(false);
                            ui.ChooseMap(false);
                            data.Trees.Remove(overseas);
                        }
                        Tree t=data.Trees.Single();
                        Check(CatalogProse(ui.UI<StackPanel>("SavedVariety")).Any(x=>x.Text.Contains("crisp")) &&
                            ui.Text("Notes").Text.Contains("Čebele"),"saved variety details separate from notes");
                        Check((TreePoint(t).Value.Grid.Value-OrchardCenter).Length<.00001,"coordinates survive restart");
                        data.Trees.Add(new Tree{Species="Pear",E=OrchardCenter.X-52,N=OrchardCenter.Y-40});
                        ui.SelectMap(true);
                        ui.SwitchLayer(Layer.Streets);
                        ui.FitOnline();
                        Check(ui.markers.Children.Count==2 && ui.visibleTiles.Count>0,"OSM viewport with two markers");
                        ((Button)((Canvas)ui.markers.Children[1]).Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.current.Id==data.Trees[1].Id,"OSM marker opens correct tree");
                        ui.SelectMap(true);
                        ui.SwitchLayer(Layer.Slovenia);
                        ui.FitOnline();
                        Check(ui.markers.Children.Count==2 && ui.visibleTiles.Count>0,"GURS fit to saved markers after restart");
                        var savedPin=(Canvas)ui.markers.Children[0];
                        var tip=new Point(Canvas.GetLeft(savedPin)+17,Canvas.GetTop(savedPin)+41);
                        Check((ui.AerialGround(tip)-TreePoint(t).Value.Grid.Value).Length<.001,"GURS pin remains anchored to saved D96 location");
                        ((Button)savedPin.Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.current.Id==t.Id,"GURS marker opens correct tree");
                        ui.SelectMap(true);
                        ui.ChooseMap(false);
                        var pin=(Canvas)ui.markers.Children[0];
                        var fruit=(Button)pin.Children[1];
                        Check(ui.markers.Children.Count==2 && ((Image)fruit.Content).Source==Art.Fruit("apple-bicolor") &&
                              Math.Abs(Canvas.GetLeft(pin)+17-400)<.001 && Math.Abs(Canvas.GetTop(pin)+41-250)<.001,"saved fruit marker at same position");
                        ui.ZoomMap(new Point(400,250),120);
                        ui.PanMap(new Vector(16,25));
                        Check(Math.Abs(Canvas.GetLeft(pin)+17-416)<.001 && Math.Abs(Canvas.GetTop(pin)+41-275)<.001,"marker follows pan and zoom");
                        ui.Refresh(data.Trees[1].Id,true);
                        fruit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(ui.current.Id==t.Id,"marker opens correct tree");
                        data.Trees.RemoveAt(1);
                        ui.Edit(t);
                        ui.Input("PlaceInput").Text="Rob potoka";
                        ui.BeginPick();
                        Check(ui.markers.Children.Count==1 && ((Canvas)ui.markers.Children[0]).Tag.Equals(TreePoint(t).Value),"edit shows previous location");
                        ui.ReadCoordinates(new Point(425,260));
                        ui.FinishPick(false);
                        Check(Object.Equals(TreePoint(ui.Draft()),TreePoint(t)) && ui.Draft().Location=="Rob potoka","cancel preserves coordinates and edited text");
                        ui.BeginPick();
                        ui.ReadCoordinates(new Point(425,260));
                        ui.FinishPick(true);
                        Check(!Object.Equals(TreePoint(ui.Draft()),TreePoint(t)) && t.Location=="Južni vrt" && (TreePoint(t).Value.Grid.Value-OrchardCenter).Length<.00001,"edit stays pending until save");
                        ui.Mode(false);
                        ui.Refresh(t.Id,true);
                        Check(t.Species=="Apple" && t.Variety=="Gala" && t.Year=="2027" && t.Rootstock=="M9" && t.Location=="Južni vrt" && t.Notes.Contains("Čebele") && t.Status=="Planned","all fields persisted across processes");
                        Check(ui.current.Id==t.Id && ui.Text("Title").Text=="Apple" && ui.Text("Kind").Text=="Gala","restored card shows species above variety");
                        string photo=data.Photo(t.Photos.Single());
                        Check(Store.Picture(photo,300).PixelWidth==128,"saved image decodes");
                        Check(((ImageBrush)((Row)ui.list.Items[0]).Preview).ImageSource==Art.Fruit("apple-bicolor"),
                            "saved Gala with a personal photo keeps the apple species icon after restart");
                        ui.Input("Search").Text="GALA čeb";
                        Check(ui.list.Items.Count==1,"multi-field search");
                        ui.filter="Planted"; ui.Refresh(null);
                        Check(ui.list.Items.Count==0,"status filter");
                        ui.Refresh(t.Id,true);
                        data.Export(zip);
                        ui.Edit(t); ui.SetStatus("Planted");
                        ui.Input("VarietyInput").Text="Golden Delicious";
                        data.Upsert(ui.Draft(),new string[0]);
                        Check(data.Trees.Single().Status=="Planted" && !File.Exists(photo),"edit status and remove photo");
                        string backedUpVariety=data.Trees.Single().Variety;
                        Check(backedUpVariety=="Golden Delicious" || backedUpVariety=="Zlati delišes","edited Golden Delicious retains verified cultivar identity");
                        string previous=data.Restore(zip);
                        Check(data.Trees.Single().Variety=="Gala" && File.Exists(photo) && Object.Equals(TreePoint(data.Trees.Single()),TreePoint(t)),"restore full backup, coordinates and photo");
                        Check(File.Exists(previous),"automatic backup before restore");
                        string broken=Path.Combine(root,"broken.zip");
                        File.Copy(zip,broken);
                        using(var f=File.Open(broken,FileMode.Open,FileAccess.ReadWrite))
                        using(var z=new ZipArchive(f,ZipArchiveMode.Update)) {
                            z.GetEntry("Photos/"+t.Photos.Single()).Delete();
                        }
                        bool refused=false;
                        try { data.Restore(broken,()=>{throw new Exception("Invalid backup must never trigger recovery");}); } catch(InvalidDataException) { refused=true; }
                        Check(refused && File.Exists(photo) && data.Trees.Single().Id==t.Id,"missing photo rejected without replacing current orchard");
                        data.Restore(previous);
                        Check(data.Trees.Single().Variety==backedUpVariety,"automatic backup also restores exact saved cultivar identity");
                        Check(!Store.ValidYear("20a4") && Store.ValidYear("") && Store.ValidYear("2024"),"optional year validation");
                        ui.Edit(null);
                        ui.Input("SpeciesInput").Text="Cherry";
                        ui.Input("VarietyInput").Text="Moja češnja 739x";
                        ui.Input("RootInput").Text="Unknown";
                        data.Upsert(ui.Draft(),new string[0]);
                        foreach(int y in new[]{1923,1928,2010,2014,2018,202202,2022,2026}) {
                            string path=Library.Document(y,root);
                            var manifest=File.ReadAllLines(@"..\references\books.csv");
                            Check(Path.GetDirectoryName(path)==Path.Combine(root,"references") &&
                                manifest.Any(l=>l.Split(',')[0].Trim('"')==Path.GetFileName(path)) &&
                                ui.Btn("Open"+y)!=null && ui.UI<System.Windows.Controls.Image>("Cover"+y)!=null,"local PDF lookup "+y);
                            var book=Library.Document(y,Path.GetFullPath(".."));
                            if(File.Exists(book)) {
                                int[] years={1923,1928,2010,2014,2018,202202,2022,2026};
                                int i=Array.IndexOf(years,y);
                                int count=new[]{432,122,110,74,148,4,159,155}[i];
                                int page=new[]{19,12,8,22,36,4,33,35}[i];
                                var searchPage=SearchPage.Read(y,book,count)[page-1];
                                int pos=searchPage.Key.IndexOf(Catalog.Fold(y==202202?"vert":"BELIČNIK"),StringComparison.Ordinal);
                                Check(pos>=0 && searchPage.Box(pos,1000,1000).Width>0,
                                    "matching PDF index and search highlight "+y);
                            }
                        }
                    }
                    ui.Mode(false);
                    ui.win.Close();
                }
                if(args[0]=="verify") {
                    using(var saved=new Store(Path.Combine(root,"Data"))) {
                        Check(saved.Trees.Any(x=>x.Variety=="Moja češnja 739x" && x.Rootstock=="Unknown"),"custom variety and Unknown persist");
                    }
                    string folder=Path.Combine(root,"recovery");
                    Directory.CreateDirectory(folder);
                    File.WriteAllText(Path.Combine(folder,"orchard.json"),"{broken");
                    using(var damaged=new Store(folder)) {
                        Check(damaged.NeedsRecovery,"detect unreadable tree file");
                        string old=damaged.Restore(zip);
                        Check(File.ReadAllText(old)=="{broken" && damaged.Trees.Single().Variety=="Gala","restore backup and preserve damaged file");
                    }
                }
                app.Shutdown();
                return 0;
            } catch(Exception e) { Console.WriteLine(e); return 1; }
        }
    }
}
