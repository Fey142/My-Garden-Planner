# My Garden Planner roadmap

My Garden Planner is a free, offline orchard journal that helps growers preserve local cultivar knowledge. See the [user guide](README.md#key-features) for current features and the [changelog](CHANGELOG.md) for the full release history.

## Proposed improvements

These proposals have no delivery dates.

| Area | Remaining work |
| --- | --- |
| Cultivar description import | Review every new and updated entry for ripe fruit skin color. Update the [cultivar artwork register](src/CultivarArtwork.tsv) for verified colors with matching artwork. Check automatic header and icon selection using cultivar names and synonyms. Record unresolved cases for follow-up. |
| Cultivar trait completeness | Audit all cultivar profiles across the 15 structured categories, then research and fill evidence-backed gaps in prioritized batches. See the detailed plan below. |
| Cultivar names | Seek independent evidence for 695 partially verified and 67 ambiguous entries. Review possible duplicates and synonym conflicts before changing any identities. |
| New cultivar | Add the Nanking cherry (Prunus tomentosa) `Snövit` (search spelling `Snovit`), confirmed by the original Finnish Blomqvist nursery. Treat the Slovenian listing `Snovik` as a likely spelling error, not a second cultivar. Verify source reuse rights and distinct identity from the existing white-fruited selections before adding structured facts or artwork. [Original nursery](https://www3.blomqvistplantskola.com/product/vita-korsbar-prunus-tomentosa-snovit/) |
| Fruit shape evidence | Find reliable shape descriptions for the 11 peach entries and one nectarine designation marked `?` in the [shape register](Catalog/peach-shapes.tsv). Keep unresolved entries under All. |
| Regional coverage | Select the remaining passionfruit groups to research. Add documented regional names, edition-specific descriptions and identified photos with reusable licenses. Rare fig species remain outside project scope. |
| Catalog checks | Extend the existing citation and identity tests to flag missing attribution and conflicting links across all sources before packaging. |
| Harvest date suggestions | Use verified cultivar ripening observations to suggest a region-appropriate harvest window in the existing date picker. Open the picker on the first suggested month and softly highlight suggested dates in orange, distinct from selected dates. Never overwrite user-entered dates. |
| Map setup | Let growers configure compatible local imagery and its center without rebuilding the app. |
| Measurement units | Add a saved Settings choice between EU metric (m, cm, mm, °C) and US customary (ft, in, °F), independent of the interface language. Convert all applicable measurements in cultivar descriptions and traits, garden dimensions, grid spacing, scale, planting distances, areas (m² or ft²) and future weather readings and forecasts, including rainfall and wind speed. Accept input in the selected units. Convert ranges and approximate values consistently, preserve source precision and avoid rounding drift. Switching units must leave stored measurements, original descriptions and user notes intact. Test both systems in SL, EN and DE. |
| Precipitation radar | Extend the radar time slider to cover the last 24 hours. Show the date and time of the selected image and mark any gaps in coverage. |
| Weather | Extend the forecast point picker with place-name lookup and an option to follow the orchard or garden location. Cache the latest forecast for that location across restarts with a visible update time and clear offline status. Keep all journal features independent of connectivity in SL, EN and DE. |
| Ensemble forecast | Add an optional GFS ensemble forecast to Home / Weather, using the [Wetterzentrale ensemble diagrams for Žirovnica](https://wetterzentrale.de/de/show_diagrams.php?model=gfs&var=201&geoid=114102&lid=ENS&bw=true) as the proposed source and visual reference. Start with 850 hPa temperature and precipitation; allow 2 m temperature and precipitation if available. Resolve the diagram to the selected weather location or clearly label a verified nearest location, show forecast run, date/time, individual members, ensemble mean and spread/uncertainty distinctly from the operational forecast. Verify provider access and reuse/embedding rights before implementation; retain attribution and an external source link. Keep existing weather views and offline journal independent. Support SL, EN and DE. |

### Cultivar trait completeness after mass import

Use the 0.9.8 import as the baseline for targeted research.

- Generate a coverage matrix of every canonical cultivar and all 15 structured categories; count missing, partially documented and conflicting traits per species and category. Separate absent evidence from traits that are genuinely not applicable. Record the baseline and completion percentages.
- Prioritize ripening windows, pollination and pollinizers, disease resistance, cold hardiness and storage, then address the other missing fields, especially for cultivars with no structured profile.
- Search additional reliable online sources specifically for each gap: primary research, cultivar trials, breeders, official registers and pomological references. Recheck identity, source reuse rights, geographical context and original precision; retain conflicting observations separately. Do not copy restricted descriptions or assume that a missing trait is a negative trait.
- Add only verified facts in SL/EN/DE with source attribution, without overwriting user-entered values or reprocessing verified traits unnecessarily. Keep uncertain or unlicensed cases outside the active catalog and document them.
- Work in validated, resumable batches and compare category coverage against the baseline. Produce a final report with remaining gaps and reasons; leave unknown values blank rather than inventing them.

### Harvest period suggestions from cultivar descriptions

Proposed next feature after the cultivar description import. Use structured, source-linked `Ripening` observations instead of blindly parsing dates from arbitrary prose. Normalize supported seasonal/date intervals, retaining source, confidence, geographic context and original precision. Prefer Slovenian and comparable regional evidence; do not directly transfer Southern Hemisphere or dissimilar climate calendars. If only a month is documented, suggest its whole month rather than invent a day. If only early/mid/late is known, display the corresponding approximate date range with an indication that it is approximate. Where credible local records conflict, expose the source and uncertainty rather than choose an unsupported precise date.

- On opening the existing calendar for a plant without a manually chosen harvest range, start on the earliest month of the best applicable suggestion. If the user already selected a range, open on their existing start month.
- Shade proposed dates softly orange, selected dates with the existing green selection, and other days with the usual neutral/light-green background. Include a small accessible legend or tooltip showing the meaning and source of the suggestion; maintain clear contrast in all themes. Consider a one-click Apply suggested period action, but never silently save or overwrite it.
- Keep manual entry and cross-year ranges unchanged, and do not infer missing dates. Support SL/EN/DE, all themes, unknown/conflicting dates and southern-hemisphere observations. Verify that manually saved dates, backups, the harvest calendar and overview remain unchanged until the user explicitly accepts or edits the proposed range.

### Vrt (Vegetable garden) — 1.0.0

Version 0.9.8 introduced the offline garden editor, bed shapes, measurements, automatic layout, initial crop placement and backups. Expand the [vegetable catalog](#vegetable-catalog) and connect gardens to the calendar and map in all three languages.

| Item | Planned feature |
| --- | --- |
| D | Reposition individual plants within a bed and move them between beds. |
| E | Calculate plant and row spacing and the number of plants that fit in a bed. |
| F | Highlight beneficial plant combinations and warn about incompatible neighbors. |
| G | Plan crop rotation using each bed’s planting history by year. |
| H | Show garden sowing, transplanting and harvest dates in its own calendar, reusing compatible calendar components. |
| I | Schedule successive crops in the same bed during a single growing season. |
| J | Plan watering using weather forecasts and expected rainfall when available. |
| K | Record harvest quantities and notes for each planting. |
| L | Link the garden plan to its location on the existing map. |
| M | Print the garden layout or export it as a PDF. |
| N | Extend garden backups to include planting history, harvests and notes as those features arrive. |
| O | Add lunar phases (Lunine mene) to the garden calendar: new moon, first quarter, full moon and last quarter, with optional daily phase or illumination display and an on/off switch. Calculate astronomical dates locally using the garden time zone; keep them separate from agronomic sowing recommendations. |
| P | Add a traditional biodynamic sowing calendar (Setveni koledar): classify days or time windows as favorable for root, leaf, flower or fruit crops according to the chosen calendar methodology. Display distinct category colors/icons and a legend, optionally alongside lunar phases, with local time-zone handling. Keep these traditional indications separate from location-based agronomic sowing windows and label them as calendar guidance, not scientifically established planting requirements. |

### Orthophoto-assisted garden layout

- Let the user select a garden area on the existing orthophoto/map or load an authorized local orthophoto. Use its georeferencing, projection and pixel resolution (or a user-specified known distance for an unreferenced image) to derive real-world metric dimensions and area. Never fabricate a scale if calibration is unavailable.
- Detect or propose the garden boundary, visible beds and paths from the selected imagery, and convert these into editable polygons/bed shapes at real scale in the existing garden editor. Show an overlay and confidence/uncertainty; allow manual tracing, drag-to-correct vertices, dimensions, orientation and removal/addition of beds before importing.
- Keep the existing plan intact until the user previews and confirms the generated layout. Preserve garden location, scale and orientation; allow manual layout if imagery is outdated, low-resolution, obscured or ambiguous. Test on calibrated sample imagery against known distances, rotated/non-rectangular plots and different map resolutions; respect imagery reuse rights and keep offline features available.

### Main navigation and contextual calendars

- Reorganize the top-level navigation into Orchard (Sadovnjak) and Garden (Vrt), with secondary navigation displayed directly underneath on pointer hover and when the group is clicked or keyboard-focused. Keep the active group and its selected page visible, support keyboard and touch/click access without relying on hover alone, and preserve the current view when switching groups.
- Orchard submenu: existing plant overview/journal, ripening calendar and Harvest Overview (Pregled zorenja), orchard-specific locations/map and archive as appropriate. Move Harvest Overview out of the top-level menu.
- Garden submenu: garden layout/bed editor, vegetable species and varieties, seed inventory and shopping list, and its own Calendar (Koledar). The garden calendar combines planned sowing/transplanting/harvest, optional astronomical lunar phases and the traditional root/leaf/flower/fruit sowing calendar; keep it separate from the orchard ripening calendar while reusing compatible calendar components.
- Keep global Settings, updates, backup/restore and help reachable without duplicating them in each area. Confirm exact submenu names and placement with the project owner before implementation; validate SL, EN and DE, themes, small windows, keyboard navigation and existing user data.

### Seed inventory and shopping list

- Before implementing the seed inventory UI, prepare an interactive or visual mockup of the add/edit seed form, inventory list and crop/variety selection in the existing orchard/app visual style. Show it to the project owner for explicit approval; only proceed with UI implementation after approval, while independent data-model and test work may continue.

- Add a personal, offline seed inventory linked to the garden species and variety catalog, with a season/year selector. Record owned seed packets/lots with crop species, cultivar, seed type (e.g. open-pollinated, F1 hybrid, organic, treated or pelleted as applicable), quantity and unit (packets, seeds or grams), seed harvest/production or packaging year, purchase or collection date, expiry/viability date, lot number, supplier, optional germination-test result and notes; support multiple lots of the same cultivar.
- Offer a searchable seed brand/producer selector with recognizable logos shown when an authorized bundled logo or user-supplied image is available. Permit custom brands without a logo and a distinct home-saved seed (Domače seme) designation instead of a commercial brand; record the original seed source separately from the home-saved status: original brand or supplier, original cultivar/lot/packet, source person or place (if known), original purchase/seed year, parent plant or earlier inventory lot, and year/date of collection. Link successive home-saved lots across seasons to preserve ancestry; permit unknown origin and never imply exact genetic identity or purity when not established. Verify logo reuse/redistribution rights before including third-party brand assets in a public release; use brand names or a neutral icon when no authorized logo is available.
- Track stock status (in stock, reserved for planned sowing, used, expired or missing); show carry-over stock when starting a new season without losing history. Allow manual stock adjustments and adding seeds for user-defined varieties.
- Compare the planned garden plantings with the selected season's inventory, using known or user-entered sowing quantities where available. Highlight missing or insufficient stock and generate an editable shopping checklist of varieties and amounts to purchase; never assume quantities from missing inventory data or automatically buy seeds.
- Include seed inventory, shopping lists and season history in existing offline backups and make the UI available in SL, EN and DE.

### Vegetable catalog

Make this the next major project once the current review of fruit cultivar descriptions is complete.

Initial scope: propose a shortlist of vegetable species traditionally or commonly grown in Slovenia, including Slovenian and botanical names, for the project owner to approve before bulk catalog entry. For each approved species, research at most ten starter cultivars, prioritizing traditional Slovenian, local and widely grown Slovenian varieties with verified Slovenian sources and registers. Keep the catalog extensible; develop the seed inventory model/UI with fictional tests independently while awaiting approval.
The first expansion adds crops 43–52 and 89 verified cultivar entries. Continue iteratively in batches of 10 additional vegetable species: propose the next 10, obtain the project owner's confirmation, then add their verified starter cultivars and species data. Repeat in successive groups of 10 until the project owner explicitly says the catalogue is sufficient. Keep the starter limit of up to 10 varieties per species unless the project owner changes the scope; do not duplicate existing species or cultivars.

For every vegetable species, generate an original AI botanical reference image and a matching species icon in the same visual style, scale, background, layout and icon language as the existing orchard species. Depict the actual edible plant/part recognizably and botanically accurately, rather than a generic crop or an individual cultivar. Show both previews to the project owner for approval before integration; retain existing themes, asset conventions, image/icon lookup and SL/EN/DE names. Integrate only approved assets and test their display in the species selector, cards and relevant inventory views.

- Add celery subtypes (celeriac, stalk celery, leaf celery) within the existing celery crop, analogous to the grape-use categorization; preserve prior cultivar identities and avoid assigning unverified subtypes.
- Build a searchable, offline two-level garden catalog analogous to the orchard catalog: plant species/crop types (with botanical identity and verified local names) and distinct cultivars/varieties linked to their species. Keep stable IDs, verified aliases, and user-added species and varieties; preserve existing garden plantings when the reference catalog is updated.
- Provide SL/EN/DE names, descriptions and structured, source-linked properties; distinguish species-wide advice from cultivar-specific evidence (e.g. growth and habit, sowing and harvest windows, spacing, frost and disease tolerance, yield and intended use). Leave unverified traits unknown rather than copying generic advice onto individual cultivars.
- In the garden editor, select a crop species first, then its cultivar, with search, synonyms and a custom entry option; reuse compatible catalog, source, localization and validation infrastructure from fruit trees.

- Start with the [Harvestino data directory at revision `c57ee3b62da0942299b3289d134c699dc56a516b`](https://github.com/dominiquedecaluwe2328/moestuin-ha/tree/c57ee3b62da0942299b3289d134c699dc56a516b/custom_components/moestuin/data) (27 December 2026, MIT). Exclude direct imports from the later AGPL-3.0 revision.
- Review `crops.json`, `varieties.json`, `guide.json`, `guide_varieties.json`, `companions.json` and `crop_tips.json`. The source covers about 110 basic vegetable crops. The wider encyclopedia contains nearly 3,500 plants and varieties across multiple categories. Select only vegetables, distinguish species from cultivars and remove duplicates.
- Map the structured fields to the existing catalog. Record the source and revision for each entry, retain the MIT copyright and license notice, and check third-party rights before reuse.
- Use English as the base language, retain verified German translations and add Slovenian names and descriptions.
- Adapt sowing, transplanting and harvest dates for Slovenia and other growing regions using location, elevation and local frost dates. Treat the Dutch and Belgian calendar as a reference only.

### UI visual reference

Review these ideas with the project owner before any redesign. Keep the interface minimalist and consistent with the Charcoal Grove theme.

- **Rounded** — Give plant cards gently rounded corners.
- **Pill** — Use for status badges and filters.
- **Leaf** — Add subtle decorative accents to the garden tab.
- **Drop** — Represent watering and rainfall.
- **Blob** — Reserve for occasional decoration. Keep it out of primary controls.

Use `CornerRadius` and suitable geometries in WPF/XAML. Reserve CSS for a possible future HTML/WebView2 garden layout editor.

## Checks for each release

- Verify that the full ZIP and an upgraded installation contain the current LICENSE, THIRD_PARTY_NOTICES.md, CC0-1.0.txt and references/fruit-icons/LICENSE.md. Flag license changes in the release notes before users install an update.

- Confirm that the private reporting link in the [security policy](SECURITY.md) works and review open Dependabot alerts. Review commit identities and check the repository history for sensitive material.
- Check the WebView2 SDK version pinned in [build.ps1](src/build.ps1) against [stable NuGet releases](https://www.nuget.org/packages/Microsoft.Web.WebView2), [Microsoft release notes](https://learn.microsoft.com/en-us/microsoft-edge/webview2/release-notes/) and [security advisories](https://msrc.microsoft.com/update-guide/). Dependabot does not track this direct download. If an update is needed, verify the package and bundled DLLs, refresh their SHA-256 hashes and [notices](THIRD_PARTY_NOTICES.md), then run the full tests and the WebView2 smoke test (`build.ps1 -WebViewSmoke`).
- Verify reuse rights for the [catalog, artwork and research records](THIRD_PARTY_NOTICES.md), including historical files. Obtain permission or use cleared alternatives where necessary.
- Build from a clean checkout. Check PDF files, image credits and the distribution file list. Exclude private coordinates and journal data. Use fictional records, licensed images and a synthetic plot for screenshots.
- Test a clean install, a direct upgrade from 0.9.1 and an upgrade from the previous release. Check manual migration from older versions, missing assets, backups and interrupted updates. Confirm that journals, bookmarks, photos and settings survive a restart.
- Refresh the README and Wiki with English screenshots from the release using fictional records. Publish the entire version section from CHANGELOG.md without shortening it, followed by installation instructions.
- Name the version commit **X.Y.Z** and the release **My Garden Planner X.Y.Z**. Publish one branded Windows ZIP and **SHA256SUMS.txt**. Include a branded delta only when it is smaller and verified. Confirm older supported updaters can use the full ZIP.

## How to help

Use the feature request form to describe a specific grower’s task and how you would verify an improvement. For a regional name or historical record, start with the [contribution guide](CONTRIBUTING.md#cultivars-and-rootstocks).
