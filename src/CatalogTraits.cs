using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Orchard
{
    // Presentation-only observations from explicit fields already present in
    // the shipped catalog. These are NOT newly approved research imports.
    internal sealed class CatalogTrait
    {
        internal readonly string Field, Text;
        internal readonly VarietyNote Source;
        internal CatalogTrait(string field,string text,VarietyNote source)
        { Field=field; Text=text; Source=source; }
    }

    internal sealed partial class Catalog
    {
        // Vocabulary for the field-labelled Pomology catalog summaries.
        // No prose inference, search ranking, or new external material.
        const string traitVocabulary=@"
Origin|Algeria|Alžirija|Algerien
Origin|Australia|Avstralija|Australien
Origin|Austria|Avstrija|Österreich
Origin|Azerbaijan|Azerbajdžan|Aserbaidschan
Origin|Belgium|Belgija|Belgien
Origin|Brazil|Brazilija|Brasilien
Origin|Bulgaria|Bolgarija|Bulgarien
Origin|California|Kalifornija|Kalifornien
Origin|Canada|Kanada|Kanada
Origin|China|Kitajska|China
Origin|Croatia|Hrvaška|Kroatien
Origin|Czech Republic|Češka|Tschechien
Origin|Egypt|Egipt|Ägypten
Origin|England|Anglija|England
Origin|France|Francija|Frankreich
Origin|Georgia|Georgia|Georgia
Origin|Germany|Nemčija|Deutschland
Origin|Greece|Grčija|Griechenland
Origin|Hungary|Madžarska|Ungarn
Origin|India|Indija|Indien
Origin|Iran|Iran|Iran
Origin|Israel|Izrael|Israel
Origin|Italy|Italija|Italien
Origin|Japan|Japonska|Japan
Origin|Mexico|Mehika|Mexiko
Origin|Morocco|Maroko|Marokko
Origin|Netherlands|Nizozemska|Niederlande
Origin|New Zealand|Nova Zelandija|Neuseeland
Origin|Pakistan|Pakistan|Pakistan
Origin|Poland|Poljska|Polen
Origin|Portugal|Portugalska|Portugal
Origin|Romania|Romunija|Rumänien
Origin|Russia|Rusija|Russland
Origin|Scotland|Škotska|Schottland
Origin|Serbia|Srbija|Serbien
Origin|South Africa|Južna Afrika|Südafrika
Origin|Spain|Španija|Spanien
Origin|Switzerland|Švica|Schweiz
Origin|Taiwan|Tajvan|Taiwan
Origin|Tunisia|Tunizija|Tunesien
Origin|Turkey|Turčija|Türkei
Origin|Ukraine|Ukrajina|Ukraine
Origin|United Kingdom|Združeno kraljestvo|Vereinigtes Königreich
Origin|United States|Združene države Amerike|Vereinigte Staaten
Origin|USA|ZDA|USA
Taste|acidic|kisel|säuerlich
Taste|aromatic|aromatičen|aromatisch
Taste|banana notes|note banane|Bananennoten
Taste|berry notes|note jagodičevja|Beerennoten
Taste|bitter|grenak|bitter
Taste|buttery|maslen|buttrig
Taste|caramel|karamela|Karamell
Taste|caramel notes|karamelne note|Karamellnoten
Taste|citrus notes|note citrusov|Zitrusnoten
Taste|creamy|kremast|cremig
Taste|crisp|hrustljav|knackig
Taste|dark berry notes|note temnega jagodičevja|Noten dunkler Beeren
Taste|earthy|zemeljski|erdig
Taste|floral|cvetličen|blumig
Taste|honey|med|Honig
Taste|honey notes|medene note|Honignoten
Taste|honeyed|meden|honigartig
Taste|juicy|sočen|saftig
Taste|low acidity|nizka kislost|säurearm
Taste|mild|blag|mild
Taste|mild sweetness|blaga sladkost|milde Süße
Taste|musky|mošusen|moschusartig
Taste|nutty|oreškast|nussig
Taste|pear notes|note hruške|Birnennoten
Taste|resinous|smolnat|harzig
Taste|rich|bogat|reichhaltig
Taste|spicy|začimben|würzig
Taste|sweet|sladek|süß
Taste|sweet-tart|sladko-kisel|süß-säuerlich
Taste|tangy|pikantno kiselkast|herb-säuerlich
Taste|tart|trpko kisel|herb-sauer
Taste|tropical|tropski|tropisch
Taste|vanilla notes|note vanilje|Vanillenoten
Taste|very sweet|zelo sladek|sehr süß
Taste|wine notes|vinske note|Weinnoten
FruitColour|amber|jantarna|bernsteinfarben
FruitColour|black|črna|schwarz
FruitColour|brown|rjava|braun
FruitColour|cream|kremna|cremefarben
FruitColour|dark green|temno zelena|dunkelgrün
FruitColour|dark purple|temno vijolična|dunkelviolett
FruitColour|dark red|temno rdeča|dunkelrot
FruitColour|deep red|intenzivno rdeča|tiefrot
FruitColour|golden|zlata|goldfarben
FruitColour|golden yellow|zlato rumena|goldgelb
FruitColour|green|zelena|grün
FruitColour|greenish-yellow|zelenkasto rumena|grünlich-gelb
FruitColour|light green|svetlo zelena|hellgrün
FruitColour|orange|oranžna|orange
FruitColour|pink|rožnata|rosa
FruitColour|purple|vijolična|violett
FruitColour|red|rdeča|rot
FruitColour|red-orange|rdeče-oranžna|rot-orange
FruitColour|rose|rožnata|rosafarben
FruitColour|violet|vijolična|violett
FruitColour|white|bela|weiß
FruitColour|yellow|rumena|gelb
FruitColour|yellow-green|rumeno zelena|gelbgrün
Flesh|amber|jantarno|bernsteinfarben
Flesh|brown|rjavo|braun
Flesh|cream|kremno|cremefarben
Flesh|dark purple|temno vijolično|dunkelviolett
Flesh|dark red|temno rdeče|dunkelrot
Flesh|deep red|intenzivno rdeče|tiefrot
Flesh|golden|zlato|goldfarben
Flesh|golden yellow|zlato rumeno|goldgelb
Flesh|green|zeleno|grün
Flesh|greenish-yellow|zelenkasto rumeno|grünlich-gelb
Flesh|light green|svetlo zeleno|hellgrün
Flesh|orange|oranžno|orange
Flesh|pink|rožnato|rosa
Flesh|purple|vijolično|violett
Flesh|red|rdeče|rot
Flesh|rose|rožnato|rosafarben
Flesh|white|belo|weiß
Flesh|yellow|rumeno|gelb
Flesh|yellow-green|rumeno zeleno|gelbgrün
Uses|cooking banana|za kuhanje|Kochbanane
Uses|cooking fruit|za kuhanje|Kochobst
Uses|dessert and cooking fruit|za svežo uporabo in kuhanje|Tafel- und Kochobst
Uses|dessert fruit|namizno sadje|Tafelobst
Uses|table fruit|namizno sadje|Tafelobst
Uses|raisin grape|za rozine|Rosinentraube
Uses|dual-purpose|dvojni namen|zweifache Nutzung
";
        static readonly Dictionary<string,string[]> catalogTraitWords=traitVocabulary.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries)
            .Select(line=>line.TrimEnd('\r').Split('|')).ToDictionary(r=>r[0]+"|"+r[1],StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string,string> pomologyFields=new Dictionary<string,string>(StringComparer.Ordinal) {
            {"Origin","Origin"},{"Flavour","Taste"},{"Skin","FruitColour"},{"Flesh","Flesh"},{"Type","Uses"}
        };
        static string CatalogTraitValue(string field,string text)
        {
            var values=new List<string>();
            foreach(string part in field=="Taste"?text.Split(new[]{", "},StringSplitOptions.None):new[]{text}) {
                string[] words;
                if(!catalogTraitWords.TryGetValue(field+"|"+part,out words))return null;
                values.Add(words[Lang.Code=="sl"?2:Lang.Code=="de"?3:1]);
            }
            return String.Join(", ",values);
        }

        // Match only the explicitly labelled, machine-structured records in
        // the Pomology index already bundled with this catalog. Reject prose
        // and malformed/trailing data; do not infer traits from words in prose.
        static IEnumerable<CatalogTrait> PomologyTraits(VarietyNote note)
        {
            if(note.SourceUrl==null || !note.SourceUrl.StartsWith("https://pomology.eu/varieties/",StringComparison.Ordinal))yield break;
            var first=Regex.Match(note.Summary,@": (?=(?:Origin|Flavour|Skin|Flesh|Type): )");
            if(!first.Success)yield break;
            string tail=note.Summary.Substring(first.Index+first.Length);
            var results=new List<CatalogTrait>();
            var fields=new HashSet<string>();
            int pos=0;
            foreach(Match match in Regex.Matches(tail,@"\G(Origin|Flavour|Skin|Flesh|Type): ([^.\r\n]+)\.(?: |$)")) {
                if(match.Index!=pos || !fields.Add(match.Groups[1].Value))yield break;
                pos+=match.Length;
                string field=pomologyFields[match.Groups[1].Value];
                string text=CatalogTraitValue(field,match.Groups[2].Value);
                if(text!=null)results.Add(new CatalogTrait(field,text,note));
            }
            if(pos!=tail.Length)yield break;
            foreach(var value in results)yield return value;
        }

        VarietyNote EvidenceNote(string label,string source)
        {
            if(String.IsNullOrWhiteSpace(source))return null;
            return new VarietyNote{Citation=CultivarSex.EvidenceUrl(source)?label:label+" \u00b7 "+source,
                SourceUrl=CultivarSex.EvidenceUrl(source)?source:null,Summary=""};
        }

        internal List<CatalogTrait> ExistingTraitsFor(string fruit,string variety,IEnumerable<VarietyNote> notes)
        {
            var traits=new List<CatalogTrait>();
            foreach(var note in notes) {
                if(note.IsParentage)traits.Add(new CatalogTrait("Parentage",note.DisplaySummary,note));
                traits.AddRange(PomologyTraits(note));
                // Exact historical relative-ripening observations are already
                // localized in the app. Preserve the comparison and edition.
                if(Regex.IsMatch(note.Summary,@"^Ripens \d{1,3} days (?:before|after) [^.;\r\n]+\.$"))
                    traits.Add(new CatalogTrait("Ripening",note.DisplaySummary,note));
            }
            string key=VarietyKey(fruit,variety,k=>true);
            if(key==null)return traits;
            int marker=key.IndexOf("/V/",StringComparison.Ordinal);
            if(marker<0)return traits;
            List<Suggestion> options;
            if(!groups.TryGetValue(key.Substring(0,marker)+"/V",out options))return traits;
            string name=key.Substring(marker+3);
            var matches=options.Where(o=>String.Equals(o.Name,name,StringComparison.OrdinalIgnoreCase)).ToArray();
            if(matches.Length!=1)return traits;
            var item=matches[0];
            if(new[]{"M","F","B"}.Contains(item.Sex) && CultivarSex.EvidenceUrl(item.SexSource))
                traits.Add(new CatalogTrait("Pollination",CultivarSex.Label(item.Sex),
                    EvidenceNote(Lang.T("Pollination"),item.SexSource)));
            if(item.Parthenocarpic && CultivarSex.EvidenceUrl(item.ParthenocarpySource))
                traits.Add(new CatalogTrait("Pollination",CultivarSex.ParthenocarpyLabel(true),
                    EvidenceNote(Lang.T("Pollination"),item.ParthenocarpySource)));
            if(new[]{"T","W","B"}.Contains(item.GrapeUse) && !String.IsNullOrWhiteSpace(item.GrapeUseSource))
                traits.Add(new CatalogTrait("Uses",Lang.T(item.GrapeUse=="T"?"Table grape use":item.GrapeUse=="W"?"Wine grape use":"Table and wine grape use"),
                    EvidenceNote(Lang.T("Uses"),item.GrapeUseSource)));
            return traits;
        }
    }
}
