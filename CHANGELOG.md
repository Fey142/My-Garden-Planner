# Changelog

## 1.0.1

- Show radar sources on separate lines. Show 1a-vreme.si only when requested, mark the displayed source in green and unavailable sources in red, and keep the map size fixed during a switch.

- Verify each vegetable photo and icon in the application asset pack and include them in the expected file count.

- Expand the vegetable catalogue to 52 crop choices and 186 cultivars, including 89 newly researched cultivars with linked sources. Add approved original AI-generated illustrative crop photographs and icons to the garden and seed inventory. Rename Redkev to Črna redkev while preserving the original ID and search aliases.

- Automatically use 1a-vreme.si for the precipitation layer if ARSO times out, returns an unreadable image or falls more than 20 minutes behind. Keep the same map, zoom and location marker, adapt the timeline to available observations and return to ARSO when it catches up. Keep the last good image with its actual timestamp if neither source updates.

- Review fruit-colour artwork for 2,239 cultivars across 14 species; correct 314 paired icons and illustrative species images where supported by evidence. Keep uncertain cultivars and pollinator artwork unchanged.

- Show the complete fruit species and cultivar name in the Add plant and Edit plant header, wrapping longer names instead of truncating them.

## 1.0.0

### Home and weather

- Read the full changelog for the installed version offline in Settings → Updates.
- Open Home to see current and upcoming ripening, planted beds, harvests this month and seed lots expiring this year.
- Choose a forecast point on the map, use a bookmark or enter coordinates. View current conditions and a seven-day forecast from Open-Meteo. Explore weather charts and precipitation radar where available. The journal and seed inventory work without an internet connection.

### Garden and seeds

- Choose from 42 vegetable crops, five maize subtypes and 97 varieties. Search the offline catalog in English, Slovenian and German, view sources and add your own entries.
- Record seed lots, packet details, quantities, expiry dates and the origin of home-saved seed. Carry stock to the next season once, without changing earlier records. Build a shopping list from missing stock or enter rows manually.
- Include seed data, custom names and shopping lists in journal backups. Existing journals open with an empty inventory. Back up before upgrading and avoid saving a seed journal with an older app.

### Map controls

- Size the bookmark button using the display scale and translated caption. Keep the menu aligned with the button.
- Switch layers with visual previews. Use HD for downloads. Location → Layers → Map imagery keeps offline imports, allowance information and cache controls accessible even when the daily allowance runs out.
- Open HD at zoom 16 or closer and choose the nearest missing square or the visible area (up to ten squares). Follow the orange progress ring during transfer. A green border indicates fully cached imagery and a clock marks an exhausted allowance.
- Choose a forecast location on the map independently of plant positions.

### Fruit catalog and research

- Review 1,387 cultivar entries. Group 138 verified duplicate labels into 104 groups, leaving 6,230 distinct cultivars. Keep the original names searchable and preserve saved plant records. Raspberry Clarita and BT RASTWO now lead to the same cultivar.
- Add 65 search synonyms for a total of 149 verified alias links. Keep uncertain identities separate.
- Expand offline coverage to 6,036 research profiles, 47,955 observations and 8,398 sources. The cultivar tables now show 47,697 of 93,450 possible trait fields. Preserve all 61 pilot descriptions and 284 original observations.
- Link directly to four horticultural research PDFs without temporary viewer parameters.

### Map downloads and offline use

- Import one or more original GURS CLSS POF16 RGB GeoTIFFs into the local map cache without a network request. Show the nearest missing filename, validate each square, skip existing copies and keep the original files. Imported imagery follows the same cache and clearing rules as downloaded imagery. The README and bundled instructions cover seed backups, weather location privacy, manual HD downloads, offline import and retry times.
- Distinguish the rolling local allowance from a CLSS rate limit, access denial, temporary service outage or a pause recorded by an older version. Show the next retry time, respect the server's wait and refresh the status as restrictions expire.
- Require an explicit download choice in HD for every new POF16 request or batch. Ignore previous automatic settings. Opening Location, panning, zooming, clearing the cache or waiting for a pause to expire cannot start a transfer. Keep DOF025 visible until the requested imagery is ready. Previously saved squares remain available offline. On short screens, settings scroll beneath the fixed close button.

## 0.9.8

### Cultivars and artwork

- Read 5,336 offline research summaries across 97 fruit choices in English, Slovenian and German. This release adds 3,341 summaries, 8,284 observations and 3,208 references. The catalog now links 20,228 observations to 4,500 cultivars and includes 4,613 references. Previous research records are preserved.
- Compare shorter trait descriptions in the table. Open Observation details under the source icon to read the full text, trial locations and citations. Keep HTTPS links to sources with encoded punctuation and PDF page numbers working on Windows.
- Find exact names and aliases first, then matches in the displayed name before partial matches in hidden aliases. Improve cultivar naming and include credited photos for Li jujube and Pakistan mulberry in source builds.
- Display matching apple headers and icons in green, yellow, yellow-red, red and dark red. Apples without confirmed artwork retain the red default. Extend color matches for sweet cherries and figs. Preserve catalog photographs and personal photos.

### Vegetable garden

- Open Garden beside Orchard, Location and Calendar. Explore the temporary sample, save it as a new garden or start an empty plan. Search six starter vegetables, drag crops onto beds and set planting status and harvest months. Saved layouts are included in backups.
- Draw rectangles, squares, circles, ovals, L-shaped beds, polygons, paths and greenhouses. Adjust vertices, resize with eight handles, rotate, duplicate, lock or align beds. Check overlaps, set north and undo or redo edits. Collapse either sidebar to enlarge the plan.
- Click dimensions on the plan or enter measurements and offsets in the sidebar. Use the A–B tape to measure distances. Preview automatic layouts with adjustable margins, columns and aisles. Fixed structures and locked beds stay in place.

### Location

- Return to the same map center, zoom and layer after changing tabs or restarting. Fit the full view on demand. Pick a plant location separately and see a red center in the green pin when coordinates are set.
- Open bookmarks beside location search, recognize the current view and zoom level, rename a bookmark independently of moving it and confirm deletions.
- Load regional imagery first and fill missing areas with satellite coverage. Show cached Slovenian POF16 imagery automatically. Choose the nearest missing square or the current view for new transfers, check the allowance and cancel downloads. Returning to Location does not restart them.
- Check cache size, trim older imagery or clear downloaded imagery after confirmation. Keep bookmarks, local maps, journal data and the download allowance intact.

### Maintenance

- Extend regression tests for maps, offline use, garden editing, backups and research profiles. Update the user guides, artwork notices and roadmap. Verify package digests before and after publication and retain the latest release for future updates.
- Refresh the README and Wiki with six English screenshots, a garden walkthrough and separate counts for catalog translations and research summaries. Check the full changelog before publishing and fix draft lookup in the release script.

## 0.9.7

### Catalog and artwork

- Choose Kousa dogwood (*Cornus kousa*) under Stone fruit or Arctic kiwi (*Actinidia kolomikta*) under Fruit vines. The catalog now offers 107 choices, including 155 new Kousa dogwood cultivars and 43 Arctic kiwi cultivars. Search in English, Slovenian or German, by botanical name or by documented aliases, including Cyrillic names and spellings without accents.
- See documented sex for 11 Arctic kiwi cultivars. Adam, Komandir and Teterev show white flowers and variegated foliage. Male kiwi and kiwiberry cultivars also show their own flowers in the list, plant card and live editor preview, including when selected by alias.
- Recognize Rock Heart by its yellow and red cherry illustration and icon. Its catalog photograph and research references are unchanged.
- Improve the background crop for Kousa dogwood and Arctic kiwi. Include all 137 matching illustration and icon pairs in the app and public build, with updated artwork credits.

### Cultivar information

- Compare 15 traits in three groups for any named variety. Icons follow the palette. Regional qualifiers stay visible and missing information is marked as unknown.
- Read 1995 verified research summaries offline in English, Slovenian and German, including the original 61 pilot profiles, 803 new descriptions and 1131 enriched existing descriptions. The current research catalog includes 11944 sourced observations and 1405 references. The ongoing review keeps ambiguous identities, unresolved conflicts and sources without adequate reuse evidence outside the publication tables. Keep historical descriptions, PDF links, personal notes, photos and saved ripening dates separate and unchanged.
- Open the book beside Variety details for citations and source links. External sites require an internet connection.
- Add 31 translated catalog summaries in Slovenian and German. Update the species tables, user guides, Wiki and catalog notices.

### Plant editor and fixes

- Keep six planting fields in a responsive header with three layouts. The planted/planned switch sits below the title, leaving more space for variety details.
- Keep the current search when reopening a dropdown by mouse or keyboard. Clear species, variety or rootstock with the × button to see all choices again.
- Preview a credited catalog photo in Photos before saving a plant. It updates with the variety and stays separate from editable personal photos.
- Keep the enlarged photo viewer and its close button within the current monitor. Press Escape to close it.
- Fix a crash when changing palettes with a two-color flower symbol (⚥) visible. Refresh its colors in the list, plant card and editor.
- Fix the download-marked WebView2 bridge startup failure on Windows without disabling system security checks. Validate the pinned bridge and use the verified embedded copy only on the documented local assembly-load failure.
- Clear the planting date or ripening period with the × button in each header field. Remove the redundant Clear buttons inside both calendars; changing one date leaves the other unchanged.
- Improve the fruit-colour palette and brush icon so both elements are visible consistently.
- Extend regression tests for multilingual search, all published research records, catalog identities, offline sources, cultivar artwork, editor layouts, date clearing, download-marked startup and palette changes.

## 0.9.6

- Review the new [My Garden Planner Personal Use License 1.0](LICENSE) before upgrading. Personal, noncommercial use remains free. Commercial use and redistribution require prior written permission. Earlier MIT grants, CC0 icons and separately licensed content retain their terms.
- Select the magnifying glass or press Ctrl+F to search within the current species and status filters. Press Esc once to clear the text and again to return to the species list. Click either part of the Add plant button to start a record. The orange plus stays separate until you save or cancel.
- Switch between monitors with different scaling settings. The window adjusts to each display and avoids repeated map redraws when switching tabs.
- The catalog includes 132 header illustrations and matching icons for 105 fruit choices. Color variants cover 616 cultivar entries across 13 fruit choices.
- Keep photo links intact after a failed edit. Reject ambiguous backups, duplicate plant IDs and invalid map positions. Explain access problems when opening a garden.
- Keep the archive form open when switching languages. Reuse unchanged calendar entries when moving between days and speed up repeated searches in plant notes.
- Bundle the 2022 grape appendix in the asset pack for compatibility with the 0.9.5 updater. Show small update sizes in kB or bytes.
- Kiwi headers show one fruit cut lengthwise on the vine. The header and icon show golden flesh for Dorì, Hort16A, Jintao, Jinyan, Soreli and ZESY002 (SunGold), a red center for Hongyang and green flesh by default.
- Find Kiwi under Actinidia chinensis, Actinidia deliciosa or Actinidia spp. Issai and Ananasnaya now appear only under Kiwiberry, including in older journals and backups. Jinyan, Bingo, Issai and Ken's Red have separate, source-linked notes on their parentage.
- The plant header and list icon show a red blush for six kiwiberry cultivars and wine-red fruit for Hardy Red, Ken's Red and Scarlet September Kiwi. Male pollinizers keep the default artwork.
- The plant header and list icon now follow fruit color for 7 gooseberry, 38 cherry plum and 151 fig entries. Figs use skin color. Unmapped cultivars keep the species artwork.
- The header and icon now show pink blueberries for Pink Lemonade, golden raspberries for Golden Queen and Sucré de Metz, and white Nanking cherries for Belaya, Leucocarpa and White Ninja.
- Search the 2022 Slovenian vine selection offline and open the relevant PDF page from each of the 60 regional cultivar notes.
- Plums and sweet cherries each have four fruit colors. The header and icon follow the selected cultivar for 80 plum and 125 sweet cherry entries, including existing plants.
- The header and icon now show yellow fruit for five Cornelian cherry cultivars and white, pink or blue grapes for 186 grapevine cultivars. The artwork follows the selected variety in the editor and updates existing plants automatically.
- Autumn olive has a new red-fruited header and icon. Selecting Amber or Fortunella (including Pointilla Fortunella) switches both to yellow fruit. Existing journal entries use the same artwork automatically.
- Plant sorting, grape use, fruit shape and species filters open from their controls and mark the active choice. Species, variety and rootstock suggestions open from the dropdown arrow. Typing in search fields, including place search, reveals results gently without replaying the animation on every keystroke. Menus respect the Windows animation setting.
- The calendar’s Show planned plants switch now uses a 450 ms Toggle Squash animation in all three palettes. It switches instantly when Windows animations are disabled.

## 0.9.5

- Tap Pill Glide moves the selection highlight between main tabs, plant filters, planting states, calendar groups, languages and color palettes. Turning off Windows animations makes selections change instantly.
- Find cultivars across languages, with or without accents. Variety suggestions and filtered plant results highlight matches, show the species’ botanical name in italics and display synonyms in the selected language. Combine a botanical name with a cultivar, for example `Malus domestica Gala`.
- Browse 105 fruit choices. Find flat peaches under Peach and flat nectarines under Nectarine. Filter varieties by shape or search for a flat fruit directly in English, Slovenian or German. Older journals retain their identifiers, illustrations, notes and photos.
- Add Canoppe, Cookie and Tintosa from the breeder’s flat nectarine catalog. Keep 12 entries of uncertain shape under All and combine five overlapping peach rootstock listings without losing citations.
- Show the localized species name and italic botanical name in the plant editor and species filter. A third line appears only when a matching synonym explains the result. Search across English, Slovenian, German and botanical names with or without accents. Exact matches come first and matching text is highlighted.

## 0.9.4

- Keep the species illustration and live cultivar name in view when adding or editing a plant. The header scales with the window and fades into the current color palette. Clear the species to return to a compact heading.
- Show preferred names for 210 cultivar choices, up from 86. Search across synonyms in English, Slovenian and German. Saved plant identifiers are unchanged.
- Document the review of 6,170 cultivar choices. Of these, 5,408 were verified, 695 remain partially verified and 67 are ambiguous. No cultivar records were merged.
- Match confirmations, warnings and the photo viewer to the app theme. Press Escape to keep editing an unsaved plant. Photo and backup selection still use Windows file dialogs.
- Offer a smaller update from 0.9.3 alongside the full Windows package.

## 0.9.3

- Show documented English, Slovenian and German cultivar names in suggestions, plant records and the calendar. Search across aliases without accents. Keep original spellings in saved records and fall back to catalog names when no local name is documented.

- Open the installed version’s changelog offline from the document icon beside the update check. Close it with the top-right X or Esc.

- Review the full release notes in a themed, scrollable confirmation window. Use the download icon to install, or cancel with the cross or Esc.

- Split Other fruit into six groups and move Schisandra from Berries to Fruit vines. Add plant and Edit plant now show counts for ten groups and sort species by their displayed names in English, Slovenian and German. Search still spans all groups. Existing species IDs and saved plants are unchanged.

- Use My Garden Planner filenames for full and incremental updates. Versions 0.9.1 and 0.9.2 use the full Windows ZIP. Earlier versions require a manual upgrade.

## 0.9.2

- Preserve the 0.9.1 portable update file manifest by embedding the new Pomology and grape-use tables in the executable. Source tables remain available in the repository.

- Add the scientifically documented Teran, Terrano and Slovene Teranovka search aliases to Refošk without a duplicate cultivar; clarify the protected wine name in its localized description.

- Compare the 20 current Sadika na dom grape listings with the catalogue and add only the 15 missing varieties, including independent descriptions where available, retail-source labels where not, three-language summaries, use filters and documented female flowers for Talisman. The grapevine catalogue now has 189 choices.

- Include all 60 varieties in the supplied Slovenian vine selection (Appendix 2), adding 42 distinct cultivars for 174 grapevine choices. Add regional recommendation/permission notes, independently sourced descriptions and Slovenian/German translations; distinguish white and red Chasselas and Moscato Giallo/Bianco while retaining legacy names as search aliases. Document the female flowers of Cipro and Pikolit.

- Add an approved dedicated flat peach icon, maintaining separate catalog entries for peach, flat peach and nectarine.

- Integrate 2,670 attributed Pomology.eu fruit profiles, with 1,992 additional deduplicated cultivar choices and localized summaries, including 30 newly added fruit groups with approved original species illustrations and icons. Add trifoliate orange as a separate species with seven independently sourced selections and Slovene search aliases (Trilistni citronovec and sibirska limona). Add black raspberry as a separate species with Cumberland, Jewel, and Purple Royalty (a red-black hybrid), with dedicated approved images. Unify table and wine grapes under the Grapevine display name (unchanged stable species key), with 45 new Pomology wine cultivars, a compact usage selector beside the Variety label and plant-card usage. Add strawberry guava (red and yellow forms) and Cas guava as separate species with dedicated approved illustrations. Normalize initial capitalization of cultivar and rootstock display names across all languages without changing saved names or historical source spellings. Make passionfruit searchable by its Latin genus and species name; reopening suggestion dropdowns preserves unfinished searches and the grape-use filter no longer closes live species suggestions while typing. Species-level and collective designations are references rather than duplicate cultivar choices. Preserve existing cultivar names, historical references and personal plant records; add sourced sex metadata for new kiwi selections. Add 30 documented rootstock options and six sourced reproductive classifications for the new groups.

- Display a small blue male, rose female or blue/rose combined sex symbol beside cultivar names in plant lists, cards, suggestions and the edit form. Classify 305 entries, including six in newly added species, across kiwi, kiwiberry, sea buckthorn, pistachio, carob and persimmon, including all 54 kiwi and 15 persimmon choices; a question mark explicitly marks uncertain or unknown sex. A separate P denotes 21 independently documented parthenocarpic entries (six kiwi, 15 persimmon). Add four persimmon entries from Pomology.eu, link all ten listed profiles, use the original Cioccolatino name with Čokolatino as a Slovenian search alias, and distinguish the American persimmon Meader and the Sicilian regional designation Vaniglia di Misilmeri. Preserve the male-pollinator calendar restriction and original names.

- Replace Check now with a circular arrow that spins while checking for updates. The tooltip and accessible name follow the selected language.

- Show a small red dot on the Settings button and beside the Updates heading whenever a new version is available.

## 0.9.1

### Backups and location search

- Restore a valid backup even if the current garden has missing or damaged photos. A new prompt in English, Slovenian and German lets you cancel or save a recovery copy with all records and usable photos. The ZIP keeps the original photo references and any damaged files separately under `Recovery/`.
- Check the incoming ZIP before replacing photos. Reject incomplete backups and keep manual exports and pre-update backups strict.
- Find towns whose names begin with numbers, including 100 Mile House and 108 Mile Ranch. Invalid coordinates still show a validation message.

### Updates and packaging

- Use the renamed My-Garden-Planner GitHub repository for release checks and exact download URL validation. Install 0.9.1 manually when upgrading from 0.9.0 or earlier.
- Clean up downloaded packages, extracted files and rollback copies after a confirmed update. Keep recovery files if installation fails.
- Share one distribution file list between the installer code and both packaging scripts. Build the image and search index pack with the same Windows PowerShell runtime from either shell.
- Rename the multi-species catalog table to `Catalog/variety-details.tsv`. The app can still read the former `saskatoon-details.tsv` when the new table is absent.
- Update the Windows instructions, catalog guide, image inventory and upgrade guidance for all 75 species.

## 0.9.0

### Branding and compatibility

- Rename My Orchard to My Garden Planner with a new garden-themed icon, app title and localized backup prompts. Keep the existing journal format, data directory, map-cache path and update protocol.
- Provide a branded portable distribution and an identical-binary compatibility distribution for existing My Orchard installations. Verify upgrades and rollback without changing personal records.

## 0.8.6

### Localization

- Use Mirabolana as the Slovenian name of cherry plum (Prunus cerasifera), preserving the previous Češnjeva sliva label as a searchable alias and maintaining existing plant identities.

### Catalog

- Add 1,379 sourced cultivar and named selection entries across the remaining 15 fruit types, with English, Slovenian and German summaries and source links. Distinguish documented hybrids, historical names, research selections and ornamental strawberry-tree cultivars. Retain Japanese wineberry without verified cultivars.

- Add Japanese rose hip (Rosa rugosa) as a distinct berry species with localized names and an original AI-generated species photograph, retaining the general rose hip entry. Keep the flower and bud visible in the panoramic card header. Add a dedicated generated fruit icon rather than reusing the ordinary rose hip icon.

- Add 25 sourced Japanese rose hip cultivars, fruit selections and research accessions, with English, Slovenian and German summaries. Distinguish hybrids, sparse-fruiting ornamental cultivars and unverified fruit traits.

- Add 57 sourced loquat, rowan and service tree cultivar and selection entries with localized descriptions. Identify five documented rowan hybrids and their parent species in descriptions; retain European crabapple without named cultivars.

- Add 100 sourced cherry plum, Nanking cherry and blackthorn cultivar, historical designation and selection entries with English, Slovenian and German summaries; label documented and possible interspecific crosses and uncertain parentage rather than treating all as pure species.

- Add 197 sourced pecan and pistachio cultivar and selection entries with localized descriptions; mark 45 male pistachio pollinizers so they cannot have ripening dates or appear in the calendar. Pecan flowering types I and II remain fruit-bearing.

- Add 60 sourced Akebia and Schisandra cultivars and selections (36 and 24 respectively), including original-name aliases, localized summaries, documented species and hybrid ancestry, and distinctions between registered cultivars and research selections.

- Add 215 sourced boysenberry, American cranberry, goji and sea buckthorn cultivar and selection entries (13, 76, 46 and 80), with localized descriptions; mark 12 verified male sea buckthorn pollinizers. Retain wild bilberry without named cultivars. Keep male-sterile fruit-bearing goji selectable in the calendar.

## 0.8.5

### Calendar

- Align the no-plants-ripening message vertically with the selected date and center the entire summary vertically between the graph and the outer card border, preserving its left alignment.

- Identify documented male pollinator cultivars automatically, display Pollinator instead of a ripening period, disable the date picker and exclude them from every harvest-calendar view.

### Localization

- Use Bavarski kivi and Rumeni dren as the Slovenian names of Kiwiberry and Cornelian cherry throughout the app while preserving previous names as searchable aliases and retaining existing plant identities.

### Catalog

- Add 130 sourced cultivar and selection entries for kiwiberry, jujube, Japanese quince, autumn olive and Cornelian cherry, with English, Slovenian and German summaries and source links. Distinguish male pollinizers, trade names and registration candidates where documented.

## 0.8.4

### Calendar

- Make the selected-day harvest summary about 20 percent more compact than before, center it vertically while keeping the left alignment, use white text in dark palettes, and let users click a plant to edit that exact record.

### Distribution

- Move static species and cultivar images, fruit icons, panorama, PDF search indexes and the place search index into a stable, read-only Data/My Orchard.assets.zip pack (excluded from journal backups). Keep a legacy embedded build for older updaters. Load both WebView2 bridge libraries from Data, including during updates.

## 0.8.3

### Updates

- Make available updates more visible with a larger red arrow inside a red circle next to the Settings icon.
- Prefer a smaller verified update ZIP containing only changed distribution files when available for the installed version, with the full package as fallback.
- Display downloaded and total MB and transfer speed; show only the current release changes in the confirmation dialog.

## 0.8.2

### Updates

- Check GitHub Releases silently at startup or manually in Settings. A small green arrow marks an available update.
- Download and verify the portable package, back up the journal and replace only distribution files through an external updater process.

### Plants

- Show separate empty messages when there are no planted, planned or active plants. Search and filter guidance appears only when relevant records exist.
- Use plant terminology instead of tree terminology in English list, map, editor and backup messages.

## 0.8.1

### Location

- Save, rename, recenter and delete named map bookmarks. A bookmark restores the map center and zoom without selecting a plant or changing the orchard collection.
- Include bookmarks in local storage and ZIP backups. Older backups open with an empty bookmark list.
- Search for D96/TM easting and northing or WGS84 latitude and longitude in decimal degrees or degrees, minutes and seconds. Invalid coordinates leave the map in place.

## 0.8.0

The main tabs are now **Plants**, **Location** and **Calendar**. The map and harvest tools remain in their familiar positions.

### Calendar

- Turn off **Show planned plants** to limit all three calendar views, counts and undated lists to planted plants. The calendar remembers this choice after restart.
- Distinguish planted and planned plants with green and amber bands and a two-item legend in all three calendar views. Grouped timelines show shared dates in olive (#898D4A) across all themes.

### Plants

- Replaced the drawn orchard with a panoramic image in empty views and on cards without species artwork.
- The Archived filter now shows a dedicated empty message when the archive is empty. Search and filter suggestions appear only when archived plants exist but none match.

### Location

- Fixed loading at maximum zoom-out by using Windows TLS defaults. Showing Retry no longer resizes the map or starts a new request.
- Show download and preparation progress in English, Slovenian and German using tile counts, received bytes or processed image rows. An indeterminate bar covers work of unknown length.
- Use overview imagery for wide views and switch to local 16 cm POF sheets at orchard scale in Slovenia. Keep the last usable imagery aligned with the map during loading or provider outages.
- Reuse pending tiles, cancel obsolete requests and limit concurrent downloads. A single Retry action lets users retry a failed view without an automatic retry loop.

## 0.7.1

### Orchard Map in Slovenia

- Prefer GURS CLSS 2023–2025 POF RGB imagery at 16 cm per pixel. The map selects visible 1 km squares and aligns adjacent sheets in D96/TM.
- Save validated GeoTIFFs and reduced overviews locally for offline use. Downloads start only after the map settles at orchard scale, with a limit of 10 visible sheets and 20 download attempts per rolling 24 hours.
- Use DOF025 for areas without available POF imagery. The footer identifies the imagery source and the map keeps existing plant coordinates and markers.
- Use the public CLSS viewer through Microsoft Edge WebView2 to locate new sheets. Previously downloaded sheets work offline. The Windows ZIP includes both required DLLs.

## 0.7.0

### Plant archive

- Choose **Archive** on a plant card to keep a record of a plant you removed or no longer plan to grow. Add an optional reason in your own words. My Orchard records the local date when you confirm and displays it as DD-MM-YYYY.
- Search **Plants → Archived** to review the original status, location, photos, notes and other details. The active lists, map, harvest calendar and active counts exclude archived plants.
- Use the circular arrows to restore the previous Planted or Planned status. ZIP backups include archived plants. Existing records from earlier versions open as active.
- The shredder in **Archived** and the trash icon on a plant card or in **Edit plant** now ask for confirmation on the button itself. Click **Confirm deletion** to delete permanently. Press **Esc** or click elsewhere to cancel without losing unsaved edits.

### Plant cards and navigation

- The top bar shows the running version beside **My Orchard**. The taller plant header shows more of the species illustration and blends it into the background with less visible banding.
- The **+** beside **Photos** adds pictures without an empty upload area on the card. Archive and delete stay at the bottom as you scroll. Button borders now render correctly at 125% Windows scaling.
- Empty views keep the orchard illustration in proportion as the window resizes. When there are no planned plants, the shortcut in **Planned** opens the form with that status selected.
- New controls and tooltips are available in English, Slovenian and German.

### Harvest Overview

- All three views now share a crosshair, date marker and list of plants ripening on the selected day. Click to pin a date. Click another day or use the arrow keys to move the pin. Click the pinned day again or press **Esc** to release it.
- The pinned date survives view changes and restarts. Each timeline includes a short usage hint and an entry count. **Individual plants** shows the ripening legend, and grouped views also explain overlapping varieties.

## 0.6.0

### Plant cards and photos

- A shorter header brings planting date, ripening period, location and rootstock together below the variety. Empty fields disappear, and the description starts directly below the header.
- All 74 species have new AI-generated illustrations. The header shows the species, while verified cultivar photos and personal photos have separate sections.
- Use the pencil beside the species name to edit a plant. The Plants list now includes scientific names, with compact labels for grouped species such as *Amelanchier spp.* The add form now says **Save plant**.

### Personal descriptions and suggestions

- Edit a variety description for one plant, starting with the reference summary when available. Clearing the personal text restores the catalog description. Paragraphs and personal notes are preserved separately.
- Saving a plant remembers custom species, varieties and rootstocks as searchable **User added** choices. Varieties and rootstocks stay with their species. These choices survive plant deletion and are included in backups.
- Remove a personal suggestion with its trash button or **Shift+Delete**. Saved plants and built-in entries stay unchanged.

### Rootstocks and languages

- The catalog now covers **359 documented species and rootstock combinations across 50 species**, including propagation options and trial selections. Sources are listed in the catalog. Check compatibility before grafting.
- Choose **Own roots (ungrafted)** wherever the rootstock field is available. The picker starts blank and offers **Unknown**. Search and display names support English, Slovenian and German.
- Medlar now appears as *Mespilus germanica*. Its rootstock options include quince MA, BA and BA 29, hawthorn and wild pear seedlings.
- **Daylight Blaze**, **Mossy Midnight** and **Charcoal Grove** keep their English names in every language.

## 0.5.0

### Language settings

- Choose **English**, **Slovenščina** or **Deutsch** under **Settings → Language**. The interface updates immediately and keeps unsaved plant edits. English remains the default. My Orchard remembers the choice after restart.
- Translated the plant list and forms, calendars, orchard map controls, Harvest Overview, reference and PDF controls, backup dialogs and messages. Adjusted narrow layouts for longer labels.

### Species and variety details

- Added Slovenian and German names for all 74 fruit species. Search by a translated name to find the same catalog entry, varieties and rootstocks.
- Added offline Slovenian and German translations of 472 distinct cultivar summaries, including Saskatoon. Each summary retains its source and edition information. New or edited summaries fall back to English until a translation is available.
- Language changes preserve stored plant records, cultivar names, personal notes and original reference documents.

## [0.4.0](https://github.com/Fey142/My-Garden-Planner/releases/tag/0.4.0)

### Plants and photos

- **All fruit species** lists only species in your orchard, including planned plants. Different varieties and recognized aliases share one option. Search and status filters leave the choices available. Removing or reclassifying the last plant of the selected species returns the filter to **All fruit species**. Both plant forms still offer the full catalog.
- Use the **Sort by** icon to order plants by **Ripening time**. Plants with the same start date follow alphabetical order and undated plants come last. The plant card now shows the ripening period.
- The list uses species icons even when a plant has personal photos. Remove a photo with **×** and choose **Undo** within five seconds to restore its position. The original file stays untouched.

### Appearance and navigation

- Choose **Daylight Blaze**, **Mossy Midnight** or **Charcoal Grove** in **Settings → Color Palette**. The app applies the palette immediately and remembers it after restart.
- **Add plant** now sits beside the plant count. Compact icons open **References**, **Backups** and **Settings**. Dialog close buttons are centered and the toolbar highlight clears when a panel closes.

### Ripening calendar

- The picker shows three consecutive months and centers the month you select. A start date still marks seven days, including across New Year.
- If a new selection exceeds 100 days, the picker tries reversing the dates once. It reports the correction or asks you to shorten the period before confirming.

### References and cultivars

- Read all seven books inside My Orchard. Scroll continuously, zoom around the pointer with **Ctrl + mouse wheel**, toggle full screen with **F11** and search the current book offline with **Ctrl + F**. **Open PDF** in a cultivar description jumps to the cited section.
- Explore 46 **Saskatoon** cultivars with synonyms, offline descriptions and source links. The **Rdeči delišes** apple now has a corrected photograph.

## [0.3.0](https://github.com/Fey142/My-Garden-Planner/releases/tag/0.3.0)

### Harvest Overview

- Set an optional **Ripening period** in **Add plant** or **Edit plant**. Choose a start day to highlight seven consecutive days, extend the end date or clear the period. Ranges can cross months and New Year. The app stores the day and month separately from **Planting Date**.
- **Individual plants** lists plants in ripening order with the full date range, species, variety and location. Weekly divisions and hover details help you read the annual timeline.
- **Group by species** lets you expand and collapse each species. **Group everything** combines the whole orchard in one row. Green marks recorded periods, dark green shows overlapping varieties and gaps stay empty.
- Move the pointer across the combined timeline to see which plants ripen on a given day. Click to pin the date or use the left and right arrow keys. The app remembers the view, expanded species and pinned day after a restart.
- Edit plants directly from the overview. Saving refreshes the calendar and the **No ripening date** list. Existing records from 0.2.2 appear there until you enter a period.

### Layout and data preservation

- The navigation tabs move to a second row in narrow windows.
- Editing a plant preserves its original latitude and longitude when the map position has not changed. Orchard backups include the new ripening periods.

## [0.2.2](https://github.com/Fey142/My-Garden-Planner/releases/tag/0.2.2)

### Plant records

- The main list and forms now use **Plants**, **Add plant**, **Edit plant** and **Search plants**. The **Delete** button has a red trash icon.
- **Planting Date** accepts a year, a month and year, or a full date. You can also leave it blank. Saved records keep exactly the precision you chose, including existing year-only dates.
- Sort plants alphabetically by species and variety or by planting year in either direction. Undated plants appear last when sorting by year. The app remembers your choice after restart and keeps filters and the current selection when you change the order.

### Species and varieties

- The species picker shows the English name, scientific name and available alternative names in one entry for each of the 74 fruit types.
- Added 159 searchable cultivar entries with source links and synonyms where available, including 82 for haskap, 25 for medlar and 52 for mulberry. Updated the haskap species photograph.
- **Rootstock** now follows the selected species. It is hidden for 24 fruit types, including currants and cranberries. Switching to one of these species prevents a previous rootstock from being saved with it.
- Choose **Chance seedling** under **Variety** for any species. Where applicable, the app fills in the rootstock. Switching to a named variety clears only the automatic value and preserves a manual choice, even after reopening the record.

## [0.2.1](https://github.com/Fey142/My-Garden-Planner/releases/tag/0.2.1)

- Added 29 pawpaw cultivars from six sources. Search offline using Pawpaw, Asimina or Asimina triloba.
- Merged duplicate Boskopski kosmač apple entries. The historical spelling Boskoopski kosmač remains searchable, and existing records retain their photos, descriptions and citations.
- Included seven compressed PDFs for offline reading, covering six editions of Sadni izbor and Martin Humek’s Praktični sadjar (1923).
- Updated Git tracking rules, PDF file sizes and SHA-256 checksums for the reference library.
- Updated the application version, map client identifier, README, user guides and third-party notices for 0.2.1.
- Expanded automated tests for pawpaw searches, cultivar aliases and compatibility with existing tree records.

## 0.2.0

- Added offline header photographs for all 74 fruit species. A matching cultivar photograph still takes priority.
- Preserved the aspect ratio of portrait photographs and added source and license details on hover.
- Added a [species photo register](Catalog/species-photos.tsv) and automated checks for image selection and offline loading.

## [0.1.0](https://github.com/Fey142/My-Garden-Planner/releases/tag/0.1.0)

First public release for Windows 11. The portable ZIP includes the application, local catalog, user guide and credits.

### Features

- Manage planned and planted trees in a searchable Windows desktop list with notes, photos and optional locations.
- Search a local fruit catalog by species, cultivar, synonym or rootstock, and enter unlisted varieties.
- Read source-linked cultivar summaries and view available cultivar images and local reference books.
- Place and revisit tree markers on a compatible local orthophoto.
- Save orchard records locally and export or restore ZIP backups.
- Open the seven optional books from local files. Building requires no PDFs.
- Explore automatic regional imagery, a local GeoNames place search and an optional Open in Google Satellite browser link.
- View worldwide EOxCloudless satellite imagery and enter locations in decimal degrees.
- Use GURS DOF025 aerial imagery in Slovenia and select **Add tree here** to start a tree record at a map location.

### Repository preparation

- Documented building from source, external book verification, local storage, and the optional map.
- Added the MIT grant for original project code, third-party notices, contribution and security guidance, a roadmap, and GitHub issue forms.
- Removed 23 rootstock citations and their source record. Kept the Slovenian Fruit Selection entries.
- Expanded the credits for ten photographs and documented the CC0 dedication for the fruit icons and preview sheet.

### Redistribution

Review [distribution restrictions](THIRD_PARTY_NOTICES.md) before publishing source, data or binaries.
