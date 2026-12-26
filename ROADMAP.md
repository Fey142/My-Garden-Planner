# My Garden Planner roadmap

My Garden Planner is a free, offline orchard journal that helps growers preserve local cultivar knowledge. See the [user guide](README.md#key-features) for current features and the [changelog](CHANGELOG.md) for the full release history.

## Proposed improvements

These proposals have no delivery dates.

| Area | Remaining work |
| --- | --- |
| Selection animations | Add a short selection hop to language and color palette choices, plant filters, planting status and calendar grouping. Animate transitions between Plants, Location and Calendar in the main menu. Respect the Windows animation setting. |
| Cultivar names | Seek independent evidence for 695 partially verified and 67 ambiguous entries. Review [possible duplicates and synonym conflicts](Catalog/cultivar-duplicates.tsv) before changing any identities. See the [review log](CULTIVAR_REVIEW_PROGRESS.md). |
| Species labels and search | In English, show English and botanical names in Add plant and Edit plant. Keep Slovenian aliases searchable with or without diacritics, without listing them in English rows. |
| Peach and nectarine | Consolidate flat peach under Peach and place flat nectarine cultivars under Nectarine. Preserve saved records, aliases, photos, notes and sources when migrating IDs. |
| Regional coverage | Select the remaining passionfruit groups to research. Add documented regional names, edition-specific descriptions and identified photos with reusable licenses. Rare fig species remain outside project scope. |
| Autumn olive artwork | Review and approve a botanically accurate replacement for the *Elaeagnus umbellata* illustration. Add a separate verified or approved image of yellow-fruited Fortunella (Pointilla Fortunella). |
| Catalog checks | Extend the existing citation and identity tests to flag missing attribution and conflicting links across all sources before packaging. |
| Map setup | Let growers configure compatible local imagery and its center without rebuilding the app. |

## Checks for each release

- Enable GitHub private vulnerability reporting or provide a working alternative in the [security policy](SECURITY.md). Review commit identities and check the repository history for sensitive material.
- Verify reuse rights for the [catalog, artwork and research records](THIRD_PARTY_NOTICES.md), including historical files. Obtain permission or use cleared alternatives where necessary.
- Build from a clean checkout. Check PDF files, image credits and the distribution file list. Exclude private coordinates and journal data. Use fictional records, licensed images and a synthetic plot for screenshots.
- Test a clean install, a direct upgrade from 0.9.1 and an upgrade from the previous release. Check manual migration from older versions, missing assets, backups and interrupted updates. Confirm that journals, bookmarks, photos and settings survive a restart.
- Name the version commit **X.Y.Z** and the release **My Garden Planner X.Y.Z**. Publish one branded Windows ZIP and **SHA256SUMS.txt**. Include a branded delta only when it is smaller and verified. Confirm older supported updaters can use the full ZIP.

## How to help

Use the feature request form to describe a specific grower’s task and how you would verify an improvement. For a regional name or historical record, start with the [contribution guide](CONTRIBUTING.md#cultivars-and-rootstocks).
