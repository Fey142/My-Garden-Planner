using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Orchard
{
    // Only the three explicitly bundled publication tables are inputs. Research
    // proposals, journal files and editable catalog folders are never scanned.
    internal sealed class ResearchSource
    {
        internal readonly string Id, Citation, Locator, Url;
        internal ResearchSource(string[] row)
        {
            Id=row[0]; Citation=row[1]; Locator=row[2]; Url=row[3];
            if(Url=="") {
                if(Locator=="") throw new InvalidDataException("Missing locator: "+Id);
                return;
            }
            Uri uri;
            if(!Uri.TryCreate(Url,UriKind.Absolute,out uri) || uri.Scheme!=Uri.UriSchemeHttps ||
               uri.IsUnc || uri.UserInfo!="" || !ValidOriginal(uri,Url))
                throw new InvalidDataException("Invalid research URL: "+Id);
            Url=uri.AbsoluteUri;
        }
        static bool ValidOriginal(Uri uri,string original)
        {
            if(uri.IsWellFormedOriginalString())return true;
            // Framework 4.8 can reject a UTF-8 path containing escaped punctuation
            // even when it round-trips exactly. Check a path-only surrogate; never
            // change the authority, query, fragment or the URL used for navigation.
            if(uri.AbsoluteUri!=original)return false;
            string authority=uri.GetLeftPart(UriPartial.Authority);
            if(!original.StartsWith(authority+"/",StringComparison.Ordinal))return false;
            int end=original.IndexOfAny(new[]{'?','#'},authority.Length);
            if(end<0)end=original.Length;
            string path=original.Substring(authority.Length,end-authority.Length);
            string check=System.Text.RegularExpressions.Regex.Replace(path,"%2[3789BbCc]|%3[Aa]","X");
            Uri probe;
            return check!=path && Uri.TryCreate(authority+check+original.Substring(end),UriKind.Absolute,out probe)
                && probe.IsWellFormedOriginalString();
        }
    }

    internal sealed class ResearchText
    {
        readonly string english, slovenian, german;
        internal readonly IList<ResearchSource> Sources;
        internal string DisplayText {
            get { return Lang.Code=="sl"?slovenian:Lang.Code=="de"?german:english; }
        }
        internal ResearchText(string[] row,int offset,Dictionary<string,ResearchSource> sources)
        {
            english=row[offset]; slovenian=row[offset+1]; german=row[offset+2];
            var list=new List<ResearchSource>();
            foreach(string id in row[offset+3].Split('|')) {
                ResearchSource source;
                if(!sources.TryGetValue(id,out source) || list.Contains(source))
                    throw new InvalidDataException("Missing or repeated research source: "+id);
                list.Add(source);
            }
            Sources=list.AsReadOnly();
        }
    }

    internal sealed class ResearchTrait
    {
        internal readonly string Field, Region, EvidenceId;
        internal readonly ResearchText Value;
        internal ResearchTrait(string[] row,Dictionary<string,ResearchSource> sources)
        {
            EvidenceId=row[1]; Field=row[2]; Region=row[3];
            Value=new ResearchText(row,4,sources);
        }
    }

    internal sealed class ResearchProfile
    {
        internal readonly string CatalogKey;
        internal ResearchText Summary, Extended;
        internal readonly List<ResearchTrait> Traits=new List<ResearchTrait>();
        internal ResearchProfile(string key) { CatalogKey=key; }
    }

    internal sealed partial class Catalog
    {
        const string SourceHeader="SourceID\tCitation\tLocator\tURL";
        const string SummaryHeader="CatalogKey\tKind\tEN\tSL\tDE\tSourceIDs\tApproved";
        const string TraitHeader="CatalogKey\tEvidenceID\tField\tRegion\tEN\tSL\tDE\tSourceIDs\tApproved";
        static readonly string[] researchFields={
            "Origin","Parentage","Growth","Flowering","Pollination","Ripening","FruitSize",
            "FruitShape","FruitColour","Flesh","Taste","DiseaseResistance","ColdHardiness","Storage","Uses"
        };
        Dictionary<string,ResearchProfile> research=new Dictionary<string,ResearchProfile>(StringComparer.Ordinal);
        Dictionary<string,ResearchProfile> researchNames=new Dictionary<string,ResearchProfile>(StringComparer.Ordinal);
        internal int ResearchCount {get{return research.Count;}}
        internal int UnmatchedResearchCount {get;private set;}
        internal string ResearchError {get;private set;}

        static IEnumerable<string> PublishedLines(string file)
        {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(file)) {
                if(stream==null) throw new InvalidDataException("Missing "+file);
                using(var reader=new StreamReader(stream,new UTF8Encoding(false,true))) {
                    string line;
                    while((line=reader.ReadLine())!=null) yield return line;
                }
            }
        }

        static IEnumerable<string[]> ResearchRows(IEnumerable<string> lines,string header)
        {
            var fields=header.Split('\t');
            int lineNumber=0;
            foreach(string line in lines) {
                if(++lineNumber==1) {
                    if(line!=header) throw new InvalidDataException("Expected "+header);
                    continue;
                }
                if(line=="") continue;
                var row=line.Split('\t');
                if(row.Length!=fields.Length) throw new InvalidDataException("Research columns at line "+lineNumber);
                for(int i=0;i<row.Length;i++) {
                    bool optional=fields[i]=="URL" || fields[i]=="Locator" || fields[i]=="Region";
                    if((!optional && row[i]=="") || row[i].Trim()!=row[i] || row[i].Any(Char.IsControl) ||
                       (fields[i]=="Approved" && row[i]!="YES"))
                        throw new InvalidDataException("Invalid "+fields[i]+" at line "+lineNumber);
                }
                yield return row;
            }
            if(lineNumber==0) throw new InvalidDataException("Missing research header");
        }

        void LoadPublishedResearch()
        {
            try {
                LoadResearch(PublishedLines("ResearchSources.tsv"),PublishedLines("ResearchDescriptions.tsv"),
                    PublishedLines("ResearchTraits.tsv"));
            } catch(InvalidDataException ex) { ResearchError=ex.Message; }
              catch(IOException ex) { ResearchError=ex.Message; }
              catch(DecoderFallbackException ex) { ResearchError=ex.Message; }
        }

        // Suggestion.Add deduplicates aliases ignoring case. Preserve the exact
        // configured display spelling too (White transparent / White Transparent).
        static IEnumerable<string> ResearchAliases(Suggestion option)
        {
            foreach(string alias in option.Aliases) yield return alias;
            foreach(string related in option.RelatedNames) yield return related;
            if(option.CultivarNames!=null)
                foreach(string label in option.CultivarNames.Skip(2).Take(3))
                    if(label!="") yield return label;
        }

        // Validate the entire batch before making any part visible. An older
        // local catalog can lack individual keys; never redirect those keys.
        internal void LoadResearch(IEnumerable<string> sourceLines,IEnumerable<string> textLines,IEnumerable<string> traitLines)
        {
            var refs=new Dictionary<string,ResearchSource>(StringComparer.Ordinal);
            foreach(var r in ResearchRows(sourceLines,SourceHeader)) {
                if(r[0].Contains("|") || refs.ContainsKey(r[0]))
                    throw new InvalidDataException("Invalid research source ID: "+r[0]);
                refs.Add(r[0],new ResearchSource(r));
            }
            var batch=new Dictionary<string,ResearchProfile>(StringComparer.Ordinal);
            foreach(var r in ResearchRows(textLines,SummaryHeader)) {
                int split=r[0].IndexOf('/');
                if(split<=0 || split==r[0].Length-1) throw new InvalidDataException("Invalid CatalogKey: "+r[0]);
                ResearchProfile profile;
                if(!batch.TryGetValue(r[0],out profile)) batch.Add(r[0],profile=new ResearchProfile(r[0]));
                var text=new ResearchText(r,2,refs);
                if(r[1]=="short" && profile.Summary==null) profile.Summary=text;
                else if(r[1]=="extended" && profile.Extended==null) profile.Extended=text;
                else throw new InvalidDataException("Invalid or repeated description kind: "+r[0]);
            }
            var evidence=new HashSet<string>(StringComparer.Ordinal);
            foreach(var r in ResearchRows(traitLines,TraitHeader)) {
                ResearchProfile profile;
                if(!batch.TryGetValue(r[0],out profile) || !researchFields.Contains(r[2]) || !evidence.Add(r[1]))
                    throw new InvalidDataException("Invalid research evidence: "+r[1]);
                profile.Traits.Add(new ResearchTrait(r,refs));
            }
            if(batch.Values.Any(p=>p.Summary==null)) throw new InvalidDataException("Missing short description");

            var active=new Dictionary<string,ResearchProfile>(StringComparer.Ordinal);
            var names=new Dictionary<string,ResearchProfile>(StringComparer.Ordinal);
            if(batch.Count!=0) {
                var ambiguous=new HashSet<string>(StringComparer.Ordinal);
                foreach(var speciesId in speciesIds) {
                    List<Suggestion> options;
                    if(!groups.TryGetValue(speciesId.Key+"/V",out options)) continue;
                    foreach(var option in options) {
                        if(option.SameCultivar!=null) continue;
                        string key=speciesId.Value+"/"+option.Name;
                        ResearchProfile profile;
                        if(!batch.TryGetValue(key,out profile)) continue;
                        if(active.ContainsKey(key)) ambiguous.Add(key);
                        else active.Add(key,profile);
                    }
                }
                foreach(string key in ambiguous) active.Remove(key);

                // Resolve only exact, unambiguous aliases. Include competing options
                // without profiles, so partial coverage cannot make an alias unique.
                foreach(var speciesId in speciesIds) {
                    List<Suggestion> options;
                    if(!groups.TryGetValue(speciesId.Key+"/V",out options)) continue;
                    string prefix=speciesId.Value+"/";
                    foreach(var option in options) {
                        ResearchProfile profile;
                        if(active.TryGetValue(prefix+option.Name,out profile))
                            foreach(string alias in ResearchAliases(option)) names[prefix+alias]=profile;
                    }
                    foreach(var option in options) {
                        string target=prefix+(option.SameCultivar??option).Name;
                        foreach(string alias in ResearchAliases(option).Concat(new[]{option.Name})) {
                            ResearchProfile match;
                            if(names.TryGetValue(prefix+alias,out match) && match.CatalogKey!=target)
                                names.Remove(prefix+alias);
                        }
                    }
                }
            }
            research=active;
            researchNames=names;
            UnmatchedResearchCount=batch.Count-active.Count;
            ResearchError=null;
        }

        internal ResearchProfile ResearchFor(string fruit,string variety)
        {
            string canonical,id;
            ResearchProfile profile;
            if(research.Count==0 || String.IsNullOrWhiteSpace(fruit) || String.IsNullOrWhiteSpace(variety) ||
               !species.TryGetValue(Fold(fruit),out canonical) || !speciesIds.TryGetValue(canonical,out id)) return null;
            // Direct keys are case and accent sensitive, including names with slashes.
            string key=id+"/"+variety;
            return research.TryGetValue(key,out profile) || researchNames.TryGetValue(key,out profile)?profile:null;
        }
    }
}
