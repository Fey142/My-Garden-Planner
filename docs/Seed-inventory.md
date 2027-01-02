# Seed inventory and vegetable catalog

Open **Garden → Seed inventory** (SL **Vrt → Semena**, DE **Garten → Saatgut**). The inventory belongs to the local journal and is available even when the garden editor displays a sample garden. The sample layout never generates shopping suggestions.

## Try it with fictional records

1. Choose a season. Add a seed lot with Ctrl+N, search for a crop, then choose its variety. Search understands the other interface languages, botanical names, accents and recorded aliases. Enter a new name directly to keep a custom crop, variety or producer. Leave the variety blank if unknown.
2. Enter a fictional packet number, amount and unit. A blank amount means unknown. Dates accept ISO year-month-day or the displayed format. Use the book button to inspect the catalog sources. Following a source link uses your default browser.
3. Save with Ctrl+S. Find the lot with Ctrl+F or filter by crop, variety, brand and status. Select a row to change the stock or mark a packet used, missing, expired or reserved.
4. Carry remaining stock forward. The previous season retains its own quantity. Repeating the transfer skips linked lots. Used, missing, expired and depleted stock stays behind. A packet that expires before January 1 of the new season is also excluded.
5. For a new generation, create a separate home-saved lot and choose its parent. Review the copied origin and record the harvest year and parent plant. A link records provenance only. It makes no claim of genetic identity. Referenced lots cannot be deleted while links depend on them.
6. In the garden, select a crop bed and choose **Crop and variety** under Details. The first six drawing tools remain shortcuts. The 52 catalog crops have matching illustrations and icons; custom crops fall back to a generic plant symbol. Save a sample garden as your own before using it for planning.
7. In **Shopping list**, choose **Add missing seeds** to check the selected season against the current saved garden and missing lots. Review suggested rows and fill in quantities. A bed's plant count does not determine the quantity of seed. Use **+ Add** for a manual row, then **Save list**.
8. Export a backup through the existing backup dialog. Restore it in an isolated test copy. Use version 1.0.0 or later for seed journals. Older binaries do not know these optional fields and can drop them on save.

## Maize

Select **Maize → Subtype → Variety**. The five lists cover flint corn, dent corn, semi-flint corn, popcorn and sweet corn. A custom variety belongs to the selected subtype. Leave the variety blank to record just the subtype. In inventory filters, choose Maize for the whole crop or a specific subtype for a narrower search.

## Data maintenance

The three UTF-8 catalog TSV files in Catalog are embedded by src/build.ps1. Keep headers, empty columns and stable IDs during batch updates. Use one physical line per record. Keep existing IDs even if the preferred spelling changes.

- **vegetables.tsv** contains crops with an empty Parent. A subtype points to its crop and repeats the crop's Botanical value. The file order determines the subtype menu order. A variety has an empty Botanical field and points directly to its subtype or to a crop without subtypes. Botanical identifies the taxon even when there are several crop choices. Aliases are separated by semicolons. Registration and Listed refer to the entry and date printed in the cited national list. A registration date is not a breeding date. Keep the official cultivar denomination identical across languages unless verified alternatives exist.
- **vegetable-traits.tsv** contains one fact per row, linked to a crop or variety by Id. Trait keys include group, growth, fruit, harvest, sowing, storage, maintenance and use. Supply the short English, Slovenian and German texts and an evidence source. A crop fact does not establish a variety fact.
- **vegetable-sources.tsv** maps source IDs to a title and an HTTPS URL. The starter selection uses the Slovenian national list dated 10 August 2026, KIS, EU nomenclature and Slovenian seed catalogs. Commercial catalog observations are supplier descriptions. Missing data remains unknown.

The journal stores user-defined names, stock snapshots, shopping rows and origin links under Seeds in orchard.json. The existing ZIP export and safety copies use the same manifest. A missing Seeds property opens as an empty inventory.

Run `powershell.exe -NoProfile -File .\src\build.ps1 -Test` on Windows. The create and verify passes use separate processes. The tests cover the inventory, seasonal carry-over, origin links, filtering, shopping, backup recovery, WPF controls and the existing garden and orchard features.
