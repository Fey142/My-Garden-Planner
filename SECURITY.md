# Security policy

## Reporting privately

For a suspected vulnerability in My Garden Planner, [report it privately on GitHub](https://github.com/Fey142/My-Garden-Planner/security/advisories/new). Keep technical details out of public issues, discussions and pull requests. See [GitHub’s private reporting instructions](https://docs.github.com/en/code-security/how-tos/report-and-fix-vulnerabilities/report-privately).

If the button is unavailable, ask the maintainer to enable private reporting in a public issue titled **Private reporting channel requested**. Include no technical details or attachments. Wait for a private channel before sending the report.

In private, include the affected commit or build, Windows version, impact, minimal reproduction with synthetic files, and any workaround. Never send live credentials, an actual backup, a home address, private photographs or precise orchard coordinates. If a credential was exposed, revoke or rotate it promptly.

## Scope and support

Security fixes target the [latest stable release](https://github.com/Fey142/My-Garden-Planner/releases/latest). Reports about `main` and earlier builds are welcome. Include the affected version and, for upgrade issues, the version you started from. There is no separate backport schedule or guaranteed response time.

Examples include a restore writing outside the intended folder, unexpected disclosure of local records, or unsafe handling of crafted images or archives. Use ordinary bug reports for non-sensitive reliability issues.

## Installing and updating

Download the Windows ZIP from the official release page. Back up your journal before upgrading. The executable is unsigned. For manual downloads, run `Get-FileHash -Algorithm SHA256 -LiteralPath 'path-to-downloaded.zip'` in PowerShell and compare the result with the matching filename in that release’s `SHA256SUMS.txt`. Discard a mismatched file. A matching checksum verifies consistency with the published file list but cannot establish who published it.

Use **Settings → Updates** for in-app upgrades. The updater checks the package hash and, for a compatible incremental update, validates the manifest, changed files and unchanged local files. It can fall back to the full Windows package if the smaller update cannot be used. Never extract an Update ZIP over an installation manually.

## What goes online

- The journal works offline. On startup and during manual checks, the app contacts GitHub for release information. GitHub receives the request IP address and the app version in the user agent.
- Online maps request imagery for the viewed area. Providers can infer the approximate location from the requested tiles and receive the request IP address. Plant markers are drawn locally. Opening a location in Google Maps shares the selected coordinates with Google. See [map providers and credits](THIRD_PARTY_NOTICES.md#other-graphics-and-maps).
- The desktop app has no built-in advertising or usage analytics. It does not upload the journal, personal photos or backups for update checks or map requests. External websites and the optional web viewer have their own privacy policies.

## Protecting your garden records

- Restrict access to the application folder, `Data/`, exported ZIPs and automatic recovery copies. Backups can include photos, notes, map bookmarks and precise planting locations. Store them on a protected device and use encrypted storage when sharing a computer.
- Restore only trusted archives. Test recovery in a separate writable directory. Use trusted PDF sources and check hashes with [restore-books.ps1](src/restore-books.ps1).
- Local builds can embed precise coordinates and copyrighted material. Review binaries, screenshots, logs and image metadata before sharing.
- Git ignore rules do not remove tracked content or earlier versions. Check branches, history, author details and artifacts before widening repository access.
- Online map tile requests and the local tile cache can reveal viewed areas. Select Local map for private offline use.
