using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Orchard
{
    internal sealed partial class GardenWorkspace
    {
        static IEnumerable<T> SeedChildren<T>(System.Windows.DependencyObject node) where T:class{
            if(node is T)yield return node as T;
            foreach(var child in System.Windows.LogicalTreeHelper.GetChildren(node).OfType<System.Windows.DependencyObject>())
                foreach(var result in SeedChildren<T>(child))yield return result;
        }
        internal void CheckSeedPanel(Action<bool,string> check,string root){
            var open=top.Children.OfType<System.Windows.Controls.Button>().First(b=>b.Content.ToString()==L("Seed inventory","Semena","Saatgut"));
            open.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            win.UpdateLayout();
            check(seedPanel.IsVisible&&!dock.IsVisible&&seedBoxes.Count==3,"Garden opens seed inventory");
            seedBoxes[0].ToggleBrowse();
            check(seedBoxes[0].VisibleResultCount>=52,"seed editor species dropdown");
            var vegetableChoice=seedBoxes[0].Suggestions("rhubarb").Single();
            check(vegetableChoice.VegetableIcon!=null,"vegetable art in crop picker");
            seedBoxes[0].Accept(vegetableChoice);win.UpdateLayout();
            check(SeedChildren<System.Windows.Controls.Border>(seedEditor).Any(b=>b.Name=="SeedCropPhoto"&&b.Background is System.Windows.Media.ImageBrush),"approved crop photo in seed details");
            check(seedBoxes[1].Suggestions("Victoria").Single().VegetableIcon!=null,"vegetable variety picker artwork");
            seedBoxes[0].Accept(seedBoxes[0].Suggestions("Zea mays").Single());
            var subtype=SeedChildren<System.Windows.Controls.ComboBox>(seedEditor).Single(box=>box.Name=="SeedSubtype");
            var variety=SeedChildren<System.Windows.Controls.TextBox>(seedEditor).Single(t=>t.Name=="SeedVariety");
            check(!variety.IsEnabled&&subtype.Items.Cast<Vegetable>().Select(t=>t.Sl).SequenceEqual(
                new[]{"Trdinka","Zobanka","Poltrdinka","Pokovka","Sladka koruza"}),"five maize subtypes in order");
            Action pump=()=>win.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            pump();
            subtype.IsDropDownOpen=true;
            pump();
            var popup=(System.Windows.Controls.Primitives.Popup)subtype.Template.FindName("PART_Popup",subtype);
            check(popup.IsOpen&&popup.Child.IsVisible,"maize subtype popup opens");
            subtype.IsDropDownOpen=false;
            string[] samples={"Belokranjska trdinka","SY Electron","SY Talisman","Jantár F1","Zarja"};
            for(int i=0;i<samples.Length;i++){
                subtype.SelectedIndex=i;
                var options=seedBoxes[1].Suggestions("");
                check(variety.IsEnabled&&variety.Text==""&&options.Any(o=>o.Name==samples[i])&&
                    options.All(o=>!samples.Contains(o.Name)||o.Name==samples[i]),"maize subtype filters "+samples[i]);
                seedBoxes[1].Accept(options.Single(o=>o.Name==samples[i]));
            }
            seedSave();
            check(db.Seeds.Lots.Single().Crop=="maize-sweet"&&db.Seeds.Lots.Single().Variety=="maize-zes006"&&
                SeedChildren<System.Windows.Controls.ComboBox>(seedEditor).Single(box=>box.Name=="SeedSubtype").SelectedIndex==4,
                "maize subtype and variety restored in editor");
            seedBoxes[0].Accept(seedBoxes[0].Suggestions("paradajz").Single());
            seedBoxes[1].Accept(seedBoxes[1].Suggestions("Volovsko").Single());
            win.UpdateLayout();
            check(SeedChildren<System.Windows.Controls.TextBox>(seedEditor).Single(t=>t.Name=="SeedVariety").Text=="Cuor di bue",
                "cultivar selected via synonym after crop");
            Action<string,string> set=(name,value)=>SeedChildren<System.Windows.Controls.TextBox>(seedEditor).Single(t=>t.Name==name).Text=value;
            set("SeedVariety","Test cultivar 41");set("SeedAmount","4");set("SeedPacket","F-41");set("SeedBrand","Test grower 41");
            seedSave();
            check(db.Seeds.Lots.Single().Quantity==4&&db.Seeds.Custom.Count==1,"save from seed editor");
            set("SeedAmount","2");seedSave();
            check(db.Seeds.Lots.Single().Quantity==2,"edit from seed editor");
            seedSearch.Text="unknown seed";
            check(!seedRows.Children.OfType<System.Windows.Controls.Button>().Any(),"inventory search hides lot");
            seedSearch.Text="F-41";
            check(seedRows.Children.OfType<System.Windows.Controls.Button>().Count()==1,"inventory search restores lot");
            win.UpdateLayout();
            if(Environment.GetEnvironmentVariable("MGP_SEED_PREVIEW")=="1"){
                var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)seedPanel.ActualWidth,(int)seedPanel.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                bitmap.Render(seedPanel);
                var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                using(var output=File.Create(Path.Combine(root,"seed-panel.png")))encoder.Save(output);
            }
            Shopping();
            var fields=SeedChildren<System.Windows.Controls.TextBox>(seedEditor).ToList();
            fields[0].Text="Test crop 41";fields[1].Text="Test variety 41";
            SeedChildren<System.Windows.Controls.Button>(seedEditor).First(b=>String.Equals(b.Content,L("+ Add","+ Dodaj","+ Hinzufügen"))).RaiseEvent(
                new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            set("Amount","1");seedSave();
            check(db.Seeds.Shopping.Single().Quantity==1,"editable shopping list");
            CloseSeeds();
            check(seedPanel==null&&dock.IsVisible,"return to existing garden");
            db.SaveSeeds(new SeedInventory());
        }
    }

    sealed partial class App
    {
        static void CheckSeeds(string root,bool create){
            string folder=Path.Combine(root,"seed-journal");
            string backup=Path.Combine(root,"seed-stock.zip");
            var reference=VegetableCatalog.Reference;
            var crops=reference.Entries.Values.Where(e=>e.Parent=="").ToList();
            var varieties=reference.Entries.Values.Where(e=>!e.IsCrop).ToList();
            Check(crops.Select(c=>c.Botanical).Distinct().Count()>=33&&reference.Entries.Values.Where(c=>c.IsCrop)
                .All(c=>reference.Subtypes.Contains(c.Id)||varieties.Any(v=>v.Parent==c.Id)),"vegetable coverage");
            Check(crops.Count==52&&varieties.Count==186,"expanded vegetable catalogue totals");
            Check(varieties.GroupBy(v=>v.Parent).All(g=>g.Count()<=10),"starter limit per crop or subtype");
            foreach(var crop in crops){
                var image=VegetableArtwork.Photo(crop.Id);var icon=VegetableArtwork.Icon(crop.Id);
                Check(image!=null&&image.PixelWidth==1536&&image.PixelHeight==1024,"vegetable photo "+crop.Id);
                Check(icon!=null&&icon.PixelWidth==256&&icon.PixelHeight==256,"vegetable icon "+crop.Id);
            }
            Check(Object.ReferenceEquals(VegetableArtwork.Icon("maize"),VegetableArtwork.Icon("maize-pop")),"subtype root artwork");
            Check(VegetableArtwork.Icon("unknown-custom-crop")==null,"custom crop retains fallback");
            Check(reference.Search(new List<Vegetable>(),"","redkev").Any(v=>v.Id=="radish"&&v.Sl=="Črna redkev"),"black radish legacy alias");
            if(create){
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder,"orchard.json"),"{\"Version\":1,\"Trees\":[]}");
            }
            using(var store=new Store(folder)){
                Check(!store.NeedsRecovery,"old and new garden journals load");
                if(create){
                    Check(!store.Seeds.HasData,"older journals need no seed data");
                    var d=store.Seeds.Copy();
                    var corn=new SeedInventory();
                    string own=corn.Resolve("maize-pop","Fictional 123");
                    corn.Lots.Add(new SeedLot{Season=2025,Crop="maize-pop",Variety=own});
                    corn.Lots.Add(new SeedLot{Season=2025,Crop="maize-sweet"});
                    corn=corn.Copy();
                    corn.Validate();
                    Check(corn.Filter(2025,"koruza", "maize").Count()==2&&corn.Filter(2025,"pokovka").Single().Variety==own&&
                        reference.Search(corn.Custom,"maize-sweet","Fictional").Count()==0&&
                        corn.Need(2025,"maize",null,"seed",null)==null&&corn.Need(2025,"maize-flint",null,"seed",null)!=null,
                        "maize subtype inventory, custom varieties and shopping");
                    Check(reference.Search(d.Custom,"","fizol").Any(c=>c.Id=="bean")&&
                        reference.Search(d.Custom,"","turski fizol").Single().Sl=="Mnogocvetni fižol"&&
                        reference.Search(d.Custom,"","tomate").Single().Id=="tomato"&&
                        reference.Search(d.Custom,"tomato","volovsko").Single().Id=="tomato-lyc084","folded search and aliases");
                    string crop=d.Resolve("","Testna vrtnina"),v=d.Resolve(crop,"Poskus Ž");
                    var a=new SeedLot{Season=2024,Crop=crop,Variety=v,Brand=d.RememberBrand("Demo"),
                        Packet="T234",Supplier="Test",Quantity=1.5m,Unit="g",Year=2023,Types="organic,pelleted",
                        Acquired="2024-01-02",Germination=95,Expires="2026-03-01"};
                    d.Lots.Add(a);
                    store.SaveSeeds(d);
                    d=store.Seeds.Copy();
                    a=d.Lots.Single();
                    a.Quantity=1.25m;a.State="reserved";
                    foreach(string state in new[]{"used","missing","expired"}){
                        var b=a.Copy();b.Id=Guid.NewGuid();b.State=state;b.Quantity=0;d.Lots.Add(b);
                    }
                    Check(d.Filter(2024,"poskus z T234",crop,v,"Demo","reserved").Count()==1&&
                        !d.Filter(2024,null,crop,v,"Other").Any()&&!d.Filter(2023).Any(),"combined seed filters");
                    Check(d.Carry(2024)==1&&d.Carry(2024)==0,"transfer once, skip empty lots");
                    var transfer=d.Filter(2025).Single();transfer.Quantity=0.25m;
                    Check(a.Quantity==1.25m&&transfer.State=="stock","prior season immutable on adjustment");
                    var b1=new SeedLot{Season=2025,Crop=crop,Variety=v,HarvestYear=2025,ParentPlant="Test 1"};
                    d.Link(b1,a);d.Lots.Add(b1);
                    var b2=new SeedLot{Season=2026,Crop=crop,Variety=v,HarvestYear=2026,Packet="Test 2"};
                    d.Link(b2,b1);d.Lots.Add(b2);
                    Check(b2.Origin.Brand=="Demo"&&b2.Origin.Year==2023&&b2.Origin.Packet=="T234","two generations");
                    bool refused=false;
                    try{d.Delete(a.Id);}catch(InvalidDataException){refused=true;}
                    Check(refused,"protect referenced lots");
                    d.Delete(d.Lots.First(l=>l.State=="expired").Id);
                    Check(d.Need(2024,crop,v,"g",2).Quantity==0.75m&&d.Need(2024,crop,v,"g",1)==null,"shopping shortfall");
                    Check(d.Need(2026,crop,v,"seed",5).Quantity==null,"no invented stock quantities");
                    d.Shopping[0].Quantity=1;d.Shopping[0].Bought=true;
                    store.SaveSeeds(d);
                    store.SaveGardens(new List<GardenPlan>{GardenPlan.Example()});
                    store.Save(new List<Tree>{new Tree{Species="Apple",Notes="Test"}});
                    var bad=d.Copy();bad.Lots[0].Quantity=-1;
                    refused=false;
                    try{store.SaveSeeds(bad);}catch(InvalidDataException){refused=true;}
                    Check(refused&&store.Seeds.Lots[0].Quantity==1.25m,"no invalid disk changes");
                    store.Export(backup);
                }else{
                    Check(store.Seeds.Lots.Count==6&&store.Seeds.Custom.Count==2,"seed restart after another process");
                    store.SaveSeeds(new SeedInventory());
                    store.Restore(backup);
                    Check(store.Seeds.Filter(2026,"T234").Single().Origin.Year==2023&&store.Seeds.Shopping[0].Bought&&
                        store.Seeds.Shopping[0].Quantity==1&&store.Seeds.Brands.Single()=="Demo"&&
                        store.Gardens.Count==1&&store.Trees.Single().Notes=="Test","garden, orchard and seed restore");
                    using(var isolated=new Store(Path.Combine(root,"seeds-only"))){
                        isolated.SaveSeeds(store.Seeds.Copy());
                        Check(File.Exists(isolated.Restore(backup)),"safety backup for a seed-only journal");
                    }
                }
            }
            Console.WriteLine("Seeds: "+(create?"create":"verify")+" passed");
        }
    }
}
