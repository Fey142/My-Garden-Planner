# My Garden Planner roadmap

My Garden Planner is a free, offline orchard journal that helps growers preserve local cultivar knowledge. See the [user guide](README.md#key-features) for current features and the [changelog](CHANGELOG.md) for the full release history.

## Proposed improvements

These proposals have no delivery dates.

| Area | Remaining work |
| --- | --- |
| Cultivar description import | Review every new and updated entry for ripe fruit skin color. Update the [cultivar artwork register](src/CultivarArtwork.tsv) for verified colors with matching artwork. Check automatic header and icon selection using cultivar names and synonyms. Record unresolved cases for follow-up. |
| Cultivar names | Seek independent evidence for 695 partially verified and 67 ambiguous entries. Review possible duplicates and synonym conflicts before changing any identities. |
| Fruit shape evidence | Find reliable shape descriptions for the 11 peach entries and one nectarine designation marked `?` in the [shape register](Catalog/peach-shapes.tsv). Keep unresolved entries under All. |
| Regional coverage | Select the remaining passionfruit groups to research. Add documented regional names, edition-specific descriptions and identified photos with reusable licenses. Rare fig species remain outside project scope. |
| Catalog checks | Extend the existing citation and identity tests to flag missing attribution and conflicting links across all sources before packaging. |
| Map setup | Let growers configure compatible local imagery and its center without rebuilding the app. |
| Weather | Let growers enter a place name or coordinates, or use the orchard or garden location set in the Location tab. Fetch and display current conditions and a seven-day forecast for the selected location in Slovenian, English and German. When offline, show the last available weather for that location with its update time, or explain that weather data is unavailable. Keep all offline journal features working independently of the weather service. |

### Vegetable catalog

Make this the next major project once the current review of fruit cultivar descriptions is complete.

- Start with the [Harvestino data directory at revision `c57ee3b62da0942299b3289d134c699dc56a516b`](https://github.com/dominiquedecaluwe2328/moestuin-ha/tree/c57ee3b62da0942299b3289d134c699dc56a516b/custom_components/moestuin/data) (27 December 2026, MIT). Exclude direct imports from the later AGPL-3.0 revision.
- Review `crops.json`, `varieties.json`, `guide.json`, `guide_varieties.json`, `companions.json` and `crop_tips.json`. The source covers about 110 basic vegetable crops. The wider encyclopedia contains nearly 3,500 plants and varieties across multiple categories. Select only vegetables, distinguish species from cultivars and remove duplicates.
- Map the structured fields to the existing catalog. Record the source and revision for each entry, retain the MIT copyright and license notice, and check third-party rights before reuse.
- Use English as the base language, retain verified German translations and add Slovenian names and descriptions.
- Adapt sowing, transplanting and harvest dates for Slovenia and other growing regions using location, elevation and local frost dates. Treat the Dutch and Belgian calendar as a reference only.

## Checks for each release

- Verify that the full ZIP and an upgraded installation contain the current LICENSE, THIRD_PARTY_NOTICES.md, CC0-1.0.txt and references/fruit-icons/LICENSE.md. Flag license changes in the release notes before users install an update.

- Confirm that the private reporting link in the [security policy](SECURITY.md) works and review open Dependabot alerts. Review commit identities and check the repository history for sensitive material.
- Check the WebView2 SDK version pinned in [build.ps1](src/build.ps1) against [stable NuGet releases](https://www.nuget.org/packages/Microsoft.Web.WebView2), [Microsoft release notes](https://learn.microsoft.com/en-us/microsoft-edge/webview2/release-notes/) and [security advisories](https://msrc.microsoft.com/update-guide/). Dependabot does not track this direct download. If an update is needed, verify the package and bundled DLLs, refresh their SHA-256 hashes and [notices](THIRD_PARTY_NOTICES.md), then run the full tests and the WebView2 smoke test (`build.ps1 -WebViewSmoke`).
- Verify reuse rights for the [catalog, artwork and research records](THIRD_PARTY_NOTICES.md), including historical files. Obtain permission or use cleared alternatives where necessary.
- Build from a clean checkout. Check PDF files, image credits and the distribution file list. Exclude private coordinates and journal data. Use fictional records, licensed images and a synthetic plot for screenshots.
- Test a clean install, a direct upgrade from 0.9.1 and an upgrade from the previous release. Check manual migration from older versions, missing assets, backups and interrupted updates. Confirm that journals, bookmarks, photos and settings survive a restart.
- Name the version commit **X.Y.Z** and the release **My Garden Planner X.Y.Z**. Publish one branded Windows ZIP and **SHA256SUMS.txt**. Include a branded delta only when it is smaller and verified. Confirm older supported updaters can use the full ZIP.

## How to help

Use the feature request form to describe a specific grower’s task and how you would verify an improvement. For a regional name or historical record, start with the [contribution guide](CONTRIBUTING.md#cultivars-and-rootstocks).
