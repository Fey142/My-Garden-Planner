using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Orchard
{
    internal sealed class VarietyNote
    {
        // First page of each row in Appendix 2, keyed by the original catalogue name.
        public static int VinePage(string name)
        {
            switch(name) {
                case "Barbera": case "Bela žlahtnina": case "Beli pinot": case "Cabernet Franc":
                case "Cabernet Sauvignon": case "Chardonnay": case "Cipro": case "Dornfelder":
                case "Fleurtai": case "Gamay": case "Glera": case "Johanniter":
                case "Kerner": case "Klarnica": case "Kraljevina": case "Laški rizling":
                    return 1;
                case "Maločrn": case "Malvazija": case "Marselan": case "Merlot":
                case "Merlot kanthus": case "Modra frankinja": case "Modri pinot": case "Monarch":
                case "Muscaris": case "Muškat ottonel": case "Pergolin": case "Pikolit":
                case "Pinela": case "Pokalca": case "Poljšakica": case "Portugalka":
                case "Ranfol": case "Ranina":
                    return 2;
                case "Rdeča žlahtnina": case "Rebula": case "Refošk": case "Renski rizling":
                case "Rizvanec": case "Rumeni muškat (Moscato Bianco)": case "Rumeni plavec": case "Sauvignon Blanc":
                case "Scheurebe": case "Sivi pinot": case "Solaris": case "Soreli":
                case "Souvignier gris": case "Syrah": case "Šentlovrenka": case "Šipon":
                case "Tannat": case "Dišeči traminec":
                    return 3;
                case "Verduc": case "Viognier": case "Vitovska grganja": case "Zelen":
                case "Zeleni silvanec": case "Zeleni sauvignon": case "Zweigelt": case "Žametovka":
                    return 4;
                default: return 1;
            }
        }

        public int Edition, PdfPage, AppendixYear;

        // Printed pagination differs from the bundled scans and two-page spreads.
        public static int DocumentPage(int year,string printed)
        {
            int page;
            if(!Int32.TryParse(printed.Split('–','-')[0],out page) || page<1) return 1;
            switch(year) {
                case 1923: return page+8;
                case 1928: return page+4;
                case 2010: return page/2+1;
                case 2014: case 2018: return page+1;
                case 2026: return page+2;
                default: return page;
            }
        }
        public string Citation, Summary, SourceUrl;
        public bool IsParentage;
        public string DisplaySummary {
            get { return IsParentage ? Lang.T("Reported interspecific cross")+" · "+Summary : Lang.Summary(Summary); }
        }
    }

    internal sealed partial class Catalog
    {
        readonly Dictionary<string,List<VarietyNote>> descriptions=
            new Dictionary<string,List<VarietyNote>>(StringComparer.OrdinalIgnoreCase);

        void LoadDescriptions(string folder)
        {
            const string file="descriptions.tsv";
            bool embedded=UsingFallback || !File.Exists(Path.Combine(folder,file));
            string[][] rows;
            try { rows=Rows(file,7,embedded).ToArray(); }
            catch(IOException) { rows=Rows(file,7,true).ToArray(); }
            foreach(var r in rows) {
                int year;
                if(!Int32.TryParse(r[2],out year) || String.IsNullOrWhiteSpace(r[6])) continue;
                string key=MainSpecies(r[0])+"/V/"+r[1];
                List<VarietyNote> notes;
                if(!descriptions.TryGetValue(key,out notes)) descriptions[key]=notes=new List<VarietyNote>();
                string title=year==1923?"Martin Humek · Praktični sadjar (1923)":Library.Title(year);
                if(r[3]!=r[2]) title+=" (published "+r[3]+")";
                string label=title+" · p. "+r[4]+(r[5]==""?"":" · "+r[5]);
                if(!notes.Any(n=>n.Citation==label && n.Summary==r[6]))
                    notes.Add(new VarietyNote{Edition=year,PdfPage=VarietyNote.DocumentPage(year,r[4]),Citation=label,Summary=r[6]});
            }
            string webFile="variety-details.tsv";
            // Support a pre-0.9.1 local catalog until the new table is installed.
            if(!UsingFallback && !File.Exists(Path.Combine(folder,webFile)) &&
                File.Exists(Path.Combine(folder,"saskatoon-details.tsv"))) webFile="saskatoon-details.tsv";
            embedded=UsingFallback || !File.Exists(Path.Combine(folder,webFile));
            try { rows=Rows(webFile,4,embedded).ToArray(); }
            catch(IOException) { rows=Rows("variety-details.tsv",4,true).ToArray(); }
            var regionalNotes=new List<KeyValuePair<string,VarietyNote>>();
            foreach(var r in rows) {
                string[] source;
                Uri link;
                if(!sources.TryGetValue(r[2],out source) || String.IsNullOrWhiteSpace(r[3]) ||
                   !Uri.TryCreate(source[3],UriKind.Absolute,out link) || link.Scheme!=Uri.UriSchemeHttps || link.IsUnc) continue;
                string key=MainSpecies(r[0])+"/V/"+r[1];
                var note=new VarietyNote{Citation=source[1],SourceUrl=link.AbsoluteUri,Summary=r[3]};
                if(r[2]=="RAJ2021") {
                    note.AppendixYear=202202;
                    note.PdfPage=VarietyNote.VinePage(r[1]);
                    regionalNotes.Add(new KeyValuePair<string,VarietyNote>(key,note));
                } else if(!descriptions.ContainsKey(key))
                    descriptions.Add(key,new List<VarietyNote>{note});
            }
            foreach(var pair in pomologyNotes) if(!descriptions.ContainsKey(pair.Key))
                descriptions.Add(pair.Key,new List<VarietyNote>{pair.Value});
            // Parentage has its own citation and survives updates to the main description.
            foreach(var r in Rows("CultivarOrigins.tsv",5,true)) {
                string key=r[0]+"/V/"+r[1];
                List<VarietyNote> notes;
                if(!descriptions.TryGetValue(key,out notes)) descriptions[key]=notes=new List<VarietyNote>();
                notes.Add(new VarietyNote{IsParentage=true,Summary=r[2],Citation=r[3],SourceUrl=r[4]});
            }
            // Regional classification is additional evidence, not a replacement
            // for an existing cultivar description or Pomology profile.
            foreach(var pair in regionalNotes) {
                List<VarietyNote> notes;
                if(!descriptions.TryGetValue(pair.Key,out notes)) descriptions[pair.Key]=notes=new List<VarietyNote>();
                notes.Add(pair.Value);
            }
        }

        string VarietyKey(string fruit,string variety,Func<string,bool> hasRecord)
        {
            string spec;
            List<Suggestion> options;
            if(String.IsNullOrWhiteSpace(variety) || !species.TryGetValue(Fold(fruit),out spec) ||
               !groups.TryGetValue(spec+"/V",out options)) return null;
            string name=variety.Trim();
            // Search ranking is deliberately not used to establish identity.
            var comparer=StringComparer.OrdinalIgnoreCase;
            if(!options.Any(x=>comparer.Equals(x.Name,name)) ||
               !hasRecord(spec+"/V/"+name)) {
                var targets=options.Where(x=>x.Aliases.Contains(name,comparer))
                    .Select(x=>x.Name).Distinct(comparer).Take(2).ToList();
                if(targets.Count!=1) return null;
                name=targets[0];
            }
            return spec+"/V/"+name;
        }

        public IEnumerable<VarietyNote> Describe(string fruit,string variety)
        {
            string key=VarietyKey(fruit,variety,descriptions.ContainsKey);
            List<VarietyNote> notes;
            foreach(string candidate in new[]{key}.Concat(LinkedKeys(fruit,variety)).Distinct(StringComparer.OrdinalIgnoreCase))
                if(candidate!=null && descriptions.TryGetValue(candidate,out notes))
                    foreach(var note in notes.OrderByDescending(n=>n.Edition)) yield return note;
        }
    }

    sealed partial class App
    {
        string referenceDraft;

        string ManualDescription()
        {
            string value=Input("DescriptionInput").Text;
            return value==referenceDraft || String.IsNullOrWhiteSpace(value) ? "" : value;
        }

        void RefreshDescriptionSource()
        {
            if(UI<StackPanel>("DescriptionEditor").Visibility==Visibility.Visible && ManualDescription()=="") {
                var notes=catalog.Describe(Input("SpeciesInput").Text,Input("VarietyInput").Text).ToList();
                referenceDraft=String.Join(Environment.NewLine+Environment.NewLine,
                    notes.Where(n=>n.Edition==notes[0].Edition).Select(n=>n.DisplaySummary).Distinct());
                Input("DescriptionInput").Text=referenceDraft;
            } else referenceDraft=null;
            UpdateDraftDetails();
        }

        void UpdateDraftDetails()
        {
            string description=Input("DescriptionInput").Text;
            if(UI<StackPanel>("DescriptionEditor").Visibility==Visibility.Visible && !String.IsNullOrWhiteSpace(description)) {
                Show("DraftVariety",false);
                var species=Input("SpeciesInput").Text;
                var variety=Input("VarietyInput").Text;
                var notes=catalog.Describe(species,variety).ToList();
                SetVarietySources("DraftVariety",catalog.ResearchFor(species,variety),notes,catalog.ExistingTraitsFor(species,variety,notes));
                return;
            }
            ShowDetails("DraftVariety",Input("SpeciesInput").Text,Input("VarietyInput").Text,description);
        }

        DockPanel CitationRow(string label,string url,int year=0,int page=0)
        {
            var source=new DockPanel{Margin=new Thickness(0,4,0,6)};
            bool pdf=year!=0;
            if(pdf || !String.IsNullOrEmpty(url)) {
                var open=new Button{Content=Lang.T(pdf?"Open PDF":"Open source"),ToolTip=pdf?label:url,FontSize=12,
                    Padding=new Thickness(9,3,9,3),MinHeight=27,Margin=new Thickness(8,0,0,0)};
                if(pdf) open.Click+=(s,e)=>OpenPDF(year,page);
                else open.Click+=(s,e)=>{
                    try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true}); }
                    catch(System.ComponentModel.Win32Exception) { Message(Lang.T("Could not open this source in your browser."),true); }
                };
                DockPanel.SetDock(open,Dock.Right);
                source.Children.Add(open);
            }
            source.Children.Add(new TextBlock{Text=label,FontSize=12,Foreground=theme["Source"],
                TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center});
            return source;
        }

        StackPanel ResearchSection(ResearchText text)
        {
            var section=new StackPanel();
            section.Children.Add(new TextBlock{Text=text.DisplayText,TextWrapping=TextWrapping.Wrap,
                LineHeight=20,Foreground=theme["Description"]});
            return section;
        }

        void ToggleVarietySources(string target)
        {
            var citations=UI<StackPanel>(target+"SourcePanel");
            if(citations.Children.Count==0)return;
            Show(target+"SourcePanel",citations.Visibility!=Visibility.Visible);
        }

        void SetVarietySources(string target,ResearchProfile profile,List<VarietyNote> notes,List<CatalogTrait> existing=null)
        {
            var citations=UI<StackPanel>(target+"SourcePanel");
            citations.Children.Clear();
            citations.Visibility=Visibility.Collapsed;
            if(profile!=null) {
                var references=profile.Summary.Sources.AsEnumerable();
                if(profile.Extended!=null)references=references.Concat(profile.Extended.Sources);
                references=references.Concat(profile.Traits.SelectMany(t=>t.Value.Sources)).Distinct();
                citations.Children.Add(new TextBlock{Text=Lang.T("Research summary"),Style=(Style)win.Resources["Label"]});
                foreach(var item in references)
                    citations.Children.Add(CitationRow(item.Citation+(item.Locator==""?"":" \u00b7 "+item.Locator),item.Url));
            }
            // Keep the full wording and trial / location context behind the
            // source icon. The main table only contains the concise fact.
            if(profile!=null && profile.Traits.Count>0) {
                var details=new StackPanel();
                foreach(var trait in profile.Traits) {
                    string context=trait.Region==""?"":" ("+Lang.T(trait.Region)+")";
                    string names=String.Join("; ",trait.Value.Sources.Select(q=>q.Citation).Distinct());
                    details.Children.Add(new TextBlock{
                        Text=Lang.T(traitLabels[trait.Field])+": "+trait.Value.DisplayText+context,
                        TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,1),Foreground=theme["Text"]});
                    details.Children.Add(new TextBlock{Text=names,FontSize=12,
                        TextWrapping=TextWrapping.Wrap,Foreground=theme["Source"],Margin=new Thickness(0,0,0,3)});
                }
                citations.Children.Add(new Expander{Tag="ResearchObservationDetails",
                    Header=Lang.T("Observation details"),Content=details,Foreground=theme["Green"],
                    Padding=new Thickness(0,6,0,0),Margin=new Thickness(0,4,0,5)});
            }
            var catalogReferences=notes.ToList();
            if(existing!=null)
                foreach(var trait in existing.Where(t=>t.Source!=null && (profile==null || !profile.Traits.Any(p=>p.Field==t.Field)))) {
                    var n=trait.Source;
                    if(!catalogReferences.Any(r=>ReferenceEquals(r,n) || (n.SourceUrl!=null && r.SourceUrl==n.SourceUrl) ||
                        (n.SourceUrl==null && r.Citation==n.Citation && r.Edition==n.Edition && r.PdfPage==n.PdfPage)))
                        catalogReferences.Add(n);
                }
            if(catalogReferences.Count>0) {
                citations.Children.Add(new TextBlock{Text=Lang.T("Catalog references"),Style=(Style)win.Resources["Label"]});
                foreach(var note in catalogReferences) {
                    int year=note.AppendixYear!=0?note.AppendixYear:note.Edition;
                    string appendix=note.AppendixYear==0?null:PdfPath(year);
                    bool local=note.SourceUrl==null || (note.AppendixYear!=0 && (appendix==null || File.Exists(appendix)));
                    citations.Children.Add(CitationRow(Lang.Citation(note.Citation),note.SourceUrl,local?year:0,note.PdfPage));
                }
            }
            Show(target+"Sources",citations.Children.Count!=0);
        }

        void ShowDetails(string target,string species,string variety,string description=null)
        {
            var panel=UI<StackPanel>(target);
            panel.Children.Clear();
            var notes=catalog.Describe(species,variety).ToList();
            var profile=catalog.ResearchFor(species,variety);
            var existing=catalog.ExistingTraitsFor(species,variety,notes);
            SetVarietySources(target,profile,notes,existing);
            if(target=="SavedVariety")Show("SavedVarietyHeader",!String.IsNullOrWhiteSpace(variety) || !String.IsNullOrWhiteSpace(description));
            if(!String.IsNullOrWhiteSpace(variety))panel.Children.Add(ResearchTraitsTable(profile,existing));
            if(!String.IsNullOrWhiteSpace(description)) {
                Show(target,true);
                panel.Children.Add(new TextBlock{Text=Lang.T("Variety description")+" · "+Lang.T("Added by user"),
                    Style=(Style)win.Resources["Label"],TextWrapping=TextWrapping.Wrap});
                panel.Children.Add(new TextBlock{Text=description,TextWrapping=TextWrapping.Wrap,
                    LineHeight=20,Foreground=theme["Description"]});
                return;
            }
            Show(target,!String.IsNullOrWhiteSpace(variety));
            if(String.IsNullOrWhiteSpace(variety)) return;
            if(profile!=null) {
                panel.Children.Add(new Expander{Tag="ResearchSummaryDetails",Header=Lang.T("Variety description"),
                    Content=ResearchSection(profile.Summary),Foreground=theme["Green"],Padding=new Thickness(0,7,0,0)});
                if(profile.Extended!=null) panel.Children.Add(new Expander{Header=Lang.T("Extended research summary"),
                    Content=ResearchSection(profile.Extended),Foreground=theme["Green"],Padding=new Thickness(0,7,0,0)});
                if(notes.Count==0) return;
            }
            if(profile!=null)
                panel.Children.Add(new TextBlock{Text=Lang.T("Variety description"),
                    Style=(Style)win.Resources["Label"]});
            if(notes.Count==0) {
                panel.Children.Add(new TextBlock{Text=Lang.T("No description available in the references"),
                    TextWrapping=TextWrapping.Wrap,Foreground=theme["Muted"]});
                return;
            }
            var catalogProse=profile==null?new StackPanel():panel;
            var older=new StackPanel();
            foreach(var summary in notes.GroupBy(n=>n.Summary)) {
                var section=summary.First().Edition==notes[0].Edition?catalogProse:older;
                section.Children.Add(new TextBlock{Text=summary.First().DisplaySummary,TextWrapping=TextWrapping.Wrap,
                    LineHeight=20,Foreground=theme["Description"]});

            }
            if(profile==null && catalogProse.Children.Count>0) panel.Children.Add(new Expander{Tag="CatalogSummaryDetails",Header=Lang.T("Variety description"),
                Content=catalogProse,Foreground=theme["Green"],Padding=new Thickness(0,7,0,0)});
            if(older.Children.Count>0) panel.Children.Add(new Expander{Tag="EarlierDescriptions",Header=Lang.T("Earlier descriptions"),
                Content=older,Foreground=theme["Green"],Padding=new Thickness(0,7,0,0)});
        }
    }
}
