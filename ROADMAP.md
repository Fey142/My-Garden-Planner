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
| Weather | Let growers enter a place name or coordinates, or use the orchard or garden location set in the Location tab. Fetch and display current conditions and a seven-day forecast for the selected location in Slovenian, English and German. When offline, show the last available weather for that location with its update time, or explain that weather data is unavailable. Keep all offline journal features working independently of the weather service. |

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
| H | Show sowing, transplanting and harvest dates in the shared calendar. |
| I | Schedule successive crops in the same bed during a single growing season. |
| J | Plan watering using weather forecasts and expected rainfall when available. |
| K | Record harvest quantities and notes for each planting. |
| L | Link the garden plan to its location on the existing map. |
| M | Print the garden layout or export it as a PDF. |
| N | Extend garden backups to include planting history, harvests and notes as those features arrive. |

### Vegetable catalog

Make this the next major project once the current review of fruit cultivar descriptions is complete.

- Start with the [Harvestino data directory at revision `c57ee3b62da0942299b3289d134c699dc56a516b`](https://github.com/dominiquedecaluwe2328/moestuin-ha/tree/c57ee3b62da0942299b3289d134c699dc56a516b/custom_components/moestuin/data) (27 December 2026, MIT). Exclude direct imports from the later AGPL-3.0 revision.
- Review `crops.json`, `varieties.json`, `guide.json`, `guide_varieties.json`, `companions.json` and `crop_tips.json`. The source covers about 110 basic vegetable crops. The wider encyclopedia contains nearly 3,500 plants and varieties across multiple categories. Select only vegetables, distinguish species from cultivars and remove duplicates.
- Map the structured fields to the existing catalog. Record the source and revision for each entry, retain the MIT copyright and license notice, and check third-party rights before reuse.
- Use English as the base language, retain verified German translations and add Slovenian names and descriptions.
- Adapt sowing, transplanting and harvest dates for Slovenia and other growing regions using location, elevation and local frost dates. Treat the Dutch and Belgian calendar as a reference only.

### UI visual reference

Review these ideas with Miha before any redesign. Keep the interface minimalist and consistent with the Charcoal Grove theme.

![CSS border-radius examples for plant cards, status labels and garden illustrations](docs/roadmap-references/css-border-radius-shapes.png)

*Third-party image for local review only. Verify permission before committing the image or including it in any public distribution.*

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
