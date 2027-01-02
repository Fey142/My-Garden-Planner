using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Collections.Generic;

namespace Orchard
{
    sealed partial class App
    {
        static string H(string en,string sl,string de){return GardenWorkspace.L(en,sl,de);}
        bool OnHome {get{return UI<ScrollViewer>("HomePage").Visibility==Visibility.Visible;}}
        DateTime homeDate;
        void SetupHome(){
            Btn("HomeTab").Content=H("Home","Domov","Start");
            Click("HomeTab",OpenHome);
            weatherKey=db.WeatherPoint;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMinutes(1)};
            timer.Tick+=(s,e)=>{
                if(!OnHome)return;
                if(homeDate!=DateTime.Today)RenderHome();
                else UpdateForecast();
            };
            win.Loaded+=(s,e)=>timer.Start();
            win.Closed+=(s,e)=>{timer.Stop();weatherSerial++;};
        }
        void OpenHome(){
            if(editing||picking)return;
            CloseSuggestions();
            SelectMap(false);
            Show("TreePage",false);
            Btn("TreesTab").Tag=null;
            Btn("HomeTab").Tag="active";
            Show("HomePage",true);
            UI<ScrollViewer>("HomePage").ScrollToTop();
            RenderHome();
        }
        TextBlock HT(string text,double size=14,string ink="Text",bool bold=false){
            return new TextBlock{Text=text,FontSize=size,Foreground=theme[ink],VerticalAlignment=VerticalAlignment.Center,
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(2)};
        }
        Border HC(UIElement content,int padding=15){
            return new Border{Child=content,Background=theme["Paper"],BorderBrush=theme["Line"],BorderThickness=new Thickness(1),
                CornerRadius=new CornerRadius(14),Padding=new Thickness(padding),Margin=new Thickness(5)};
        }
        Button HB(string title,Action action){
            var b=new Button{Content=title,Padding=new Thickness(9,6,9,6),Margin=new Thickness(3),Foreground=theme["Green"]};
            b.Click+=(s,e)=>action();
            return b;
        }
        static Grid SplitHome(UIElement a,UIElement b){
            var g=new Grid();
            foreach(double n in new[]{1.55,1})g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(n,GridUnitType.Star)});
            Grid.SetColumn(b,1);g.Children.Add(a);g.Children.Add(b);
            return g;
        }
        void HomeRow(Panel host,string key,string value){HomeRow(host,HT(key),value);}
        void HomeRow(Panel host,UIElement key,string value){HomeRow(host,key,HT(value,14,"Green",true));}
        void HomeRow(Panel host,UIElement key,UIElement value){
            host.Children.Add(new Border{BorderBrush=theme["Line"],BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(0,6,0,6),
                Child=SplitHome(key,value)});
        }
        static DateTime NextStart(RipeningPeriod period,DateTime today){
            int y=today.Year;
            while(true){
                var date=new DateTime(y,period.StartMonth,Math.Min(period.StartDay,DateTime.DaysInMonth(y,period.StartMonth)));
                if(date>=today)return date;
                y++;
            }
        }
        string HomeFruit(Tree t){
            return String.IsNullOrWhiteSpace(t.Variety)?catalog.FruitLabel(t.Species):catalog.VarietyLabel(t.Species,t.Variety);
        }
        string Countdown(DateTime date){
            int n=(date-homeDate).Days;
            if(n==0)return H("Today","Danes","Heute");
            return H("In "+n+(n==1?" day":" days"),"Čez "+n+(n==1?" dan":" dni"),"In "+n+(n==1?" Tag":" Tagen"));
        }
        Border HomeFeature(Tree t){
            var panel=new StackPanel{Margin=new Thickness(20),VerticalAlignment=VerticalAlignment.Center};
            if(t==null){
                panel.Children.Add(HT(H("Next to ripen","Naslednja zori","Nächste Reife"),22,"Text",true));
                panel.Children.Add(HT(H("Add ripening dates to planted fruit in Orchard.","V Sadovnjaku vpiši čas zorenja zasajenih rastlin.","Im Obstgarten Reifezeit für gepflanzte Obstsorten eintragen.")));
                panel.Children.Add(HB(Lang.T("Orchard"),()=>SelectMap(false)));
                return HC(panel);
            }
            var grid=new Grid{MinHeight=202};
            var photo=catalog.PhotoFor(t);
            var species=catalog.SpeciesPhotoFor(t.Species,t.Variety);
            ImageSource image=null;
            string tip="";
            if(t.Photos.Count>0)try{image=Store.Picture(db.Photo(t.Photos[0]),760);}catch(Exception ex){System.Diagnostics.Trace.WriteLine(ex.Message);}
            if(image==null&&photo!=null){
                image=CatalogImage("Variety."+photo[2]);
                tip=String.Join("\n",photo.Skip(3));
            }
            if(image==null&&species!=null){
                image=CatalogImage("Species."+species[2]);
                tip=Lang.Fruit(species[0])+" · "+Lang.T("AI-generated illustration · ChatGPT · December 2026");
            }
            var art=new Image{Source=image??Art.Fruit(catalog.Icon(t.Species,t.Variety)),Stretch=image==null?Stretch.Uniform:Stretch.UniformToFill,
                ToolTip=tip==""?null:tip,OpacityMask=new LinearGradientBrush(Colors.Transparent,Colors.Black,0){EndPoint=new Point(.46,0)}};
            var holder=new Border{Child=art,ClipToBounds=true};
            holder.SizeChanged+=(s,e)=>holder.Clip=new RectangleGeometry(new Rect(e.NewSize),12,12);
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(53,GridUnitType.Star)});
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(47,GridUnitType.Star)});
            Grid.SetColumn(holder,1);grid.Children.Add(holder);
            panel.Children.Add(HT(H("Next to ripen","Naslednja zori","Nächste Reife"),14,"Planted",true));
            var title=HT(HomeFruit(t),29,"Text",true);title.FontFamily=new FontFamily("Georgia");panel.Children.Add(title);
            panel.Children.Add(HT(String.Join(" · ",new[]{catalog.FruitLabel(t.Species),t.Location}.Where(x=>!String.IsNullOrEmpty(x))),14,"Muted"));
            panel.Children.Add(HT(t.Ripening.Value.ToString(),16));
            panel.Children.Add(HT(Countdown(NextStart(t.Ripening.Value,homeDate)),15,"Green",true));
            grid.Children.Add(panel);
            return HC(grid,0);
        }
        void RenderHome(){
            homeDate=DateTime.Today;
            var host=UI<StackPanel>("HomeBody");
            host.Children.Clear();
            forecastHost=new StackPanel();
            host.Children.Add(HC(forecastHost,10));
            UpdateForecast();
            var plants=db.ActivePlants.Where(t=>t.Status=="Planted").ToList();
            var fruit=plants.Where(t=>!catalog.IsMalePollinator(t)&&catalog.HarvestVarietyKey(t)!=null).ToList();
            var groups=fruit.GroupBy(catalog.HarvestVarietyKey,StringComparer.OrdinalIgnoreCase).ToList();
            int today=RipeningPeriod.Index(homeDate.Month,homeDate.Day);
            var dated=fruit.Where(t=>t.Ripening.HasValue).ToList();
            var next=dated.Where(t=>!t.Ripening.Value.Contains(today)||t.Ripening.Value.Start==today)
                .OrderBy(t=>NextStart(t.Ripening.Value,homeDate)).ThenBy(HomeFruit)
                .GroupBy(catalog.HarvestVarietyKey,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToList();
            var following=new StackPanel();
            following.Children.Add(HT(H("Ripening next","Sledijo po zorenju","Danach reif"),18,"Text",true));
            foreach(var t in next.Skip(1).Take(3)){
                var line=new DockPanel{Margin=new Thickness(0,5,0,4)};
                var date=NextStart(t.Ripening.Value,homeDate);
                var count=HT(Countdown(date),13,"Green");DockPanel.SetDock(count,Dock.Right);line.Children.Add(count);
                line.Children.Add(new Image{Source=Art.Fruit(catalog.Icon(t.Species,t.Variety)),Width=39,Height=39,Margin=new Thickness(0,0,9,0)});
                var info=new StackPanel();
                info.Children.Add(HT(HomeFruit(t),15,"Text",true));
                info.Children.Add(HT(catalog.FruitLabel(t.Species)+" · "+date.ToString("d",Lang.Culture),13,"Muted"));
                line.Children.Add(info);following.Children.Add(line);
            }
            if(next.Count<2)following.Children.Add(HT(H("No further dates","Ni dodatnih datumov","Keine weiteren Termine"),14,"Muted"));
            host.Children.Add(SplitHome(HomeFeature(next.FirstOrDefault()),HC(following)));
            var orchard=new StackPanel();
            orchard.Children.Add(HT(H("In the orchard","Trenutno v sadovnjaku","Im Obstgarten"),18,"Text",true));
            HomeRow(orchard,H("Varieties ripening","Sorte v obdobju zorenja","Reifende Sorten"),groups.Count(g=>g.Any(t=>t.Ripening.HasValue&&t.Ripening.Value.Contains(today))).ToString());
            HomeRow(orchard,H("Starting in the next 14 days","Začetek zorenja v naslednjih 14 dneh","Reifebeginn in den nächsten 14 Tagen"),
                next.Count(t=>NextStart(t.Ripening.Value,homeDate)>homeDate&&NextStart(t.Ripening.Value,homeDate)<=homeDate.AddDays(14)).ToString());
            HomeRow(orchard,H("Varieties without dates","Sorte brez časa zorenja","Sorten ohne Reifezeit"),groups.Count(g=>g.All(t=>!t.Ripening.HasValue)).ToString());
            var veg=new StackPanel();
            veg.Children.Add(HT(H("In the garden","Trenutno na vrtu","Im Garten"),18,"Text",true));
            var beds=db.Gardens.SelectMany(g=>g.Beds).Where(b=>b.Kind!="path"&&b.Kind!="house").ToList();
            var planted=beds.Where(b=>b.Planted&&b.Kind!="empty").ToList();
            var harvest=planted.Where(b=>b.HarvestFrom>0&&(homeDate.Month-b.HarvestFrom+12)%12<=(b.HarvestTo-b.HarvestFrom+12)%12)
                .Select(GardenWorkspace.BedCrop).Distinct().ToList();
            var lots=db.Seeds.Filter(homeDate.Year).Where(l=>(l.State=="stock"||l.State=="reserved")&&l.Quantity!=0).ToList();
            HomeRow(veg,H("Planted beds","Zasajene grede","Bepflanzte Beete"),planted.Count+" / "+beds.Count);
            HomeRow(veg,H("Harvest this month","Spravilo ta mesec","Ernte diesen Monat"),harvest.Count==0?"—":String.Join(", ",harvest));
            HomeRow(veg,H("Seed lots expiring this year","Serije semen z rokom letos","Dieses Jahr ablaufende Saatgutpartien"),
                lots.Count(l=>!String.IsNullOrEmpty(l.Expires)&&l.Expires.StartsWith(homeDate.Year+"-")&&String.CompareOrdinal(l.Expires,homeDate.ToString("yyyy-MM-dd"))>=0).ToString());
            host.Children.Add(SplitHome(HC(orchard),HC(veg)));
            var stats=new System.Windows.Controls.Primitives.UniformGrid{Columns=5};
            Action<string,int> stat=(label,n)=>{
                var item=HT(label+"   "+n,15,"Green",true);item.TextAlignment=TextAlignment.Center;stats.Children.Add(item);
            };
            stat(H("Plants","Rastline","Pflanzen"),plants.Count);
            stat(H("Fruit species","Sadne vrste","Obstarten"),plants.Select(t=>catalog.HarvestSpeciesKey(t.Species)).Distinct().Count());
            stat(H("Varieties","Sorte","Sorten"),plants.Select(catalog.HarvestVarietyKey).Where(k=>k!=null).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            stat(H("Beds","Grede","Beete"),beds.Count);
            stat(H("Seed lots","Serije semen","Saatgutpartien"),lots.Count);
            host.Children.Add(HC(stats));
        }
    }
}
