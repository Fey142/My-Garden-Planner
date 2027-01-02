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
        public System.Windows.Media.ImageSource VegetableIcon { get; set; }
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
        internal readonly List<string> VerifiedIdentityAliases=new List<string>();
        internal void LinkDisplay(Suggestion primary)
        {
            SameCultivar=primary;
            if(primary.Name!=Name)primary.RelatedNames.Add(Name);
            primary.Add(Name);
            foreach(string alias in aliases)primary.Add(alias);
            foreach(string token in keys)if(!primary.keys.Contains(token))primary.keys.Add(token);
            primary.Selection |= Selection; primary.Priority = Math.Min(primary.Priority,Priority);
            if(!String.IsNullOrEmpty(SexSource)) primary.RecordSex(Sex,SexSource);
            if(Parthenocarpic) primary.RecordParthenocarpy(ParthenocarpySource);
            primary.MalePollinator |= MalePollinator;
            if(primary.Shape=="") primary.Shape=Shape;
            if(primary.GrapeUse=="") { primary.GrapeUse=GrapeUse; primary.GrapeUseSource=GrapeUseSource; }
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
            if(localizedAliases==null || !localizedAliases.TryGetValue(Lang.Code,out labels)) labels="";
            var seen=new HashSet<string>{Catalog.Fold(DisplayName)};
            return String.Join(" · ",labels.Split(new[]{" · "},StringSplitOptions.RemoveEmptyEntries)
                .Concat(RelatedNames).Concat(VerifiedIdentityAliases)
                .Where(a=>!String.IsNullOrWhiteSpace(a) && seen.Add(Catalog.Fold(a))));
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
                // Verified final cultivar-identity audit, 2027-01-02; source keys retained.
                new[]{"Pear","Avranška","avranška"},
                new[]{"Pear","Rjavka","rjavka"},
                new[]{"Pear","Vinska moštnica","vinska moštnica"},
                new[]{"Pear","Zimska dekanka","zimska dekanka"},
                new[]{"Apple","Carjevič","Rdeči mašancgar"},
                new[]{"Apple","Jonatan","Jonathan"},
                new[]{"Apple","Kanadska reneta","Kanadka"},
                new[]{"Apple","Renoirciv","Rene"},
                new[]{"Apple","UEB 32642","Opal"},
                new[]{"Pear","Kleržo","clairgeau"},
                new[]{"Pear","Hardijeva","Gellertovka"},
                new[]{"Pear","Hardijeva","Hardyjeva maslenka"},
                new[]{"Pear","Hardijeva","gellertova maslenka"},
                new[]{"Pear","Klapova","Klappovka"},
                new[]{"Pear","Klapova","klapovka"},
                new[]{"Pear","Pastorjeva","Pastorjevka"},
                new[]{"Pear","Pastorjeva","pastorovka"},
                new[]{"Pear","Boskova steklenka","Boskovka"},
                new[]{"Pear","Lukasova","Alexander Lucas"},
                new[]{"Pear","Lukasova","Aleksander Lukas"},
                new[]{"Pear","Viljamovka","williamovka"},
                new[]{"Pomegranate","Barski Slatki","Slatki barski"},
                new[]{"Pomegranate","Sladun","Crveni sladun"},
                new[]{"Pomegranate","Sladun","Hercegovački sladun"},
                new[]{"Pomegranate","Karaderviš","Crni zuban"},
                new[]{"Pomegranate","Afganski","Russian 26"},
                new[]{"Date","Sayer","Shamran"},
                new[]{"Cherry","Napoleonova","Napoleon"},
                new[]{"Cherry","Napoleonova","Royal Ann"},
                new[]{"Lime","Key Lime","West Indian"},
                new[]{"Lime","Persian","Persian Lime"},
                new[]{"Hazelnut","Gunslebener Zellernuss","Gunslebenska"},
                new[]{"Hazelnut","Gunslebener Zellernuss","Gunslebenski zellerski"},
                new[]{"Hazelnut","Fercoril-Corabel","Fercoril"},
                new[]{"Hazelnut","Unito 119","Križanec št. 119"},
                new[]{"Cherry","Kordia","Techlovicka II"},
                new[]{"Cherry","Denisenova rumena","Donissens Gelbe Knorpelkirsche"},
                new[]{"Plum","Zelena renkloda","Reine Claude Dorée"},
                new[]{"Plum","Zelena renkloda","Reine Claude Verte"},
                new[]{"Plum","Wangenheims Fruhzwetsche","Wangenheims Frühzwetschge"},
                new[]{"Plum","Kirke","Kirke's Blue"},
                new[]{"Plum","Bühlska rana češplja","Bühler Frühzwetschge"},
                new[]{"Plum","Bühlska rana češplja","Quetsche de Buhl"},
                new[]{"Plum","Victoria","Viktorija"},
                new[]{"Apple","Ananasova reneta","Ananasrenette"},
                new[]{"Apple","Londonski peping","London Pippin"},
                new[]{"Apple","Polka","Trajan"},
                new[]{"Apple","Telamon","Waltz"},
                new[]{"Apple","Boskopski kosmač","Belle de Boskoop"},
                new[]{"Apple","Boskopski kosmač","Schone van Boskoop"},
                new[]{"Pear","Beurré d'Anjou","Anjou"},
                new[]{"Apple","Cellini","Čellini"},
                new[]{"Apple","Ribston Pippin","ribstonov peping"},
                new[]{"Pear","Beurré d'Hardenpont","Hardenpontova maslenka"},
                new[]{"Pear","Josephine de Malines","Josephine von Mecheln"},
                new[]{"Pear","Josephine de Malines","Josipina Mechelnska"},
                new[]{"Pear","Nouveau Poiteau","poiteau"},
                new[]{"Pear","Winter Nelis","zimska nelisovka"},
                new[]{"Pear","Winter Nelis","nelisovka"},
                new[]{"Pear","Magdalenka","zelena Magdalenka"},
                new[]{"Pear","komtesa pariška","parižanka"},
                new[]{"Pear","Le Lectier","Lektierovka"},
                new[]{"Pear","Napoleonova maslenka","napoleonovka"},
                new[]{"Pear","Dielova maslenka","dielovka"},
                new[]{"Pear","Salzburška","Salcburška"},
                new[]{"Pear","Salzburška","solnograška"},
                new[]{"Apple","Baumanova reneta","Baumannova reneta"},
                new[]{"Apple","Blenheim Orange","Blenheimska reneta"},
                new[]{"Apple","Blenheim Orange","Blenheimska zlata reneta"},
                new[]{"Apple","Blenheim Orange","Goldrenette von Blenheim"},
                new[]{"Apple","Aderslebenski kalvil","Adersleberski kalvil"},
                new[]{"Apple","Transparente de Croncels","Krončelsko jabolko"},
                new[]{"Apple","Grafenštajnc","Grafensteinc"},
                new[]{"Apple","Grafenštajnc","Grafenšteinc"},
                new[]{"Apple","Grafenštajnc","grafenšteinec"},
                new[]{"Apple","Grafenštajnc","gravensteinsko jabolko"},
                new[]{"Apple","Koksova oranžna reneta","Coxova oranževka"},
                new[]{"Apple","Koksova oranžna reneta","Koksova oranževka"},
                new[]{"Fig","Panachée","Panasce"},
                new[]{"Apple","Rosa del Caldaro","Rosa Mantovana"},
                new[]{"Apple","Zuccalmaglio reneta","Von Zuccalmaglios Renette"},
                new[]{"Apple","Landsberger Renette","Landsberška reneta"},
                new[]{"Peach","bela Magdalena","Madeleine Blanche"},
                new[]{"Orange","Macetera","Blanca Macetera"},
                new[]{"Apple","Jakob lebel","Jakob Lebel"},
                new[]{"Apple","Prinčevo jabolko","prinčevo jabolko"},
                new[]{"Pear","Anžulemka","angoulemka"},
                new[]{"Pear","Anžulemka","anžulemka"},
                new[]{"Pear","Olivier de Serres","olivier des serres"},
                new[]{"Apple","Rumeni Richard","Rumeni Rihard"},
                new[]{"Apple","Štajerski mošancelj","štajerski mašancgar"},
                new[]{"Pear","Društvenka","društvena dekanka"},
                new[]{"Pear","Društvenka","društvenka"},
                new[]{"Pear","Merodova maslenka","Doppelte Philippsbirne"},
                new[]{"Apple","Angleška špitalska reneta","angleška bolniška reneta"},
                new[]{"Lemon","Continella","Continella L.A.C."},
                new[]{"Gooseberry","Bela triumf","Bela triumph"},
                new[]{"Red currant","Honghton castle","Houghton Castle"},
                new[]{"Red currant","Fayov rodovitni","Faysov novi rdeči"},
                new[]{"Red currant","Rdeči versaillski ribez","Versaillaise rouge"},
                new[]{"Apple","koks pomona","Cox pomona"},
                new[]{"Apple","Kludijevo jesensko jabolko","Kludijev jesenski kalvil"},
                new[]{"Apple","kraljevo jabolko","Queen"},
                new[]{"Apple","Mankovo jabolko","Manks Codlin"},
                new[]{"Apple","škrlatasti kuzinot","škrlatni kuzinot"},
                new[]{"Pear","Blumenbachova maslenka","blumenbachovka"},
                new[]{"Pear","olivierka","Olivijerka"},
                new[]{"Pear","charneuska","Köstliche von Charneux"},
                new[]{"Pear","charneuska","šarnajska"},
                new[]{"Apple","Charlamovsky","Charlamowsky"},
                new[]{"Apple","Charlamovsky","Charlomovsky"},
                new[]{"Apple","Charlamovsky","Duchess of Oldenburg"},
                new[]{"White currant","Beli hollandski ribez","Holandski beli"},
                new[]{"Red currant","Rdeči hollandski ribez","Veliki rdeči holandski"},
                new[]{"Gooseberry","Rdeča triumf","Rdeča triumph"},
                new[]{"Gooseberry","Rdeča triumf","Whinham’s Industry"},
                new[]{"Apple","Lanes princ Albert","Lane's Prince Albert"},
                new[]{"Cherry","Waterloo","Seabright"},
                new[]{"Cornelian cherry","Łukianowskij","Lukyanovsky"},
                new[]{"Blueberry","Elliott","Elliot"},
                new[]{"Apple","Pisani kardinal","Kardinal"},
                new[]{"Apple","Kaselska reneta","Große Kasseler Renette"},
                new[]{"Apple","Kaselska reneta","kaselska reneta"},
                new[]{"Apple","Kaselska reneta","Velika kaselska reneta"},
                new[]{"Apple","Bojkovo jabolko","Boikovo jabolko"},
                new[]{"Apple","Damasonski kosmač","Damasonov kosmač"},
                new[]{"Apple","Zeleni štetinec","Grüner Stettiner"},
                new[]{"Apple","beli astrahan","Beli astrakan"},
                new[]{"Apple","beli astrahan","Vit Astrakan"},
                new[]{"Apple","Rdeči astrahan","rdeči astrahan"},
                new[]{"Apple","Rdeči astrahan","Rdeči astrakan"},
                new[]{"Apple","Rdeči astrahan","Red Astrachan"},
                new[]{"Apple","Beli zimski kalvil","beli zimski kalvil"},
                new[]{"Apple","Beli zimski kalvil","Calvilla Bianca"},
                new[]{"Apple","Beli zimski kalvil","Calville Blanc d'Hiver"},
                new[]{"Apple","Zlata parmena","zimska zlata parmena"},
                new[]{"Apple","Zlata parmena","zlata parmena"},
                new[]{"Walnut","Parisienne","Pariški oreh"},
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
            // Evidence-backed names from the final identity audit. Never treat a comparator
            // in a patent as its denomination, and never remap a competing catalog identity.
            foreach(var alias in new[]{
                new[]{"Raspberry","Clarita","BT RASTWO","RASP_CLARITA_PAT","Diego Ioriatti, Plant named BT RASTWO, USPP33447 (2021) · https://patents.justia.com/patent/PP33447"},
                new[]{"Raspberry","Amira","BP1","RASP_BP1_PAT","Maria Maddalena Grisenti, Variety of Rubus plant named BP1, USPP22459 (2012) · https://patents.google.com/patent/USPP22459P3/en"},
                new[]{"Raspberry","Himbo Top","Rafzaqu","RAFZAQU-USPP19512","Peter Hauenstein, US plant patent, Raspberry plant named Rafzaqu · https://patents.google.com/patent/USPP19512P3/en"},
                new[]{"Blueberry","Megas Blue","OBF0604","BB175_MEG","Canadian Food Inspection Agency, Canadian plant breeders rights report OBF0604 (MegasBlue) (2019/2023) · https://active.inspection.gc.ca/english/plaveg/pbrpov/cropreport/bl/app00009564e.shtml"},
                new[]{"Lemon","Lemox","C3869","LEMOX_PP17520","Reforgiato Recupero, Russo, Recupero; USPTO, Yellow Star Seedless, USPP17520 (2007) · https://patents.justia.com/patent/PP17520"},
                new[]{"Lemon","Lemox","Yellow Star Seedless","LEMOX_PP17520","Reforgiato Recupero, Russo, Recupero; USPTO, Yellow Star Seedless, USPP17520 (2007) · https://patents.justia.com/patent/PP17520"},
                new[]{"Mulberry","Bal Dut","Arapgir Beyazı","M097-TTSM-2023-DUT","Türkiye Tarım ve Orman Bakanlığı, TTSM, 2023 fruit registration committee report: Arapgir Beyazı and İstanbul Dutu (2023) · https://www.tarimorman.gov.tr/BUGEM/TTSM/Belgeler/Yay%C4%B1nlar/Tescil%20Raporlar%C4%B1/2023/Meyve%20ve%20Asma%20T%C3%BCrleri/Meyve%20%20Tescil%20Raporu%202023%202.pdf#page=20"},
                new[]{"Mulberry","KAEM Beyazı","İstanbul Dutu","M097-TTSM-2023-DUT","Türkiye Tarım ve Orman Bakanlığı, TTSM, 2023 fruit registration committee report: Arapgir Beyazı and İstanbul Dutu (2023) · https://www.tarimorman.gov.tr/BUGEM/TTSM/Belgeler/Yay%C4%B1nlar/Tescil%20Raporlar%C4%B1/2023/Meyve%20ve%20Asma%20T%C3%BCrleri/Meyve%20%20Tescil%20Raporu%202023%202.pdf#page=20"},
                new[]{"Apricot","Pišeška marelica","Pišečka","MKGP-PRP-PISESKA","MKGP / cultivar maintainers and research institutions, PRP Slovenia 2007–2013, Annex 9; local and traditional cultivars (PRP 2007–2013) · https://www.gov.si/assets/ministrstva/MKGP/PROJEKTI/SKUPNA-KMETIJSKA-POLITIKA/PRP-2007-2013/Programski-dokumenti-in-spremembe/3-sprememba/Priloga_9_PRP_2007_-_2013_K.pdf"},
                new[]{"Sour cherry","Anglaise hâtive","May Duke","SOUR_HEDRICK","U. P. Hedrick, New York State Agricultural Experiment Station, The Cherries of New York (1915) · https://www.gutenberg.org/cache/epub/46327/pg46327-images.html"},
                new[]{"Raspberry","Zeva","Zeva Remontante","RASP_ZEVA_GRIN","USDA-ARS NCGR, GRIN PI553472, Zeva Remontante (1963 introduction) · https://npgsweb.ars-grin.gov/gringlobal/accessiondetail?id=1448444"},
                new[]{"Raspberry","Zeva","Zeva Herbsternte","RASP_ZEVA_GRIN","USDA-ARS NCGR, GRIN PI553472, Zeva Remontante (1963 introduction) · https://npgsweb.ars-grin.gov/gringlobal/accessiondetail?id=1448444"},
                new[]{"Blackberry","Oregon Thornless","Evergreen Thornless","BLACK_OREGON_GRIN","USDA-ARS NCGR, Evergreen Thornless (Oregon) PI553651 () · https://npgsweb.ars-grin.gov/gringlobal/accessiondetail?id=1448623"},
                new[]{"Blackberry","Oregon Thornless","Thornless Evergreen","BLACK_OREGON_GRIN","USDA-ARS NCGR, Evergreen Thornless (Oregon) PI553651 () · https://npgsweb.ars-grin.gov/gringlobal/accessiondetail?id=1448623"},
                new[]{"Table grape","Ranina","Bouvier","M097-RUSJAN2013-SI-GRAPE","Denis Rusjan, University of Ljubljana, Genetic and Phenotypic Diversity and Relations Between Grapevine Varieties: Slovenian Germplasm (2013) · https://doi.org/10.5772/51773"},
                new[]{"Apple","Rubinette","Rafzubin","M097-EU2023-2429-APPLE","European Commission, Official Journal of the European Union, Commission Delegated Regulation (EU) 2023/2429: marketing standards for apples, consolidated 4 October 2025 (2023/2025) · https://eur-lex.europa.eu/eli/reg_del/2023/2429/2025-10-04/eng"},
                new[]{"Table grape","Zeleni sauvignon","Sauvignonasse","M097-SI-APPENDIX2","Republika Slovenija, Pravno-informacijski sistem Republike Slovenije (PISRS), Priloga 2: Sorte vinske trte, ki se smejo saditi v posameznih vinorodnih okoliših, in njihovi sinonimi (Appendix 2) · https://pisrs.si/api/datoteke/integracije/358406863"},
                new[]{"Table grape","Bicane","Napoléon","M097-EU2789-1999-TABLE","European Commission, Commission Regulation (EC) No 2789/1999, marketing standard for table grapes, consolidated 1 June 2001 (1999/2001) · https://eur-lex.europa.eu/legal-content/EN/TXT/PDF/?uri=CELEX%3A01999R2789-20010601#page=8"},
                new[]{"Pear","Pera Spadona di Cesena","Scipiona","M097-ER2022-SCIPIONA","Regione Emilia-Romagna, Bollettino Ufficiale n337, determinazione 20459/2022, allegato24 SCIPIONA RER V057 (2022) · https://bur.regione.emilia-romagna.it/area-bollettini/bollettini-in-lavorazione/n-337-del-10-11-2022-parte-seconda.2022-11-09.6853529155/bollettino_view/%2B%2Bwidget%2B%2Bform.widgets.pdf_firmato/%40%40download#page=159"},
                new[]{"Goji","Big Lifeberry","SMNDBL","M369_BIG_PP31084","Timothy D. Wood / USPTO / Spring Meadow Nursery, Lycium plant named SMNLBBB, USPP31084P2 (2019) · https://patents.google.com/patent/USPP31084P2/en"},
                new[]{"Lime","Inerme","Sans épine","LIME_UNECE2024","United Nations Economic Commission for Europe, UNECE citrus fruit variety list ECE/CTCS/WP.7/2024/8 (official meeting document) (2024) · https://unece.org/sites/default/files/2024-09/ECE_CTCS_WP.7_2024_08R.pdf#page=6"},
                new[]{"Lime","Newell","Newell’s Thornless Key","LIME_UNECE2024","United Nations Economic Commission for Europe, UNECE citrus fruit variety list ECE/CTCS/WP.7/2024/8 (official meeting document) (2024) · https://unece.org/sites/default/files/2024-09/ECE_CTCS_WP.7_2024_08R.pdf#page=6"},
                new[]{"Lime","Yung","Mexican Thornless","LIME_UNECE2024","United Nations Economic Commission for Europe, UNECE citrus fruit variety list ECE/CTCS/WP.7/2024/8 (official meeting document) (2024) · https://unece.org/sites/default/files/2024-09/ECE_CTCS_WP.7_2024_08R.pdf#page=6"},
                new[]{"Lime","Yung","Spineless Mexican","LIME_UNECE2024","United Nations Economic Commission for Europe, UNECE citrus fruit variety list ECE/CTCS/WP.7/2024/8 (official meeting document) (2024) · https://unece.org/sites/default/files/2024-09/ECE_CTCS_WP.7_2024_08R.pdf#page=6"},
                new[]{"Lime","Yung","Thornless Mexican","LIME_UNECE2024","United Nations Economic Commission for Europe, UNECE citrus fruit variety list ECE/CTCS/WP.7/2024/8 (official meeting document) (2024) · https://unece.org/sites/default/files/2024-09/ECE_CTCS_WP.7_2024_08R.pdf#page=6"},
                new[]{"Plum","Malling Elizabeth","p7-38","CPVO_MALLING2020_R405","CPVO, Official Gazette of the Community Plant Variety Office issue 3/2020 (2020-06-15) · https://cpvo.europa.eu/sites/default/files/documents/gazette202003.pdf#page=63"},
                new[]{"Plum","Malling Elizabeth","Malling Early","CPVO_MALLING2020_R405","CPVO, Official Gazette of the Community Plant Variety Office issue 3/2020 (2020-06-15) · https://cpvo.europa.eu/sites/default/files/documents/gazette202003.pdf#page=63"},
                new[]{"Cornelian cherry","Łukianowskij","Lukianivskyi","UKR_REGISTER2018_R438","Ukrainian competent authority, State Register of Plant Varieties Suitable for Dissemination in Ukraine, 2018 (2018) · https://www.rivneprod.gov.ua/wp-content/uploads/2019/05/Derzhavnyj-reyestr-sortiv-roslyn-prydatnyh-dlya-poshyrennya-v-Ukrayini-na-2018-rik.pdf#page=394"},
                new[]{"Chestnut","Bouche rouge","Marron de Vesseaux","CAES_CHESTNUT2022_R455","Sandra L. Anagnostakis, Connecticut Agricultural Experiment Station, Named chestnut cultivars 2022 (2022) · https://portal.ct.gov/-/media/CAES/DOCUMENTS/Biographies/Anagnostakis/CULTIVARS-OF-CHESTNUT.pdf?la=en"},
                new[]{"Chestnut","Marron de Lyon","Dorée de Lyon","CAES_CHESTNUT2022_R455","Sandra L. Anagnostakis, Connecticut Agricultural Experiment Station, Named chestnut cultivars 2022 (2022) · https://portal.ct.gov/-/media/CAES/DOCUMENTS/Biographies/Anagnostakis/CULTIVARS-OF-CHESTNUT.pdf?la=en"},
                new[]{"Strawberry","Klodia","CIVH725","USPP35594_R470","Michelangelo Leis; USPTO, Strawberry plant named CIVH725, U.S. plant patent PP35594 (2024) · https://patents.justia.com/patent/PP35594"},
                new[]{"Strawberry","Tardive de Léopold","Späte aus Leopoldshall","BSA_STRAW2020_R471","Bundessortenamt, Germany, Gesamtliste der Obstsorten Erdbeere, Oktober 2020 (2020) · https://www.bundessortenamt.de/bsa/media/Files/Obstliste/GLO_EDB_215.pdf"},
                new[]{"Peach","Extreme 436","PRO436","EROCM2021_PRO436_R475","Regione Emilia-Romagna, OCM stone-fruit variety exceptions list 2021 (2021) · https://bur.regione.emilia-romagna.it/area-bollettini/bollettini-in-lavorazione/n-22-del-28-01-2021-parte-seconda.2021-01-27.0660767364/reg-ue-n-1308-2013-regolamenti-ue-nn-2017-891-e-2017-892-approvazione-ai-sensi-della-delibera-di-giunta-regionale-n-132-2019-degli-elenchi-annuali-delle-varieta-di-drupacee-e-pomacee-utilizzabili-in-deroga-alla-certificazione-nazionale-volontaria-per-la/elenco-varieta-drupacee-in-der.2021-01-27.1611752109#page=3"},
                new[]{"Mandarin","IVIA TRI-703","Aitana","MAN_MAPA2019_APPROVED","Ministerio de Agricultura, Pesca y Alimentación, Boletín del Registro de Variedades Protegidas 4/2019 (2019) · https://www.mapa.gob.es/ministerio/pags/Biblioteca/Revistas/pdf_RVP/BOL-RVProtegidas-4-2019.pdf#page=10"},
                new[]{"Mandarin","IVIA TRI-705","Altea","MAN_MAPA2019_APPROVED","Ministerio de Agricultura, Pesca y Alimentación, Boletín del Registro de Variedades Protegidas 4/2019 (2019) · https://www.mapa.gob.es/ministerio/pags/Biblioteca/Revistas/pdf_RVP/BOL-RVProtegidas-4-2019.pdf#page=10"},
                new[]{"Mandarin","IVIA TRI-707","Vera","MAN_MAPA2019_APPROVED","Ministerio de Agricultura, Pesca y Alimentación, Boletín del Registro de Variedades Protegidas 4/2019 (2019) · https://www.mapa.gob.es/ministerio/pags/Biblioteca/Revistas/pdf_RVP/BOL-RVProtegidas-4-2019.pdf#page=10"},
                new[]{"Mandarin","IVIA TRI-752","Tardana","MAN_MAPA2021_TARDANA","Ministerio de Agricultura, Pesca y Alimentación, Boletín del Registro de Variedades Protegidas 5/2021 (2021) · https://www.mapa.gob.es/ministerio/pags/Biblioteca/Revistas/pdf_RVP/RVP-5-2021.pdf#page=10"},
                new[]{"Mandarin","Clemenrubí","PRI 23","MAN_UNECE2024","UNECE, UNECE citrus fruit variety list ECE/CTCS/WP.7/GE.1/2024/6 (2024) · https://unece.org/sites/default/files/2024-03/ECE_CTCS_WP.7_GE.1_2024_06E.pdf#page=16"},
                new[]{"Mandarin","Clemenrubí","AVASA PRI 23","MAN_UNECE2024","UNECE, UNECE citrus fruit variety list ECE/CTCS/WP.7/GE.1/2024/6 (2024) · https://unece.org/sites/default/files/2024-03/ECE_CTCS_WP.7_GE.1_2024_06E.pdf#page=16"},
                new[]{"Mandarin","Nules","Clemenules","MAN_UNECE2024","UNECE, UNECE citrus fruit variety list ECE/CTCS/WP.7/GE.1/2024/6 (2024) · https://unece.org/sites/default/files/2024-03/ECE_CTCS_WP.7_GE.1_2024_06E.pdf#page=16"},
                new[]{"Mandarin","Algerian","Fina","MAN_UNECE2024","UNECE, UNECE citrus fruit variety list ECE/CTCS/WP.7/GE.1/2024/6 (2024) · https://unece.org/sites/default/files/2024-03/ECE_CTCS_WP.7_GE.1_2024_06E.pdf#page=16"},
                new[]{"Mandarin","Ueno","Ueno Wase","M197_UENO","Japan MAFF, Ueno Wase registration 915 (上野早生) (1985 registration) · https://www.hinshu2.maff.go.jp/vips/cmm/apCMM112.aspx?LANGUAGE=Japanese&TOUROKU_NO=915"},
                new[]{"Elderberry","Black Lace","Eva","ELD_EVA2005","Horticulture Research International, East Malling, Sambucus plant named Eva USPP15575 (2005) · https://patents.google.com/patent/USPP15575P2/en"},
                new[]{"Elderberry","Black Lace","595-35","ELD_EVA2005","Horticulture Research International, East Malling, Sambucus plant named Eva USPP15575 (2005) · https://patents.google.com/patent/USPP15575P2/en"},
                new[]{"Avocado","Carmen","Mendez No. 1","USPP11173_CARMEN","Carlos Mendez Vega, US patent, Avocado tree named Mendez No. 1 (2000) · https://patents.google.com/patent/USPP11173P/en"},
                new[]{"Avocado","Carmen","Carmen Hass","USPP11173_CARMEN","Carlos Mendez Vega, US patent, Avocado tree named Mendez No. 1 (2000) · https://patents.google.com/patent/USPP11173P/en"},
                new[]{"Pomegranate","Šerbetlija","Šerbetaš","FBIH_POM_REGISTER","Federal Institute of Agriculture, Consolidated approved fruit cultivar list, Federation of Bosnia and Herzegovina (Consolidated official list) · https://faz.ba/wp-content/uploads/2023/03/Sortna-lista-FBiH.pdf#page=149"},
                new[]{"Guava","Cortibel Lisa Grande","LG","INCAPER2024GUAVA","Incaper; Espírito Santo, Brazil, Tecnologias para produção de goiaba, 2ª edição; capítulo 3: Melhoramento Genético, Botânica e Variedades de Goiabeira (2024) · https://biblioteca.incaper.es.gov.br/digital/bitstream/item/4971/1/Livro-tecnologias-producao-goiaba-2a-edicao-2024-Incaper.pdf"},
                new[]{"Jambolan","CISH J-42","IC0587714","P602J","A.K. Singh, Anju Bajpai, H. Ravishankar, ICAR-CISH, Seedless jamun fruits (2014) · https://epubs.icar.org.in/index.php/IndHort/article/download/90098/36783/231207#page=1"},
                new[]{"Jambolan","CISH J-42","INGR11024","P602J","A.K. Singh, Anju Bajpai, H. Ravishankar, ICAR-CISH, Seedless jamun fruits (2014) · https://epubs.icar.org.in/index.php/IndHort/article/download/90098/36783/231207#page=1"},
                new[]{"Longan","Diamond River","Petch Sakorn","LONG_UF2026","University of Florida IFAS, Longan Growing in the Florida Home Landscape MG049 (2026) · https://ask.ifas.ufl.edu/publication/MG049/pdf#page=8"},
                new[]{"Lychee","Wai Chee","Kim Cheng","LYC_FAO2002","C. M. Menzel / FAO, Lychee production in the Asia-Pacific region, Chapter 4 (2002) · https://www.fao.org/4/AC681E/ac681e06.htm"},
                new[]{"Raspberry","Rubaca","Niniane","LOCAL-2010-P63","Strokovna skupina za sadjarstvo, Sadni izbor za Slovenijo 2010 (2010) · "},
                new[]{"Strawberry tree","Bocarm","Mercurius","ARB_BOCARM_PBR","Plantipp, representative of breeder Wandrille de Thomassin, Mercurius ('Bocarm') EU 67455 (undated) · https://plantipp.eu/uk/varieties/arbutus-unedo-mercurius-bocarmpbr"},
                new[]{"Avocado","Wurtz","Minicado","AV182_UCR","University of California Riverside, Avocado Variety Collection (n.d.) · https://avocado.ucr.edu/variety-list"},
                new[]{"Avocado","Wurtz","Littlecado","AV182_UCR","University of California Riverside, Avocado Variety Collection (n.d.) · https://avocado.ucr.edu/variety-list"},
                new[]{"Saskatoon","Greatberry Aroma","KOJUAAGA","SASK_GREAT_AROMA","Greatberry / Koju, clone propagator, Greatberry Aroma / KOJUAAGA (undated) · https://www.greatberry.de/en/varieties/greatberry-aroma/"},
                new[]{"Pistachio","Napoletana","Bianca","IT72-528","CREA / Carlo Fideghelli (coord.), Atlante dei fruttiferi autoctoni italiani III – Napoletana (2017) · https://www.crea.gov.it/documents/70419/0/VOLUME_3%2B%281%29fruttiferi.pdf/bd035a9a-134b-358c-d579-f2f3325df216?download=true&t=1602505032824&version=1.0#page=528"},
                new[]{"Peach","Royal Glory","Zaifer","PC128_ROY","Royal Horticultural Society, Royal Glory Zaifer (Online) · https://www.rhs.org.uk/plants/524675/prunus-persica-var-persica-royal-glory-zaifer-f/details"},
                new[]{"Hazelnut","Merveille de Bollwiller","Hall's Giant","HZ102_SI115","National expert group, Sadni izbor za Slovenijo 2026 (2026) · "},
                new[]{"Hazelnut","Merveille de Bollwiller","Hallesche Riesen","HZ102_SI115","National expert group, Sadni izbor za Slovenijo 2026 (2026) · "},
                new[]{"Hazelnut","Merveille de Bollwiller","Wunder aus Bollwiller","HZ102_SI115","National expert group, Sadni izbor za Slovenijo 2026 (2026) · "},
                new[]{"Hazelnut","Merveille de Bollwiller","Halska leska","HZ102_SI115","National expert group, Sadni izbor za Slovenijo 2026 (2026) · "},
                new[]{"Strawberry","Onebor","Marmolada","LOCAL-2010-P59","Strokovna skupina za sadjarstvo, Slovenija, Sadni izbor za Slovenijo 2010 (2010) · https://sadjarstvo.javnesluzbe.si/wp-content/uploads/2018/12/Sadni-izbor-za-Slovenijo-2010.pdf#page=59"},
                new[]{"Nectarine","Supercrimson","Zairupe","LOCAL-2010-P42","Strokovna skupina za sadjarstvo, Sadni izbor za Slovenijo 2010 (2010) · https://sadjarstvo.javnesluzbe.si/wp-content/uploads/2018/12/Sadni-izbor-za-Slovenijo-2010.pdf#page=42"},
                new[]{"Cherry plum","Desertnaya","Nikitskaya Krasnaya 804","CP88_desertnaya_nikitskaya_krasnaya_804_konservnaya_804_desertnaya_konservnaya","VNIISPK; named originator profiles, Алыча — Десертная (undated) · https://vniispk.ru/varieties/desertnaya-nikitskaya-krasnaya-804-konservnaya-804-desertnaya-konservnaya"},
                new[]{"Cherry plum","Desertnaya","Konservnaya 804","CP88_desertnaya_nikitskaya_krasnaya_804_konservnaya_804_desertnaya_konservnaya","VNIISPK; named originator profiles, Алыча — Десертная (undated) · https://vniispk.ru/varieties/desertnaya-nikitskaya-krasnaya-804-konservnaya-804-desertnaya-konservnaya"},
                new[]{"Cherry plum","Desertnaya","Desertnaya Konservnaya","CP88_desertnaya_nikitskaya_krasnaya_804_konservnaya_804_desertnaya_konservnaya","VNIISPK; named originator profiles, Алыча — Десертная (undated) · https://vniispk.ru/varieties/desertnaya-nikitskaya-krasnaya-804-konservnaya-804-desertnaya-konservnaya"},
                new[]{"Cherry plum","Iyulskaya Roza","Iyunskaia Roza","CP87_iulskaya_roza_iunskaya_roza_kometa_rannyaya","VNIISPK, Russian Research Institute of Fruit Crop Breeding; named originator profiles, Алыча — Июльская Роза (undated) · https://vniispk.ru/varieties/iulskaya-roza-iunskaya-roza-kometa-rannyaya"},
                new[]{"Cherry plum","Iyulskaya Roza","Kometa Rannyaya","CP87_iulskaya_roza_iunskaya_roza_kometa_rannyaya","VNIISPK, Russian Research Institute of Fruit Crop Breeding; named originator profiles, Алыча — Июльская Роза (undated) · https://vniispk.ru/varieties/iulskaya-roza-iunskaya-roza-kometa-rannyaya"},
                new[]{"Cherry","Ferprime","Primulat","LOCAL-2010-P45","Strokovna skupina za sadjarstvo, Sadni izbor za Slovenijo 2010 (2010) · "},
                new[]{"Cherry","Kordia","Attika","CH80_BC","BC Fruit Growers Association, Cherry Varieties, BC Tree Fruit Production Guide (2026) · https://www.bctfpg.ca/varieties/cherry-varieties/"},
                new[]{"Cherry","Kordia","Attica","CH80_BC","BC Fruit Growers Association, Cherry Varieties, BC Tree Fruit Production Guide (2026) · https://www.bctfpg.ca/varieties/cherry-varieties/"},
                new[]{"Cherry","Magar","Garnet","LOCAL-2018-P74","Strokovna skupina za sadjarstvo, Sadni izbor za Slovenijo 2018 (2018) · "},
                new[]{"Olive","Cipressino","Frangivento","OL92_CI","Perri, Zelasco et al., CREA Rende, Il germoplasma olivicolo del campo collezione del CREA – Frangivento, synonym Cipressino (2022) · https://www.crea.gov.it/documents/70419/0/Il%2Bgermoplasma%2Bolivicolo%2Bdel%2BCampo%2BCollezione%2Bdel%2BCREA%2B%281%29.pdf/6e9a7bb6-cc6d-a35a-e954-7272d1f3317c?download=true&t=1664883198882&version=1.0#page=155"},
                new[]{"Table grape","Black Magic","Kodrjanka","VCR65-27","Vivai Cooperativi Rauscedo (Italian commercial cultivation guide), VCR Catalogue général des variétés et des clones à raisin de table – Black Magic (2021) · https://vivairauscedo.com/contributi/download/catalogo-fr-2021.pdf#page=27"},
                new[]{"Table grape","Black Magic","Codreanca","VCR65-27","Vivai Cooperativi Rauscedo (Italian commercial cultivation guide), VCR Catalogue général des variétés et des clones à raisin de table – Black Magic (2021) · https://vivairauscedo.com/contributi/download/catalogo-fr-2021.pdf#page=27"},
                new[]{"Table grape","Nero d'Avola","Calabrese","VCR67-61","Vivai Cooperativi Rauscedo, commercial cultivar and clonal technical profiles, VCR Catalogo generale 2020 – Nero d'Avola (2020) · https://vivairauscedo.com/contributi/download/catalogo-it-2020.pdf#page=61"},
                new[]{"Table grape","Pikolit","Piculit","KGZ15-88","Andreja Škvarč, Darja Marc, Davor Mrzlić; KGZS KGZ Nova Gorica / STS Vrhpolje, Stare primorske sorte vinske trte – Pikolit (2015) · https://www.kmetijskizavod-ng.si/mma/stare_primorske_sorte_koncnapdf/2023051108380257/#page=88"},
                new[]{"Table grape","Pikolit","Picolit","KGZ15-88","Andreja Škvarč, Darja Marc, Davor Mrzlić; KGZS KGZ Nova Gorica / STS Vrhpolje, Stare primorske sorte vinske trte – Pikolit (2015) · https://www.kmetijskizavod-ng.si/mma/stare_primorske_sorte_koncnapdf/2023051108380257/#page=88"},
                new[]{"Table grape","Pikolit","Piccolit","KGZ15-88","Andreja Škvarč, Darja Marc, Davor Mrzlić; KGZS KGZ Nova Gorica / STS Vrhpolje, Stare primorske sorte vinske trte – Pikolit (2015) · https://www.kmetijskizavod-ng.si/mma/stare_primorske_sorte_koncnapdf/2023051108380257/#page=88"},
                new[]{"Table grape","Primitivo","Zinfandel","VCR67-146","Vivai Cooperativi Rauscedo, commercial cultivar and clonal technical profiles, VCR Catalogo generale 2020 – Primitivo (2020) · https://vivairauscedo.com/contributi/download/catalogo-it-2020.pdf#page=146"},
                new[]{"Table grape","Regina","Dattier de Beyrouth","VCR65-31","Vivai Cooperativi Rauscedo (Italian commercial cultivation guide), VCR Catalogue général des variétés et des clones à raisin de table – Regina (2021) · https://vivairauscedo.com/contributi/download/catalogo-fr-2021.pdf#page=31"},
                new[]{"Table grape","Ribier","Alphonse Lavallée","VCR65-24","Vivai Cooperativi Rauscedo (Italian commercial cultivation guide), VCR Catalogue général des variétés et des clones à raisin de table – Ribier (2021) · https://vivairauscedo.com/contributi/download/catalogo-fr-2021.pdf#page=24"},
                new[]{"Table grape","Sultanina","Thompson Seedless","VCR65-42","Vivai Cooperativi Rauscedo (Italian commercial cultivation guide), VCR Catalogue général des variétés et des clones à raisin de table – Sultanina (2021) · https://vivairauscedo.com/contributi/download/catalogo-fr-2021.pdf#page=42"},
                new[]{"Table grape","Sultanina","Kishmish blanc","VCR65-42","Vivai Cooperativi Rauscedo (Italian commercial cultivation guide), VCR Catalogue général des variétés et des clones à raisin de table – Sultanina (2021) · https://vivairauscedo.com/contributi/download/catalogo-fr-2021.pdf#page=42"},
                new[]{"Table grape","Vitovska grganja","Beli refošk","KGZ15-125","Andreja Škvarč, Darja Marc, Davor Mrzlić; KGZS KGZ Nova Gorica / STS Vrhpolje, Stare primorske sorte vinske trte – Vitovska grganja (2015) · https://www.kmetijskizavod-ng.si/mma/stare_primorske_sorte_koncnapdf/2023051108380257/#page=125"},
                new[]{"Table grape","Vitovska grganja","Grganja","KGZ15-125","Andreja Škvarč, Darja Marc, Davor Mrzlić; KGZS KGZ Nova Gorica / STS Vrhpolje, Stare primorske sorte vinske trte – Vitovska grganja (2015) · https://www.kmetijskizavod-ng.si/mma/stare_primorske_sorte_koncnapdf/2023051108380257/#page=125"},
                new[]{"Table grape","Vitovska grganja","Vitouska","KGZ15-125","Andreja Škvarč, Darja Marc, Davor Mrzlić; KGZS KGZ Nova Gorica / STS Vrhpolje, Stare primorske sorte vinske trte – Vitovska grganja (2015) · https://www.kmetijskizavod-ng.si/mma/stare_primorske_sorte_koncnapdf/2023051108380257/#page=125"},
                new[]{"Apple","BAY 3484","Baya Marisa","AP111_BAY","Bayerisches Obstzentrum original breeder, Baya Marisa, Bay3484 (Online) · https://www.bayoz.de/en/obstsorten/apfel-baya-marisa/"},
                new[]{"Goji","No. 1 Lifeberry","KOJULBN","koju-lifeberry-no1","Kordes Jungpflanzen, No. 1 Lifeberry (KOJULBN) · https://www.koju.de/en/LYCIUM-barbarum-No.1-Lifeberry-KOJULBN/2056.1"},
                new[]{"Red currant","Fayov rodovitni","Fay's New Red","currant-fay-burpee1883","Burpee's farm annual (1883), historical catalogue · https://www.flickr.com/photos/internetarchivebookimages/20323322109/"},
                new[]{"Red currant","Fayov rodovitni","Fay's Prolific","currant-fay-burpee1883","Burpee's farm annual (1883), historical catalogue · https://www.flickr.com/photos/internetarchivebookimages/20323322109/"},
                new[]{"Cherry","Thurn Taxis","Schneiderova","UKZUZ2019-SCHNEIDEROVA","ÚKZÚZ Czech Central Institute for Supervising and Testing in Agriculture, Věstník 3/2019 · https://ukzuz.gov.cz/public/portal/ukzuz/en/-a14379---6orbyVWV/vestnik-3-2019"},
                new[]{"Apple","Delorina","Harmonie","DELBARD-HARMONIE","Georges Delbard breeder/producer, Harmonie (Delorina) cultivar page; BSA 2020 confirms denomination · https://www.georgesdelbard.com/product/pommier-harmonie"},
                new[]{"Nectarine","Boreal","T 333-31","IRTA2021-NECTARINE-LATE","IRTA Setmana Fructícola 2021, trial cultivar descriptions · https://transferencia.irta.cat/wp-content/uploads/2021/10/CAT_setmana-fructi%CC%81cola-2021_baix.pdf#page=30"},
                new[]{"Nectarine","Kinolea","4052-15","IRTA2021-NECTARINE-LATE","IRTA Setmana Fructícola 2021, trial cultivar descriptions · https://transferencia.irta.cat/wp-content/uploads/2021/10/CAT_setmana-fructi%CC%81cola-2021_baix.pdf#page=30"},
                new[]{"Nectarine","Esmeralda","NJ 1055-10","IRTA2021-NECTARINE-LATE","IRTA Setmana Fructícola 2021, trial cultivar descriptions · https://transferencia.irta.cat/wp-content/uploads/2021/10/CAT_setmana-fructi%CC%81cola-2021_baix.pdf#page=30"},
                new[]{"Nectarine","Atanais","5661-26","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Matiss","5661-56","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Nefertiti","BN950-6","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Clariss","4052-22","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Canoppe","CN591-2","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Cookie","CN592-12","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Tintosa","CN239-49","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Copacabana","5709-11","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Garcima","N2-88","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Origami","TN344-52","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Tahiti","BN931-16","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Nectarine","Patagonia","T64-36","PSB2025-CATALOG-NECTARINE","PSB Producción Vegetal 2025 English breeder catalog, named nectarine and flat nectarine cultivars · https://psbproduccionvegetal.com/wp-content/uploads/2025/11/PSB-catalogo-60P-IN-Digital.pdf"},
                new[]{"Kousa dogwood","Galzam","Galilean","MT691-LCN","Lake County Nursery, LCN Selections, named cultivars. · https://www.lakecountynursery.com/our-plants/lcn-selections/"},
                new[]{"Feijoa","INIA-Fagro Isleña","FAS RN3VIII5","MT704-INIA2025","Dini et al. (2025), Uruguayan feijoa cultivars, Agrociencia Uruguay 29:e1806. · https://ainfo.inia.uy/digital/bitstream/item/18491/1/AGRO.2025.29.NE3.1806.pdf"},
                new[]{"Fig","Violette de Bordeaux","Negronne","MT730-BAUDP","Baud fig catalogue, cultivar list · https://www.fig-baud.com/figuiers.html"},
                new[]{"Mandarin","Minneola","Honeybell","MT771-UCR3340","University of California Riverside Citrus Variety Collection, CRC 3340 (Minneola) · https://citrusvariety.ucr.edu/crc3340"},
                new[]{"Apple","Renoirciv","Rene","MT793-SADNI2022","Renoirciv: SADNI2022 · https://www.gov.si/assets/ministrstva/MKGP/JAVNI-RAZPISI/2024/JR-mladi-kmeti-2024/Sadni_izbor_2022.pdf#page=28"},
                new[]{"Apple","Renoirciv","Renoir","MT793-SADNI2022","Renoirciv: SADNI2022 · https://www.gov.si/assets/ministrstva/MKGP/JAVNI-RAZPISI/2024/JR-mladi-kmeti-2024/Sadni_izbor_2022.pdf#page=28"},
                new[]{"Apple","Renoirciv","Civren","MT793-SADNI2022","Renoirciv: SADNI2022 · https://www.gov.si/assets/ministrstva/MKGP/JAVNI-RAZPISI/2024/JR-mladi-kmeti-2024/Sadni_izbor_2022.pdf#page=28"},
                new[]{"Apple","Reinette de Flandre","Reinette d'Osnabrück","MT800-ENRX2024","ENRX2024: cultivar records · https://www.enrx.fr/wp-content/uploads/2024/08/ENRX_BRP_A4_40p_VarietesFruitieres_WEB.pdf#page=14"},
                new[]{"Table grape","Cotton Candy","IFG Seven","PAT65-USPP23399P2","Original breeder patent disclosure, IFG Seven – US plant patent USPP23399P2 (2013) · https://patents.google.com/patent/USPP23399P2/en"},
                new[]{"Table grape","Sweet Sapphire","IFG Six","PAT65-USPP23531P3","Original breeder patent disclosure, IFG Six – US plant patent USPP23531P3 (2013) · https://patents.google.com/patent/USPP23531P3/en"},
                new[]{"Table grape","Sweet Globe","IFG Ten","PAT65-USPP24583P3","Original breeder patent disclosure, IFG Ten – US plant patent USPP24583P3 (2014) · https://patents.google.com/patent/USPP24583P3/en"},
                new[]{"Table grape","Allison","Sheegene-20","PAT65-USPP23125P2","Original breeder patent disclosure, Sheegene-20 – US plant patent USPP23125P2 (2012) · https://patents.google.com/patent/USPP23125P2/en"},
                new[]{"Table grape","Timpson","Sheegene-2","PAT65-USPP19912P2","Original breeder patent disclosure, Sheegene-2 – US plant patent USPP19912P2 (2009) · https://patents.google.com/patent/USPP19912P2/en"},
                new[]{"Table grape","Autumn Crisp","Sugrathirtyfive","PAT65-USPP20491P2","Original breeder patent disclosure, Sugrathirtyfive – US plant patent USPP20491P2 (2009) · https://patents.google.com/patent/USPP20491P2/en"},
                new[]{"Table grape","Sable Seedless","Sugrasixteen","PAT65-USPP11749P2","Original breeder patent disclosure, Sugrasixteen – US plant patent USPP11749P2 (2001) · https://patents.google.com/patent/USPP11749P2/en"},
                new[]{"Table grape","Scarlotta Seedless","Sugranineteen","PAT65-USPP14088P3","Original breeder patent disclosure, Sugranineteen – US plant patent USPP14088P3 (2003) · https://patents.google.com/patent/USPP14088P3/en"},
                new[]{"Table grape","Candy Snaps","IFG Twenty-one","GR178_CAND","David Cain / International Fruit Genetics, Grapevine IFG Twenty-one USPP26541P3 (2016) · https://patents.google.com/patent/USPP26541P3/en"},
                new[]{"Orange","Powell Navel","Powell Late Navel","ORANGE_POWELL_PAT","Original Australian cultivar patent, USPP6733 Powell Late Navel (1989) · https://patentimages.storage.googleapis.com/92/b2/cd/42617f7ed2e606/USPP6733.pdf"},
                new[]{"Mango","Calypso","B74","MANGOB74PATENT","Tony Whiley et al.; Queensland, Australia, Mango tree named ‘B74’ (2007) · https://patents.google.com/patent/USPP17770P3/en"},
                new[]{"Cherry","Sonata","Sumleta","CH80_SO","US plant patent USPP11378, Summerland breeder, Cherry tree named Sumleta (2000) · https://patents.google.com/patent/USPP11378P/en"},
                new[]{"Cherry","Sonata","13N-6-59","CH80_SO","US plant patent USPP11378, Summerland breeder, Cherry tree named Sumleta (2000) · https://patents.google.com/patent/USPP11378P/en"},
                new[]{"Table grape","Sweet Celebration","IFG 68-175","M097-USPP21664","David Cain, International Fruit Genetics, Grapevine IFG 68-175, USPP21664P3 (2011) · https://patents.google.com/patent/USPP21664P3/en"},
                new[]{"Table grape","ARRA Mystic Dream","ARRATHIRTYTWO","M097-USPP27533","Shachar Karniel, Agricultural Research and Development, Seedless table grape named ARRATHIRTYTWO, USPP27533P2 (2017) · https://patents.google.com/patent/USPP27533P2/en"},
                new[]{"Cherry","Sweet Aryana","PA1UNIBO","USPP25996","Stefano Lugli, Riccardo Correale, Michelangelo Grandi; US patent grant, Cherry tree named PA1UNIBO (2015, 20 Oct 2015) · https://patents.justia.com/patent/PP25996"},
                new[]{"Cherry","Sweet Lorenz","PA2UNIBO","USPP25982","Stefano Lugli, Riccardo Correale, Michelangelo Grandi; US patent grant, Cherry tree named PA2UNIBO (2015, 13 Oct 2015) · https://patents.justia.com/patent/PP25982"},
                new[]{"Cherry","Marysa","PA6UNIBO","USPP29677","Stefano Lugli, Riccardo Correale, Michelangelo Grandi; US patent grant, Cherry tree named PA6UNIBO (2018) · https://patents.justia.com/patent/PP29677"},
                new[]{"Cherry","Sweet Stephany","PA7UNIBO","USPP29765","Stefano Lugli, Riccardo Correale, Michelangelo Grandi; US patent grant, Cherry tree named PA7UNIBO (2018) · https://patentimages.storage.googleapis.com/c2/94/a2/9dece2051c9979/USPP29765.pdf#page=1"},
                new[]{"Cherry","Sentennial","SPC103","USPP26645-SPC103","William David Lane and Richard MacDonald; US plant patent grant, Prunus tree named SPC103 (2016) · https://patents.justia.com/patent/PP26645"},
                new[]{"Kiwi","Dorì","AC1536","USPTO_AC1536_R459","Guglielmo Costa, Raffaele Testolin, Guido Cipriani; US patent grant, US plant patent PP27060, Actinidia chinensis Planchon plant named AC1536 (2016) · https://patents.justia.com/patent/PP27060"},
                new[]{"Cranberry","Crimson Queen","NJS98-23","USPP18252_R478","Nicholi Vorsa / Rutgers University / USPTO, Cranberry variety NJS98-23, USPP18252P3 (2007) · https://patents.google.com/patent/USPP18252P3/en"},
                new[]{"Cranberry","Demoranville","NJS98-35","USPP18911_R478","Nicholi Vorsa / Rutgers University / USPTO, Cranberry variety NJS98-35, USPP18911P2 (2008) · https://patents.google.com/patent/USPP18911P2/en"},
                new[]{"Cranberry","Ruby Star","WI02-A4G-X1","USPP35108_R478","Eric Zeldin / Wisconsin Alumni Research Foundation / USPTO, Cranberry plant WI02-A4G-X1, USPP35108P3 (2023) · https://patents.google.com/patent/USPP35108P3/en"},
                new[]{"Tamarillo","Tango","Sweeten","USPP21299_TANGO_R483","Greg Pringle / Plant & Food Research / USPTO, Tamarillo plant named Sweeten, USPP21299P3 (2010) · https://patents.google.com/patent/USPP21299P3/en"},
                new[]{"Mandarin","Shasta Gold","TDE2","PAT_MAN_TDE2_15461","Roose and Williams, US Patent and Trademark Office, Mandarin hybrid tree named 'TDE2', US Plant Patent PP15461 (2005) · https://patents.google.com/patent/USPP15461P3/en"},
                new[]{"Mandarin","Tahoe Gold","TDE3","PAT_MAN_TDE3_15703","Roose and Williams, US Patent and Trademark Office, Mandarin hybrid tree named 'TDE3', US Plant Patent PP15703 (2005) · https://patents.google.com/patent/USPP15703P3/en"},
                new[]{"Mandarin","Yosemite Gold","TDE4","PAT_MAN_TDE4_16289","Roose and Williams, US Patent and Trademark Office, Mandarin hybrid tree named 'TDE4', US Plant Patent PP16289 (2006) · https://patents.google.com/patent/USPP16289P3/en"},
                new[]{"Avocado","GEM","3-29-5","AV182_GEM","University of California, Avocado tree 3-29-5 USPP14239 (2003) · https://patents.google.com/patent/USPP14239P3/en"},
                new[]{"Apple","Bonita","UEBI 406/1","FRESH-PATBONITA","Černý et al. (2018), Apple tree named UEBI 406/1, USPP29959P3 · https://patents.google.com/patent/USPP29959P3/en"},
                new[]{"Apple","Luna","UEB 3375/2","FRESH-PATLUNA","Tupý et al. (2005), Apple tree named UEB 3375/2, USPP16084P2 · https://patents.google.com/patent/USPP16084P2/en"},
            }) {
                List<Suggestion> options;
                string prefix=alias[0]+"/V";
                if(!groups.TryGetValue(prefix,out options))continue;
                var entry=options.FirstOrDefault(x=>x.Name==alias[1] && x.SameCultivar==null);
                if(entry==null)continue;
                string token=Fold(alias[2]), key=prefix+"/"+token;
                if(options.Any(x=>(x.SameCultivar??x)!=entry && x.Keys.Contains(token)))continue;
                Suggestion prior;
                if(index.TryGetValue(key,out prior) && (prior==null || (prior.SameCultivar??prior)!=entry))continue;
                entry.Add(alias[2]);
                entry.VerifiedIdentityAliases.Add(alias[2]);
                index[key]=entry;
                entry.Cite(alias[3],"Verified cultivar identity",alias[4]);
            }
            // Bind curated names to existing species-specific identities only.
            foreach(var r in Rows("CultivarNames.tsv",6,true)) {
                List<Suggestion> options;
                string prefix=r[0]+"/V";
                if(!groups.TryGetValue(prefix,out options))continue;
                var original=options.FirstOrDefault(x=>x.Name==r[1]);
                if(original==null)continue;
                var entry=original.SameCultivar??original;
                for(int i=2;i<=4;i++) {
                    if(r[i]=="")continue;
                    string key=prefix+"/"+Fold(r[i]);
                    Suggestion prior;
                    if(index.TryGetValue(key,out prior) && (prior==null || (prior.SameCultivar??prior)!=entry)) {
                        r[i]="";continue;
                    }
                    entry.Add(r[i]);
                    index[key]=entry;
                }
                // Prefer a curated primary label; an old linked name can supply a missing locale.
                if(original==entry || entry.CultivarNames==null) entry.CultivarNames=r;
                else for(int i=2;i<=4;i++)if(entry.CultivarNames[i]=="")entry.CultivarNames[i]=r[i];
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
                        var labelRows=aliasRows[pair.Key+"/"+option.Name]
                            .Concat(option.RelatedNames.SelectMany(n=>aliasRows[pair.Key+"/"+n]));
                        foreach(var aliasesForLocale in labelRows.GroupBy(a=>a[2]))
                            option.SetDisplayAliases(aliasesForLocale.Key,String.Join("|",aliasesForLocale.Select(a=>a[3])));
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
