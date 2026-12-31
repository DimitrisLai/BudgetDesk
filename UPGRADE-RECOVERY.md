# BudgetDesk 2.026.5 for Windows

## Keep the original and the latest transactions

1. **Before updating**, export a readable JSON backup from the current app. Keep it in a safe, separate location. Close all copies. For the standalone app, also copy the entire active data folder while it is closed. Use Settings & backup → Open data folder to locate it. The usual standalone location is `%LOCALAPPDATA%\BudgetDesk\Data`.
2. **At first launch**, Export original JSON preserves a portable version before category migration or automatic posting. Exit leaves the live budget untouched. Accepting a storage option allows the app to open the budget and record due payments. The normal standalone update uses the same folder and requires no import.
3. **After opening**, compare balances, transfer pairs, recent purchases, schedules, splits, goals and categories. A scheduled payment may have become due while the app was closed. Export a second JSON under a different name. Repeat after important changes and before switching computers. Keep both backups until the restored budget and subsequent entries have been verified.
4. **To move to a new profile**, export JSON while the original profile still works. Open the destination with its own privacy choice. Test the file in an isolated budget before using Restore backup. Check the CUSTOM DATA marker and active folder. Restore replaces every record in that budget. Opening a restored copy can post due entries. CSV is a report and cannot restore a budget.
5. **If a migration appears wrong**, stop editing and close the app. Preserve the active folder, Backups, Recovery and any separately exported files. Retain the original installation and Windows profile. Do not uninstall, reset, change names in place, remove categories or open the live files with an older release. A new copy cannot reproduce an older file that was already removed.
6. **Reconcile copies separately.** Preserve any transactions posted after the upgrade, including edits, deletions and automatic entries. Compare both histories and account balances in disposable copies. Re-enter only missing items after checking for duplicates. Recheck transfers on both sides, schedule progress and receipt splits. Export and verify the reconciled copy before replacing anything. There is no automatic merge. If the correct balance is uncertain, keep both originals and use a synthetic example when seeking help.

## What is protected

| Item | Location and handling |
| --- | --- |
| Current budget | The live filename remains `budget.json`. Readable mode uses plain UTF-8 JSON. Windows mode uses a marked DPAPI CurrentUser envelope and verifies the round trip before committing. A protected file needs access to its Windows profile. The app does not silently revert to an unprotected save. |
| Automatic snapshots | Backups normally retains 20 previous files in their original format. A prior readable version stays readable after switching to protection. |
| Pre-update originals | On the first replacement for schema or category migration, conversion to protection, or crossing 20 categories, Recovery retains the exact previous bytes under a name containing their SHA-256. A failure to create or verify the copy blocks that save. These files are outside normal rotation. Protect older readable copies separately. |
| Portable copies | Manual JSON and CSV are readable. Anyone who can access them may see financial data. Use a secure storage location outside the application. An additional copy on the same disk cannot cover disk loss. |
| Consent | The local receipt records the notice version, choice and time separately from financial data. Its scope includes restored data and scheduled entries in this folder. Privacy removes the receipt and exits. Existing records stay in place. |
| Diagnostics | The app attempts to create a technical log on every startup, including canceled launches. The [privacy policy](PRIVACY.md) describes the contents and cleanup. |

Schema 8 remains in use. The 40 MiB cap applies to UTF-8 JSON including added fields and categories. A protected envelope has a bounded overhead allowance. Older versions can reject files above their limit, protected files and budgets with more than 20 categories. Keep any rejected file intact. Rates outside 0.000001 through 1000000, rates with more than six decimal places and amounts outside the reporting range require review of a separate copy. The app does not silently change a rate to make it fit.

Windows protection reduces exposure of new data at rest. It cannot stop software that can act as the current Windows user or protect a deliberate plaintext export. The receipt stores a local preference. Windows permissions still govern file access. See [ProtectedData](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.protecteddata?view=netframework-4.8.1).

## Microsoft Store update remains on hold

The GitHub ZIP is a standalone application. A passing build cannot establish the upgrade path of an installed MSIX. Use disposable profiles and synthetic records. Record each OS build, package identity, version, architecture, build commit, EXE and package SHA-256 and results. Do not use personal financial records, private keys or account details in test reports.

| Test | Evidence needed on the actual candidate |
| --- | --- |
| W01–W03 | Upgrade the installed previous Store package in place with matching identity and increasing four-part version. Verify user data, 20 → 32 categories on the limits sample exactly once, automatic bills and one-off entries once, and the original after 21 or more saves. |
| W04–W06 | Test blocked writes, low disk space, interrupted replacements and backup rotation. Map live data, backups, logs, locks and demo data across two users and both installation orders with standalone present. Exercise simultaneous access and external edits during save. Check the originals independently. |
| W07–W08 | Restore an external JSON export on another machine and profile. Compare IDs, amounts, transfers, rates, splits, schedules, pauses and missing or deleted items. Rehearse reset, uninstall and reinstall only on disposable systems. Verify consent withdrawal, recovery after profile loss and access boundaries. |
| W09–W14 | Exercise term edits, partial returns, currency transfers, cancellation and deletion, inline categories and 100-category limits, splits across tabs, month and year reports, schedule boundaries, sleep and dependency changes. |
| W15–W16 | Verify English, Greek and Czech, both themes, keyboard and screen reader access, small windows and 100–200% scaling. Check first launch, data folder, demo, manuals and exports under a standard user. |
| W17 | Inspect the final package manifest, assets, binary and installation contents. Exclude source, support scripts, tests, sample budgets and secrets from the Store payload. Check compatibility, WACK and the exact binary submitted. |

Confirm the actual Store listing and existing package identity in Partner Center before packaging. Review account eligibility, privacy disclosures, consent, encryption, jurisdiction and certification notes against the [Microsoft Store policies](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies). No Store approval or policy determination is claimed by this release.
