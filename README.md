# My Garden Planner

![Platform: Windows 11](https://img.shields.io/badge/Windows-11-0078D4)
![Desktop: WPF](https://img.shields.io/badge/Desktop-WPF-512BD4)
![Storage: local](https://img.shields.io/badge/Storage-Local-356B42)

**My Garden Planner** is a Windows 11 app for keeping an orchard journal and planning a vegetable garden. It is free for personal, noncommercial use. Keep plant records, compare cultivars, draw beds to scale and track ripening dates offline. Online maps, weather updates and external source links need an internet connection. No account is required.

[Wiki](https://github.com/Fey142/My-Garden-Planner/wiki) · [Orchard and fruit plants](#orchard-and-fruit-plants) · [Home and weather](#home-and-weather) · [Vegetable garden (WIP)](#vegetable-garden) · [Seed inventory](docs/Seed-inventory.md) · [Screenshots](#screenshots) · [Installation](#installation) · [Getting started](#getting-started) · [User guide](Instructions.txt) · [Catalog guide](Catalog/Instructions.txt) · [Contributing](#contributing)

> **Latest release: [My Garden Planner 1.0.1](https://github.com/Fey142/My-Garden-Planner/releases/tag/1.0.1)** · [Changelog](CHANGELOG.md) · [Build from source](#build-and-run-from-source)
>
> [Download the Windows ZIP](https://github.com/Fey142/My-Garden-Planner/releases/download/1.0.1/My-Garden-Planner-1.0.1-Windows.zip) · [SHA-256 checksum](https://github.com/Fey142/My-Garden-Planner/releases/download/1.0.1/SHA256SUMS.txt) · [Upgrade instructions](#windows-11-portable-app)
>
> Extract the ZIP to a writable folder and open **My Garden Planner.exe**. See [License](#license) for the terms of 0.9.6 onward and the earlier MIT grant. [Third-party material](THIRD_PARTY_NOTICES.md) has separate terms. The [reference books](#reference-books) are included in the repository as separate PDFs.

[![Gala apple in Orchard with a yellow-red header and source-linked fruit characteristics](docs/screenshots/tree-details.png?v=1.0.1)](docs/screenshots/tree-details.png)

*The sample orchard in My Garden Planner 1.0.1, shown in Charcoal Grove. All plant and seed records are fictional; the weather example uses an actual forecast for Celje, Slovenia (46.24° N, 15.27° E), captured on 2 January 2027.*

**New in 1.0.1** · Corrected 314 fruit-colour illustration and icon assignments and improved long cultivar headings. Precipitation radar now falls back to 1a-vreme.si when ARSO is unavailable or delayed. The WIP garden includes 52 crop choices, 186 cultivars and 104 crop images and icons. See the [complete changes](CHANGELOG.md#101).

**Updating from 1.0.0?** Back up your journal first. Open **Settings → Updates**. The app checks for a smaller update containing only changed files and falls back to the full ZIP when needed. For a fresh installation or manual upgrade, use the Windows ZIP above. The Update ZIP is for the in-app updater only.

## About My Garden Planner

A tree may arrive with a nursery label, a local name passed down by a neighbor, or no known variety at all. My Garden Planner lets you record what you know today and refine the identification later.

The project has a particular interest in Slovenian and Central European fruit growing. Its catalog preserves regional names, documented synonyms, and historical spellings alongside modern selections. Community contributions can help growers trace a name back to a source and keep local knowledge accessible.

## Key features

- Switch between **English**, **Slovenščina** and **Deutsch** in **Settings → Language**. The interface and all 107 fruit choices work offline. See [catalog counts](#reading-the-catalog-counts) for the two collections of cultivar descriptions.
- Plan the harvest with a [ripening calendar](#calendar) for individual plants, each species or the whole orchard.
- The 107 fruit choices use 141 header illustrations and matching icons. Male kiwi, kiwiberry and Arctic kiwi pollinizers show flowers. For 1,503 entries across 14 fruit choices, the [artwork register](src/CultivarArtwork.tsv) selects the color variant for the cultivar. Apples use red, green, yellow, yellow-red or dark red artwork. Unidentified apples keep the original red illustration.
- Choose a species, then click the magnifying glass or press **Ctrl+F**. Search by cultivar, name or notes within the selected species and status. Press **Esc** once to clear the text and again to return to the species list. **All fruit species** lists species from active records, or from the archive when **Archived** is selected. **Add plant** and **Edit plant** still offer the full catalog.
- Sort by species and variety, planting year or ripening time. The app remembers the last sort order.
- Choose **Daylight Blaze**, **Mossy Midnight** or **Charcoal Grove** under **Settings → Color Palette**. These names stay in English in all three languages.
- Browse and search the eight local PDFs in the built-in PDF viewer.
- Find cultivars and rootstocks by fruit species, including names with or without diacritics.
- Read source-linked cultivar descriptions and view identified fruit photographs where available.
- Identify documented female, male and combined flower types, explicitly uncertain classifications, and independently documented parthenocarpy. Grapevine offers an All, Table, Wine or Both use filter; all 60 cultivars from the Slovenian appendix include regional notes.
- Place trees on a local orthophoto and open a tree record from its marker.
- Select **+** beside **Photos** to add pictures to a plant card. Use **Undo** within five seconds to restore a removed photo.
- Export and restore plants, photos, bookmarks, gardens, seed lots and shopping lists in a ZIP backup.
- Check GitHub Releases in **Settings → Updates**. The document icon beside the refresh arrow opens **Last update changelog** for the installed version, even offline. A red dot on **Settings** and beside **Updates** indicates a new stable release. Choose **Update now** to review the changes and install it. Compatible smaller update packages download only changed files; otherwise the full ZIP is used.

## Orchard and fruit plants

Manage fruit plants, browse the cultivar catalog and plan your harvest.

### Supported fruit species and cultivar database

The [species catalog](Catalog/species.tsv) offers **107 choices in ten groups**. These are practical categories for growers. Peach and Nectarine have separate cultivar lists. Each includes both classic and flat fruit.

| Group | Choices | Fruit species in the picker |
| --- | ---: | --- |
| Pome fruit | 11 | Apple, European crabapple, Japanese quince, Loquat, Medlar, Nashi, Pear, Quince, Rowan, Saskatoon, Service tree |
| Stone fruit | 11 | Apricot, Cherry, Cherry plum, Cornelian cherry, Kousa dogwood, Nanking cherry, Nectarine, Peach, Plum, Sloe, Sour cherry |
| Berries | 27 | Aronia, Autumn olive, Bilberry, Black currant, Black raspberry, Blackberry, Blueberry, Boysenberry, Cloudberry, Cranberry, Elderberry, Goji, Gooseberry, Haskap, Japanese rose hip, Japanese wineberry, Jostaberry, Lingonberry, Loganberry, Mulberry, Raspberry, Red currant, Rose hip, Sea buckthorn, Strawberry, Tayberry, White currant |
| Nuts | 6 | Almond, Chestnut, Hazelnut, Pecan, Pistachio, Walnut |
| Fruit vines | 7 | Akebia, Arctic kiwi, Grapevine, Kiwi, Kiwiberry, Passionfruit, Schisandra |
| Citrus | 12 | Bergamot, Bitter orange, Calamondin, Citron, Grapefruit, Kumquat, Lemon, Lime, Mandarin, Orange, Pomelo, Trifoliate orange |
| Mediterranean fruit | 9 | Argan, Caper, Carob, Date, Fig, Olive, Pomegranate, Prickly pear, Strawberry tree |
| Uncommon temperate fruit | 3 | Jujube, Pawpaw, Persimmon |
| Guavas and relatives | 7 | Cas guava, Feijoa, Guava, Jaboticaba, Jambolan, Pitanga, Strawberry guava |
| Tropical and subtropical fruit | 14 | Amla, Avocado, Banana, Cherimoya, Dragon fruit, Longan, Lucuma, Lychee, Mango, Papaya, Pineapple, Sapodilla, Tamarillo, White sapote |

In Add plant and Edit plant, open the species list to see the number of choices in each group. Names are sorted alphabetically in the selected language. Typing searches all groups at once. The species picker shows the local name and the botanical name in italics. When a synonym matches instead, it appears on a third line.

Browse the [catalog entries](Catalog/entries.tsv) and [sources](Catalog/sources.tsv). Coverage varies by species. Image-backed suggestions cite their individual source records. The catalog is incomplete; the [Pomology overlay](Catalog/pomology.tsv) adds a separately attributed CC BY-SA 4.0 comparison of 2,670 public fruit profiles across existing and 30 newly added species (1,992 additional cultivar choices, including two individually documented avocado cultivars). Trifoliate orange adds seven independently sourced selections as a separate species. Strawberry guava includes red and yellow forms; Cas guava is a separately attributed species rather than a cultivar. Grapevine combines 87 existing table grape choices and 45 new wine grape cultivars under the unchanged stored species key, with table, wine and dual-purpose filters and usage on plant cards. The [2022 Appendix 2](https://pisrs.si/api/datoteke/integracije/351458733) adds the synonym Sauvignon vert for Zeleni sauvignon. The offline viewer offers the 2022 appendix between the Slovenian fruit selections and historical references. Regional notes for each of the 60 cultivars open the page where its row starts. The supplied [Slovenian vine selection, Appendix 2](https://pisrs.si/api/datoteke/integracije/351458733) adds 42 distinct cultivars and documents all 60 listed cultivars by recommended or permitted region, bringing the grapevine catalogue to 174 choices. A comparison with the Sadika na dom assortment adds 15 further cultivars (189 choices total), with attributed descriptions, without duplicating five existing varieties. Search for **Crimson Seedless** under **Grapevine** using its alias `C 102-26`. The grape catalogue has 92 table-only, 86 wine-only and 11 dual-use choices. The Pomology overlay and grape-use table are embedded in the executable in portable releases for compatibility with the 0.9.1 updater; their editable source tables remain available in the repository.

#### Finding a cultivar

Search by any catalog synonym in all three interface languages. For example, **White Transparent**, **Beličnik** and **Klarapfel** lead to the same apple. Suggestions show the preferred name, the botanical name of the species in italics and only synonyms tagged for the current language. Search still checks all languages, including aliases without a language tag. Try `Malus domestica Gala` or `belicnik` under **Apple**. Exact matches come first. The plant search also highlights matching text. See [localized synonyms](src/CultivarAliases.tsv) for the display list. [Cultivar names](src/CultivarNames.tsv) records verified preferences by species. Missing labels fall back to the catalog name. Changing languages leaves stored plant records intact.

Choose **Apple** and type `Gal` to find **Gala**. Under **Grapevine**, type `Crimson` to find **Crimson Seedless**. Use the arrow keys to navigate suggestions and **Enter** to select one.

The species picker groups the name in your chosen language, scientific name and available alternatives in a single entry. The catalog includes 82 haskap, 25 medlar and 75 mulberry cultivars. **Saskatoon** groups 46 cultivars with [offline summaries](Catalog/variety-details.tsv). The same source-linked summaries cover 32 kiwiberry, 37 jujube, 11 Japanese quince, 15 autumn olive and 45 Cornelian cherry cultivar and selection entries. The Slovenian names are Bavarski kivi and Rumeni dren, with the older names still searchable. The expanded catalog includes 1,379 further sourced entries across 15 species, including citrus, guava, feijoa, pomegranate, carob, passionfruit and berry selections. Research selections and ornamental forms are identified in their summaries. **Open source** opens the cited website in your browser.

Save a plant with a custom species, variety or rootstock to remember the name under **User added**. Varieties and rootstocks appear only for the corresponding species. Remove a suggestion with the trash icon or **Shift+Delete**. This leaves saved records intact.

#### Peaches and nectarines

Choose **Peach** or **Nectarine**, then use **Shape** beside **Variety**. **All** includes entries whose shape is uncertain. **Classic** and **Flat** show only classified entries. Changing species resets the filter. To go straight to flat cultivars, type `flat peach` or `Platerina` in the species field and select the result. Try **Saturn** under Peach or **Cookie** under Nectarine.

| Species | Classic | Flat | Shape unconfirmed | Total |
| --- | ---: | ---: | ---: | ---: |
| Peach | 51 | 5 | 11 | 67 |
| Nectarine | 57 | 3 | 1 | 61 |

The [shape register](Catalog/peach-shapes.tsv) records the evidence for each choice. [PSB Producción Vegetal](https://psbproduccionvegetal.com/en/flat-nectarines/) lists Canoppe, Cookie and Tintosa as flat nectarines. Earlier **Flat peach** plants now appear under **Peach** with their original illustration. Existing journals and backups retain the original identifiers, photos and notes.

#### Rootstock catalog

The **Rootstock** field appears for **70 of the 107** catalog choices. The catalog contains **384 documented species and rootstock combinations**, including propagation options. A rootstock used for two species counts once for each. Multiple sources for the same combination count only once.

- Search in English, Slovenian or German. For example, **Pear seedling**, **Sejanec hruške** and **Birnensämling** find the same pear rootstock. Switching languages keeps the stored value and any notes you entered.
- Select **Own roots** for an ungrafted plant. **(ungrafted)** appears below the name in smaller text. The field starts blank and **Unknown** is available when you do not know the rootstock.
- Suggestions depend on the fruit species. The [source register](Catalog/sources.tsv) includes nursery listings, extension guides and research trials. A trial entry does not establish commercial availability or compatibility with every cultivar.

The latest catalog review added 165 combinations across 20 previously covered species, including Geneva apple rootstocks, OHxF pear rootstocks and named chestnut selections. See the [catalog guide](Catalog/Instructions.txt) for editing and translation instructions.

#### Sources and identification

- The [Slovenian Fruit Selection records](Catalog/Sadni-izbor.md) cover editions titled 1928, 2010, 2014, 2018, 2022, and 2026.
- Martin Humek’s *Praktični sadjar* (1923) is a separate [historical reference](Catalog/Humek1923.tsv). Historical descriptions reflect their period.
- **Pawpaw (Asimina triloba)** includes 29 cultivars selected from Slovenian and Central European nurseries and university references. The list is unranked. Search for Prima 1216, Sunflower or NC-1 to get started.
- [Additional sources](Catalog/sources.tsv) extend the catalog beyond the Slovenian selections. [Variety details](Catalog/descriptions.tsv) retain source references so readers can compare editions.
- The [cultivar photo register](Catalog/variety-photos.tsv) records the identity, author, source, and license for each linked photograph. Each catalog species has its own [AI-generated header illustration](Catalog/species-photos.tsv) created with ChatGPT in December 2026. Autumn olive uses red fruit by default. Choose Amber or Fortunella (Pointilla Fortunella) to switch both the header and icon to yellow fruit. Cornelian cherry shows yellow fruit for Alosza, Flava, Jantarnyj, Nieżnyj and [Pervenets](https://up.lublin.pl/wp-content/uploads/2024/06/Cornelian-cherry-Cornus-mas-L..pdf#page=42). Grapevines use white, pink or blue artwork for [186 cultivars](src/CultivarArtwork.tsv), based on berry skin color. For example, [Gewürztraminer](https://www.plantgrape.fr/en/varieties/fruit-varieties/112) shows pink berries. Plums use purple, green, golden or red artwork. Sweet cherries use red, yellow, yellow with a red blush, or dark red. Unknown varieties and regional entries covering several colors keep the original species image. A verified cultivar photo appears separately below the variety details when available. Hover over either image to see its source. Personal photos stay in **Photos**.

### Orchard planning and visualization

[![Gala apple in Orchard with a yellow-red header, M9 rootstock and fruit characteristics](docs/screenshots/tree-details.png?v=1.0.1)](docs/screenshots/tree-details.png)

Start with **Planned** plants and a written location such as “North fence”. If there are no planned plants, the shortcut in **Planned** opens the form with this status selected. You can use the tree list and location descriptions without setting up a map.

The map shows progress while downloading and preparing imagery. Wide views use lower-resolution imagery. If loading fails, the last usable layer stays aligned with your markers. Select **Retry** when the connection is available again.

Open **Location** and search for a place or coordinates. The background loads automatically. Zoom around the pointer with the wheel and drag to pan. Select a fruit marker to open its tree. Click an empty location, open **+** and choose **Add plant here** to open a new record with coordinates. Only **Save plant** writes the record.

To position a tree, use the pin beside **Location**, click the trunk position, and choose **Confirm location**. The pin shows a red center when coordinates are set. The coordinates remain in the draft until you save the tree. **Cancel** returns to the form without changing the prior position. Coordinates and written descriptions are stored separately.

### Calendar

Want to know what ripens together in September, or where the gaps are in summer? Open **Add plant** or **Edit plant** and set **Ripening period** from your own observations. Select **13 Jul** to mark **13–19 Jul**, then choose **26 Jul** to extend the range. Confirm and save the plant. The three-month picker centers the selected month. For ranges longer than 100 days it tries swapping the dates once, then asks for a correction if needed. This optional period repeats annually, can cross New Year and is independent of **Planting Date**.

[![Individual plants in Calendar, with twelve ripening periods for planted and planned fruit](docs/screenshots/harvest-overview.png?v=1.0.1)](docs/screenshots/harvest-overview.png)

*The twelve sample plants are sorted by ripening date. Green bars mark planted fruit and amber bars mark planned fruit. Switch off **Show planned plants** to compare only the planted rows.*

| View | What you can do |
| --- | --- |
| **Individual plants** | Compare full date ranges, species, varieties and locations in order of ripening. Hover over a bar for details. |
| **Group by species** | Collapse a species to see its combined periods or expand it to inspect and edit individual plants. |
| **Group everything** | Move across one timeline to see what ripens on each day. Click to pin a date, then use the left and right arrow keys to move by one day. |

In all three views, click the timeline to pin the date and the list of ripening plants. Click another date or use the arrow keys to move the pin. Click the pinned date again or press **Esc** to release it.

Green bands show planted plants and amber bands show planned plants. In grouped views, olive marks dates shared by both. Darker shades mark overlapping varieties of the same status. Gaps remain blank.

Turn off **Show planned plants** to see only planted plants in all three views, counts and lists, including **No ripening date**. Calendar remembers your choice, view, expanded groups and pinned date.

Cultivar sex is shown by a small blue ♂, rose ♀ or two-color ⚥ in the plant list, card and editing suggestions for kiwi, kiwiberry, Arctic kiwi, sea buckthorn, pistachio, carob and persimmon. Question marks distinguish explicitly uncertain or unknown sex. P marks independently documented parthenocarpy (fruit development without fertilization); this does not establish bisexuality. Symbols are display-only and not part of saved variety names. Documented non-fruiting male cultivars show **Pollinator** instead of a ripening period; the date picker is disabled and they do not appear in the calendar or its counts. **No ripening date** keeps other active plants without a period visible, including those from earlier versions. Choose **Edit** to add a period. Saving immediately updates the overview. The app remembers your last view, expanded species and pinned day.

### Variety details and photos

Select **Kousa dogwood** under **Stone fruit** or **Arctic kiwi** under **Fruit vines**. Male kiwi, kiwiberry and Arctic kiwi cultivars show flowers in the list and header. Try **Adam** and **Vitakola** to see how the Arctic kiwi artwork changes.

In **Add plant** and **Edit plant**, the fields at the top adapt to the window width. Reopening the species, variety or rootstock list keeps the current search. Click **×** in that field to clear it. The planting date and ripening period also have independent × buttons when a value is present; click the field itself to open its picker. A credited catalog photo appears under **Photos** as soon as you select a variety that has one. Removing a personal photo leaves the catalog photo intact.

**Variety details** groups 15 traits by origin and growth, fruit characteristics, and ripening, resistance and use. Open the book to check citations. Select the source icon to read the full observation, including the trial location where available. A missing value means the catalog has no confirmed information for that trait.

#### Reading the catalog counts

| Collection | What the count means |
| --- | --- |
| Catalog translations | 5,419 English summary texts with Slovenian and German translations. |
| Research summaries | 6,036 cultivar summaries, each available in English, Slovenian and German. |
| Research observations | 47,955 observations across 6,029 catalog keys, with 8,398 references in the research catalog. |

The catalog lists 6,230 distinct fruit cultivars after verified synonyms are grouped. A cultivar can appear in both collections. Adding these numbers would overcount distinct cultivars. Both collections work offline. Opening an external source requires a connection.

### Plant archive

If a plant dies, moves to another garden or is no longer part of your plans, you can keep its history.

1. Choose **Archive** at the bottom of the plant card. Enter a reason if you like, then click **Archive plant**. My Garden Planner records the local date as DD-MM-YYYY.
2. Select **Orchard → Archived** to find the full record, including its previous status, location, notes and photos. **All**, **Planted** and **Planned** show active plants only. Archived records stay off the map, harvest calendar and active counts.
3. Choose the **circular arrows** to restore the previous Planted or Planned status.

[![Archived Bluecrop blueberry with the archive date, reason, restore button and shredder](docs/screenshots/archived.png?v=1.0.1)](docs/screenshots/archived.png)

**Permanent deletion** is a separate action. Click the shredder in **Archived** or the trash icon on an active card or in **Edit plant**. Click **Confirm deletion** on the same button to delete the record permanently. Press **Esc** or click elsewhere to cancel.

ZIP backups include both active and archived plants. Older records open as active. Use version 0.7.0 or later to restore backups that contain archived plants.

### Individual tree management

Only the fruit species is required. Add a variety, planting date, location, status, notes and photos as needed. **Planting Date** can be blank or as precise as you know, for example **2026**, **Nov 2026** or **15 Nov 2026**.

The card header shows the recorded planting date, ripening period, location and rootstock. Click the pencil beside the species name to edit the plant. In the form, the pencil beside **Variety details** opens a personal description for this plant. You can start with the reference text and clear your changes to show the catalog description again.

For an unnamed seedling, select **Chance seedling** under **Variety**. The app fills in the rootstock where applicable. A later variety change preserves any rootstock you entered manually.

**Variety details** updates when you change the cultivar. Where a source provides them, summaries can include ripening time, fruit characteristics, uses, and growing notes. Your own **Notes** and **Photos** remain separate from the shared catalog.

## Home and weather

[![Home dashboard with a real seven-day forecast for the sample location, orchard counts and seed stock](docs/screenshots/home.png?v=1.0.1)](docs/screenshots/home.png)

Open **Home** for varieties ripening now or starting in the next 14 days, planted beds, harvests this month and seed lots expiring this year. The dashboard uses dates from your journal.

Select **Weather location** to enter coordinates, use a bookmark or choose a point on the map. Enable weather to see current conditions and a seven-day forecast including today. The app saves the point locally and sends coordinates rounded to two decimals to Open-Meteo. **Reset selected location** stops forecast updates.

For a location in Slovenia, open **Precipitation radar** to view the ARSO images. If ARSO is unavailable or more than 20 minutes behind, the app checks [1a-vreme.si](https://www.1a-vreme.si/radarska-slika-padavin/) for the precipitation layer. Both feeds cover the whole region and receive no garden coordinates. The map stays in place and the timeline follows the available images. The second source appears only when requested. A green dot marks the displayed feed and red means unavailable. Hover over a source for its status. Check the observation time if both feeds are delayed.

The temperature anomaly chart is available in supported European regions. These views require internet access. If an update fails, Home can show the last forecast from the current session. Your journal and seed inventory still work offline.

## Vegetable garden

**Work in progress (WIP).** The garden and seed inventory are under active development.

[![Sample vegetable garden](docs/screenshots/garden.png?v=1.0.1)](docs/screenshots/garden.png)

Open **Garden** to try the sample or choose **+** to start with an empty plan. The sample is temporary. Choose **Save as…** to keep your changes in a new garden. Saved gardens are included in journal backups.

Select a shape to draw a bed, path or greenhouse. Click a dimension to edit it or use the A–B tape to check distances. Lock beds before previewing an automatic layout with **Arrange**. Drag one of six starter vegetables onto a bed or use **Crop and variety** to select from 52 crops, five maize subtypes and 186 varieties. Set the planting status and harvest months. In **Seed inventory**, track lots and their origins, carry stock between seasons and prepare a shopping list. Back up the journal before upgrading. Earlier versions can lose seed data if they save the journal. See the [Garden walkthrough](https://github.com/Fey142/My-Garden-Planner/wiki#vegetable-garden) for measurements and layout controls.

[![Seasonal seed inventory with a selected Begunec tomato seed lot](docs/screenshots/seed-inventory.png?v=1.0.1)](docs/screenshots/seed-inventory.png)

[![Home-saved lettuce seed showing original source and harvest year](docs/screenshots/seed-detail.png?v=1.0.1)](docs/screenshots/seed-detail.png)

**Work in progress** · The starter vegetable catalog is incomplete. You can add custom names. The orchard calendar tracks fruit ripening. An integrated vegetable sowing calendar and automatic climate adjustments are planned.

## Screenshots

Select any screenshot to open it at full size. The example map uses a synthetic GeoTIFF to show the local map viewer. The illustrated plot is not included in the download.

| Orchard | Add plant |
| --- | --- |
| [![Orchard](docs/screenshots/tree-details.png?v=1.0.1)](docs/screenshots/tree-details.png) | [![Add plant](docs/screenshots/add-tree.png?v=1.0.1)](docs/screenshots/add-tree.png) |
| **Archive** | **Calendar** |
| [![Archive](docs/screenshots/archived.png?v=1.0.1)](docs/screenshots/archived.png) | [![Calendar](docs/screenshots/harvest-overview.png?v=1.0.1)](docs/screenshots/harvest-overview.png) |
| **Location** | **Weather** |
| [![Location](docs/screenshots/orchard-map.png?v=1.0.1)](docs/screenshots/orchard-map.png) | [![Home forecast](docs/screenshots/home.png?v=1.0.1)](docs/screenshots/home.png) |
| **Vegetable garden (WIP)** | **Seed inventory (WIP)** |
| [![Garden](docs/screenshots/garden.png?v=1.0.1)](docs/screenshots/garden.png) | [![Seed inventory](docs/screenshots/seed-inventory.png?v=1.0.1)](docs/screenshots/seed-inventory.png) |
| **Home-saved seed** | |
| [![Home-saved seed detail](docs/screenshots/seed-detail.png?v=1.0.1)](docs/screenshots/seed-detail.png) | |

## Installation

### Windows 11 portable app

1. Open the [latest release](https://github.com/Fey142/My-Garden-Planner/releases/latest) and download the Windows ZIP under **Assets**.
2. In File Explorer, right-click the ZIP and choose **Extract All**. Use a folder where you can save files.
3. Open the extracted **My Garden Planner** folder and double-click **My Garden Planner.exe**.

The version number appears beside **My Garden Planner** in the top bar. The portable app uses .NET Framework 4.8 or 4.8.1 with WPF on x64 Windows 11. The executable is unsigned. The WebView2 bridge is stored under Data; the updater may initially stage both DLLs beside the executable and moves the verified copies after startup. New CLSS downloads require the Microsoft Edge WebView2 Runtime. Your trees and personal photos are stored in the **Data** folder beside the executable. Export a backup before replacing or moving an existing installation. Reference books open offline inside My Garden Planner using the built-in Windows PDF renderer. Press **Ctrl + F** to search the current book. The search indexes in `Catalog/pdf-search-*.gz` are derived from the text layers of the eight PDFs and follow the same terms as the source books. If a PDF changes, update `references/books.csv`, run `python src/prepare-pdf-search.py` with `pypdfium2` installed and rebuild. Normal builds use the prepared indexes.

**Upgrading from 0.9.0 or earlier** — Install 1.0.1 manually (or use 0.9.1 as an intermediate upgrade). Older installers check downloads against the previous GitHub repository address.

1. Export a ZIP with **Backups → Export backup** and close the old app. Save any custom catalog files separately.
2. Extract the new Windows ZIP into a separate writable folder and run **My Garden Planner.exe**.
3. Choose **Backups → Restore backup**. Check your plants, photos, gardens and map bookmarks before moving the old folder. Reselect preferences in the new installation.

**From 0.9.1 onward** — In a portable installation, open **Settings → Updates** to check for future releases. The app verifies the download and saves a backup before replacing distribution files. After a successful restart it removes temporary update files. Failed installations keep recovery files. Source checkouts do not install updates.

### Reference books

The repository includes eight PDFs in [references](references/). The portable app keeps seven of them in the **references** folder beside **My Garden Planner.exe**. It reads *Trsni izbor 2022* from the asset pack when the separate PDF is absent. This preserves the package layout expected by the 0.9.5 updater. To restore missing books, copy the corresponding PDFs from the source checkout. [books.csv](references/books.csv) lists filenames, byte sizes and SHA-256 hashes. Catalog suggestions, descriptions and photos work without the separate books.

Consult the [edition guide](Catalog/Sadni-izbor.md), [source register](Catalog/sources.tsv), and [Praktični sadjar at dLib](https://dlib.si/details/URN%3ANBN%3ASI%3ADOC-USN4KIMJ) for bibliographic information. A different scan of the same book may have a different hash or pagination.

### Build and run from source

Only developers need this step. The build uses Windows PowerShell 5.1 and the .NET Framework compiler. The first build downloads the pinned Microsoft.Web.WebView2 1.0.4402.50 SDK from NuGet and verifies its SHA-256 checksum. Later builds can reuse the cached SDK. Include `Microsoft.Web.WebView2.Core.dll`, `WebView2Loader.dll` (x64) and the [third-party notices](THIRD_PARTY_NOTICES.md) alongside the executable in a portable build.

1. Clone or extract the project into a writable folder. Open PowerShell in its root.
2. Close any running copy before rebuilding. Run the following commands in order.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1
& ".\My Garden Planner.exe"
```

The [build script](src/build.ps1) embeds the catalog and translations and builds a separate ZIP for images and search indexes. For subsequent launches, double-click **My Garden Planner.exe**.

To add a single book, place it in the **references** subfolder next to the executable with the exact manifest filename. To verify and copy the complete set from a local folder, use the [restore script](src/restore-books.ps1). Replace the example path with your own. The script checks SHA-256 hashes, skips existing matching books and never downloads files.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\src\restore-books.ps1 -Source "D:\OrchardBooks"
```

### Automatic satellite and aerial imagery

Location remembers the last map center, zoom and layer when you leave the tab or close the app. Picking a point for a plant leaves this view unchanged. Manual POF16 transfers stop when you leave Location.

Open **Layers** to choose **Automatic**, **DOF25** (Slovenia), **Satellite imagery** or **Street map**. Automatic selects a background for the area and reuses local HD imagery. Only an explicit download choice under **HD** requests new POF16 squares.

Open **Bookmarks** in the map toolbar. The button shows the saved name when the center and zoom match a bookmark. The menu highlights that view and lists zoom levels. Choose **New bookmark** to save the view, the pencil to rename or move it, or the trash icon to confirm removal. Use the arrow keys to navigate, Enter to select and Esc to close. Bookmarks are saved locally and included in ZIP backups. Older backups have no bookmarks.

Search for decimal GPS, DMS, or D96/TM coordinates.

Select **Location** or the pin beside **Location** to open the map. Press **Ctrl+F** to focus the map search. Type a place name such as `Ljubljana` and press **Enter** or choose the arrow. Click a suggestion or use the arrow keys and **Enter**. To narrow results, add a region or country after a comma, e.g. `Springfield, Massachusetts`. The search accepts names without accents. Selecting a town moves the view. Click the trunk location separately to place a tree.

Place names come from a local [GeoNames](https://www.geonames.org/) extract of worldwide towns and cities with additional settlements in Slovenia. Coverage is incomplete and does not include street addresses. Search text stays on your device. Displaying the resulting area requests map imagery online.

The map selects a service locally using the center of the view. Wide views use Sentinel-2. At closer zoom levels the app requests regional imagery first and only loads satellite tiles for missing or transparent areas.

| Area | Detail layer | Appears from zoom |
| --- | --- | --- |
| Slovenia | GURS CLSS POF RGB, with DOF025 fallback | 13 for cached detail, 16 for manual HD downloads |
| Austria | basemap.at Orthofoto | 13 |
| Switzerland | SWISSIMAGE | 13 |
| Other areas | OpenAerialMap where available | 15 |

Coverage, dates and accuracy vary. The country outlines are approximate. Near a border, center the view on the orchard. When a close-up has no detail, the map can return to a readable overview. Manual zoom is still available.

### Worldwide satellite imagery

The background from [EOxCloudless](https://cloudless.eox.at) uses Copernicus Sentinel imagery from 2016 and 2017 with approximately 10 m source pixels. Use it to find the orchard. New plantings may be missing and individual trunks are too small to locate reliably. Zooming past level 14 enlarges the same tiles.

For a measured location, enter latitude followed by longitude in decimal degrees, e.g. `-33.8688, 151.2093`. **Search** centers the map and places a temporary marker. Select **Add plant here** or, in the location picker, **Confirm location**. Save the tree to keep the position.

The global view covers the Web Mercator range (approximately 85.05° S to 85.05° N). Within the existing regional grid (13–17° E, 45–47.1° N), trees retain D96/TM coordinates (EPSG:3794). Elsewhere, the app saves WGS84 latitude and longitude. Backups preserve both formats. Use this build or later when restoring worldwide locations, as older builds only understand the regional grid.

### Aerial imagery for Slovenia

The map uses GURS when you zoom in on Slovenia. Search for a nearby town or enter latitude and longitude. Click the trunk position, check the orange dot and open **+ → Add plant here**. To move an existing tree, use the location pin in **Edit plant** and confirm the new point before saving.

The map automatically displays saved **GURS CLSS 2023–2025 POF RGB** imagery (POF16, 16 cm per pixel). For new detail, center your orchard, zoom to level 16 or closer and click **HD**. Choose **Download nearest square** for the closest missing square. With at most ten 1 km² squares in view, **Download visible squares** can request several at once. The preview stays visible during the transfer. Searching and moving around the map use no POF16 attempts.

The app opens the [CLSS viewer](https://clss.si/) through WebView2 and downloads one sheet at a time, starting near the center. Each file can exceed 80 MB. Before displaying it, the app verifies the 6250 × 6250 GeoTIFF, D96/TM registration and pixel spacing. Choose **Stop download**, move the map, change zoom or leave Location to cancel the remaining work. An attempt already sent still counts. **Map imagery** shows the remaining local allowance of 20 attempts per rolling 24 hours on this Windows profile. The [provider's limits](https://assets.flycom.si/clss/navodila_pregledovalnik_clss.pdf#page=7) also apply to downloads made elsewhere.

**HD downloads are manual only.** An arrow indicates available imagery. Open **HD** and choose the nearest square or the visible area to send the selected square centers to CLSS. The orange ring shows transfer progress. A green border means all visible squares are cached. A clock marks an exhausted local allowance. Returning to the map, clearing the cache or reaching the retry time never starts a transfer.

If downloads are paused, **Map imagery** shows the reason and the earliest time for a manual retry in local time. An older version may have recorded only the deadline. The local count can still be positive during a server restriction. Waiting does not start a new transfer.

If you already have original POF16 RGB GeoTIFFs from CLSS or GURS, use **Location → Layers → Map imagery → Import POF16 files**. Select one or more files with their original names, such as `POF_461_101.tif`. At a close zoom the panel shows the nearest missing filename. Import works offline, even during a download pause. The app checks each file against the square in its name and skips squares already in the cache. It does not import infrared POFI files. Keep the originals outside the cache.

**Map imagery → Map cache** shows the size of downloaded tiles and high-resolution sheets. Choose 500 MB, 2 GB or 5 GB and confirm **Reduce to selected size** to remove older images while keeping visible and busy images.

To remove all cached imagery, including the current view and imported POF16 copies, stop any active POF16 transfer or import and confirm **Clear cache**. Busy files may need another attempt. Ordinary tiles can reload after you close the panel. To use POF16 offline again, reimport the original files or request a new download. Clearing the cache preserves the journal, bookmarks and remaining allowance. A new download uses the allowance.

Previously loaded sheets are available offline, including after a restart. Missing areas use [GURS DOF025](https://www.e-prostor.gov.si/podrocja/drzavni-topografski-sistem/daljinsko-zaznavanje/) (25 cm) where available, including at overview scales, when the limit is reached, or if WebView2 or the viewer is unavailable. The integration uses the public viewer and may require updates if its interface changes. Check positions on site when accuracy matters.

### Optional custom map for private builds

The CLSS cache requires no setup. A separately configured private build can override the automatic map with a local GURS DOF025 file. It expects a GeoTIFF with a model transformation matrix, PixelIsArea registration, D96/TM (EPSG:3794) coordinates, and a resolution of 0.25 m per pixel.

1. Supply a compatible, lawfully obtained image at `references/orchard-orthophoto.tif`.
2. Copy [OrchardLocation.example.cs](src/OrchardLocation.example.cs) to `src/OrchardLocation.local.cs` if the local file does not already exist. Set the center to the image midpoint in easting and northing.
3. Rebuild the application. The local configuration takes precedence over the example.

A compatible orthophoto opens automatically before you load online imagery. Search for a place or coordinates to switch to the online view. Without a compatible image the app goes straight to the online map.

## Getting started

English is the default. Open the gear icon and choose **Settings → Language**. You can change back at any time under **Nastavitve → Jezik** or **Einstellungen → Sprache**. My Garden Planner saves your choice in `Data/language.txt`. The app uses verified cultivar names in the selected language where available. Your notes, saved identifiers and the original reference books stay unchanged.

1. In **Orchard**, click **Add plant** and choose **Apple** under **Fruit species**.
2. Search for **Gala** in **Variety** and review **Variety details**.
3. Choose a rootstock or **Unknown**. Set the status to **Planned** or **Planted**.
4. Add a location, planting date, photos, or notes as needed. Click **Save plant**.
5. Find the tree in the list. Use **Edit plant** and **Save changes** to update it.
6. Open **Calendar** and choose **Edit** beside a plant under **No ripening date**. Add a period and save to see it on the timeline.
7. Choose **Backups → Export backup** and keep the ZIP on a separate device.

## Technology stack

| Component | Implementation |
| --- | --- |
| Desktop interface | C#, WPF, [XAML](src/Main.xaml), .NET Framework |
| Orchard records | [Local JSON storage](src/Store.cs), managed photo files, ZIP backups |
| Harvest calendar | [Annual ranges and WPF timeline](src/Harvest.cs) |
| Cultivar search | [C# catalog](src/Catalog.cs) and UTF-8 TSV resources |
| Map | [WPF and GeoTIFF](src/Map.cs), [online maps](src/OnlineMap.cs), [automatic imagery](src/AutoMaps.cs), [tile client](src/MapTiles.cs) |
| Build and tests | Windows PowerShell, Framework C# compiler, [test harness](src/Test.cs) |


## Privacy and local data storage

The journal and local map require no cloud service. Opening **Location** or the location picker automatically requests imagery when using the online map. The app does not request map tiles at startup. New POF16 downloads require an explicit choice in **HD**. Optional weather updates send the chosen forecast coordinates rounded to two decimals to Open-Meteo. Each selected provider (EOX, GURS, basemap.at, swisstopo or OpenAerialMap) receives your IP address and the requested tile area, which can reveal the approximate orchard location. The app renders markers locally and sends no tree records, notes or personal photos.

The app caches viewed tiles under `%LOCALAPPDATA%\My Orchard Public` in separate `CLSS-2023-2025`, `GURS`, `EOX2016`, `basemap.at`, `swisstopo` and `OpenAerialMap` folders. These caches can reveal viewed areas. The CLSS folder includes downloaded sheets, the viewer profile and the local request counter. The viewer receives the centers of requested kilometre squares. Map caches are separate from orchard backups.

Use a private, writable directory outside any automatically shared folder.

| Local path | Contents |
| --- | --- |
| `Data/orchard.json` | Active and archived plants, archive dates and reasons, ripening periods, notes, optional coordinates, map bookmarks, saved gardens, seed lots and shopping lists |
| `Data/theme.txt` and `Data/plant-sort.txt` | Local palette and plant sort preferences |
| `Data/harvest-view.json` | Last harvest view, expanded species and pinned day (excluded from orchard backups) |
| `Data/weather-location.txt` | Optional forecast point saved on this device, excluded from journal backups |
| `Data/map-view.txt` | Last map center coordinates, zoom and layer on this device (excluded from orchard backups) |
| `Data/Photos/` | Managed copies of personal photos |
| `references/orchard-orthophoto.tif` | Optional private map |
| `src/OrchardLocation.local.cs` | Private build-time map center |
| `references/*.pdf` | Seven compressed offline reference books |

**Restore backup** replaces the current orchard and first saves a safety copy in `Data`. The ZIP includes active and archived plants, personal variety descriptions, user-added suggestions, bookmarks, gardens, seed records, shopping lists and personal photos. If local photos are missing or damaged, you can cancel or continue with a recovery copy. This copy restores all records and usable photos. The original journal and damaged files are kept separately in its `Recovery/` folder. Incomplete incoming backups are rejected. Keep separate copies of the books, map, and local configuration.

Git ignores private paths and build outputs. A locally built executable can contain the orchard center. Keep it, backup archives, and personal screenshots out of public issues and pull requests.

## Roadmap

See the [project roadmap](ROADMAP.md) and [changelog](CHANGELOG.md).

These are proposed priorities for community discussion. They are not shipped features or release commitments.

- **Asset licensing** — document redistribution rights for bundled assets.
- **Regional cultivars** — expand documented synonyms, cited descriptions, and reusable cultivar photographs for underrepresented fruit types.
- **Map setup** — let growers configure a compatible local image and its center without recompiling.

## Separate asset pack

The app stores images and offline search indexes in **Data/My Orchard.assets.zip** after first launch. Journal backups exclude this file and the two WebView2 bridge DLLs. Launching the build from PowerShell 7 runs the same Windows PowerShell 5.1 build as a direct invocation. This keeps the pack byte-identical across shells for unchanged inputs on the same system.

## Preparing update packages

These steps are for the maintainer and private testing. Public distribution requires [written permission](LICENSE).

Build the executable from a clean checkout without private location settings. The branded ZIP and the in-app updater use [one distribution file list](src/distribution-files.txt). From the repository root, provide an empty output folder.

```powershell
git fetch --tags
.\src\build-distribution.ps1 -Version 1.0.1 -OutputDirectory .\dist\1.0.1
```

Use the target version in place of 1.0.1. The script selects the highest earlier stable version tag. Before building, check that it matches the last published release and put that release’s full Windows ZIP and SHA256SUMS.txt in `dist/<base>/`. For an offline checkout, specify `-BaseVersion` and optionally `-BaseZip` with the checksum file beside it. Packaging stops if the base cannot be verified or the update is not smaller.

Keep temporary builds in `dist/_work/` and the three release files in `dist/<version>/`. Store review notes and personal data elsewhere. Attach all three files to the same draft GitHub release.

- `My-Garden-Planner-<target>-Windows.zip` contains the complete application for new installations and fallback.
- `My-Garden-Planner-<base>-to-<target>-Update.zip` contains the changed files and update manifest.
- `SHA256SUMS.txt` covers both archives.

Use the entire version section from [CHANGELOG.md](CHANGELOG.md) for the GitHub release body, including every heading and bullet. Put the installation instructions under a separate `## Installation` heading after the changelog. The publication script checks the draft against the version heading and full text before publishing.

Publish the prepared draft from the main checkout with `.\src\publish-release.ps1 -Version 1.0.1 -Publish`, substituting the target version. This requires an authenticated GitHub CLI. The script checks the draft assets, publishes it and verifies that the latest stable release matches all three local files before removing older version folders and `dist/_work/`. If GitHub has not updated yet or publication was done manually, run the same command without `-Publish` to verify and finish cleanup. Keep the latest version for the next update.

Verify both downloads against the checksums. Test the update on a clean copy of the previous release and check that the resulting files match the full ZIP. A client without a compatible direct update uses the full ZIP.

## Contributing

Read the [contribution guide](CONTRIBUTING.md). For vulnerabilities, follow the [security policy](SECURITY.md).

Growers, pomologists, photographers, translators, and developers can all help. A correction with a page reference is as useful as a code change.

- **Cultivar records** — include the fruit species, original spelling, source, edition, and page or accession number. Provide evidence for synonyms and preserve conflicting accounts separately.
- **Photos** — document cultivar identity, photographer, source URL, reuse license, and any edits. Avoid images that reveal private locations.
- **Bug reports** — include Windows version, reproduction steps, and expected and actual behavior. Use fictional trees and remove identifying information.
- **Code changes** — keep changes focused, check the [Git allow-list](.gitignore), and test in a clean working copy.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1 -Test
```

The tests use temporary orchard records and separate processes to exercise persistence. Without a local map, the test harness generates a synthetic GeoTIFF. It also checks catalog links, image decoding, and backup recovery.

## License

Starting with **0.9.6**, the [My Garden Planner Personal Use License 1.0](LICENSE) covers the application, source code, documentation, Wiki and protected original catalog content. Copyright © 2026 Miha Katnik. The source is available for inspection and private modification.

- **For your own garden**, you may install the app, build a private copy, make backups and restore your journal for free. Your own entries, photos and locations remain yours.
- **To contribute**, you may fork the project on GitHub and submit improvements under the [contribution terms](CONTRIBUTING.md). Share the official release link with other growers.
- **For commercial or organizational use, redistribution, rebranding or reuse of protected content in another product**, [request written permission](https://github.com/Fey142/My-Garden-Planner/issues/new) from Miha Katnik first. Keep copyright and attribution notices intact.

The [MIT grant in 0.9.5](https://github.com/Fey142/My-Garden-Planner/blob/0.9.5/LICENSE) continues to apply to code previously offered under it. Separate rights also apply to individual components.

The [fruit icon register](references/fruit-icons/LICENSE.md) identifies 73 original project icons and their preview sheet under [CC0 1.0](CC0-1.0.txt). The later icons listed in the register, including the new fruit color variants, fall under the personal use license to the extent of the author's rights. The application name and logo have separate branding terms in section 4 of the license.

The Pomology overlay, its translations and adaptations retain [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). See [third-party notices](THIRD_PARTY_NOTICES.md) for other materials. Consult the [photo register](Catalog/variety-photos.tsv) for attribution and license links, including [National Fruit Collection](https://nationalfruitcollection.org.uk/) material under the Open Government Licence and images under various Creative Commons licenses. Preserve required credits and comply with the applicable terms for adaptations.

Redistribution rights for the reference books and compiled datasets still require review. Access to a source document does not establish permission to redistribute it.
