using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Orchard
{
    internal static class CultivarSex
    {
        internal static string Glyph(string sex,bool leadingSpace=true)
        {
            string glyph=sex=="M"?"\u2642":sex=="F"?"\u2640":sex=="B"?"\u26A5":
                sex=="F?"?"\u2640?":sex=="B?"?"\u26A5?":sex=="U"?"?":"";
            return glyph.Length>0 && leadingSpace?" "+glyph:glyph;
        }
        internal static string Label(string sex)
        {
            return sex=="M"?Lang.T("Male cultivar"):sex=="F"?Lang.T("Female cultivar"):
                sex=="B"?Lang.T("Cultivar with male and female reproductive flowers"):
                sex=="F?"?Lang.T("Probably female - unconfirmed"):
                sex=="B?"?Lang.T("Reported male and female reproductive flowers - unconfirmed"):
                sex=="U"?Lang.T("Cultivar sex unknown"):"";
        }
        internal static bool Valid(string sex)
        {
            return sex=="M" || sex=="F" || sex=="B" || sex=="F?" || sex=="B?" || sex=="U";
        }
        internal static string Resource(string sex)
        {
            return sex=="M"?"MaleSex":sex=="F" || sex=="F?"?"FemaleSex":sex=="B" || sex=="B?"?"BothSex":"Muted";
        }
        internal static string ParthenocarpyLabel(bool yes)
        {
            return yes?Lang.T("Parthenocarpic cultivar - fruit develops without fertilization"):"";
        }
        internal static string ReproductiveLabel(string sex,bool parthenocarpic)
        {
            string a=Label(sex),b=ParthenocarpyLabel(parthenocarpic);
            return a+(a!="" && b!=""?", ":"")+b;
        }
        internal static bool EvidenceUrl(string source)
        {
            Uri url; return Uri.TryCreate(source,UriKind.Absolute,out url) && url.Scheme=="https";
        }
    }

    internal sealed class Suggestion
    {
        public string Name { get; private set; }
        internal string Shape=""; // C, F or empty when the form is not documented
        internal string Artwork;
        internal string GrapeUse="";
        internal string GrapeUseSource="";
        internal bool MatchesGrapeUse(string filter) {
            return String.IsNullOrEmpty(filter) || GrapeUse==filter ||
                GrapeUse=="B" && (filter=="T" || filter=="W");
        }
        public string Category {get;set;}
        internal UserOption Option {get;set;}
        public bool CanRemove {get {return Option!=null;}}
        public bool UserAdded {get {return CanRemove || Category=="My species";}}
        public string RemoveLabel {get {return Lang.T("Remove suggestion")+" · "+Name;}}
        public string DisplayCategory { get { return Lang.T(Category); } }
        // Only rootstock rows receive these labels. A variety can share the same name.
        string[] rootstockLabels;
        public void SetRootstockLabels(string[] labels)
        {
            rootstockLabels=labels;
            foreach(string label in labels) AddSearchKey(label);
        }
        public bool IsOwnRoots {get;set;}
        internal string[] CultivarNames;
        internal Suggestion SameCultivar;
        internal readonly List<string> RelatedNames=new List<string>();
        internal void LinkDisplay(Suggestion primary)
        {
            SameCultivar=primary;
            if(primary.Name!=Name)primary.RelatedNames.Add(Name);
            primary.Add(Name);
            foreach(string alias in aliases)primary.Add(alias);
            foreach(string citation in citations)if(!primary.citations.Contains(citation))primary.citations.Add(citation);
            foreach(string source in sources)if(!primary.sources.Contains(source))primary.sources.Add(source);
        }
        public string DisplayName { get {
            if(SameCultivar!=null)return SameCultivar.DisplayName;
            if(CultivarNames!=null) {
                string label=CultivarNames[Lang.Code=="sl"?3:Lang.Code=="de"?4:2];
                return label==""?Lang.InitialCapital(Name):label;
            }
            if(IsOwnRoots) return Lang.Rootstock(Lang.OwnRoots);
            if(rootstockLabels!=null) return Lang.InitialCapital(rootstockLabels[Lang.Code=="sl"?2:Lang.Code=="de"?3:1]);
            if(Category=="All plants" || Category=="No named variety" || Priority<0) return Lang.T(Name);
            return ScientificName!=""?Lang.Fruit(Name):Category==null?Lang.InitialCapital(Name):Name;
        } }
        public string DisplayPicker { get { return Lang.Translated?DisplayName:PickerName; } }
        internal Suggestion ParentSpecies;
        public string VarietyBotanical {get{return ParentSpecies==null?"":ParentSpecies.ScientificName;}}
        internal string[] BotanicalKeys=new string[0];
        Dictionary<string,string> localizedAliases;
        public string DisplayAliases { get {
            if(UserAdded) return Lang.T("User added");
            string labels;
            return localizedAliases!=null && localizedAliases.TryGetValue(Lang.Code,out labels)?labels:"";
        } }
        public void SetDisplayAliases(string language,string names)
        {
            string primary=language=="sl"?Lang.SlovenianFruit(Name):language=="de"?Lang.GermanFruit(Name):PickerName;
            if(ParentSpecies!=null) {
                primary=CultivarNames==null?Name:CultivarNames[language=="sl"?3:language=="de"?4:2];
                if(String.IsNullOrEmpty(primary))primary=Name;
            }
            var seen=new HashSet<string>{Catalog.Fold(primary??Name),Catalog.Fold(ScientificName)};
            if(localizedAliases==null)localizedAliases=new Dictionary<string,string>();
            localizedAliases[language]=String.Join(" · ",names.Split('|').Where(a=>
                keys.Contains(Catalog.Fold(a)) && seen.Add(Catalog.Fold(a))));
        }
        public bool Selection {get;private set;}
        internal bool MalePollinator {get;set;}
        string recordedSex="", sexSource="";
        bool sexConflict;
        public string Sex {get{return sexConflict?"":recordedSex;}}
        public string SexGlyph {get{return CultivarSex.Glyph(Sex);}}
        public string SexTooltip {get{return CultivarSex.Label(Sex);}}
        public bool Parthenocarpic {get{return !String.IsNullOrEmpty(ParthenocarpySource);}}
        public string ParthenocarpyGlyph {get{return Parthenocarpic?" P":"";}}
        public string ParthenocarpyTooltip {get{return CultivarSex.ParthenocarpyLabel(Parthenocarpic);}}
        public string ChoiceAccessibleName {get{
            string label=CultivarSex.ReproductiveLabel(Sex,Parthenocarpic);
            return ChoiceTitle+(label==""?"":", "+label);
        }}
        internal string SexSource {get{return sexConflict?"":sexSource;}}
        internal string ParthenocarpySource {get;private set;}
        internal void RecordParthenocarpy(string source)
        {
            if(CultivarSex.EvidenceUrl(source) && String.IsNullOrEmpty(ParthenocarpySource)) ParthenocarpySource=source;
        }
        internal void RecordSex(string sex,string source)
        {
            if(!CultivarSex.Valid(sex) || !CultivarSex.EvidenceUrl(source)) return;
            if(recordedSex=="U" && sex!="U" || recordedSex==sex+"?") {recordedSex=sex;sexSource=source;return;}
            if((sex=="U" && recordedSex!="") || sex==recordedSex+"?") return;
            if(recordedSex!="" && recordedSex!=sex) {sexConflict=true;return;}
            recordedSex=sex; if(sexSource=="") sexSource=source;
        }
        string searchPhrase;
        public string SearchNote { get { return searchPhrase==null?null:Lang.T("Also searchable as ")+searchPhrase+Lang.T(" (ambiguous search term only)."); } }
        public void AddSearchKey(string label)
        {
            string key=Catalog.Fold(label);
            if(!keys.Contains(key)) keys.Add(key);
        }
        public void SearchAlso(string phrase) {
            if(String.IsNullOrWhiteSpace(phrase)) return;
            keys.Add(Catalog.Fold(phrase));
            searchPhrase=phrase;
        }
        public string HistoricalPage {get;set;}
        string AliasText { get {
            return ParentSpecies==null?String.Join(" · ",aliases):DisplayAliases;
        } }
        public string ChoiceTitle { get { return IsOwnRoots?Lang.T("Own roots"):DisplayName; } }
        public string Subtitle { get {
            if(UserAdded) return Lang.T("User added");
            if(IsOwnRoots) return Lang.T("(ungrafted)");
            if(ParentSpecies!=null)return DisplayAliases;
            if(HistoricalPage!=null) return Lang.T("Historical reference · p. ")+HistoricalPage+
                (Selection?" · "+Editions:"")+(aliases.Count==0?"":" · "+AliasText);
            if(Category!=null) return DisplayAliases==""?DisplayCategory:DisplayAliases;
            if(Selection) return Editions+(aliases.Count==0?"":" · "+AliasText);
            return aliases.Count==0 ? Lang.T(Source) : AliasText;
        } }
        public string Detail { get { return DisplayName + (AliasText==""?"":"\n"+AliasText)+(SearchNote==null?"":"\n"+SearchNote)+(citations.Count==0?"":"\n\n"+String.Join("\n",citations.Select(Lang.Citation))); } }
        public string Source { get { return String.Join(" · ",sources); } }
        string Editions {get {return String.Join(" · ",sources.Where(s=>s.StartsWith("SI ")).OrderByDescending(s=>s,StringComparer.Ordinal));}}
        readonly List<string> aliases=new List<string>(), citations=new List<string>(), sources=new List<string>();
        readonly List<string> keys=new List<string>();
        public IEnumerable<string> Keys { get {return keys;} }
        public IEnumerable<string> Aliases { get {return aliases;} }
        public int Priority=3;
        public Suggestion(string name) { Name=PickerName=name; ScientificName=OtherNames=""; keys.Add(Catalog.Fold(name)); }
        // Display the first botanical label and index all variants without changing species IDs.
        public string PickerName {get;private set;}
        public string ScientificName {get;private set;}
        public string OtherNames {get;private set;}
        // Keep original spellings for matches that are not visible in the two main lines.
        internal List<string> SpeciesTerms;
        internal string MatchingSpeciesAlias(string query)
        {
            if(SpeciesTerms==null || String.IsNullOrWhiteSpace(query))return "";
            string term=Catalog.Fold(query);
            if(term=="" || Catalog.Fold(DisplayPicker).Contains(term) || Catalog.Fold(ScientificName).Contains(term))return "";
            // Prefer a complete match, then a prefix. Ties favor the active language.
            string best="";
            int rank=3;
            foreach(string name in DisplayAliases.Split(new[]{" · "},StringSplitOptions.RemoveEmptyEntries).Concat(SpeciesTerms)) {
                string key=Catalog.Fold(name);
                if(key==term)return name;
                int pos=key.IndexOf(term,StringComparison.Ordinal);
                if(pos<0)continue;
                int score=pos==0?1:2;
                if(score<rank) {best=name;rank=score;}
            }
            return best;
        }
        public void SetSpeciesLabels(string botanicalNames)
        {
            var labels=(botanicalNames ?? "").Split('|');
            ScientificName=labels[0];
            BotanicalKeys=labels.Concat(labels.SelectMany(l=>l.Split('·'))).Select(Catalog.Fold).Where(k=>k!="").Distinct().ToArray();
            foreach(string label in labels)
                foreach(string part in label.Split('·'))
                    if(!String.IsNullOrWhiteSpace(part))AddSearchKey(part.Trim());
            string suffix=" ("+ScientificName+")";
            PickerName=ScientificName!="" && Name.EndsWith(suffix,StringComparison.OrdinalIgnoreCase)
                ? Name.Substring(0,Name.Length-suffix.Length) : Name;
            if(Name=="Table grape") PickerName="Grapevine";
            SpeciesTerms=new[]{PickerName,Lang.SlovenianFruit(Name),Lang.GermanFruit(Name),searchPhrase,Name}
                .Concat(aliases).Concat(labels.Skip(1)).Where(x=>!String.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            OtherNames=String.Join(" · ",aliases.Where(a=>!String.Equals(a,PickerName,StringComparison.OrdinalIgnoreCase)
                && !labels.Contains(a,StringComparer.OrdinalIgnoreCase)));
        }
        public void Add(string alias)
        {
            if(String.IsNullOrWhiteSpace(alias) || String.Equals(alias,Name,StringComparison.OrdinalIgnoreCase) || aliases.Contains(alias,StringComparer.OrdinalIgnoreCase)) return;
            aliases.Add(alias);
            keys.Add(Catalog.Fold(alias));
        }
        public void Cite(string id,string label,string detail)
        {
            Selection|=id.StartsWith("SI");
            Priority=Math.Min(Priority,id.StartsWith("SI")?0:id.StartsWith("IMG_")?2:id=="H1923"?3:1);
            if(!sources.Contains(label)) sources.Add(label);
            if(!citations.Contains(detail)) citations.Add(detail);
        }
        public int Rank(string q)
        {
            if(q=="") return 0;
            int best=99;
            if((CultivarNames!=null || Lang.Translated || IsOwnRoots || rootstockLabels!=null) && DisplayName!=Name) {
                string display=Catalog.Fold(DisplayName);
                if(display==q) return 0;
                if(display.Contains(q)) best=display.StartsWith(q)?2:4;
            }
            for(int i=0;i<keys.Count;i++) {
                int pos=keys[i].IndexOf(q,StringComparison.Ordinal);
                if(pos<0) continue;
                best=Math.Min(best,(q==keys[i]?0:pos==0?2:4)+(i==0?0:1));
                if(best==0) break;
            }
            return best;
        }
        internal int VarietyRank(string query,string term,bool botanical)
        {
            string label=Catalog.Fold(DisplayName);
            if(label==query || (term!="" && label==term))return 0;
            int rank=Rank(query);
            if(term!="" && term!=query)rank=Math.Min(rank,Rank(term));
            // Exact aliases still resolve first; among partial matches, prefer
            // the visible name, then hidden/localized aliases. Sort A-Z only
            // within equally relevant results.
            if(rank<=1)return 1;
            if(label.StartsWith(query,StringComparison.Ordinal) ||
                (term!="" && label.StartsWith(term,StringComparison.Ordinal)))return 2;
            if(label.Contains(query) || (term!="" && label.Contains(term)))return 3;
            return rank<=3?4:rank<99?5:botanical?6:99;
        }
        public override string ToString() { return Name; }
    }

    internal sealed partial class Catalog
    {
        readonly Dictionary<string,string> species=new Dictionary<string,string>();
        // Older lists sometimes use an existing alias as a separate canonical
        // name. Include both sets of terms for search, never for identity.
        readonly Dictionary<string,Suggestion> extraSearchNames=new Dictionary<string,Suggestion>();
        readonly Dictionary<string,string> icons=new Dictionary<string,string>();
        readonly Dictionary<string,string> speciesIds=new Dictionary<string,string>();
        readonly HashSet<string> withoutRootstock=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly List<Suggestion> custom=new List<Suggestion>();
        static readonly StringComparer alphabet=StringComparer.Create(CultureInfo.GetCultureInfo("sl-SI"),true);
        readonly Dictionary<string,List<Suggestion>> groups=new Dictionary<string,List<Suggestion>>();
        readonly Dictionary<string,string[]> sources=new Dictionary<string,string[]>();
        readonly List<Suggestion> choices=new List<Suggestion>();
        readonly Dictionary<string,Suggestion> index=new Dictionary<string,Suggestion>();
        readonly Dictionary<string,Suggestion> historical=new Dictionary<string,Suggestion>(StringComparer.OrdinalIgnoreCase);
        static Suggestion OwnRootOption(Suggestion item)
        {
            item.IsOwnRoots=true;
            foreach(string alias in new[]{"Own roots","Own-rooted","Wurzelecht","ungrafted","unveredelt","necepljena"})
                item.AddSearchKey(alias);
            return item;
        }
        readonly Suggestion ownRoots=OwnRootOption(new Suggestion(Lang.OwnRoots));
        readonly Suggestion unknown=new Suggestion("Unknown"){Priority=-1};
        public bool UsingFallback {get;private set;}
        // A pasted value can end in a split surrogate at a TextBox length limit.
        // Repair only the search key. Leave the user's original text alone.
        internal static string NormalizeSearch(string raw,NormalizationForm form)
        {
            try { return raw.Normalize(form); }
            catch(ArgumentException) {
                var valid=new StringBuilder(raw.Length);
                for(int i=0;i<raw.Length;i++) {
                    if(Char.IsSurrogatePair(raw,i)) { valid.Append(raw[i]); valid.Append(raw[++i]); }
                    else if(!Char.IsSurrogate(raw[i]) && raw[i]!='\ufffe' && raw[i]!='\uffff') valid.Append(raw[i]);
                }
                return valid.ToString().Normalize(form);
            }
        }
        public static string Fold(string raw)
        {
            if(String.IsNullOrEmpty(raw)) return "";
            var s=new StringBuilder();
            foreach(char c in NormalizeSearch(raw,NormalizationForm.FormD).ToLowerInvariant()) {
                if(c=='ß') s.Append("ss");
                else if(c=='ł') s.Append('l');
                else if(c=='đ') s.Append('d');
                else if(c=='ı') s.Append('i');
                else if(c=='ø') s.Append('o');
                else if(Char.IsLetterOrDigit(c)) s.Append(c);
            }
            return s.ToString();
        }
        static IEnumerable<string[]> Rows(string file,int min,bool embedded)
        {
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Catalog",file);
            using(Stream stream=embedded ? Assembly.GetExecutingAssembly().GetManifestResourceStream(file) : File.OpenRead(path))
            using(var reader=new StreamReader(stream,Encoding.UTF8,true)) {
                reader.ReadLine();
                string line;
                while((line=reader.ReadLine())!=null) {
                    if(String.IsNullOrWhiteSpace(line)) continue;
                    var row=line.Split('\t');
                    if(row.Length<min || row[0].Length==0) throw new InvalidDataException(file);
                    yield return row;
                }
            }
        }
        public Catalog()
        {
            unknown.Cite("","Rootstock not known","Use when the rootstock is not known.");
            string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Catalog");
            try { Load(!Directory.Exists(folder)); }
            catch(Exception) {
                UsingFallback=true;
                extraSearchNames.Clear(); sources.Clear(); species.Clear(); choices.Clear(); groups.Clear(); index.Clear(); historical.Clear(); icons.Clear();
                speciesIds.Clear(); withoutRootstock.Clear(); pomologyNotes.Clear();
                Load(true);
            }
            // Attach artwork to catalog identities once, after any fallback and alias resolution.
            foreach(var r in Rows("CultivarArtwork.tsv",3,true)) {
                var cultivar=ArtworkCultivar(r[0],r[1]);
                if(cultivar==null || cultivar.Name!=r[1])continue;
                cultivar.Artwork=r[2];
                artworkSpecies.Add(SpeciesKey(r[0]));
            }
            LoadDescriptions(folder);
            LoadPublishedResearch();
            // Include aliases and translated labels, even if an older backup predates an entry.
            foreach(var group in groups) {
                int split=group.Key.LastIndexOf('/');
                string id=SpeciesKey(group.Key.Substring(0,split));
                foreach(var option in group.Value)
                    foreach(string key in option.Keys)
                        builtInKeys.Add(id+group.Key.Substring(split)+"/"+key);
            }
            foreach(string label in Lang.Labels(SuggestBox.ChanceSeedling)) {
                builtInKeys.Add("V/"+Fold(label));
                builtInKeys.Add("R/"+Fold(label));
            }
            foreach(string label in Lang.Labels("Unknown").Concat(ownRoots.Keys)
                .Concat(Lang.Labels("Own roots").Zip(Lang.Labels("(ungrafted)"),(name,note)=>name+" "+note)))
                builtInKeys.Add("R/"+Fold(label));
        }
        void AddSpecies(string name,string aliases,string category="Other fruit",string icon="-",string searchOnly="",string botanicalNames="")
        {
            var item=new Suggestion(name){Category=category};
            choices.Add(item);
            icons[name]=icon;
            species[Fold(name)]=name;
            foreach(var alias in aliases.Split('|')) {
                if(String.IsNullOrWhiteSpace(alias)) continue;
                item.Add(alias); species[Fold(alias)]=name;
            }
            string slovenian=Lang.SlovenianFruit(name);
            if(slovenian!=null) {
                species[Fold(slovenian)]=name;
                item.AddSearchKey(slovenian);
            }
            string german=Lang.GermanFruit(name);
            if(german!=null) {
                species[Fold(german)]=name;
                item.AddSearchKey(german);
            }
            item.SearchAlso(searchOnly);
            item.SetSpeciesLabels(botanicalNames);
        }
        // The two fruit shapes are facets of a species. Old journals, catalogs
        // and option IDs remain readable without rewriting any stored records.
        static readonly Dictionary<string,string[]> flatNames=new Dictionary<string,string[]> {
            {"Peach",new[]{"Flat peach","Flat peaches","Donut peach","Doughnut peach","Chinese flat peach","Saturn peach",
                "Kitajska breskev","Ploščata breskev","Ploščate breskve","Plattpfirsich","Tellerpfirsich",
                "Flacher Pfirsich","Paraguayo","Peento","Pesca tabacchiera"}},
            {"Nectarine",new[]{"Flat nectarine","Flat nectarines","Donut nectarine","Doughnut nectarine",
                "Ploščata nektarina","Ploščate nektarine","Plattnektarine","Tellernektarine","Flache Nektarine","Platerina"}}
        };
        static readonly Dictionary<string,string> flatSpecies=flatNames.SelectMany(p=>
            p.Value.Select(name=>new {Key=Fold(name),Species=p.Key})).ToDictionary(x=>x.Key,x=>x.Species);

        static string MainSpecies(string name) { return name=="Flat peach"?"Peach":name; }
        // Only these two exact names were offered under both kiwi groups in 0.9.5.
        internal static bool LegacyKiwiberry(string fruit,string variety)
        {
            return (String.Equals(fruit,"Kiwi",StringComparison.OrdinalIgnoreCase) ||
                    String.Equals(fruit,"Kivi",StringComparison.OrdinalIgnoreCase) ||
                    String.Equals(fruit,"Kiwifruit",StringComparison.OrdinalIgnoreCase)) &&
                (String.Equals(variety,"Issai",StringComparison.OrdinalIgnoreCase) ||
                 String.Equals(variety,"Ananasnaya",StringComparison.OrdinalIgnoreCase));
        }
        static string MainId(string id) { return id=="flat-peach"?"peach":id; }
        internal string ShapeSpecies(string fruit)
        {
            string name;
            return species.TryGetValue(Fold(fruit),out name) && flatNames.ContainsKey(name)?name:"";
        }
        internal string FruitLabel(string fruit)
        {
            string name=ShapeSpecies(fruit);
            return Lang.Fruit(name==""?fruit:name);
        }
        internal static string FlatLabel(string name) { return Lang.T(name=="Peach"?"Flat peach":"Flat nectarine"); }
        internal static bool FlatTerm(string value) { return flatSpecies.ContainsKey(Fold(value)); }
        internal static bool FlatQuery(string name,string input)
        {
            string q=Fold(input);
            return q.Length>=3 && flatNames.ContainsKey(name) &&
                !new[]{name,Lang.SlovenianFruit(name),Lang.GermanFruit(name)}.Any(x=>Fold(x).Contains(q)) &&
                flatNames[name].Any(x=>Fold(x).StartsWith(q,StringComparison.Ordinal));
        }
        internal string FruitShape(string fruit,string variety)
        {
            if(ShapeSpecies(fruit)=="")return "";
            var option=ExactVariety(fruit,variety);
            if(option!=null && option.Shape!="")return option.Shape;
            return FlatTerm(fruit)?"F":"";
        }
        readonly HashSet<string> artworkSpecies=new HashSet<string>{"peach"};
        static bool HasMaleFlowers(string id) { return id=="kiwi" || id=="kiwiberry" || id=="arctic-kiwi"; }
        internal bool HasVarietyArtwork(string fruit)
        {
            string id=SpeciesKey(fruit);
            return HasMaleFlowers(id) || artworkSpecies.Contains(id);
        }
        Suggestion ArtworkCultivar(string fruit,string variety)
        {
            var item=ExactVariety(fruit,variety);
            // Humek-only choices are indexed by their printed spelling. Never
            // merge historical spellings or change the saved name for artwork.
            string canonical;
            if(item==null && !String.IsNullOrWhiteSpace(variety) && species.TryGetValue(Fold(fruit),out canonical))
                historical.TryGetValue(canonical+"/V/"+variety,out item);
            return item;
        }
        string ArtworkVariant(string fruit,string variety)
        {
            string id=SpeciesKey(fruit);
            if(id=="peach")return FruitShape(fruit,variety)=="F"?"flat-peach":null;
            // Use the same exact pollinator identity as the ripening calendar.
            if(HasMaleFlowers(id) && IsMalePollinator(fruit,variety))return id+"-male";
            if(!artworkSpecies.Contains(id))return null;
            var cultivar=ArtworkCultivar(fruit,variety);
            return cultivar==null?null:cultivar.Artwork;
        }
        public bool ShowsRootstock(string fruit)
        {
            string name,id;
            return !species.TryGetValue(Fold(fruit),out name) ||
                   !speciesIds.TryGetValue(name,out id) || !withoutRootstock.Contains(id);
        }
        public string StoredFruit(string value)
        {
            string canonical;
            return species.TryGetValue(Fold(value),out canonical) &&
                   (Lang.Fruit(canonical)==value || flatNames.ContainsKey(canonical)) ? canonical : value;
        }
        public Row PlantRow(Tree tree,string search="",bool speciesFiltered=false)
        {
            var cultivar=ExactVariety(tree.Species,tree.Variety);
            if(cultivar!=null) cultivar=cultivar.SameCultivar??cultivar;
            string query=Fold(search),label=VarietyLabel(tree.Species,tree.Variety);
            string name;
            var known=species.TryGetValue(Fold(tree.Species),out name)?choices.FirstOrDefault(x=>x.Name==name):null;
            string scientific=known==null?"":known.ScientificName;
            // Only abbreviate lists of taxa that share a genus in the Plants list.
            if(query=="" && !speciesFiltered && scientific.Contains("·")) {
                var taxa=scientific.Split('·').Select(x=>x.Trim()).ToArray();
                string genus=taxa[0].Split(' ')[0];
                if(genus.Length>1 && taxa.All(x=>x.StartsWith(genus+" ",StringComparison.Ordinal)))
                    scientific=genus+" spp.";
            }
            return new Row {
                Data=tree, VarietyLabel=label, Icon=Icon(tree.Species,tree.Variety),
                Filtering=query!="" || speciesFiltered, VarietyAliases=cultivar==null?"":cultivar.DisplayAliases,
                MatchPriority=query=="" || Fold(label)==query?0:
                    Fold(tree.Variety)==query || (cultivar!=null && cultivar.Rank(query)<=1)?1:2,
                Species=known!=null && tree.Species==known.Name?known.DisplayPicker:FruitLabel(tree.Species),
                ScientificSuffix=String.IsNullOrWhiteSpace(scientific)?"":"  "+scientific,
                Sex=SexFor(tree.Species,tree.Variety), Parthenocarpic=ParthenocarpyFor(tree.Species,tree.Variety)
            };
        }
        public string SpeciesSortName(string fruit)
        {
            string name;
            return species.TryGetValue(Fold(fruit),out name) ? choices.First(x=>x.Name==name).DisplayPicker : fruit;
        }
        public string Icon(string fruit,string variety="")
        {
            string artwork=ArtworkVariant(fruit,variety);
            if(artwork!=null)return artwork;
            string spec;
            return species.TryGetValue(Fold(fruit),out spec)?icons[spec]:"-";
        }
        readonly HashSet<string> orchardIds=new HashSet<string>();
        string SpeciesKey(string fruit)
        {
            string folded=Fold(fruit), name, id;
            if(species.TryGetValue(folded,out name))
                return speciesIds.TryGetValue(name,out id) ? id : "catalog:"+name;
            return "custom:"+(folded.Length==0?fruit.Trim():folded);
        }

        // Rebuild from the complete orchard before applying any list filters.
        public bool UpdateOrchardSpecies(IEnumerable<string> names,string selected)
        {
            string previous=SpeciesKey(selected);
            bool existed=orchardIds.Contains(previous);
            orchardIds.Clear();
            custom.Clear();
            foreach(string name in names) {
                if(String.IsNullOrWhiteSpace(name) || !orchardIds.Add(SpeciesKey(name))) continue;
                if(!Known(name)) custom.Add(new Suggestion(name){Category="My species"});
            }
            custom.Sort((x,y)=>alphabet.Compare(x.Name,y.Name));
            return existed && !orchardIds.Contains(previous);
        }
        public List<Suggestion> OrchardSpecies(string query)
        {
            var seen=new HashSet<string>();
            return Search("","S",query).Where(item=>{
                string id=SpeciesKey(item.Name);
                return orchardIds.Contains(id) && seen.Add(id);
            }).ToList();
        }
        public bool Filter(Tree tree,string input)
        {
            if(String.IsNullOrWhiteSpace(input))return true;
            return Filter(tree.Species,input) && (!FlatQuery(ShapeSpecies(tree.Species),input) || FruitShape(tree.Species,tree.Variety)=="F");
        }
        public bool Filter(string fruit,string input)
        {
            if(String.IsNullOrWhiteSpace(input)) return true;
            string spec,match,q=Fold(input);
            if(!species.TryGetValue(Fold(fruit),out spec))
                return !species.ContainsKey(q) && (custom.Any(c=>Fold(c.Name)==q)?Fold(fruit)==q:Fold(fruit).Contains(q));
            if(species.TryGetValue(q,out match)) return SpeciesKey(spec)==SpeciesKey(match);
            return choices.First(x=>x.Name==spec).Rank(q)<99;
        }
        // Confirmed spelling in Humek and the 1928 selection. Keep the printed names in citations.
        void LinkBoskopSpellings()
        {
            const string group="Apple/V/";
            Suggestion item;
            if(!index.TryGetValue(group+Fold("Boskopski kosmač"),out item) ||
               item==null || item.Name!="Boskopski kosmač") return;
            const string variant="Boskoopski kosmač";
            string aliasKey=group+Fold(variant);
            Suggestion other;
            if(index.TryGetValue(aliasKey,out other) && other!=item) return;
            item.Add(variant);
            index[aliasKey]=item;
            historical[group+variant]=item;
            historical[group+item.Name]=item;
        }

        void LoadHistorical(bool embedded)
        {
            const string file="Humek1923.tsv";
            bool useResource=embedded || !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Catalog",file));
            if(!Known("Gooseberry")) AddSpecies("Gooseberry","Kosmulja");
            if(!Known("White currant")) AddSpecies("White currant","Beli ribez");
            var rows=Rows(file,9,useResource).ToList();
            if(rows.Count==0) throw new InvalidDataException(file);
            // Group repeated citations by spelling only. Fold is for searching, never identity.
            foreach(var r in rows) {
                string fruit;
                int page,pdf;
                if(!species.TryGetValue(Fold(r[0]),out fruit) || String.IsNullOrWhiteSpace(r[1]) ||
                    !Int32.TryParse(r[3],out page) || page<1 || !Int32.TryParse(r[4],out pdf) || pdf<1 ||
                    r[6]!="Historical reference" || r[7].Length==0) throw new InvalidDataException(file);
                string group=fruit+"/V",key=group+"/"+r[1];
                Suggestion item;
                if(!historical.TryGetValue(key,out item)) {
                    historical[key]=item=new Suggestion(r[1]){HistoricalPage=r[3]};
                    if(!groups.ContainsKey(group)) groups[group]=new List<Suggestion>();
                    groups[group].Add(item);
                }
                foreach(string alias in r[2].Split('|')) item.Add(alias);
                item.Cite("H1923",r[6],r[7]+" · printed p. "+page+" · PDF p. "+pdf+" · "+r[5]);
            }
        }

        // Source-specific overlay keeps the CC BY-SA catalog separate from the
        // existing editions, preserves canonical names, and never rewrites saved plants.
        readonly Dictionary<string,VarietyNote> pomologyNotes=new Dictionary<string,VarietyNote>(StringComparer.OrdinalIgnoreCase);
        void LoadPomology(bool embedded,Dictionary<string,Suggestion> unique)
        {
            const string file="pomology.tsv";
            bool fromResource=embedded || !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Catalog",file));
            var rows=Rows(file,12,fromResource).ToList();
            var targets=new Dictionary<string,Suggestion>(StringComparer.Ordinal);
            foreach(var r in rows) {
                string fruit;
                if(!species.TryGetValue(Fold(r[0]),out fruit)) { if(fromResource&&!embedded) continue; throw new InvalidDataException(file); }
                if(!CultivarSex.EvidenceUrl(r[4]) || !r[4].StartsWith("https://pomology.eu/varieties/",StringComparison.Ordinal) ||
                   !new[]{"New","Match","Group","Species"}.Contains(r[11])) throw new InvalidDataException(file);
                if(r[11]=="Group" || r[11]=="Species") continue;
                if(String.IsNullOrWhiteSpace(r[1]) || r[1].Length>150) throw new InvalidDataException(file);
                string group=fruit+"/V", key=group+"/"+Fold(r[1]);
                Suggestion item;
                if(!unique.TryGetValue(key,out item) && !historical.TryGetValue(group+"/"+r[1],out item)) {
                    item=unique[key]=new Suggestion(r[1]);
                    if(!groups.ContainsKey(group)) groups[group]=new List<Suggestion>();
                    groups[group].Add(item);
                    // A canonical name takes priority over an old, ambiguous synonym.
                    index[key]=item;
                }
                targets[r[4]]=item;
            }
            // Pre-register all canonical names and existing aliases before accepting
            // any imported alias. Never let a source's ambiguous label change identity.
            var occupied=new Dictionary<string,Suggestion>(StringComparer.Ordinal);
            foreach(var pair in groups) foreach(var item in pair.Value) foreach(var token in item.Keys) {
                string key=pair.Key+"/"+token; Suggestion prior;
                occupied[key]=occupied.TryGetValue(key,out prior)&&prior!=item?null:item;
            }
            foreach(var r in rows) {
                string fruit;
                if(!species.TryGetValue(Fold(r[0]),out fruit)) continue;
                string group=fruit+"/V";
                string citation="Pomology.eu · "+r[2]+" · "+r[4]+" · CC BY-SA 4.0";
                if(r[11]=="Species" || r[11]=="Group") {
                    choices.First(x=>x.Name==fruit).Cite("POM", "Pomology.eu",citation);
                    if(r[11]=="Group" && groups.ContainsKey(group))
                        foreach(string name in r[1].Split('|')) {
                            var found=groups[group].FirstOrDefault(x=>x.Name==name);
                            if(found!=null) found.Cite("POM","Pomology.eu",citation);
                        }
                    continue;
                }
                Suggestion item=targets[r[4]];
                item.Cite("POM","Pomology.eu",citation);
                // Correct the imported alias before building both search and identity keys.
                // RHS Plants lists Bornholm under Bornholms Diamant, separately from Brown Turkey.
                string aliases=r[3];
                if(fruit=="Fig" && item.Name=="Bornholms Diamant") aliases+="|Bornholm";
                foreach(string alias in aliases.Split('|')) {
                    if(String.IsNullOrWhiteSpace(alias)) continue;
                    if(fruit=="Fig" && item.Name=="Brown Turkey" && Fold(alias)=="bornholm") continue;
                    string key=group+"/"+Fold(alias); Suggestion prior;
                    if(occupied.TryGetValue(key,out prior)&&prior!=item) { item.AddSearchKey(alias); continue; }
                    item.Add(alias);
                    occupied[key]=item;
                    if(!index.ContainsKey(key)) index[key]=item;
                }
                if(r[6]!="" && item.Sex=="") item.RecordSex(r[6],r[7]);
                if(r[8]=="P") item.RecordParthenocarpy(r[9]);
                if(r[10]=="MalePollinator" && item.Sex=="M") item.MalePollinator=true;
                string noteKey=group+"/"+item.Name;
                if(!String.IsNullOrWhiteSpace(r[5])&&(!pomologyNotes.ContainsKey(noteKey)||Fold(r[2])==Fold(item.Name)))
                    pomologyNotes[noteKey]=new VarietyNote{Citation="Pomology.eu · CC BY-SA 4.0",SourceUrl=r[4],Summary=r[5]};
            }
        }

        void Load(bool embedded)
        {
            foreach(var r in Rows("sources.tsv",5,embedded)) sources.Add(r[0],r);
            var displayAliases=Rows("SpeciesAliases.tsv",3,true).ToLookup(r=>r[0]);
            var kinds=Rows("species.tsv",2,embedded).ToList();
            var bundledLabels=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            if(!embedded && kinds.Any(r=>r.Length<8 || r[0]=="Kiwi" && r[7]=="Actinidia spp.|Actinidia"))
                foreach(var r in Rows("species.tsv",8,true)) bundledLabels[r[0]]=r[7];
            // Older local catalogs only have the original icon slug. Use the bundled
            // defaults for those IDs, leaving unknown/custom species visible.
            if(!embedded && kinds.Any(r=>r.Length<7))
                foreach(var r in Rows("species.tsv",7,true))
                    if(r[6]=="false") withoutRootstock.Add(r[5]);
            foreach(var r in kinds) {
                if(r[0]=="Flat peach")continue;
                string icon=r.Length>3?r[3]:"-";
                string labels;
                if(r.Length>7 && !(r[0]=="Kiwi" && r[7]=="Actinidia spp.|Actinidia")) labels=r[7];
                else bundledLabels.TryGetValue(r[0],out labels);
                AddSpecies(r[0],r[1],r.Length>2?r[2]:"Other fruit",icon,r.Length>4?r[4]:"",labels);
                foreach(var row in displayAliases[r[0]])choices.Last().SetDisplayAliases(row[1],row[2]);
                string id=r.Length>5?r[5]:icon;
                if(id=="" || id=="-") continue;
                speciesIds[r[0]]=id;
                if(r.Length>6) {
                    bool show;
                    if(Boolean.TryParse(r[6],out show) && !show) withoutRootstock.Add(id);
                    else withoutRootstock.Remove(id);
                }
            }
            foreach(var pair in flatNames) {
                var parent=choices.FirstOrDefault(x=>x.Name==pair.Key);
                if(parent==null) continue;
                foreach(string alias in pair.Value) {
                    species[Fold(alias)]=pair.Key;
                    parent.AddSearchKey(alias);
                    parent.SpeciesTerms.Add(alias);
                }
            }
            var unique=new Dictionary<string,Suggestion>();
            foreach(var r in Rows("entries.tsv",9,embedded)) {
                if(r[1]=="V" && LegacyKiwiberry(r[0],r[2])) r[0]="Kiwiberry";
                if(!species.ContainsKey(Fold(r[0])) || (r[1]!="R" && r[1]!="V") || r[2].Length==0 || r[2].Length>150) throw new InvalidDataException("entries.tsv");
                string group=species[Fold(r[0])]+"/"+r[1],key=group+"/"+Fold(r[2]);
                Suggestion item;
                if(!unique.TryGetValue(key,out item)) {
                    item=unique[key]=new Suggestion(r[2]);
                    if(!groups.ContainsKey(group)) groups[group]=new List<Suggestion>();
                    groups[group].Add(item);
                }
                // The official list calls Moscato Bianco Rumeni muškat, while older
                // saved records used that bare name for Moscato Giallo. Keep the
                // original citation, but never ambiguously remap the legacy alias.
                if(r[4]!="RAJ2021" || r[2]!="Rumeni muškat (Moscato Bianco)") item.Add(r[8]);
                if(r.Length>9 && r[1]=="V" && r[9]=="MalePollinator") item.MalePollinator=true;
                if(r.Length>11 && r[1]=="V") item.RecordSex(r[10],r[11]);
                if(r.Length>13 && r[1]=="V" && r[12]=="P") item.RecordParthenocarpy(r[13]);
                foreach(string alias in r[3].Split('|')) item.Add(alias);
                var source=sources[r[4]];
                string label=r[4]=="SI22"?"SI 2022":r[4]=="SI26"?"SI 2026":source[1].Split('·')[0].Trim();
                if(r[4]=="RS25") label="Slovenian variety list 2025";
                string loc=r[7]!="" ? "PDF p. "+r[7] : r[6];
                item.Cite(r[4],label,source[1]+" · "+r[5]+" · "+loc+" · "+r[8]);
            }
            if(unique.Count==0) throw new InvalidDataException("Empty catalog");
            // Older local catalogs may lack the role or sex fields. Retain verified bundled
            // metadata only for matching canonical entries, without adding cultivar names.
            if(!embedded) foreach(var r in Rows("entries.tsv",9,true)) {
                if(r[1]!="V") continue;
                string canonical;
                Suggestion item;
                if(species.TryGetValue(Fold(r[0]),out canonical) &&
                    unique.TryGetValue(canonical+"/V/"+Fold(r[2]),out item)) {
                    if(r.Length>9 && r[9]=="MalePollinator") item.MalePollinator=true;
                    if(r.Length>11) item.RecordSex(r[10],r[11]);
                    if(r.Length>13 && r[12]=="P") item.RecordParthenocarpy(r[13]);
                }
            }
            // Ambiguous aliases should not silently identify a saved tree.
            foreach(var pair in groups) foreach(var item in pair.Value) foreach(var token in item.Keys) {
                string key=pair.Key+"/"+token;
                Suggestion prior;
                index[key]=index.TryGetValue(key,out prior) && prior!=item ? null:item;
            }
            foreach(var pair in unique) index[pair.Key]=pair.Value;
            LinkBoskopSpellings();
            LoadHistorical(embedded);
            // Attach earlier editions without re-indexing any pre-existing tree or alias.
            foreach(var r in Rows("selection.tsv",10,embedded)) {
                if((r[1]!="V" && r[1]!="R") || String.IsNullOrWhiteSpace(r[2]) || r[4]!="SI"+r[5] ||
                    !Library.Earlier.Contains(Int32.Parse(r[5])) || r[6]=="" || r[7]=="" || !r[9].StartsWith("https://"))
                    throw new InvalidDataException("selection.tsv");
                string group=species[Fold(r[0])]+"/"+r[1],key=group+"/"+Fold(r[2]);
                Suggestion item;
                if(!unique.TryGetValue(key,out item) && !historical.TryGetValue(group+"/"+r[2],out item)) {
                    item=unique[key]=new Suggestion(r[2]);
                    if(!groups.ContainsKey(group)) groups[group]=new List<Suggestion>();
                    groups[group].Add(item);
                    if(!index.ContainsKey(key)) index[key]=item;
                }
                foreach(string alias in r[3].Split('|')) item.Add(alias);
                item.Cite(r[4],"SI "+r[5],Library.Title(Int32.Parse(r[5]))+" · printed p. "+r[6]+" · PDF p. "+r[7]+" · "+r[8]);
            }
            LoadPomology(embedded,unique);
            foreach(var r in Rows("peach-shapes.tsv",5,true)) {
                if(!flatNames.ContainsKey(r[0]) || (r[2]!="C" && r[2]!="F" && r[2]!="?") || r[3]=="" || r[4]=="")
                    throw new InvalidDataException("peach-shapes.tsv");
                List<Suggestion> rows;
                if(!groups.TryGetValue(r[0]+"/V",out rows))continue;
                foreach(var item in rows.Where(o=>o.Name==r[1]))
                    if(r[2]!="?")item.Shape=r[2];
            }
            const string grapeUsesFile="grape-uses.tsv";
            bool embeddedUses=embedded || !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Catalog",grapeUsesFile));
            foreach(var r in Rows(grapeUsesFile,3,embeddedUses)) {
                if(r.Length!=3 || !new[]{"T","W","B"}.Contains(r[1]) || String.IsNullOrWhiteSpace(r[2]))
                    throw new InvalidDataException(grapeUsesFile);
                var item=ExactVariety("Table grape",r[0]);
                if(item!=null && item.Name==r[0]) {item.GrapeUse=r[1];item.GrapeUseSource=r[2];}
            }
            // Keep distinct source keys for old records and their citations. Only
            // verified pairs share a picker row, never arbitrary matching strings.
            foreach(var pair in new[]{
                new[]{"Apple","Ananasova reneta","Ananas Reinette"},
                new[]{"Apple","Gdanski robač","Danziger Kantapfel"},
                new[]{"Plum","Nancyška mirabelka","Mirabelle de Nancy"},
                new[]{"Plum","Bühlska rana češplja","Buhler Fruhzwetsche"},
                new[]{"Apple","Bojkovo jabolko","Boiken"},
                new[]{"Apple","Zlati delišes","Golden Delicious"},
                new[]{"Apple","Grafenštajnc","Gravenstein"},
                new[]{"Apple","Koksova oranžna reneta","Cox's Orange Pippin"},
                new[]{"Pear","Boskova steklenka","Beurre Bosc"},
                // Ochmian et al. (2016): full cultivar in methods, abbreviated name in tables.
                new[]{"Cornelian cherry","Schönbrunner Gourmet Dirndl","Schönbrunner"}}) {
                List<Suggestion> rows;
                if(!groups.TryGetValue(pair[0]+"/V",out rows))continue;
                var primary=rows.FirstOrDefault(x=>x.Name==pair[1] && x.HistoricalPage==null) ?? rows.FirstOrDefault(x=>x.Name==pair[1]);
                var linked=rows.FirstOrDefault(x=>x.Name==pair[2]);
                if(primary!=null && linked!=null)linked.LinkDisplay(primary);
            }
            // The picker can combine identical printed spellings while the
            // historical index and its page-specific citations stay intact.
            foreach(var pair in groups.Where(g=>g.Key.EndsWith("/V"))) {
                foreach(var old in pair.Value.Where(x=>x.HistoricalPage!=null)) {
                    Suggestion primary;
                    if(index.TryGetValue(pair.Key+"/"+Fold(old.Name),out primary) &&
                       primary!=null && primary!=old && primary.Name==old.Name)
                        old.LinkDisplay(primary.SameCultivar??primary);
                }
            }
            // Bind curated names to existing species-specific identities only.
            foreach(var r in Rows("CultivarNames.tsv",6,true)) {
                List<Suggestion> options;
                string prefix=r[0]+"/V";
                if(!groups.TryGetValue(prefix,out options))continue;
                var entry=options.FirstOrDefault(x=>x.Name==r[1] && x.SameCultivar==null);
                if(entry==null)continue;
                for(int i=2;i<=4;i++) {
                    if(r[i]=="")continue;
                    string key=prefix+"/"+Fold(r[i]);
                    Suggestion prior;
                    if(index.TryGetValue(key,out prior) && prior!=entry) {
                        if(prior==null || prior.SameCultivar!=entry)r[i]="";
                        continue;
                    }
                    entry.Add(r[i]);
                    index[key]=entry;
                }
                entry.CultivarNames=r;
            }
            // The language of an alias is independent of its searchability. Unmarked
            // aliases still resolve in all languages and never become new identities.
            var aliasRows=Rows("CultivarAliases.tsv",4,true).ToLookup(r=>r[0]+"/V/"+r[1]);
            var labelsByName=Rows("Rootstocks.tsv",4,true).ToDictionary(row=>row[0]);
            foreach(var pair in groups) {
                bool variety=pair.Key.EndsWith("/V");
                if(variety) {
                    var parent=choices.FirstOrDefault(x=>x.Name==pair.Key.Substring(0,pair.Key.Length-2));
                    foreach(var option in pair.Value) {
                        option.ParentSpecies=parent;
                        Suggestion indexed;
                        if(option.SameCultivar==null && (!index.TryGetValue(pair.Key+"/"+Fold(option.Name),out indexed) || indexed!=option))
                            extraSearchNames[pair.Key+"/"+option.Name]=option;
                        foreach(var alias in aliasRows[pair.Key+"/"+option.Name])
                            option.SetDisplayAliases(alias[2],alias[3]);
                    }
                }
                if(!variety) foreach(var item in pair.Value) {
                    if(item.Name==Lang.OwnRoots) OwnRootOption(item);
                    string[] labels;
                    if(labelsByName.TryGetValue(item.Name,out labels)) item.SetRootstockLabels(labels);
                }
                pair.Value.Sort((a,b)=>{
                    int rank=variety?b.Selection.CompareTo(a.Selection):a.Priority.CompareTo(b.Priority);
                    if(rank!=0) return rank;
                    int name=alphabet.Compare(a.Name,b.Name);
                    return name!=0?name:a.Priority.CompareTo(b.Priority);
                });
            }
        }
        readonly HashSet<string> builtInKeys=new HashSet<string>();
        bool InCatalog(string id,string kind,string name)
        {
            if(kind=="S") return Known(name);
            if(kind=="V" && LegacyKiwiberry(id,name)) return true;
            string key=kind+"/"+Fold(name);
            return builtInKeys.Contains(key) || builtInKeys.Contains(id+"/"+key);
        }
        static string CleanOption(string value)
        {
            return System.Text.RegularExpressions.Regex.Replace((value??"").Trim(),@"\s+"," ");
        }
        internal void Remember(List<UserOption> saved,Tree tree,Tree previous=null)
        {
            if(String.IsNullOrWhiteSpace(tree.Species)) return;
            string id=SpeciesKey(tree.Species);
            bool sameSpecies=previous!=null && SpeciesKey(previous.Species)==id;
            Action<string,string> add=(kind,raw)=>{
                string name=CleanOption(raw);
                // Editing other fields must not recreate a removed suggestion.
                if(sameSpecies && (kind=="S" || String.Equals(name,CleanOption(kind=="V"?previous.Variety:previous.Rootstock),
                    StringComparison.OrdinalIgnoreCase))) return;
                if(name=="" || saved.Any(o=>MainId(o.SpeciesId)==id && o.Kind==kind &&
                    (kind=="S" || String.Equals(o.Name,name,StringComparison.OrdinalIgnoreCase)))) return;
                if(InCatalog(id,kind,name)) return;
                saved.Add(new UserOption{SpeciesId=id=="peach" && FlatTerm(tree.Species)?"flat-peach":id,Kind=kind,Name=name});
            };
            if(!Known(tree.Species)) add("S",tree.Species);
            add("V",tree.Variety);
            if(ShowsRootstock(tree.Species)) add("R",tree.Rootstock);
        }

        static readonly string[] PickerGroups={
            "Pome fruit","Stone fruit","Berries","Nuts","Fruit vines","Citrus",
            "Mediterranean fruit","Uncommon temperate fruit","Guavas and relatives",
            "Tropical and subtropical fruit","Other fruit","My species"
        };

        public List<Suggestion> Search(string fruit,string type,string input,List<UserOption> saved=null)
        {
            string spec=null,query=Fold(input);
            List<Suggestion> rows;
            // The filter reflects existing plants. Editors only offer remembered names.
            if(type=="S") rows=saved==null?choices.Concat(custom).ToList():choices;
            else if(!species.TryGetValue(Fold(fruit),out spec) || !groups.TryGetValue(spec+"/"+type,out rows)) rows=new List<Suggestion>();
            IEnumerable<Suggestion> options=rows;
            var parent=type=="V" && spec!=null?choices.FirstOrDefault(x=>x.Name==spec):null;
            if(type=="R") {
                // Reuse a sourced catalog entry where available, including its citations.
                var own=rows.FirstOrDefault(x=>x.IsOwnRoots) ?? ownRoots;
                options=new[]{unknown}.Concat(rows.Where(x=>!x.IsOwnRoots));
                if(ShowsRootstock(fruit)) options=new[]{own}.Concat(options);
            }
            if(saved!=null && saved.Count>0) {
                string id=SpeciesKey(fruit);
                var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var extra=saved.Where(o=>o.Kind==type && (type=="S" || MainId(o.SpeciesId)==id) &&
                    !InCatalog(MainId(o.SpeciesId),type,o.Name) && seen.Add(type=="S"?SpeciesKey(o.Name):CleanOption(o.Name)))
                    .Select(o=>new Suggestion(o.Name){Option=o,ParentSpecies=parent,Shape=o.SpeciesId=="flat-peach"?"F":"",Category=type=="S"?"My species":null})
                    .OrderBy(o=>o.Name,alphabet);
                options=options.Concat(extra);
            }
            if(type=="S" && query!="") {
                var comparer=StringComparer.Create(Lang.Culture,true);
                return options.Select(x=>new {Item=x,Rank=Fold(x.DisplayPicker)==query?0:Math.Max(1,x.Rank(query))})
                    .Where(x=>x.Rank<99).OrderBy(x=>x.Rank).ThenBy(x=>x.Item.DisplayPicker,comparer)
                    .Select(x=>x.Item).ToList();
            }
            if(type=="S" && query=="") {
                var comparer=StringComparer.Create(Lang.Culture,true);
                return options.OrderBy(o=>Array.IndexOf(PickerGroups,o.Category))
                    .ThenBy(o=>o.DisplayPicker,comparer).ToList();
            }
            // Raw catalog queries also serve the source audit. The editor passes its saved options.
            if(type=="V" && saved!=null)options=options.Where(x=>x.SameCultivar==null);
            if(type=="V") {
                var comparer=StringComparer.Create(Lang.Culture,true);
                if(query=="")return options.OrderBy(x=>x.DisplayName,comparer).ToList();
                // A taxon can qualify a name ("Malus domestica Gala"). Do not
                // put a species-wide token in the cultivar identity index.
                string term=query;
                bool botanical=false;
                if(parent!=null && query.Length>=3) {
                    botanical=parent.BotanicalKeys.Any(k=>k.Contains(query));
                    if(!botanical && input.Any(Char.IsWhiteSpace)) {
                        var words=input.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
                        for(int i=words.Length-1;i>0;i--) {
                            string prefix=Fold(String.Join(" ",words.Take(i)));
                            if(prefix.Length>=3 && parent.BotanicalKeys.Any(k=>k.StartsWith(prefix,StringComparison.Ordinal))) {
                                term=Fold(String.Join(" ",words.Skip(i)));
                                break;
                            }
                        }
                    }
                }
                return options.Select(x=>new {Item=x,Rank=x.VarietyRank(query,term,botanical)}).Where(x=>x.Rank<99)
                    .OrderBy(x=>x.Rank).ThenBy(x=>x.Item.DisplayName,comparer).Select(x=>x.Item).ToList();
            }
            if(query=="") return options.ToList();
            // Stable ordering retains localized alphabetic order for all partial matches.
            return options.Select(x=>new {Item=x,Rank=x.Rank(query)}).Where(x=>x.Rank<99)
                .OrderBy(x=>x.Rank).Select(x=>x.Item).ToList();
        }
        // Match exact labels within the selected species. Search aliases do not rewrite free text.
        public string RootstockLabel(string fruit,string value)
        {
            List<Suggestion> rows;
            string spec;
            if(species.TryGetValue(Fold(fruit),out spec) && groups.TryGetValue(spec+"/R",out rows)) {
                var item=rows.FirstOrDefault(x=>String.Equals(x.Name,value,StringComparison.OrdinalIgnoreCase));
                if(item!=null) return item.DisplayName;
            }
            return Lang.Rootstock(value);
        }
        public string StoredRootstock(string fruit,string value)
        {
            List<Suggestion> rows;
            string spec;
            if(species.TryGetValue(Fold(fruit),out spec) && groups.TryGetValue(spec+"/R",out rows)) {
                var matches=rows.Where(x=>x.DisplayName==value).Take(2).ToList();
                if(matches.Count==1) return matches[0].Name;
            }
            return Lang.StoredRootstock(value);
        }
        public bool Known(string name) { return species.ContainsKey(Fold(name)); }
        // Use explicit links only. Folded search matches must never assign
        // a photograph or merge two different historical spellings.
        IEnumerable<string> LinkedKeys(string fruit,string value)
        {
            string spec;
            if(String.IsNullOrWhiteSpace(value) || !species.TryGetValue(Fold(fruit),out spec))yield break;
            var hit=ExactVariety(fruit,value);
            if(hit==null)yield break;
            var main=hit.SameCultivar??hit;
            if(main.RelatedNames.Count==0 || (!String.Equals(main.Name,value,StringComparison.OrdinalIgnoreCase) &&
                !main.Aliases.Contains(value,StringComparer.OrdinalIgnoreCase)))yield break;
            yield return spec+"/V/"+main.Name;
            foreach(string other in main.RelatedNames)yield return spec+"/V/"+other;
        }
        internal string VarietyLabel(string fruit,string value)
        {
            var item=ExactVariety(fruit,value);
            return item!=null && (item.CultivarNames!=null || item.SameCultivar!=null) ? item.DisplayName : Lang.Variety(value);
        }
        internal string StoredVariety(string fruit,string value)
        {
            var item=ExactVariety(fruit,value);
            return item!=null && item.CultivarNames!=null && item.CultivarNames.Skip(2).Take(3).Contains(value,StringComparer.OrdinalIgnoreCase)
                ? item.Name : Lang.Stored(value,SuggestBox.ChanceSeedling);
        }
        Suggestion ExactVariety(string fruit,string variety)
        {
            string canonical;
            Suggestion item;
            return !String.IsNullOrWhiteSpace(fruit) && !String.IsNullOrWhiteSpace(variety) &&
                species.TryGetValue(Fold(fruit),out canonical) &&
                index.TryGetValue(canonical+"/V/"+Fold(variety),out item) ? item : null;
        }
        internal bool IsGrapevine(string fruit)
        {
            string canonical;
            return species.TryGetValue(Fold(fruit),out canonical) && canonical=="Table grape";
        }
        internal string GrapeUseLabel(string fruit,string variety)
        {
            if(!IsGrapevine(fruit)) return "";
            var item=ExactVariety(fruit,variety);
            string use=item==null?"":item.GrapeUse;
            return use=="T"?Lang.T("Table grape use"):use=="W"?Lang.T("Wine grape use"):
                use=="B"?Lang.T("Table and wine grape use"):"";
        }
        internal string SexFor(string fruit,string variety)
        {
            var item=ExactVariety(fruit,variety);
            return item==null?"":item.Sex;
        }
        internal bool ParthenocarpyFor(string fruit,string variety)
        {
            var item=ExactVariety(fruit,variety);
            return item!=null && item.Parthenocarpic;
        }
        internal bool IsMalePollinator(string fruit,string variety)
        {
            string canonical;
            Suggestion item;
            return !String.IsNullOrWhiteSpace(fruit) && !String.IsNullOrWhiteSpace(variety) &&
                species.TryGetValue(Fold(fruit),out canonical) &&
                index.TryGetValue(canonical+"/V/"+Fold(variety),out item) && item!=null && item.MalePollinator;
        }
        internal bool IsMalePollinator(Tree plant)
        {
            return plant!=null && IsMalePollinator(plant.Species,plant.Variety);
        }
        public bool Matches(Tree t,string text)
        {
            if(String.IsNullOrWhiteSpace(text) || t.Matches(text)) return true;
            string spec;
            var tokens=new List<string>{Fold(t.Species),Fold(t.Variety),Fold(t.Rootstock),Fold(t.Location),t.Year,Fold(t.Status)};
            if(Lang.Translated) {
                tokens.Add(Fold(Lang.Status(t.Status)));
                tokens.Add(Fold(Lang.Variety(t.Variety)));
            }
            tokens.Add(Fold(RootstockLabel(t.Species,t.Rootstock)));
            if(species.TryGetValue(tokens[0],out spec)) {
                var keys=choices.First(x=>x.Name==spec).Keys;
                if(flatNames.ContainsKey(spec) && FruitShape(t.Species,t.Variety)!="F")
                    keys=keys.Where(k=>!flatSpecies.ContainsKey(k));
                tokens.AddRange(keys);
                Suggestion item;
                if(index.TryGetValue(spec+"/V/"+tokens[1],out item) && item!=null) tokens.AddRange((item.SameCultivar??item).Keys);
                if(extraSearchNames.TryGetValue(spec+"/V/"+t.Variety,out item)) tokens.AddRange(item.Keys);
                if(historical.TryGetValue(spec+"/V/"+t.Variety,out item)) tokens.AddRange(item.Keys);
                if(index.TryGetValue(spec+"/R/"+tokens[2],out item) && item!=null) tokens.AddRange(item.Keys);
            }
            var terms=text.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Select(Fold).Where(q=>q.Length>0).ToArray();
            string notes=null;
            return terms.Length!=0 && terms.All(q=>tokens.Any(tk=>tk.Contains(q)) ||
                (notes??(notes=t.SearchNotes())).Contains(q));
        }
    }

    static class Library
    {
        public static readonly int[] Earlier={2018,2014,2010,1928};
        public static string Title(int year) {
            if(year==202202) return "Trsni izbor (2022) · Priloga 2";
            return year==1928?"Sadni izbor za Slovenijo v besedi in sliki (1928)":"Sadni izbor za Slovenijo "+year;
        }
        public static string HistoricalBook(string baseDirectory)
        {
            return Path.Combine(baseDirectory,"references","Praktični sadjar - Martin Humek (1923).pdf");
        }
        public static string Document(int year,string baseDirectory)
        {
            string file;
            switch(year) {
                case 1923: return HistoricalBook(baseDirectory);
                case 1928: case 2010: case 2014: case 2018: file="Sadni izbor "+year+".pdf"; break;
                case 202202: file="Trsni izbor 2022.pdf"; break;
                case 2022: file="Sadni_izbor_2022.pdf"; break;
                case 2026: file="Sadni-izbor-2026_koncna-elektronska-oblika.pdf"; break;
                default: throw new ArgumentOutOfRangeException("year");
            }
            return Path.Combine(baseDirectory,"references",file);
        }
    }
}
