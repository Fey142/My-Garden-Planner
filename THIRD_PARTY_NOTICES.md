# Third-party notices and redistribution review

From 0.9.6 the [My Garden Planner Personal Use License 1.0](LICENSE) covers the project material defined in section 1. The earlier MIT grant for original code is reproduced in that file. Each separate license below governs its own material, including embedded copies. Check the rights for each component before reuse.

## Pomology catalog data

[Pomology — pomology.eu](https://pomology.eu/) provides cultivar listings and an [open API](https://pomology.eu/api/v1) labeled CC BY-SA 4.0. The separate [Pomology overlay](Catalog/pomology.tsv) is adapted from its public index as accessed 26 December 2026: cultivar names and aliases were reconciled with existing records; short summaries were generated from public descriptive traits, translated, and simplified. All overlay data and its corresponding translations and adaptations are distributed under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), with a direct URL per profile. No Pomology images or restricted member research dossiers are included.

## Research cultivar descriptions and traits

The separate publication tables [ResearchDescriptions.tsv](src/ResearchDescriptions.tsv), [ResearchSources.tsv](src/ResearchSources.tsv) and [ResearchTraits.tsv](src/ResearchTraits.tsv) retain source IDs and per-observation references. Source-specific rights supersede the general project licence. Original translations and factual adaptations of openly licensed material retain the source-specific licence; no source photographs or original table layouts are included. National Fruit Collection (Brogdale) source IDs beginning NFC- retain Crown copyright and [Open Government Licence v3.0](https://www.nationalarchives.gov.uk/doc/open-government-licence/version/3/) notice. Individual cited records under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) retain attribution and that licence where applicable; citations and direct source links identify the original works, and the published summaries and translations are adaptations. Other explicitly licensed records retain their specific licence terms. Only independently worded factual attributes are included from sources identified as public-domain or official administrative records.

**LIME_IJH2025:** R. K. Sonkar, A. Thirugnanavel, M. S. Ladaniya, A. K. Das, Anjitha George, Naresh Meshram, G. T. Behere, Ashutosh A. Murkute, Ashok Kumar, Shantanu Chinchkhede and Jayshree Kolwadkar, *Performance of acid lime varieties on rough lemon under Hasta bahar season in Vidarbha region of Maharashtra*, Indian Journal of Horticulture 82(1), 11-16 (2025), [DOI 10.58993/ijh/2025.82.1.2](https://doi.org/10.58993/ijh/2025.82.1.2). The [publisher article page](https://www.journal.iahs.org.in/index.php/ijh/article/view/2676?articlesBySimilarityPage=24) explicitly specifies [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). The observations and corresponding summaries and translations sourced to LIME_IJH2025 are adapted from the regional trial and distributed under CC BY-SA 4.0, not the personal-use project licence. Retain attribution and licence, identify further changes; no original prose, figures or table layouts are reproduced.

**M097-BIH-MUSCAT2020:** Mersija Delić, Fikreta Behmen, Semira Sefo, Saša Matijašević and Saud Hamidović, *The effect of pruning on fruiting capacity of Muscat Bleu table grape variety in the Herzegovina conditions*, Works of the Faculty of Agriculture and Food Sciences University of Sarajevo 70(1), 29–36 (2020), [DOI 10.67407/rppf.2020.1.29](https://doi.org/10.67407/rppf.2020.1.29). The [author-posted full text](https://www.researchgate.net/publication/410120004_THE_EFFECT_OF_PRUNING_ON_FRUITING_CAPACITY_OF_MUSCAT_BLEU_TABLE_GRAPE_VARIETY_IN_THE_HERZEGOVINA_CONDITIONS) identifies [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/); the journal's [open access policy](https://radovi.ppf.unsa.ba/index.php/rppf/focus) specifies CC BY 4.0. The independent factual summaries, observations and translations sourced to M097-BIH-MUSCAT2020 are distributed under CC BY-SA 4.0, not the personal-use project licence. Retain attribution, licence, and identify changes. No original text, images or table arrangement reproduced.

**COR77_LUB:** Iwona Szot, *Cornelian cherry (Cornus mas L.)*, University of Life Sciences in Lublin Publishing House, 2024, copyright by Uniwersytet Przyrodniczy w Lublinie - Wydawnictwo, [DOI 10.24326/mon.2024.4](https://doi.org/10.24326/mon.2024.4). The monograph is explicitly [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) (PDF p.5). Independently restated observations and translations from the named cultivar descriptions and the factual values credited to Klymenko (2004/2013) are attributed to the respective sources. The **COR77_LUB** observations, summaries and translations in the separate research TSVs, including any adapted expression protected by copyright, are distributed under CC BY-SA 4.0, not the personal-use project licence. Keep licence and attribution and identify further changes on redistribution. No third-party artwork or original table layout is reproduced.
## Species illustrations

The [species image register](Catalog/species-photos.tsv) maps 141 ChatGPT illustrations to 107 catalog species plus four additional apple colors, male flowers for kiwi, kiwiberry and Arctic kiwi, flat peach, yellow autumn olive, yellow Cornelian cherry, pink blueberry, golden raspberry, white Nanking cherry, two additional colors each for gooseberries, kiwiberries and kiwis and three additional colors each for grapes, plums, sweet cherries, cherry plums and figs. The [icon directory](references/fruit-icons/) contains 141 PNG files. The [original CC0 dedication](references/fruit-icons/LICENSE.md) covers the 73 icons from 0.6.0 and their preview sheet. Of those icons, 71 are still bundled. The 70 later icons include four apple variants, both autumn olive designs and the new Cornelian cherry, grape, plum, sweet cherry, blueberry, raspberry, Nanking cherry, gooseberry, cherry plum, fig, kiwiberry, kiwi, Kousa dogwood and Arctic kiwi artwork. These later icons and original header illustrations fall under the personal use license to the extent of the author's rights. The application logo is separate. The offline illustrations represent the plants and do not authenticate cultivars.

## Cultivar photographs

Use [variety-photos.tsv](Catalog/variety-photos.tsv) as the **per-image attribution register**. Match the filename under `Catalog/variety-photos/` to **File**. Retain the accession or title, **Author**, **Source**, **License**, **LicenseURL**, and identification notes. Some photographs are linked to several cultivar records. The counts below group by distinct filename.

| Recorded terms | Files | Conditions to check |
| --- | ---: | --- |
| [Open Government Licence v2.0](https://www.nationalarchives.gov.uk/doc/open-government-licence/version/2/) | 19 | Preserve provider attribution and version-specific terms. |
| [Open Government Licence v3.0](https://www.nationalarchives.gov.uk/doc/open-government-licence/version/3/) | 763 | Preserve provider attribution and check exclusions. |
| CC BY [2.0](https://creativecommons.org/licenses/by/2.0/), [3.0](https://creativecommons.org/licenses/by/3.0/), [4.0](https://creativecommons.org/licenses/by/4.0/) | 27 | Credit the creator and source, link the applicable license and record edits. |
| CC BY-SA [2.0](https://creativecommons.org/licenses/by-sa/2.0/), [3.0](https://creativecommons.org/licenses/by-sa/3.0/), [3.0 Germany](https://creativecommons.org/licenses/by-sa/3.0/de/), [4.0](https://creativecommons.org/licenses/by-sa/4.0/) | 181 | Retain attribution. Distribute adaptations under the applicable share-alike terms. |
| [CC0](https://creativecommons.org/publicdomain/zero/1.0/) | 10 | Retain provenance. Check rights outside the dedication. |
| Public domain | 4 | Verify each file page and the applicable jurisdiction before relying on the designation. |

**National Fruit Collection, Brogdale — Crown copyright.** Contains public sector information licensed under the Open Government Licence v2.0 and v3.0 as identified per file above. The [collection’s copyright statement](https://nationalfruitcollection.org.uk/) excludes logos. Check third-party rights and avoid implying endorsement.

[Wikimedia Commons](https://commons.wikimedia.org/wiki/Commons:Reusing_content_outside_Wikimedia) hosts material under multiple terms. Consult each linked file page. For public-domain claims, see [Bing Cherries](https://commons.wikimedia.org/wiki/File:Bing_Cherries_(USDA_ARS).jpg#Licensing), [Ciliegia ferrovia](https://commons.wikimedia.org/wiki/File:Ciliegia_ferrovia.jpg#Licensing), [Diospyros kaki](https://commons.wikimedia.org/wiki/File:Diospyros_kaki_20101123_c.jpg#Licensing), and [Pear La France](https://commons.wikimedia.org/wiki/File:PearLaFrance.jpg#Licensing).

### Attribution and distribution

- The register lists 1,003 JPEG files and one PNG file. Three pairs have identical file contents under separate source records (Telamon, Boiken and Court Pendu Plat). Retain the source-specific OGL versions for both records in each pair.
- The seven INRA DIST photographs credit Jean Weber as photographer. For Rajka and Rebella, retain the Commons credit DesClics and the embedded artist credit Jean DELESTIENNE. Apply the recorded CC BY-SA 4.0 conditions despite the less restrictive EXIF label. For Arkansas Black, retain the Commons author Gphoto and the copyright credit to Gabriel Stiritz.
- A Wikimedia thumbnail URL in the Identity field indicates a resized source rendition. Keep prior notices, license versions and author credits. Record further changes such as cropping or retouching when redistributing.
- Include this notice and the [complete photo register](Catalog/variety-photos.tsv) in an accessible form with any authorized distribution, including an executable. The license review covers the recorded terms and available metadata. It cannot establish the chain of title of every upload.

## Other graphics and maps

| Material | Status |
| --- | --- |
| [Original 73 fruit icons and preview sheet](references/fruit-icons/LICENSE.md) | Generated with ChatGPT for My Orchard. Miha Katnik applies [CC0 1.0 Universal](CC0-1.0.txt) to his rights in these works. This dedication excludes cultivar photographs. |
| `src/GardenPlanner.ico` and embedded visual artwork | The build can render the application icon using [Art.cs](src/Art.cs). Confirm rights in rendered artwork and any inputs separately from the code. |
| Map labels and borders | [Natural Earth](https://www.naturalearthdata.com/about/terms-of-use/) 1:10m Admin 0 Countries (public domain) provides shared land borders and label positions. [Preparation script](src/prepare-map-guide.cjs) extracts shared segments and adds localized country names. The Slovenian outline uses the geoBoundaries data credited below. City and village labels use the same GeoNames data as place search. Borders are approximate and for orientation only. |
| Place search | Place names and coordinates © [GeoNames](https://www.geonames.org/) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). [Source files](https://download.geonames.org/export/dump/) include cities500.zip, SI.zip, countryInfo.txt and admin1CodesASCII.txt. [Preparation script](src/prepare-places.cjs) filters populated places, deduplicates IDs, normalizes names, selects aliases and adds region and country labels. The compressed index in Catalog/places.tsv.gz is bundled with the executable. No GeoNames web service is used. |
| Radar availability in Slovenia | The SVN-RADAR outline in [MapRegions.tsv](src/MapRegions.tsv) is derived from the [2026 Slovenia boundary, SVN-ADM0-92787935](https://www.geoboundaries.org/data/snapshots/64c2d8ecd0fe8481558ab931dbeeb8a5f74353ee79406e3b10576d22fb4e03ed/gbOpen/SVN/ADM0/geoBoundaries-SVN-ADM0.geojson) by [geoBoundaries](https://www.geoboundaries.org/) using the Surveying and Mapping Authority of the Republic of Slovenia (GURS), Register of Spatial Units, municipalities via stefanb/gurs-rpe. [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Exterior ring simplified to about five metres and rounded to five decimal places. Radar imagery from ARSO meteo.si. |
| European weather map | [WXCharts](https://www.wxcharts.com/) by MetDesk, ECMWF HRES 2 m temperature anomalies relative to ERA5 1991–2020. The viewer loads the original interactive page on demand. [Natural Earth](https://www.naturalearthdata.com/about/terms-of-use/) 1:10m Admin 0 Countries, public domain, provides approximate coverage outlines processed by [prepare-weather-europe.cjs](src/prepare-weather-europe.cjs). |
| Automatic country selection | [Natural Earth](https://www.naturalearthdata.com/about/terms-of-use/), public domain. [MapRegions.tsv](src/MapRegions.tsv) contains the exterior rings for SVN, AUT and CHE extracted from [1:10m Admin 0 Countries](https://github.com/nvkelso/natural-earth-vector/blob/master/geojson/ne_10m_admin_0_countries.geojson). Used only as a guide to imagery coverage. |
| Austria | [© basemap.at](https://basemap.at/orthofoto/) Orthofoto, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The app scales the imagery and adds markers. Keep the attribution visible. |
| Switzerland | [SWISSIMAGE](https://www.swisstopo.admin.ch/en/orthoimage-swissimage-10), © swisstopo. Follow [source attribution guidelines](https://www.swisstopo.admin.ch/en/source-reference-ogd-swisstopo) and [geoservice usage limits](https://www.swisstopo.admin.ch/en/faq-free-geodata). |
| OpenAerialMap | [Open Imagery Network contributors](https://openaerialmap.org/about/), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Images from the [public tile service](https://global.imagery.hotosm.org/) are scaled, displayed with markers and overlaid on EOX. Black edge padding is treated as transparent. Retain the attribution when sharing. |
| Google Maps | The optional [Google Maps URL](https://developers.google.com/maps/documentation/urls/get-started) opens an external satellite view. No Google imagery or SDK is distributed. |
| Satellite · World and Auto background | EOxCloudless https://cloudless.eox.at by EOX IT Services GmbH (Contains modified Copernicus Sentinel data 2016 & 2017). The [2016 mosaic](https://cloudless.eox.at/license-non-commercial) is licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The app scales images and draws markers locally. Keep attribution visible in screenshots. Tiles load on demand and are cached locally under [EOX fair use guidelines](https://cloudless.eox.at/documentation/faq). No imagery is bundled. Newer mosaics have different terms. |
| GURS CLSS POF RGB | Geodetska uprava Republike Slovenije (GURS), CLSS 2023–2025, POF RGB, 16 cm. [CLSS viewer](https://clss.si/) · [Download instructions, pp. 7–8](https://assets.flycom.si/clss/navodila_pregledovalnik_clss.pdf#page=7) · [GURS terms](https://www.e-prostor.gov.si/dostopi/javni-dostop/) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The app locally aligns and scales on-demand sheets and overlays plant markers. Keep the provider, product and period visible when sharing. No sheets are bundled. |
| GURS DOF025 | Geodetska uprava Republike Slovenije, DOF025, current public WMTS layer as accessed on the date shown in the map footer. [GURS terms and service](https://www.e-prostor.gov.si/dostopi/javni-dostop/) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Tiles are displayed at the selected scale with local tree markers. Retain the source, dataset and applicable data date when sharing screenshots. The service access date is distinct from the flight date. No imagery is bundled. |
| README badges and Windows symbols | Badges are served by [Shields.io](https://shields.io/). Windows fonts and glyphs are platform resources. No font redistribution rights are granted. |

## Data and publications

The [research source register](src/ResearchSources.tsv) identifies each publication,
accession or passage used in the [short summaries](src/ResearchDescriptions.tsv).
These summaries report selected facts in three languages. The research tables distribute
no source documents, tables, scans or photographs. References to patents and
protected cultivars grant no propagation rights.

- National Fruit Collection, Brogdale, Crown copyright. Contains public sector information licensed under the [Open Government Licence v3.0](https://www.nationalarchives.gov.uk/doc/open-government-licence/version/3/). Accession markers refer to NFC observations (a) and M. Smith, *National Apple Register*, 1971 (b). The [collection's terms](https://nationalfruitcollection.org.uk/access.php) exclude logos. Summaries have been edited and translated.
- L. Raudonė et al. (2021), [Phenolic Profiles, Antioxidant Activity and Phenotypic Characterization of Lonicera caerulea L. Berries, Cultivated in Lithuania](https://pmc.ncbi.nlm.nih.gov/articles/PMC7830503/), tables 1–4. © 2021 the authors, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The Leningradskij Velikan summary selects, condenses and translates trial findings.
- Historical references include M. Humek, *Praktični sadjar* (1923), § 102, pp. 349–351, and S. A. Beach, *The Apples of New York* (1905), vol. 1, p. 96. The two sources describe different places and seasons. Their names and dates have not been used to merge catalog records.

The [peach and nectarine shape register](Catalog/peach-shapes.tsv) documents classification evidence. The [species aliases](src/SpeciesAliases.tsv) and [cultivar aliases](src/CultivarAliases.tsv) support multilingual search. Preserve source identifiers and uncertainty flags when reusing these records. The same source terms apply to data embedded in the executable and to separately distributed copies.

**Clearance required before publication.** The [source register](Catalog/sources.tsv) maps IDs in [entries.tsv](Catalog/entries.tsv) to publications. A citation establishes provenance. Permission to republish a compilation, extract, image or text needs a separate basis.

| Source or record | Material and review finding |
| --- | --- |
| `SI22`, `SI26`, [selection.tsv](Catalog/selection.tsv) | Slovenian selections for 1928, 2010, 2014, 2018, 2022 and 2026. Consult the [edition guide](Catalog/Sadni-izbor.md). Verify publisher terms for each edition, including tables, images and substantial extracts. |
| [Humek1923.tsv](Catalog/Humek1923.tsv) | Martin Humek, [Praktični sadjar](https://dlib.si/details/URN%3ANBN%3ASI%3ADOC-USN4KIMJ), NUK/dLib. Verify the work and digitization terms independently, including for the [1928 selection](https://www.dlib.si/details/URN:NBN:SI:DOC-W50FIQGS). |
| `RS25`, `K25` | Slovenian public-sector publications. Verify publication-specific reuse conditions and attribution. |
| `B25`, `BIF`, `KP`, `PO`, `PS`, `BTA`, `BTN` | Bilje, Kozjanski park, Porenta and Battistini sources. No blanket permission established for republication of nursery or regional lists. |
| `NFC` | National Fruit Collection accession information. Apply the source-specific terms above. |
| Image-derived suggestions | Source IDs beginning with IMG_ identify individual image records. Check the accession or original filename against the [register](Catalog/variety-photos.tsv). |
| Kiwiberry, jujube, Japanese quince, autumn olive and Cornelian cherry (0.8.5) | Named cultivars, documented aliases and original short factual summaries cite the relevant extension services, breeders, arboreta, studies and nursery sources in Catalog/sources.tsv. No source photographs or source PDF copies have been added for these five groups. |
| Expanded catalog (0.8.6) | 1,379 named cultivar and selection records with independently worded factual summaries and source links; includes research selections and historical names. No source images or publications are bundled by this addition. Review source-specific reuse terms before redistribution. |
| Slovenian vine selection and nursery grape cultivars (0.9.2) | The supplied official Appendix 2, individually cited cultivar research, extension guides and nursery sources support factual names, regional classifications and independently worded descriptions. No additional source photographs or documents are bundled. |
| Other data | Review species names, aliases, summaries, comparison tables and identification citations independently. [Wikidata structured data](https://www.wikidata.org/wiki/Wikidata:Licensing) is CC0. Referenced photographs and external sources have separate terms. |

The [book manifest](references/books.csv) identifies eight optional PDFs. These include seven compressed books and the original [Slovenian vine selection, Appendix 2 (2022)](https://pisrs.si/api/datoteke/integracije/351458733) from PISRS. The PDFs remain separate from the executable. The embedded search indexes (`Catalog/pdf-search-*.gz`) contain normalized text and character positions derived from those editions. The same source terms apply to these indexes. The PDFs are outside the project license. The project owner reports that redistribution of all seven books is permitted. No independent license verification is recorded here. Do not redistribute books or private imagery without permission.

## Software and services

- The Windows application uses Microsoft .NET Framework, WPF, system libraries and the Framework C# compiler. Building uses Windows PowerShell. These are externally installed Microsoft components governed by their own [product terms](https://www.microsoft.com/en-us/useterms/).
- The optional book verification script uses Windows PowerShell. The first build retrieves [Microsoft.Web.WebView2 1.0.4402.50](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4402.50) for CLSS. The portable app includes the WebView2 Core .NET assembly and the x64 loader. Include the following SDK notices with distributions.
- Online map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), under the [Open Database License](https://opendatacommons.org/licenses/odbl/1-0/). Keep attribution visible. Standard raster tiles are loaded on demand from the OpenStreetMap Foundation under its [tile usage policy](https://operations.osmfoundation.org/policies/tiles/). Do not package cached tiles. For higher traffic, arrange a suitable provider before distributing widely.


### Map layer preview illustrations

The four small fixed, cropped, resized 216 × 152 PNG illustrations in the layer menu depict actual public locations (not synthetic imagery). They are not raw tiles, navigable offline map data or tile caches. No additional downloads are made to display the illustrations.

- **Automatic:** user-provided application screenshot of GURS CLSS POF RGB (16 cm, 2023–2025), viewed 1 January 2027, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Cropped to map imagery only and resized; same neighbourhood as the DOF025 preview.
- **DOF025:** user-provided application screenshot of GURS DOF025 (25 cm), viewed 1 January 2027, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Cropped to map imagery only and resized; same neighbourhood as the POF RGB preview.
- **Satellite:** Bled region, EOxCloudless https://cloudless.eox.at by EOX IT Services GmbH (Contains modified Copernicus Sentinel data 2016 & 2017), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). 2016 mosaic tile z12/x2208/y1451, cropped and resized.
- **Street map:** user-provided application screenshot of the Cesta Gorenjskega odreda area in Bled, © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL; standard map rendering viewed 1 January 2027, cropped and resized static illustration, not a packaged tile.

Provider credits are displayed immediately below the preview illustrations and in this notice.
## Precipitation radar

The app requests live precipitation overlays from [ARSO meteo.si](https://meteo.arso.gov.si/) and uses [1A vreme.si](https://www.1a-vreme.si/radarska-slika-padavin/) as a fallback. Radar images are loaded into memory on demand and are not distributed with the application.

## Radar refresh animation

The WPF animation in [RadarProgress.cs](src/RadarProgress.cs) adapts the [Uiverse.io loader by pradipkaityuiux](https://uiverse.io/pradipkaityuiux/mean-yak-69).

~~~text
MIT License

Copyright (c) pradipkaityuiux (PradipKaity)

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
~~~

## Microsoft WebView2 SDK

~~~text
Copyright (C) Microsoft Corporation. All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are
met:

   * Redistributions of source code must retain the above copyright
notice, this list of conditions and the following disclaimer.
   * Redistributions in binary form must reproduce the above
copyright notice, this list of conditions and the following disclaimer
in the documentation and/or other materials provided with the
distribution.
   * The name of Microsoft Corporation, or the names of its contributors
may not be used to endorse or promote products derived from this
software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
"AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
~~~

~~~text
NOTICES AND INFORMATION
Do Not Translate or Localize

This software incorporates material from third parties. Microsoft makes certain
open source code available at https://3rdpartysource.microsoft.com, or you may
send a check or money order for US $5.00, including the product name, the open
source component name, and version number, to:

Source Code Compliance Team
Microsoft Corporation
One Microsoft Way
Redmond, WA 98052
USA

Notwithstanding any other terms, you may reverse engineer this software to the
extent required to debug changes to any libraries licensed under the GNU Lesser
General Public License.

----------------------------------------------------------------

Antlr3.Runtime 3.5.2-rc1 - BSD 3-Clause

[The "BSD license"]
Copyright (c) 2011 The ANTLR Project
All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions
are met:

 1. Redistributions of source code must retain the above copyright
    notice, this list of conditions and the following disclaimer.
 2. Redistributions in binary form must reproduce the above copyright
    notice, this list of conditions and the following disclaimer in the
    documentation and/or other materials provided with the distribution.
 3. Neither the name of the copyright holder nor the names of its
    contributors may be used to endorse or promote products derived from
    this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE AUTHOR ``AS IS'' AND ANY EXPRESS OR
IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES
OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED.
IN NO EVENT SHALL THE AUTHOR BE LIABLE FOR ANY DIRECT, INDIRECT,
INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT
NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF
THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.

---------------------------------------------------------

---------------------------------------------------------

StringTemplate4 4.0.9-rc1 - BSD 3-Clause

[The "BSD license"]
Copyright (c) 2011 The ANTLR Project
All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions
are met:

 1. Redistributions of source code must retain the above copyright
    notice, this list of conditions and the following disclaimer.
 2. Redistributions in binary form must reproduce the above copyright
    notice, this list of conditions and the following disclaimer in the
    documentation and/or other materials provided with the distribution.
 3. Neither the name of the copyright holder nor the names of its
    contributors may be used to endorse or promote products derived from
    this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE AUTHOR ``AS IS'' AND ANY EXPRESS OR
IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES
OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED.
IN NO EVENT SHALL THE AUTHOR BE LIABLE FOR ANY DIRECT, INDIRECT,
INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT
NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF
THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.

---------------------------------------------------------
~~~
