# Cultivar research data

The three UTF-8 TSV files beside this document are the publication layer. They
ship as embedded resources. The first pilot contains 61 short summaries and
57 references. The structured pilot initially contained nine supported properties for Christmas Pearmain. All 61 approved summaries are now represented by 284 sourced observations, including the original nine. Subsequent observations are narrower trilingual paraphrases of already approved summaries with their original source IDs; no unapproved research candidates have been imported. Building or
opening the application never scans research folders, reads proposal manifests,
fetches web pages or writes research into a journal. The portable package file
list and the journal backup format are unchanged.

## Tables

Use the exact headers in the files. Each line is one record, with literal tabs
between columns. There is no CSV quoting, trimming or multiline escaping. Keep
the tab for an empty optional column.

| File | Record | Rules |
|---|---|---|
| [ResearchSources.tsv](ResearchSources.tsv) | One reference per SourceID | Citation is the visible source title. Locator holds a page, edition or section. URL is an optional absolute HTTPS address without credentials. A source without a URL needs a locator and displays as text. Use distinct IDs when citing different passages. |
| [ResearchDescriptions.tsv](ResearchDescriptions.tsv) | One row per CatalogKey and Kind | Require one `short` row. An optional `extended` row has its own citations. EN, SL and DE are complete texts for that row. |
| [ResearchTraits.tsv](ResearchTraits.tsv) | One observation per unique EvidenceID | Reference the profile by CatalogKey. Give Field, optional Region, localized values and evidence sources. Retain multiple observations of a trait when regions or findings differ. Omit unsupported observations. |

Both texts and observations require an ordered, nonempty list of distinct
SourceIDs separated by `|` and an explicit `YES` in Approved. An approval
marker belongs only in reviewed publication data. Candidate status, technical
compatibility and manual sampling do not grant approval.

Supported fields are `Origin`, `Parentage`, `Growth`, `Flowering`, `Pollination`,
`Ripening`, `FruitSize`, `FruitShape`, `FruitColour`, `Flesh`, `Taste`,
`DiseaseResistance`, `ColdHardiness`, `Storage` and `Uses`. Values are text.
Include measured units, limits and geographic qualifications in each language.
The application displays supported properties in three sections with 15 consistent rows. Unverified values stay marked as unknown. Observations never
change a plant's calendar, pollination settings or artwork.

## Identity and display

CatalogKey is the exact SpeciesId from the species table, a slash, then the
full canonical variety name, including any further slashes. Match case and
diacritics. Never generate keys from translated labels, search results or
synonyms. A linked secondary entry has no independent research profile.
If the active catalog lacks a key or the key is ambiguous, the profile stays
inactive. In particular, do not move retired kiwi keys to kiwiberry.

After binding, a unique exact alias or localized cultivar name can display
the bound profile. Each translation belongs to one identity and kind. English
text is not a shared translation key. The plant card and editor display the
research summary, its citations and an optional expandable longer text. Every named variety shows the properties table first, and the short description remains available under an expandable section. The catalog display also uses explicit existing field-labelled Pomology values, parentage, precise relative ripening statements and documented sex, parthenocarpy and grape-use records, keeping their citations. Research traits take precedence for the same property. Other prose remains intact; candidates are not imported. The book icon reveals
all research and catalogue sources on request.
Historical editions, web notes, parentage and regional PDF references remain
in the existing catalog section. Personal descriptions retain priority.
Only an explicit click on a web citation opens the browser.

## Future data checks

1. Reconcile every key against the current catalog. Resolve conflicts and
   numeric discrepancies, verify translations and source reuse rights, and
   obtain approval for the specific rows before adding any publication data.
2. Keep the historical tables and translation dictionaries intact. Preserve
   original evidence, region and locator for each supported claim. Do not copy
   draft files directly into these resources.
3. Run the build tests. Update the expected counts for each approved batch.
   Require no
   ResearchError and zero UnmatchedResearchCount with the current catalog.
   Malformed, incomplete or unapproved batches are rejected as a unit.
4. Compare the embedded and portable catalogs offline. Verify exact and
   ambiguous names, all three languages, visible citations, PDF pages,
   manual notes, and new and saved plants. Validate external URLs separately.
