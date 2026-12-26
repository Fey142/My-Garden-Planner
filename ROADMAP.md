# My Garden Planner roadmap

The goal is a free, offline orchard journal that helps growers preserve local cultivar knowledge. The [README](README.md#key-features) describes current behavior. The items below are proposals without delivery dates.

## Release checklist

- Verify reuse rights for the [catalog, artwork and research records](THIRD_PARTY_NOTICES.md). Obtain permission or prepare cleared alternatives where necessary. Check the repository history as well as the current tree.
- Review commit identities and remove sensitive material from any public distribution. Establish a working private reporting route.
- Validate a clean Windows build with distributable inputs. Check the resulting package for embedded books, image credits and local coordinates.
- Prepare screenshots using fictional records, licensed images and a synthetic plot.

## 0.9.0 transition

- Validate the brand transition from My Orchard to My Garden Planner, including the legacy updater and new portable package. Test direct upgrades, older installations, missing asset recovery and backups. Preserve journal, bookmarks, photos and settings.

## Proposed improvements

| Priority area | Desired outcome |
| --- | --- |
| Regional coverage | More cultivars have documented names, edition-specific descriptions and identified photos with reusable licenses. Pomology comparison now covers 2,670 profiles, including 30 newly added groups and trifoliate orange as a separate species; remaining passionfruit groups await selection; rare fig species are excluded by project scope. The 0.9.2 grapevine expansion covers 189 cultivars including all 60 of the Slovenian vine selection. |
| Map setup | Growers can configure compatible local imagery and its center without rebuilding. |
| Peach and nectarine catalog consolidation | Merge flat peach into Peach and flat nectarine into Nectarine. Keep cultivar names, flat-fruit search aliases, existing plant records and related photos, notes and source links intact; migrate stored category IDs safely. |
| Species picker grouping (Add plant) | Split the current Other fruit catch-all into useful fruit groups such as Citrus, Tropical and subtropical fruit, and other appropriate groups. Review the full catalog, keep species IDs and personal records unchanged, and localize group names in English, Slovenian and German. |
| Language-aware species labels and search | In the English interface, do not show Slovenian alternative names in species picker rows; continue displaying English and botanical names. Preserve Slovenian names and aliases as search keys so a Slovenian query still returns the same species without changing its stored identity. Apply consistently in Add plant and Edit plant, including diacritic-insensitive search. |
| Catalog maintenance | Automated checks identify missing citations, conflicting identity links and missing attribution fields before distribution. |
| Species artwork | Replace the inaccurate autumn olive (Elaeagnus umbellata) species illustration with a botanically representative image based on verified references; review and approve the replacement before changing the current asset. |
| Cultivar sex indicators | Implemented in 0.9.2: male (♂), female (♀), combined (⚥) and explicitly uncertain or unknown symbols for 308 cultivar and selection entries (including six in newly added species) in kiwi, kiwiberry, sea buckthorn, pistachio, carob, persimmon and grapevine. All 54 kiwi and 15 persimmon choices classified; 21 independently sourced parthenocarpic entries receive P. Mulberry and fig are intentionally excluded. |
| Cultivar artwork | Add a dedicated, verified or approved image of the yellow-fruited autumn olive cultivar Fortunella (Pointilla Fortunella), distinct from red-fruited cultivars and the general species image. |

## How to help

Use the feature request form to describe a specific grower’s task and how you would verify an improvement. For a regional name or historical record, start with the [contribution guide](CONTRIBUTING.md#cultivars-and-rootstocks).
