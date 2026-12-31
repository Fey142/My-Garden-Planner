using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Globalization;

namespace Orchard
{
    // Id is independent of spelling, display language and position in the file.
    public sealed class Vegetable
    {
        public string Id, Parent, Botanical, En, Sl, De, Aliases, Registration, Listed, Source;
        // A subtype has a botanical name and a crop parent. Varieties have no botanical name.
        internal bool IsSubtype {get{return Parent!=""&&!String.IsNullOrEmpty(Botanical);}}
        internal bool IsCrop {get{return Parent==""||IsSubtype;}}
        internal string FullName {get{return IsSubtype?VegetableCatalog.Reference.Entries[Parent].Name+" · "+Name:Name;}}
        internal string Name { get {return GardenWorkspace.L(En,Sl,De);} }
        internal string SearchText {get{return String.Join(" ",En,Sl,De,Botanical,Aliases,Registration,
            IsSubtype?VegetableCatalog.Reference.Entries[Parent].SearchText:"");}}
        public override string ToString(){return Name;}
    }

    internal sealed class VegetableCatalog
    {
        internal readonly Dictionary<string,Vegetable> Entries=new Dictionary<string,Vegetable>();
        internal readonly Dictionary<string,string[]> Sources=new Dictionary<string,string[]>();
        internal readonly ILookup<string,string[]> Facts;
        internal readonly ILookup<string,Vegetable> Subtypes;
        internal static readonly VegetableCatalog Reference=new VegetableCatalog();

        static IEnumerable<string[]> Rows(string file,string header){
            using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(file))){
                if(reader.ReadLine()!=header.Replace('|','\t'))throw new InvalidDataException(file);
                string line;
                while((line=reader.ReadLine())!=null){
                    if(line=="")continue;
                    var row=line.Split('\t');
                    if(row.Length!=header.Split('|').Length||String.IsNullOrWhiteSpace(row[0]))throw new InvalidDataException(file);
                    yield return row;
                }
            }
        }
        VegetableCatalog(){
            foreach(var r in Rows("vegetable-sources.tsv","Id|Title|Url")){
                if(!Uri.IsWellFormedUriString(r[2],UriKind.Absolute)||!r[2].StartsWith("https://")||r[1]=="")
                    throw new InvalidDataException(r[0]);
                Sources.Add(r[0],r);
            }
            var ordered=new List<Vegetable>();
            foreach(var r in Rows("vegetables.tsv","Id|Parent|Botanical|En|Sl|De|Aliases|Registration|Listed|Source")){
                DateTime date;
                if(!Sources.ContainsKey(r[9])||r[3]==""||r[4]==""||r[5]==""||(r[1]==""&&r[2]=="")||
                    (r[7]=="")!=(r[8]=="")||r[8]!=""&&!DateTime.TryParseExact(r[8],"dd.MM.yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out date))
                    throw new InvalidDataException(r[0]);
                Entries.Add(r[0],new Vegetable{Id=r[0],Parent=r[1],Botanical=r[2],En=r[3],Sl=r[4],De=r[5],
                    Aliases=r[6],Registration=r[7],Listed=r[8],Source=r[9]});
                ordered.Add(Entries[r[0]]);
            }
            // Preserve file order in the subtype menu, independently of dictionary iteration order.
            foreach(var e in ordered.Where(v=>v.IsSubtype)){
                Vegetable root;
                if(!Entries.TryGetValue(e.Parent,out root)||root.Parent!=""||root.Botanical!=e.Botanical)
                    throw new InvalidDataException(e.Id);
            }
            Subtypes=ordered.Where(v=>v.IsSubtype).ToLookup(v=>v.Parent);
            foreach(var e in Entries.Values.Where(v=>!v.IsCrop)){
                Vegetable crop;
                if(!Entries.TryGetValue(e.Parent,out crop)||!crop.IsCrop||Subtypes.Contains(e.Parent))
                    throw new InvalidDataException(e.Id);
            }
            Facts=Rows("vegetable-traits.tsv","Id|Trait|En|Sl|De|Source").ToLookup(r=>r[0]);
            foreach(var group in Facts)
                if(!Entries.ContainsKey(group.Key)||group.Any(r=>!Sources.ContainsKey(r[5])||r.Any(String.IsNullOrWhiteSpace)))
                    throw new InvalidDataException(group.Key);
        }
        internal static bool Matches(string query,string fields){
            if(String.IsNullOrWhiteSpace(query))return true;
            var key=Catalog.Fold(fields);
            return query.Split((char[])null,StringSplitOptions.RemoveEmptyEntries).All(t=>key.Contains(Catalog.Fold(t)));
        }
        internal IEnumerable<Vegetable> Search(List<Vegetable> custom,string parent,string query){
            return Entries.Values.Concat(custom).Where(v=>v.Parent==parent&&!v.IsSubtype&&Matches(query,v.SearchText))
                .OrderBy(v=>v.Name,StringComparer.Create(Lang.Culture,true));
        }
    }
}
