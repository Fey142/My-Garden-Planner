# Cultivar review progress (0.9.4 preparation)

Last checkpoint: 2026-12-26.

- Catalog: 6,170 cultivar choices across 106 fruit species; no additions or merges.
- First-pass comparison across available external indexes: 6,170/6,170 (100%). Targeted rounds 4–32 completed; remaining cases documented for follow-up with new evidence.
- Verified status: 5,408; partially verified: 695; ambiguous: 67; pending: 0; no reliable source located: 0.
- Language-name records: 168 before / 210 now; three languages populated: 42.
- Added preferred names: English 29, Slovenian 11, German 20; 60 additional preferred names across all checkpoints, plus one corrected German spelling (Goldmuskateller). No translation inferred for undocumented entries.
- Duplicate / alias-conflict candidates: 198; confirmed synonyms, genetic matches, distinct cultivars/sports, trade-name and rejected locale candidates distinguished. No merges or deleted records.
- Sources checked: Pomology live index 2,827 profiles; BUND-Lemgo 3,541 entries; National Fruit Collection 3,656 accession names / 905 detail pages; 2,075 occurrences checked on original published book pages; 564 other cited URLs attempted; American Pomological Society 10,468 published names and cross-references.

Evidence: Catalog/cultivar-review.tsv. Conflicts: Catalog/cultivar-duplicates.tsv. Existing catalog-only evidence is not external verification. Verified original means the cited source confirms the original, not that no regional names exist. Original fallback is shown in missing language fields; source mentions without explicit synonym linkage are partial evidence. No literal translations or merge of sports and clones.

Additional targeted web queries: 996 previously unmatched choices; 136 named in opened source pages, 591 with a candidate result. A search result alone is not verification. The linked source records must be checked in context before introducing any new localized names.

Conflict review: 10 ambiguous; 39 ambiguous or possible wrong alias; 4 confirmed distinct cultivars; 4 confirmed distinct sport; 37 confirmed duplicate; 4 confirmed genetic match possible sport; 3 confirmed trade name relationship; 2 confirmed wrong alias; 2 distinct cultivar; 86 possible duplicate; 7 resolved not an identity conflict. No identity migrations.

Official Slovenian variety register (actual DOCX): checked 147 existing cultivar choices by registration number. Additional manually corroborated preferred names: 9; conflicting candidate spellings are recorded rather than applied.

Follow-up source-name searches: examined 387 candidate sources for the still-pending choices; 268 further exact-name mentions found and recorded as partial evidence. The remaining candidates require manual contextual confirmation or a better source.

## Verification and build

- Third checkpoint: full automated suite completed with 13,906 PASS assertions, zero failures (create and verify runs); localized list, alias search, accent folding, saved identity, calendar regression checks passed. Production build successful; git diff --check passed.
- Sixth checkpoint: full automated suite completed with 13,966 PASS assertions, zero reported failures; production build successful; git diff --check passed after normalizing CHANGELOG line endings.
- Eighth checkpoint: full automated suite completed with 13,972 PASS assertions, zero reported failures; production build successful; git diff --check passed.
- Ninth checkpoint: full automated suite completed with 13,984 PASS assertions, zero reported failures; production build successful; git diff --check passed. Tenth pass changes evidence/conflict records only.
- Twelfth checkpoint: full automated suite completed with 13,990 PASS assertions. Thirteenth checkpoint: 13,996 PASS assertions; production build and git diff --check successful. Eighteenth checkpoint: 14,008 PASS assertions, zero FAIL assertions; nineteen-round evidence changes only.
- Twenty-third checkpoint: 14,014 PASS, zero FAIL assertions. Thirty-second final checkpoint: 14,020 PASS assertions, zero FAIL assertions, test exit code 0; production build completed successfully and git diff --check passed.
- Release version unchanged; no commit, push, tag, release, or Wiki publication.

## Second-pass structured source review

- Unresolved choices only: 392 matched against additional curated species records (BLE Red List 2026, ProSpecieRara 2025 explicit language columns, UCR accession catalog); 0 new German preferences. Prior verified rows left unchanged; one additional ambiguity held for review.
- Newly verified status transitions: 335; the structured source and exact row/ accession locator are in SecondPassContext.
- UCR accession confirmation does not establish commercial registration, distinct clone or sport identity, or undocumented language synonyms. Original name fallback remains when no language-specific preference is documented.

## Second-pass contextual and individual source review

- Only unresolved entries revisited: 366 cited source URLs examined in context (147 distinct cultivar/selection matches), 73 direct NFC cherry and currant profiles (66 exact species and cultivar matches), 40 explicitly labelled book passages for 24 cultivar choices, and 530 additional individual searches. The latter located 403 candidate results; 120 exact-name mentions, including 28 qualifying additional direct source records after excluding uncertain trade/coded names and overlapping evidence. Search-result leads alone do not constitute verification.
- OECD / UNECE apple variety table: 241 source records read; 11 unresolved catalog choices matched. Opal/UEB32642 documented as a trademark/denomination relationship; Gala/Galaxy and Elstar/Elshof documented as distinct named sports. These and confirmed synonym associations remain non-destructive conflict records; verified identifiers are not merged.
- Croatian official national variety list 2025: 522 parsed fruit variety records within explicitly matched species; 33 further unresolved choices matched, including Gloster 69 as an explicit synonym. Croatia registry language is not assumed to be Slovenian.
- New preferred names: Avranška → Louise Bonne of Jersey (English; PYC004, USDA PI 541220, NFC accession 1976-154 and explicit Slovenian source; historical disagreement retained in evidence); Trevuška → Frühe von Trévoux (German; ProSpecieRara OB-10148 in both language editions and additional Slovenian and German corroboration). Both remain partially verified because other existing synonyms are still unresolved. No canonical identifiers changed.
- Second-round total: 543 additional fully verified records since the previous 3,629 checkpoint. 4,172 verified, 1,998 unresolved; the latter are not represented as fully checked. No already verified records were modified in the evidence table.
- Exact sources, locator/context, candidate links, trade names and clonal relationships retained in the evidence TSV. Original spelling remains the fallback absent a reliable established alternative.

## Third-pass contextual review

- Only unresolved records revisited. Candidate-source queue: 260 distinct primary or specialist sources attempted; 70 PDF and 70 HTML responses obtained, 120 inaccessible or failed. Additional direct profile attempts: 52 (UCR citrus and CFIA honeysuckle); 51 returned individual cultivar pages. The raw downloads are temporary, not distributed with the app.
- Exact source tables: CIHEAM pistachio variety trial; IRFAP Balearic carob survey; official Portuguese carob collection sheets; IARI guava germplasm and Indian Journal of Plant Genetic Resources cultivar table; USDA plant inventory explicit taxon/PI denomination; Oregon State and UMass berry guides; ProSpecieRara service-tree accessions; UPOV goji example varieties; named genotypes from FAO AGRIS deposited pomegranate research; Russian sea buckthorn 55-variety genomic study and review; NMSU individual jujube descriptions; named Russian plum hybrids in VNIISPK and breeding station article. Named cultivars, accessions, experimental genotypes and clonal selections kept distinct; source labels do not establish commercial registration.
- Original Humek 1923 images examined: printed pp. 63, 340, 349–351. Adersleberski kalvil is genuinely printed on p350 (PDF p358), not an OCR reconstruction; Austrian official historical list distinguishes multiple seedlings called Adersleber Kalvill, so modern cultivar equivalence remains ambiguous. Other exact historical labels verified without inferring translations. Seven Austrian official 2026 fruit variety lists (861 row records: apple 567, pear 198, apricot 55, peach 5, sour cherry 2, cherry 28, plum 6) compared to unresolved choices; distinct cultivar names and explicit aliases only.
- Official Slovenian 2025 vine list, all 53 VIN records extracted; UC Davis FPS 27 individual profiles, KGZS/Slovenian genetic research and Austrian/French regulatory profiles cross-referenced. Zeleni sauvignon VIN016 is separate from Sauvignon Blanc VIN052 despite contradictory foreign source; Frankenthal is a parent of Muscat Hamburg, not its synonym. Refošk/Teran historical cultivar-name relationship documented without treating wine names as unrestricted labelling synonyms. Registered trade names separated from cultivar denominations in CFIA, UCR, ASHS and NMSU sources. SNP genetic matches for jujube recorded as possible clone/sport or synonym relationships without merging.
- Additional preferred English names (10): Cipro—Moscato Rosa; Pikolit—Picolit; Pokalca—Schioppettino; Rebula—Ribolla Gialla; Malvazija—Malvasia Istriana; Maločrn—Piccola Nera; Portugalka—Blauer Portugieser; Zeleni sauvignon—Sauvignonasse; Rumeni muškat (Moscato Bianco)—Muscat Blanc à Petits Grains; Rumeni muškat (Moscato Giallo)—Moscato Giallo. Preferred German names (5): Cipro—Rosenmuskateller; Muškat Hamburg—Muskat-Trollinger; Muškat ottonel—Muskat Ottonel; Šentlovrenka—Sankt Laurent; Reinette franche—Edelrenette. Corrected Goldmuscateller to Goldmuskateller. Canonical and previously stored plant identities unchanged.
- Third-round total: 433 additional verified records since the 4,172 checkpoint; 658 unresolved entries received additional direct source evidence. 4,605 verified / 6,170 total (74.6%), 1,565 unresolved. Previously verified rows left unchanged; unresolved aliases retained, not treated as verified by mere source mentions. ThirdPassContext, ThirdPassDate, VerifiedTradeNames and VerifiedClonalRelations record source evidence and limitations. ThirdPassAttemptedURLs / ThirdPassUnavailableURLs now record candidate attempts for 331 still-unresolved choices (108 choices have at least one inaccessible source) to prevent repeating the same checks.

## Fourth-pass Slovenian historical and regulatory source review

- Examined historical Slovenian published variety lists 1997/1998, the 2000 deletion list, 2001 registration extract and SURS 2007 crosswalk against Eurostat and MKGP; KIS 2022 and 2024 heritage publications, KGZS Celje traditional collection, Slovene lexicographic references, CPVO apple/plum synonym tables and Austrian Haschhof SSR study, Czech reference-pear SSR guide and direct breeder paper, Laimburg and Bavaria red-fleshed apple sources and Pomologen-Verein conservation collection.
- Source-backed Slovenian display names added: Majski cvet (MayFlower), General Leklerk (General Leclerc), Šampion (Champion), Donisenova rumena (Donissens Gelbe Knorpelkirsche), Piemontski (Tonda Gentile Delle Langhe), Altanova renkloda (Graf Althanns Reneklode). English Donissens Yellow and Count Althanns Gage. Primruž is officially documented as an Akane synonym, not preferred over Akane by the historical registry. No literal translation.
- New conflict evidence: 2000 Slovenian deletion list explicitly groups Sladun, Crveni sladun, Hercegovački sladun and Sladunac; KIS distinguishes Gambovec as a local variant of Štajerski mošancelj, not an automatic duplicate. Rumenka is a vernacular early yellow pear name, not a unique identified cultivar. Historical Šarlamovska equivalence to Duchess of Oldenburg recorded without merging spelling duplicates. Names from withdrawn lists are historical documentation, not current approval.
- Fourth round: 36 records received explicit additional evidence, 19 additional verified cultivar choices; 4,624/6,170 verified, 1,546 unresolved. 8 preferred language names added (English 2, Slovenian 6, German 0). 4 additional identity conflict records. Checkpoint saved; build/test pending until fifth-pass batch is applied.
- New lead: Slovenian secondary mirror of the EU Plant Variety Portal dated 3 December 2026 has 49 relevant species/taxon index pages; 193 exact name/alias candidates representing 170 unresolved choices. Inspect actual detail record(s), official registration references and documented synonyms, not list membership alone. No official registry is implied by the mirror itself.

## Fifth-pass additional registry and breeder evidence

- Parsed 49 secondary EU-register mirror taxon pages and 180 distinct individual profiles for 161 unresolved choices. Recorded exact denomination, taxon, registration numbers, country, dates, listed synonyms and source status; mirror data dated 3 December 2026 is not independently verified current official registration. Prior independent breeder, specialist repository, patent and regulatory profiles corroborate promotion only for exact names with no remaining unresolved aliases. Alias-only matches and unconfirmed taxon boundaries remain unresolved. Attempted 41 Spanish MAPA direct register detail URLs; none yielded accessible official records, now logged.
- Russian state register 2024 (public PDF copy), visual-layout extraction pp391–437: 2,719 variety rows across 64 species headings; 81 exact existing Cyrillic names, with species, registration code, date and PDF page. Genus-level Rosa/Amelanchier records do not alone prove exact species; keep unresolved unless other direct evidence is available. Additional official Russian patent list and direct breeder paper for Zvezdnaya Noch, felt-cherry parent sources. No inferred translations of Cyrillic.
- NARO breeder cultivar list and individual releases; Japanese MAFF individual records, NARO genetic marker panel. Confirmed Japanese spellings wherever directly documented; Southern Yellow hybrid taxonomy flagged. IVIA original loquat profiles Javierín and Saval-2, Nagasaki breeder and RAD-Seq study Kusunoki, UF/IFAS loquat selections, USDA cranberry and Corylus records, Slovene KGZS Nova Gorica exact peach Chiara and Sanguinella di Amelia. UNECE lemon/grapefruit reference tables and breeder newsletter: FE1 and JR13 share Jackson LS in the reference table but are listed separately, Sweet Sunrise is a trademark.
- Additional Slovenian names: Germersdorfska (Germersdorfer, official PRV044 distinct from PRV046 Schneiders), Kereška (Pándy meggy, historical PRC008, Croatian accession FRU00115), Zgodnja Moretinijeva (current official PYC042 spelling). Older 2017/2018/2020/2021 Slovene lists compared; 712 extracted cultivar rows, no forced historic spelling or duplicate migration. Historical PRV006 Denisenova/Donisenova confirmed as same registration ID with spelling variation; identity conflict retained for possible later migration.
- Fifth round: 266 records gained contextual evidence, 92 additional verified cultivar choices; 4,716/6,170 verified, 1,454 remaining. 3 further preferred names. 174 conflicts retained. No canonical record changes or release.


## Sixth-pass original specialist, breeder and historical evidence

- University Catania carob germplasm table, University Missouri pecan trial and patent, Incaper 2024 guava cultivar descriptions and Embrapa, USDA cranberry accessions and Polish field trial, Turkish official breeder and agronomic studies, ICAR pomegranate gene bank, Australian passionfruit breeder reports and Brazilian cultivar register and IAC/Embrapa records.
- Visually inspected original Humek 1923 scans (printed pp11, 62, 64, 66, 67, 133). Exact historical Slovenian labels confirmed; no uncertain modern equivalent or generic green-plum identity inferred. Historical Charlomovsky/Charlamovsky wording documented without merging.
- Additional English names from explicitly named Australian selections: Redlands Triangular (3-1) and Redlands Pink (3-26). Original codes remain canonical. No further Slovenian equivalents assigned without documented equivalence.
- Sixth round: 103 choices received additional evidence; 80 additional verified choices. 4,796/6,170 verified, 1,374 unresolved. SixthPassContext and source URLs preserve actual evidence and discourage repetition.


## Seventh-pass historical 1928 and native-language breeder sources

- Visually inspected original Sadni izbor 1928 printed pp58–60 and 64 (PDF pp62–64, 68): Proskauska breskev, Črni Leesov ribez, Fayov rodovitni, Honghton castle, Rdeči versaillski ribez and two hazelnut names. Junge 1932 p189 and 1913 German pomology both document Proskauer Pfirsich, matching distinctive origin in Proskau from American peach seed; add German preferred name. Three suspected historical duplicate relationships recorded without merging or claiming unproven translations.
- Taiwanese Kaohsiung molecular marker study, actual Table 1, 32 accessions with taxon and native names: 24 exact catalog choices; breeder ministry official registration and TARI bilingual Tainung No.1 (Emperor). Original names and selection codes retained; unproven English trade synonyms remain partial.
- Japan Fruit Association Akebia chapter names and numbered breeder selections, with furigana and taxon A. trifoliata within app's Akebia spp. group; source explicitly distinguishes numbered seedling selections from parent; Shiratama appears twice, identity still partial. Korea RDA and municipality original cultivar announcements, Chinese breeder articles for Ruizhu and Ziyun, Chinese national standard Chaiqi 2, Ningxia germplasm table Ningnongqi 2. Source spelling and registration scope recorded, no inferred language alternatives.
- Seventh round: 56 choices with additional evidence; 45 additional verified choices. 4,841/6,170 verified, 1,329 unresolved; one additional preferred German name, no new supported Slovenian preferred names beyond the nine earlier.


## Eighth-pass additional original register and indexed tables

- UMass cranberry cultivar Table 1 individual indexed pages 89–91 now accessible in context despite previously inaccessible complete PDF; 12 exact historical cultivar rows. Turkish Ministry seven registered mulberry cultivar entries, exact names; Canadian/US International Amelanchier Registry individual taxon records and Purdue/Morton accession evidence for Rogers/Lustre. Explicit commercial names of Rogers, Elizabeth, JB30 classified as trade names.
- Danish original Cormas cultivar release and Polish Lublin Cornus mas monograph, exact cultivar-origin table and breeding table. Numbered or alternate identity claims not guessed. Indian PPV authority DUS table and ICAR-CCRI breeder report for two NRCC acid limes, three Indian lemons; NARO individual original citrus names with furigana for Seiho, Yoko, Seto Unshiu.
- Eighth round: 53 choices received additional evidence; 44 additional verified cultivar choices. 4,885/6,170 verified, 1,285 unresolved. No additional localized display name; exact old names and identity retained.


## Ninth-pass Swiss register, historical cultivar sources and new direct records

- Swiss Federal Office of Agriculture original 80-page register downloaded and extracted with PDFium; 802 fruit/related taxon row candidates across the full document, compared to unresolved cultivar and alias spellings. Four useful exact records (Angold, Amur, Mailon, Maistar), René ambiguity retained, Jubilee Celebration rejected as false-positive for unrelated Rugosa Jubilee.
- USDA Corvallis medlar cultivar table and separate seed accession, Hungarian official medlar heritage publication, historical Gaucher and German preservation profile for Alencon pear, Belgian high-stem fruit pomology synonym row for Elton Heart, indexed USDA cherry-plum details; candidate accession De Caradeuc still partial. Brooks & Olmo original register paragraph Riwaka Tahi/832F74. USDA NCGR Boysen DNA study distinguishes Boysen 43 and Riwaka Choice seedlings from Boysen, two conflict records, not merged.
- USSR rosehip GOST Appendix and Dresden rose garden Pi Ro 3 synonym record. Kazakhstan breeder study directly names two sea buckthorn male selections with full codes; IRFAP original individual accession Sa Llebre, New Zealand cultivar nursery Golden Goose. New German preferred names: Dechantsbirne aus Alencon and Eltonkirsche; no new Slovenian equivalent proved.
- Ninth round: 21 choices received additional evidence; 17 additional verified choices. 4,902/6,170 verified, 1,268 unresolved. Current checkpoint saved; unchanged version.


## Tenth-pass original citrus and guava breeder references

- Original Chinese cultivar introduction Jinqiuzao distinguishes parent Youxi Jingan; Japanese official MAFF variety 14785 and registration gazette, Embrapa original Tahiti CNPMF 02 release, NSW lemon cultivar manual Villafranca nucellar, South African CRI Nelruby individual profile, Embrapa Montenegrina/Salteñita explicit regional synonym.
- Polish Nurserymen Association Rogów and Cornell extension Meader male/female context. Venezuelan original guava monograph downloaded and searched across all pages for unresolved cultivar and alias spellings, checked exact excerpts: Rojo Africano, Guanabara, Allahabad Safeda, Red Indian, white Kumagai synonym; Weber/Webber × Supreme discrepancy retained. Italian Panascè name documented; possible Panachée identity remains separate.
- Tenth round: 16 choices received additional evidence; 11 additional verified choices. 4,913/6,170 verified, 1,257 unresolved. No new preferred localized names. Source and identity constraints maintained.


## Eleventh-pass direct cultivar tables, breeder aliases and institutional accessions

- Original IPGRI 1997 carob monograph (92 PDF pages) with explicit cultivar descriptions and synonyms, plus original Andalusian 1995 field survey. Actual page evidence now available for earlier name-only candidates.
- UF 2016 pomegranate selection guide full original trial table, Montenegro EURISCO institutional accession worksheet, Çukurova and Turkish breeder original records. Exact named field selections and explicit synonyms, no inferred clones or registration.
- ASHS/USDA honeysuckle register direct cultivar/trade-name linkage, Saskatchewan breeder 2019 explicit selection codes, South Ural original breeding paper and Polish collection trial. Prior partial aliases corrected only where explicit context establishes relation.
- Original Kozjanski Park brochure and NFC individual accession confirm Parkerjev peping/Ledrovka/Rjasta reneta with English Parker’s Pippin. Historical Charneuska scan checked; likely duplicate retained without forced Slovenian preference.
- Eleventh round: 80 choices received additional evidence; 65 additional verified choices. 4,978/6,170 verified, 1,192 unresolved; 1 additional preferred display names.


## Twelfth-pass original UCR modern citrus workbook and accession inventory

- Downloaded the UCR Modern Citrus Cultivars Descriptive Database workbook (2,324 rows, 2,825 normalized cultivar/synonym/trade-name keys); compared the exact unresolved cultivar names and aliases, then inspected matching rows and taxon and registrations. Exact Henderson 13/Sweetheart, RedHeart/Flamingo 17, IVIA TRI denomination codes, NARO native spellings, lemon patent codes, and multiple commercial aliases clarified. Silva’s Seedless and US Seedless Surprise taxon conflict held; US Furr-ST is not Clemcott, no automatic species/identity change.
- UCR original 14-page accession inventory, individual Perlis and Torrey Pines accession profiles, named trifoliate accessions with rootstock qualifiers. Earlier name-only matches now backed by specific CRC/PI identifiers; clones and sports remain separate.
- Original Turkey ISSR grapefruit table and Indian ICAR/TNAU acid lime cultivar list; actual species and cultivar row context; no additional language display preference inferred.
- Twelfth round: 94 choices received additional evidence; 68 additional verified choices. 5,046/6,170 verified, 1,124 unresolved; 0 additional preferred display names.


## Thirteenth-pass current Slovenian register and specialist cultivar publications

- Actual current Slovenian official variety-list .doc (10 Aug 2026) downloaded and converted read-only with macros disabled; extracted 220 fruit/vine records, matched unresolved original/alias names and reviewed exact entries. New Slovenian display preferences Lotova (Lotovka, PRC009) and Čačanska najboljša (PRD007); newly confirmed English Duchesse d’Angouleme and German Herzogin von Angoulême for official Anžulemka PYC056, supported by UK NFC and Swiss cultivar repository. Current official synonyms and identity conflicts retained without merging.
- Greenclon original Arbutus unedo breeder clone catalogue; original Turkish research genotypes, Rosa rugosa sampling paper, BSA indexed wild-fruit description and nomenclature validation paper for invalid/uncertain Agrita. BSA full download returned 503; contextual indexed page inspected only.
- Original 180-page Russian subtropical feijoa monograph, explicit native variety descriptions and selection codes, original Epagri and INIA cultivar releases and Colombian original review (13 pages). Exact selection names and code relationships recorded. No literal translation.
- Thirteenth round: 67 choices received additional evidence; 55 additional verified choices. 5,101/6,170 verified, 1,069 unresolved; 4 additional preferred display names.


## Fourteenth-pass breeder grape profiles and cultivar equivalences

- Original breeder trial, named university cultivar profiles, Hungarian official register, and German/Australian grape variety records: exact selection codes and cultivar synonyms only. Expanded descriptive and historical names remain partial unless independently linked.
- Fourteenth round: 12 choices received additional evidence; 5 additional verified choices. 5,106/6,170 verified, 1,064 unresolved; 0 additional preferred display names.


## Fifteenth-pass international Cornus monograph and Chinese original cultivar tables

- International Dendrology Society 2026 Cornus cultivar monograph, complete four downloaded alphabetical sections, exact breeder and accession context; P5 rescued, sports and Sunrise trade-name distinction preserved. Chinese bilingual L. barbarum trial table 1 and government cultivar rights 20230132/20230136; inconsistency in N9 Latin label handled with Chinese name and correct abstract. Turkish university comparator names remain partial if exact taxon not explicit.
- Fifteenth round: 39 choices received additional evidence; 25 additional verified choices. 5,131/6,170 verified, 1,039 unresolved; 0 additional preferred display names.


## Sixteenth-pass original sea buckthorn breeder inventory and Swedish cultivar guide

- Yury Zubarev, Lisavenko institute head of sea-buckthorn breeding, original 2009 presentation downloaded and examined with cultivar inventory on page 4. Swedish SLU 2026 guide directly identifies female/male Balsgård cultivar denominations. Original Canadian breeder interview plus AAFC guide distinguish seed strain and clonal releases. No unsupported names introduced.
- Sixteenth round: 30 choices received additional evidence; 16 additional verified choices. 5,147/6,170 verified, 1,023 unresolved; 0 additional preferred display names.


## Seventeenth-pass original Brazilian and Australian passionfruit breeder releases

- Original Brazilian Embrapa book questions 86/88, federal plant-variety application, 180-page Australian breeding program PF15000 final report and downloaded UF IFAS article. Explicit denominations and parents only; experimental numbers remain distinguished from commercial cultivars. Australian Purple / Nellie Kelly identity remains ambiguous following separate listings.
- Seventeenth round: 26 choices received additional evidence; 23 additional verified choices. 5,170/6,170 verified, 1,000 unresolved; 0 additional preferred display names.


## Eighteenth-pass historical central-European pomology and Croatian synonym field study

- Original 580-page Austrian 1912 pomological work downloaded and examined, including named synonyms, historic regional names in Carniola and multiple distinct sports; University Zagreb 2016 field study explicit synonym sections and NFC accession 1951-341. Two additional documented German display names; Slovenian historical aliases Londonski pepinek and Londonski jedrnjač accepted, original Slovenian priority preserved. Existing duplicate IDs not merged.
- Eighteenth round: 14 choices received additional evidence; 2 additional verified choices. 5,172/6,170 verified, 998 unresolved; 2 additional preferred display names.


## Nineteenth-pass original cranberry breeding numbers and Amelanchier international registry

- UMass cranberry breeding chapter documents historical USDA selection numbers, Washington cultivar No. 72, and original #35. BC research farm names BG and Pilgrim King. WARF direct licensing cultivar-code table. University of Saskatchewan international Amelanchier registry (2003) specifies cultivar taxa and Brooks White / Altaglow and Snowcloud / Majestic. Montana State original trial confirms Lee 8.
- Nineteenth round: 27 choices received additional evidence; 25 additional verified choices. 5,197/6,170 verified, 973 unresolved; 0 additional preferred display names.


## Twentieth-pass federal wild fruit list and original regional cultivar catalogs

- German Federal Plant Variety Office 1999 official descriptive wild fruit list restores Clamony, Miss Green and Mykros and confirms other named Actinidia selections. Original RHS cultivar profile distinguishes Weiki clones; RHS Mirzan record confirms trade designation. Turkey Ministry 2022 catalogue restores Rosa canina Ay. Historical nursery original catalogue establishes Purple Kimono as a trade designation but does not determine species.
- Twentieth round: 13 choices received additional evidence; 7 additional verified choices. 5,204/6,170 verified, 966 unresolved; 0 additional preferred display names.


## Twenty-first-pass original pistachio registration and cultivar development reports

- Original UC ANR replicated trial restores Aria; Iranian registration and 2026 cultivar trial corroborate Abbas Ali Damghan / Abasali and distinguish named cultivars from numbered selections. Turkey Ministry breeder journal original issue 7 names cultivars and pollenizers. Etna management plan explicitly equates Napoletana, Bianca and Nostrale; historic specialist monograph documents Syrian and Italian names.
- TwentyFirst round: 20 choices received additional evidence; 16 additional verified choices. 5,220/6,170 verified, 950 unresolved; 0 additional preferred display names.


## Twenty-second-pass original IAC, Tunisian and Italian accession context

- German Federal Plant Variety Office original Serinus release and Polish national cultivar association Czarna. CIHEAM original Tunisian paper confirms Zehri as cultivar-population. Original IAC bulletin directly confirms registered IAC 304 / IAC 5 identity without merging IDs. CREA Acireale original germplasm table and Catania monograph verify clonal numbers and separate Femminello sports.
- TwentySecond round: 18 choices received additional evidence; 10 additional verified choices. 5,230/6,170 verified, 940 unresolved; 0 additional preferred display names.


## Twenty-third-pass original cultivar monographs and breeder records for difficult pending cases

- Carya original breeder catalog restores K2. Original Sangareddy station publication confirms Kohir Safeda spelling, University Hawaii bulletin confirms Rolfs and hybrid provenance, Tamil Nadu original trial names White Seedless. Original Julia Morton cultivar chapter recovered in an accessible publication, with explicit Brazilian and Venezuelan denominations as well as named USDA hybrid M-21471A. Earlier conflicting Australian Purple / Nellie Kelly labels remain flagged.
- TwentyThird round: 17 choices received additional evidence; 14 additional verified choices. 5,244/6,170 verified, 926 unresolved; 1 additional preferred display names.


## Twenty-fourth-pass accessible UNECE French commercial nomenclature and original research trials

- Found the accessible French version of ECE/CTCS/WP.7/2024/8 after inaccessible English URLs. Exact table entries restore Ruben SL, Messer, Ruby Pink, Newell, Inerme and Continella L.A.C.; regional aliases and commercial designations documented without asserting genetic clone equality. Original New Mexico cultivar trial confirms So PI 37484 and Akdeniz University doctoral study confirms Beynar.
- TwentyFourth round: 43 choices received additional evidence; 31 additional verified choices. 5,275/6,170 verified, 895 unresolved; 0 additional preferred display names.


## Twenty-fifth-pass original Polish, Swedish, German and Spanish records

- Polish advisory centre confirms Warszawa; Swedish doctoral thesis records Sylwia and Sylwana; federal German wild fruit publication confirms Svetka and Vebecina 115. Spanish government documents confirm C-16 and other late pollenizers, UC original cultivar table independently distinguishes Pete 1 female and male. Carob E3 is documented in a scholarly review but the underlying full original trial is not accessible; kept partial.
- TwentyFifth round: 16 choices received additional evidence; 11 additional verified choices. 5,286/6,170 verified, 884 unresolved; 0 additional preferred display names.


## Twenty-sixth-pass original catalog locator and remaining priority cases

- Re-opened exact origin catalog locators, not just name searches. KGZS Bilje original Slovenian offering verifies Piatta I. Bavarian original garden association trial article names Big and Sweet. Indian Journal of Plant Genetic Resources original page 327 visually inspected, confirms Ethridge Selection and five additional records. Two Schisandra, Japanese Hosomurasaki, Pomology K5 and Slovenian nursery Mia have partial contextual evidence but independent origin/complete identity remains unproven. No pending/no-source entries remain: each has at least some named documented evidence.
- TwentySixth round: 13 choices received additional evidence; 8 additional verified choices. 5,294/6,170 verified, 876 unresolved; 0 additional preferred display names.


## Twenty-seventh-pass original northern pecan field records and breeder patents

- Downloaded original KSU research specialist William Reid cultivar gallery with field measurements and cultivar origins. Society of Ontario Nut Growers confirms named ultra-northern selections, Oklahoma experiment station extension names original cultivars, and USDA plant patents explicitly document Pueblo and Seneca. UGA extension confirms Carter and Elliott/Elliot.
- TwentySeventh round: 19 choices received additional evidence; 19 additional verified choices. 5,313/6,170 verified, 857 unresolved; 0 additional preferred display names.


## Twenty-eighth-pass original catalog locator bulk review and Slovenian expert publications

- Grouped remaining partial records by earlier catalog source IDs not previously read in full. Original KIS 2016 cultivar table, Slovenian Official Gazette 1997 pear and pomegranate names, KGZS Bilje local catalog, Turkish strawberry tree genotype trial, Latvian university rose hybrid work, Catania and Spanish carob trial, and Iranian pistachio and Akebia breeder studies. Verified only named rows, kept language and clone conflicts.
- TwentyEighth round: 44 choices received additional evidence; 37 additional verified choices. 5,350/6,170 verified, 820 unresolved; 0 additional preferred display names.


## Twenty-ninth-pass direct extension cultivar profiles and regional original fruit registers

- Downloaded Clemson loquat and UF IFAS passionfruit cultivar guides and 344-page Embrapa monograph; exact registry rows. Original KSU cultivar list, BSA Latvian quince names, Brooks and Olmo boysenberry register entries, West Herzegovina original pomegranate pomological study. Current Bilje fig profile and local nursery cross-reference are recorded without forcing identity.
- TwentyNinth round: 21 choices received additional evidence; 20 additional verified choices. 5,370/6,170 verified, 800 unresolved; 0 additional preferred display names.


## Thirtieth-pass direct breeder trial and Chinese germplasm table review

- Original UGA cultivar trial, KSU breeder program, Lubera cultivar page, UMass SARE original cultivar trial and Rutgers original Vasanna release. Zhejiang A&F University bilingual 2019 SSR accession table and Chinese Academy of Sciences germplasm review confirm named goji accessions; wild and commercial materials separately characterized.
- Thirtieth round: 18 choices received additional evidence; 16 additional verified choices. 5,386/6,170 verified, 784 unresolved; 0 additional preferred display names.


## Thirty-first-pass further federal germplasm and regional collection entries

- Original national German wild fruit publication, USDA Corvallis medlar cultivar catalog and official Spanish IRFAP carob/fig germplasm collection lists; Portuguese original carob germplasm study. Explicit names only, residual aliases and numbering not promoted without direct evidence.
- ThirtyFirst round: 17 choices received additional evidence; 11 additional verified choices. 5,397/6,170 verified, 773 unresolved; 0 additional preferred display names.


## Thirty-second-pass additional original breeder releases and national variety passport records

- Indian Council of Agricultural Research original CAZRI Vishal release, MPKV original Phule Arakta cultivar sheet, Indian Plant Variety Journal Phule Sharbati passport, UC original Zarand breeding evaluation, Japanese SSR original Mogi table, USDA-affiliated UCR Dry accession and IARI guava trial. Additional English preferred spelling for Arakta only, canonical ID unchanged.
- ThirtySecond round: 11 choices received additional evidence; 11 additional verified choices. 5,408/6,170 verified, 762 unresolved; 1 additional preferred display names.

## By species

| Group | Species | Total | Verified localized | Verified original | Partial | Ambiguous | Pending | Source unavailable |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Pome fruit | Apple | 919 | 45 | 794 | 39 | 41 | 0 | 0 |
| Pome fruit | European crabapple | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Pome fruit | Japanese quince | 11 | 0 | 5 | 5 | 1 | 0 | 0 |
| Pome fruit | Loquat | 28 | 0 | 25 | 3 | 0 | 0 | 0 |
| Pome fruit | Medlar | 25 | 1 | 17 | 7 | 0 | 0 | 0 |
| Pome fruit | Nashi | 4 | 0 | 4 | 0 | 0 | 0 | 0 |
| Pome fruit | Pear | 260 | 21 | 219 | 16 | 4 | 0 | 0 |
| Pome fruit | Quince | 11 | 2 | 9 | 0 | 0 | 0 | 0 |
| Pome fruit | Rowan | 22 | 0 | 9 | 13 | 0 | 0 | 0 |
| Pome fruit | Saskatoon | 46 | 0 | 33 | 13 | 0 | 0 | 0 |
| Pome fruit | Service tree | 21 | 0 | 9 | 12 | 0 | 0 | 0 |
| Stone fruit | Apricot | 44 | 1 | 42 | 1 | 0 | 0 | 0 |
| Stone fruit | Cherry | 171 | 8 | 158 | 5 | 0 | 0 | 0 |
| Stone fruit | Cherry plum | 66 | 1 | 20 | 45 | 0 | 0 | 0 |
| Stone fruit | Cornelian cherry | 45 | 0 | 33 | 12 | 0 | 0 | 0 |
| Stone fruit | Flat peach | 5 | 0 | 5 | 0 | 0 | 0 | 0 |
| Stone fruit | Nanking cherry | 28 | 0 | 6 | 22 | 0 | 0 | 0 |
| Stone fruit | Nectarine | 58 | 0 | 40 | 18 | 0 | 0 | 0 |
| Stone fruit | Peach | 62 | 4 | 57 | 1 | 0 | 0 | 0 |
| Stone fruit | Plum | 181 | 14 | 163 | 4 | 0 | 0 | 0 |
| Stone fruit | Sloe | 6 | 0 | 1 | 5 | 0 | 0 | 0 |
| Stone fruit | Sour cherry | 21 | 4 | 16 | 1 | 0 | 0 | 0 |
| Berries | Aronia | 4 | 0 | 4 | 0 | 0 | 0 | 0 |
| Berries | Autumn olive | 15 | 0 | 3 | 12 | 0 | 0 | 0 |
| Berries | Bilberry | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Berries | Black currant | 32 | 2 | 30 | 0 | 0 | 0 | 0 |
| Berries | Blackberry | 12 | 0 | 12 | 0 | 0 | 0 | 0 |
| Berries | Blueberry | 33 | 0 | 33 | 0 | 0 | 0 | 0 |
| Berries | Boysenberry | 13 | 0 | 5 | 8 | 0 | 0 | 0 |
| Berries | Cranberry | 76 | 0 | 71 | 5 | 0 | 0 | 0 |
| Berries | Elderberry | 7 | 1 | 6 | 0 | 0 | 0 | 0 |
| Berries | Goji | 46 | 0 | 34 | 12 | 0 | 0 | 0 |
| Berries | Gooseberry | 13 | 0 | 13 | 0 | 0 | 0 | 0 |
| Berries | Haskap | 82 | 0 | 69 | 12 | 1 | 0 | 0 |
| Berries | Japanese wineberry | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Berries | Jostaberry | 1 | 0 | 1 | 0 | 0 | 0 | 0 |
| Berries | Lingonberry | 36 | 0 | 21 | 15 | 0 | 0 | 0 |
| Berries | Loganberry | 5 | 0 | 0 | 5 | 0 | 0 | 0 |
| Berries | Mulberry | 75 | 1 | 56 | 17 | 1 | 0 | 0 |
| Berries | Raspberry | 28 | 0 | 28 | 0 | 0 | 0 | 0 |
| Berries | Red currant | 21 | 1 | 12 | 8 | 0 | 0 | 0 |
| Berries | Rose hip | 21 | 0 | 7 | 14 | 0 | 0 | 0 |
| Berries | Japanese rose hip | 25 | 0 | 11 | 13 | 1 | 0 | 0 |
| Fruit vines | Schisandra | 24 | 0 | 6 | 18 | 0 | 0 | 0 |
| Berries | Sea buckthorn | 80 | 0 | 50 | 30 | 0 | 0 | 0 |
| Berries | Strawberry | 77 | 1 | 75 | 1 | 0 | 0 | 0 |
| Berries | Tayberry | 1 | 0 | 1 | 0 | 0 | 0 | 0 |
| Berries | White currant | 5 | 0 | 5 | 0 | 0 | 0 | 0 |
| Nuts | Almond | 11 | 0 | 11 | 0 | 0 | 0 | 0 |
| Nuts | Chestnut | 37 | 0 | 37 | 0 | 0 | 0 | 0 |
| Nuts | Hazelnut | 48 | 1 | 46 | 1 | 0 | 0 | 0 |
| Nuts | Pecan | 80 | 0 | 76 | 4 | 0 | 0 | 0 |
| Nuts | Pistachio | 120 | 0 | 107 | 13 | 0 | 0 | 0 |
| Nuts | Walnut | 41 | 1 | 39 | 1 | 0 | 0 | 0 |
| Fruit vines | Akebia | 36 | 0 | 19 | 17 | 0 | 0 | 0 |
| Mediterranean fruit | Carob | 142 | 0 | 126 | 16 | 0 | 0 | 0 |
| Guavas and relatives | Feijoa | 80 | 0 | 72 | 8 | 0 | 0 | 0 |
| Mediterranean fruit | Fig | 577 | 5 | 549 | 23 | 0 | 0 | 0 |
| Citrus | Grapefruit | 57 | 0 | 47 | 10 | 0 | 0 | 0 |
| Guavas and relatives | Guava | 195 | 1 | 171 | 23 | 0 | 0 | 0 |
| Uncommon temperate fruit | Jujube | 37 | 0 | 22 | 9 | 6 | 0 | 0 |
| Fruit vines | Kiwi | 22 | 0 | 18 | 3 | 1 | 0 | 0 |
| Fruit vines | Kiwiberry | 32 | 0 | 21 | 11 | 0 | 0 | 0 |
| Citrus | Kumquat | 28 | 0 | 13 | 15 | 0 | 0 | 0 |
| Citrus | Lemon | 113 | 0 | 95 | 17 | 1 | 0 | 0 |
| Citrus | Lime | 38 | 0 | 32 | 6 | 0 | 0 | 0 |
| Citrus | Mandarin | 238 | 0 | 211 | 22 | 5 | 0 | 0 |
| Mediterranean fruit | Olive | 76 | 0 | 73 | 3 | 0 | 0 | 0 |
| Citrus | Orange | 187 | 0 | 178 | 9 | 0 | 0 | 0 |
| Fruit vines | Passionfruit | 84 | 2 | 69 | 11 | 2 | 0 | 0 |
| Uncommon temperate fruit | Pawpaw (Asimina triloba) | 31 | 0 | 27 | 4 | 0 | 0 | 0 |
| Uncommon temperate fruit | Persimmon | 15 | 0 | 12 | 3 | 0 | 0 | 0 |
| Mediterranean fruit | Pomegranate | 282 | 2 | 258 | 21 | 1 | 0 | 0 |
| Mediterranean fruit | Strawberry tree | 34 | 0 | 29 | 5 | 0 | 0 | 0 |
| Fruit vines | Table grape | 189 | 26 | 133 | 28 | 2 | 0 | 0 |
| Tropical and subtropical fruit | Avocado | 18 | 0 | 16 | 2 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Banana | 36 | 4 | 31 | 1 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Mango | 44 | 0 | 43 | 1 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Papaya | 17 | 0 | 17 | 0 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Pineapple | 2 | 0 | 2 | 0 | 0 | 0 | 0 |
| Mediterranean fruit | Date | 276 | 0 | 273 | 3 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Lychee | 13 | 2 | 10 | 1 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Longan | 8 | 0 | 7 | 1 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Dragon fruit | 24 | 0 | 19 | 5 | 0 | 0 | 0 |
| Mediterranean fruit | Prickly pear | 3 | 0 | 3 | 0 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Cherimoya | 20 | 0 | 20 | 0 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Tamarillo | 13 | 0 | 13 | 0 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Amla | 8 | 0 | 8 | 0 | 0 | 0 | 0 |
| Mediterranean fruit | Argan | 9 | 0 | 9 | 0 | 0 | 0 | 0 |
| Mediterranean fruit | Caper | 7 | 0 | 7 | 0 | 0 | 0 | 0 |
| Berries | Cloudberry | 5 | 0 | 5 | 0 | 0 | 0 | 0 |
| Guavas and relatives | Jaboticaba | 6 | 0 | 6 | 0 | 0 | 0 | 0 |
| Guavas and relatives | Jambolan | 1 | 0 | 1 | 0 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Lucuma | 12 | 0 | 12 | 0 | 0 | 0 | 0 |
| Guavas and relatives | Pitanga | 5 | 0 | 5 | 0 | 0 | 0 | 0 |
| Tropical and subtropical fruit | Sapodilla | 9 | 0 | 9 | 0 | 0 | 0 | 0 |
| Tropical and subtropical fruit | White sapote | 14 | 0 | 14 | 0 | 0 | 0 | 0 |
| Citrus | Pomelo | 3 | 0 | 3 | 0 | 0 | 0 | 0 |
| Citrus | Citron | 7 | 0 | 5 | 2 | 0 | 0 | 0 |
| Citrus | Bergamot | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Citrus | Bitter orange | 2 | 0 | 2 | 0 | 0 | 0 | 0 |
| Citrus | Calamondin | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Citrus | Trifoliate orange | 7 | 0 | 6 | 1 | 0 | 0 | 0 |
| Berries | Black raspberry | 3 | 0 | 2 | 1 | 0 | 0 | 0 |
| Guavas and relatives | Strawberry guava | 2 | 0 | 0 | 2 | 0 | 0 | 0 |
| Guavas and relatives | Cas guava | 0 | 0 | 0 | 0 | 0 | 0 | 0 |

## Final checkpoint

Rounds 4–32 saved. All 6,170 choices have been reviewed. 5,408 are verified, 695 remain partial and 67 ambiguous; no entry is still pending or entirely without located contextual evidence. The remaining cases require independent cultivar/clone/alias documentation, not repetition of source-name searches. The exact source URLs and all attempted/contextual evidence remain in Catalog/cultivar-review.tsv and Catalog/cultivar-duplicates.tsv. No commit, push, version change or release.
