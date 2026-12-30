using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ShapePath=System.Windows.Shapes.Path;

namespace Orchard
{
    sealed partial class App
    {
        // Original 24-unit line drawings with a common 1.5-unit stroke.
        // Keeping paths in code allows every palette to use its live accent brush.
        static readonly Dictionary<string,string[]> traitIcons=new Dictionary<string,string[]>(StringComparer.Ordinal) {
            {"Origin",new[]{"M8 6.4 A9 9 0 1 0 16 6.4 M9.5 10.1 C6 15 8.5 22 12 23.5 M14.5 10.1 C18 15 15.5 22 12 23.5 M3 14.5 H21 M5 19 Q12 16 19 19 M12 12 C9.5 8 7.4 6 8 3.8 C8.5 -.4 15.5 -.4 16 3.8 C16.6 6 14.5 8 12 12 Z M10.2 4.2 A1.8 1.8 0 1 0 13.8 4.2 A1.8 1.8 0 1 0 10.2 4.2",""}},
            {"Parentage",new[]{"M2 7 C0 4 4 1 9 2 C9 6 6 9 2 7 Z M3 7 L7 3 M15 7 C13 4 17 1 22 2 C22 6 19 9 15 7 Z M16 7 L20 3 M5 10 V13 H18 V10 M11.5 13 V16 M8.5 22 C6.5 19 10.5 16 15.5 17 C15.5 21 12.5 24 8.5 22 Z M9.5 22 L13.5 18",""}},
            {"Growth",new[]{"M7 14 C0 15 0 8 4 7 C3 1 13 1 12 7 C17 8 16 15 9 14 Z M8 14 V22 M4 22 H12 M19 2 V22 M19 2 H23 M19 7 H21.5 M19 12 H23 M19 17 H21.5 M19 22 H23",""}},
            {"Pollination",new[]{"M10.5 17.4 C6 17.6 1 16 1 12.7 C1 9.3 6.6 10.7 10.5 16 M10.5 17.4 C15 17.6 21 15.8 21 12.7 C21 9.3 15.2 10.7 10.5 16 M4.7 11.1 C2.4 6.3 6.1 6.3 7.3 9.5 M16.3 11.1 C18.3 6.3 15.2 6.3 13.8 9.5 M10.5 17.3 C8.9 18.7 8.6 20 10.5 20 C12.5 20 12 18.8 10.5 17.3 M10.5 20 V23 M10.5 16 V4.3 M8.3 4.2 Q10.5 1.8 12.7 4.2 M10.5 16 C8.4 12 7 10.2 6.4 6.5 M10.5 16 C12.6 12 14 10.2 14.6 6.5","M5.2 5.85 A1.05 1.45 0 1 0 7.3 5.85 A1.05 1.45 0 1 0 5.2 5.85 M13.7 5.85 A1.05 1.45 0 1 0 15.8 5.85 A1.05 1.45 0 1 0 13.7 5.85 M17.5 4.55 A.75 .75 0 1 0 19 4.55 A.75 .75 0 1 0 17.5 4.55 M20.5 2.25 A.75 .75 0 1 0 22 2.25 A.75 .75 0 1 0 20.5 2.25 M22 6.25 A.75 .75 0 1 0 23.5 6.25 A.75 .75 0 1 0 22 6.25"}},
            {"FruitSize",new[]{"M8.5 7 C5 4 .8 6 1 11.8 C1 17 4 22 7 21 C8.5 20 9 20 10.5 21 C13.5 22 16.3 17 16.5 11.8 C16.8 6 12.5 4 8.5 7 Z M8.5 7 C8.4 4 9.5 2.1 10.8 1.5 M9.8 3.8 C11 .5 14.4 .5 15.8 1 C14.6 4.6 11.8 5.5 9.8 3.8 Z M19 2 V22 M19 2 H23 M19 7 H21.5 M19 12 H23 M19 17 H21.5 M19 22 H23",""}},
            {"FruitShape",new[]{"M2.1 2.1 H11.4 V11.4 H2.1 Z M1.3 18.15 A4.75 4.75 0 1 0 10.8 18.15 A4.75 4.75 0 1 0 1.3 18.15 M18 4.7 L23 16.3 H12.9 Z",""}},
            {"FruitColour",new[]{"M15.6 4.8 C11.3 2 5.6 4.5 3.1 9.0 C.7 13.4 1.5 18.6 5.8 21.2 C10.1 23.8 16.6 21.9 19.7 17.6 C21.3 15.4 20.3 13.7 18.2 14.2 C16.3 14.7 16 13.3 16.8 11.8 M13 10.4 C10.6 10.5 10.2 13.2 8.4 15.3 C11.3 16.1 15 15.4 15.5 12.3 Z M13 10.4 L14.7 8.4 L17.2 10.2 L15.5 12.3 M14.7 8.4 L21 1.6 Q21.8 .8 22.6 1.7 Q23.1 2.4 22.4 3.2 L17.2 10.2","M8.50 6.4 A1.1 1.1 0 1 0 10.70 6.4 A1.1 1.1 0 1 0 8.50 6.4 M4.50 9.3 A1.1 1.1 0 1 0 6.70 9.3 A1.1 1.1 0 1 0 4.50 9.3 M3.20 13.8 A1.1 1.1 0 1 0 5.40 13.8 A1.1 1.1 0 1 0 3.20 13.8 M5.40 18.3 A1.1 1.1 0 1 0 7.60 18.3 A1.1 1.1 0 1 0 5.40 18.3 M10.20 19.6 A1.1 1.1 0 1 0 12.40 19.6 A1.1 1.1 0 1 0 10.20 19.6"}},
            {"Flesh",new[]{"M12 7 C8 4.4 2.4 6.1 2.7 13.4 C2.7 19 7.3 23 10.2 21.8 C11.4 21.2 12.6 21.2 13.8 21.8 C16.7 23 21.3 19 21.3 13.4 C21.6 6.1 16 4.4 12 7 Z M12 7 C12 4.3 13 2.2 14.4 1.3 M11.6 4.8 C7.8 5 4.6 2.2 5.1 .8 C8.7 .1 11 1.5 11.6 4.8 Z","M11.15 13.25 C8.6 13 8 10.1 9.7 11.05 C11.4 12 11 12.4 11.15 13.25 Z M12.85 13.25 C12.6 12.4 12.6 12 14.3 11.05 C16 10.1 15.4 13 12.85 13.25 Z M11.15 14.95 C8.6 15.2 8 18.1 9.7 17.15 C11.4 16.2 11 15.8 11.15 14.95 Z M12.85 14.95 C12.6 15.8 12.6 16.2 14.3 17.15 C16 18.1 15.4 15.2 12.85 14.95 Z"}},
            {"Taste",new[]{"M3.8 17 L19.2 4.1 A10 10 0 0 1 3.8 17 Z M6 15.2 A7.5 7.5 0 0 0 17.5 5.5","M8.7 15.3 A.8 1.1 -40 1 0 10.3 15.3 A.8 1.1 -40 1 0 8.7 15.3 M12.2 13.4 A.8 1.1 -40 1 0 13.8 13.4 A.8 1.1 -40 1 0 12.2 13.4 M15.1 10.9 A.8 1.1 -40 1 0 16.7 10.9 A.8 1.1 -40 1 0 15.1 10.9"}},
            {"Flowering",new[]{"M2 4 H21 V21 H2 Z M2 9 H21 M7 1 V6 M16 1 V6 M10.2 11.9 A1.3 1.3 0 1 0 12.8 11.9 A1.3 1.3 0 1 0 10.2 11.9 M13.1 14 A1.3 1.3 0 1 0 15.7 14 A1.3 1.3 0 1 0 13.1 14 M12 17.6 A1.3 1.3 0 1 0 14.6 17.6 A1.3 1.3 0 1 0 12 17.6 M8.4 17.6 A1.3 1.3 0 1 0 11 17.6 A1.3 1.3 0 1 0 8.4 17.6 M7.3 14 A1.3 1.3 0 1 0 9.9 14 A1.3 1.3 0 1 0 7.3 14","M10.7 15 A.8 .8 0 1 0 12.3 15 A.8 .8 0 1 0 10.7 15"}},
            {"Ripening",new[]{"M2 4 H21 V20 H2 Z M2 9 H21 M7 1 V6 M16 1 V6 M7 14 L10 17 L16 12",""}},
            {"DiseaseResistance",new[]{"M12 1 C9 4 5 4.7 2.4 4.7 C1.8 13.4 5.7 18.3 12 23 C18.3 18.3 22.2 13.4 21.6 4.7 C19 4.7 15 4 12 1 Z M9 16 C6.6 11.8 9.3 8.2 16.9 8 C17.1 13.8 13.2 17.3 9 16 Z M8 18 L14.4 10.6",""}},
            {"ColdHardiness",new[]{"M12 1.5 V22.5 M2.91 6.75 L21.09 17.25 M2.91 17.25 L21.09 6.75 M12 6.1 L8.9 3.8 M12 6.1 L15.1 3.8 M12 17.9 L8.9 20.2 M12 17.9 L15.1 20.2 M6.89 9.05 L3.35 10.2 M6.89 9.05 L6.45 5.2 M17.11 14.95 L20.65 13.8 M17.11 14.95 L17.55 18.8 M6.89 14.95 L3.35 13.8 M6.89 14.95 L6.45 18.8 M17.11 9.05 L20.65 10.2 M17.11 9.05 L17.55 5.2",""}},
            {"Storage",new[]{"M12 6 C8 3 4 7 6 12 M12 6 C16 3 20 7 18 12 M12 6 C11.8 3.5 13 2.6 14 1.7 M13.1 3.2 C14.2 .3 17 .4 18 1 C16.6 4.6 14.5 4.5 13.1 3.2 Z M1.5 12 H22.5 V22 H1.5 Z M1.5 17 H22.5 M5 12 V22 M19 12 V22",""}},
            {"Uses",new[]{"M5 1 V21 M1 1 V7 Q1 11 5 11 Q9 11 9 7 V1 M17 1 V21 M17 1 Q13 3 14 11 H17",""}}
        };

        // Group and property order matches the approved mock-up.
        static readonly string[][] traitGroups={
            new[]{"Origin and growth","Origin","Parentage","Growth","Pollination"},
            new[]{"Fruit characteristics","FruitSize","FruitShape","FruitColour","Flesh","Taste"},
            new[]{"Ripening, resistance and uses","Flowering","Ripening","DiseaseResistance","ColdHardiness","Storage","Uses"}
        };
        static readonly Dictionary<string,string> traitLabels=new Dictionary<string,string>(StringComparer.Ordinal) {
            {"Origin","Origin"},{"Parentage","Pedigree"},{"Growth","Growth / vigour"},{"Pollination","Pollination"},
            {"FruitSize","Fruit size"},{"FruitShape","Fruit shape"},{"FruitColour","Fruit colour"},{"Flesh","Flesh"},
            {"Taste","Taste / aroma"},{"Flowering","Flowering"},{"Ripening","Picking time"},{"DiseaseResistance","Disease resistance"},
            {"ColdHardiness","Cold hardiness"},{"Storage","Storage"},{"Uses","Uses"}
        };

        Canvas TraitIcon(string field)
        {
            var canvas=new Canvas{Width=24,Height=24,VerticalAlignment=VerticalAlignment.Center,
                HorizontalAlignment=HorizontalAlignment.Center,IsHitTestVisible=false};
            string[] paths=traitIcons[field];
            var outline=Geometry.Parse(paths[0]);
            outline.Freeze();
            canvas.Children.Add(new ShapePath{Data=outline,Stroke=theme["Green"],StrokeThickness=1.5,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round});
            if(paths[1]!="") {
                var marks=Geometry.Parse(paths[1]); marks.Freeze();
                canvas.Children.Add(new ShapePath{Data=marks,Fill=theme["Green"]});
            }
            return canvas;
        }


        // Source-backed original facts stay intact; these are presentation-only
        // editorial summaries for particularly verbose observations.
        static readonly Dictionary<string,string[]> conciseTraitOverrides=new Dictionary<string,string[]>(StringComparer.Ordinal) {
            {"M097-Batch459-Kiwi-kiwi/Tomuri-1",new[]{"Male pollinizer, no edible fruit.","Moški opraševalec, brez užitnih plodov.","Männlicher Pollenspender, keine essbaren Früchte."}},
            {"M097-Batch459-Kiwi-kiwi/Tomuri-2",new[]{"Named material donated from California in 2001.","Imenovani material iz Kalifornije, doniran leta 2001.","Benanntes Material aus Kalifornien, 2001 übergeben."}},
            {"COV097-B001-13",new[]{"Pakistan (accession identity not confirmed).","Pakistan (identiteta akcesije ni potrjena).","Pakistan (Akzessionsidentität nicht bestätigt)."}},
            {"COV097-B001-14",new[]{"Up to about 89 mm in Virginia, 114 mm in California.","Do približno 89 mm v Virginiji, 114 mm v Kaliforniji.","Bis etwa 89 mm in Virginia, 114 mm in Kalifornien."}},
            {"COV097-B001-15",new[]{"Long and slender.","Dolgi in ozki plodovi.","Lange, schlanke Früchte."}},
            {"COV097-B001-16",new[]{"Firm (accession identity not confirmed).","Čvrsto (identiteta akcesije ni potrjena).","Fest (Akzessionsidentität nicht bestätigt)."}},
            {"COV097-B001-17",new[]{"21 May 2012 (US observation, accession identity not confirmed).","21. maj 2012 (opažanje v ZDA, identiteta akcesije ni potrjena).","21. Mai 2012 (US-Beobachtung, Akzessionsidentität nicht bestätigt)."}},
            {"COV097-B002-4",new[]{"Self-fertile.","Samooplodna.","Selbstfruchtbar."}},
            {"COV097-B002-6",new[]{"High soluble solids-to-acidity ratio.","Visoko razmerje topnih sušin do kislin.","Hohes Verhältnis löslicher Feststoffe zur Säure."}},
            {"COV097-B002-8",new[]{"Resistant to powdery mildew and leaf spot; not immune.","Odporna proti pepelasti plesni in listni pegavosti; ni imuna.","Resistent gegen Mehltau und Blattflecken; nicht immun."}},
            {"COV097-B002-9",new[]{"H6: −20 to −15 °C (hardiness rating, not a survival threshold).","H6: −20 do −15 °C (ocena odpornosti, ne meja preživetja).","H6: −20 bis −15 °C (Winterhärtestufe, keine Überlebensgrenze)."}},
            {"COV097-B002-10",new[]{"Fresh consumption; unsuitable for mechanical harvesting.","Sveža poraba; neprimerna za strojno obiranje.","Frischverzehr; nicht für maschinelle Ernte geeignet."}},
            {"M097-Batch620-ManualJujubeOriginalEvidence-jujube/Li-1",new[]{"China, Fuma near Anyihsien; historical and modern province names differ.","Kitajska, Fuma pri Anyihsienu; zgodovinski in sodobni navedbi province se razlikujeta.","China, Fuma bei Anyihsien; historische und heutige Provinzangaben weichen ab."}},
            {"M097-Batch620-ManualJujubeOriginalEvidence-jujube/Li-2",new[]{"Over 20 g.","Več kot 20 g.","Über 20 g."}},
            {"M097-Batch620-ManualJujubeOriginalEvidence-jujube/Li-3",new[]{"Dark mahogany-brown (historical description).","Temno mahagonijevo rjava (zgodovinski opis).","Dunkel mahagonibraun (historische Beschreibung)."}},
            {"M097-Batch620-ManualJujubeOriginalEvidence-jujube/Li-4",new[]{"Fresh eating.","Sveža poraba.","Frischverzehr."}},
            {"M097-Batch620-ManualJujubeOriginalEvidence-jujube/Li-5",new[]{"After Maya and Jinsi 2, before Lang (New Mexico).","Za sortama Maya in Jinsi 2, pred Lang (Nova Mehika).","Nach Maya und Jinsi 2, vor Lang (New Mexico)."}},
            {"COV097-B022-ExactFactsAll-4-3",new[]{"Flowers open in the afternoon.","Cvetovi se odpirajo popoldne.","Blüten öffnen sich nachmittags."}},
            {"M097-Batch417-QuinceBizzarria-quince/Leskovačka-1",new[]{"Registered in Serbia in 2024.","Registrirana v Srbiji leta 2024.","2024 in Serbien registriert."}},
        };
        static string ConciseTraitText(ResearchTrait trait)
        {
            string[] translated;
            if(conciseTraitOverrides.TryGetValue(trait.EvidenceId,out translated))
                return translated[Lang.Code=="sl"?1:Lang.Code=="de"?2:0];
            string value=trait.Value.DisplayText;
            // Strip only recognizable attribution phrases, not substantive
            // cultivar names, breeder identities, uncertainty or geography.
            string sourcePattern=Lang.Code=="sl"?
                @"(?:po (?:navedbah )?(?:vira|viru|opisu sorte|žlahtnitelja|žlahtnitelju|patentnem opisu|patentu|prvotnem patentu|registru|RHS|NFC|USDA|NARO|UCR|preglednem članku iz leta \d{4})|po oceni žlahtnitelja)":
                Lang.Code=="de"?
                @"(?:laut (?:der |dem |des )?(?:Quelle|Sortenbeschreibung|Züchter|Patent|Originalpatent|erteiltem Patent|Register|RHS|NFC|USDA|NARO|UCR|Übersichtsartikel von \d{4}))":
                @"(?:according to (?:the )?(?:source|cultivar profile|breeder|patent|original patent|granted patent|register|RHS|NFC|USDA|NARO|UCR|\d{4} review)|as reported by (?:the )?(?:source|breeder|RHS|NFC|USDA|NARO|UCR))";
            var opts=System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant;
            value=System.Text.RegularExpressions.Regex.Replace(value,@"^"+sourcePattern+@"\s*[,]?\s+(?=\S)","",opts);
            value=System.Text.RegularExpressions.Regex.Replace(value,@"\s*,?\s+"+sourcePattern+@"(?=\s*[.;,)]|\s*$)","",opts);
            value=System.Text.RegularExpressions.Regex.Replace(value,@"\(\s*"+sourcePattern+@"\s*\)","",opts);
            value=System.Text.RegularExpressions.Regex.Replace(value,@"\s+([.;,])","$1");
            value=System.Text.RegularExpressions.Regex.Replace(value,@" {2,}"," ").Trim();
            if(value.Length==0 || value==trait.Value.DisplayText)return trait.Value.DisplayText;
            return Char.ToUpper(value[0],Lang.Culture)+value.Substring(1);
        }

        StackPanel ResearchTraitsTable(ResearchProfile profile,List<CatalogTrait> existing)
        {
            var table=new StackPanel{Tag="ResearchTraitsTable",Margin=new Thickness(0,0,0,8)};
            foreach(var group in traitGroups) {
                table.Children.Add(new Border{Background=theme["PanelStrip"],Padding=new Thickness(8,5,8,5),
                    Margin=new Thickness(0,5,0,0),Child=new TextBlock{Text=Lang.T(group[0]),FontWeight=FontWeights.SemiBold,
                        Foreground=theme["Green"],TextWrapping=TextWrapping.Wrap}});
                for(int i=1;i<group.Length;i++) {
                    string field=group[i];
                    var row=new Grid();
                    row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(34)});
                    row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
                    row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1.45,GridUnitType.Star)});
                    var icon=TraitIcon(field);
                    row.Children.Add(icon);
                    var name=new TextBlock{Text=Lang.T(traitLabels[field]),TextWrapping=TextWrapping.Wrap,
                        Foreground=theme["Text"],Margin=new Thickness(3,3,8,3),VerticalAlignment=VerticalAlignment.Center};
                    Grid.SetColumn(name,1); row.Children.Add(name);
                    var values=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,3,4,3)};
                    var observations=(profile==null?Enumerable.Empty<ResearchTrait>():profile.Traits).Where(t=>t.Field==field)
                        .Select(ConciseTraitText)
                        .Distinct().ToArray();
                    if(observations.Length==0)observations=existing.Where(t=>t.Field==field).Select(t=>t.Text).Distinct().ToArray();
                    foreach(var value in observations.Length==0?new[]{"-"}:observations)
                        values.Children.Add(new TextBlock{Text=value,TextWrapping=TextWrapping.Wrap,LineHeight=19,
                            Foreground=theme[observations.Length==0?"Muted":"Text"],Margin=new Thickness(0,1,0,1)});
                    Grid.SetColumn(values,2);row.Children.Add(values);
                    table.Children.Add(new Border{Tag=field,Child=row,Background=theme[i%2==1?"Tile":"Paper"],
                        Padding=new Thickness(3,3,3,3),MinHeight=33});
                }
            }
            return table;
        }
    }
}
