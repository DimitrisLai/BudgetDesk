# Budget Desk — changelog

## 2.026.5 Final · 31 December 2026

- Group equivalent midnight transfers in term deposit history and keep unknown times blank in saved entries.
- Check expanded UTF-8 JSON against one 40 MiB cap. Validate reporting rates and combined values before replacing a budget.
- Pin a verified original outside the 20 rotating snapshots when migrating, activating Windows protection or crossing 20 categories.
- Request consent per folder before opening records or posting scheduled payments. Offer Windows profile protection, a portable JSON export and withdrawal under Privacy.
- Keep CUSTOM DATA on language and theme changes. Limit automatic logs, omit raw exception messages and update the privacy policy and manuals in three languages.

[Upgrade instructions](RELEASE-NOTES.md) · [Recovery plan](UPGRADE-RECOVERY.md)

## 2.026.4 Final · 31 December 2026

- Create and select a category from a draft expense. Keep its payee, amount, description and account in place.
- Expand the icon picker to 36 choices and the category limit to 100. Add 12 translated categories to new and existing budgets, skipping matching names.
- Split one receipt across up to five tabs of 20 categories. Preserve saved allocations, transaction links and the original order of shares.
- Update the English, Greek and Czech offline manuals. Keep a backup before updating because versions through 2.026.3 accept only 20 categories.

[2.026.4 instructions and examples](https://github.com/DimitrisLai/BudgetDesk/releases/tag/v2.26.4)

## 2.026.3 Final · 31 December 2026

- Start new term deposits without charging a regular account. Show the selected funding account’s balance for the chosen day and explain any shortfall.
- Allow corrections to the opening balance and individual incoming transfers. Preserve posting dates, unrelated transfers and previously entered currency amounts.
- Add Delete to the list and the editor. Preview the balance changes and linked transfer count, default to Cancel and verify the budget is still current before removal.
- Update the English, Greek and Czech manuals, including the deposit screenshots. Keep schema 8 and the stable budget folder.

[Release notes for 2.026.3](https://github.com/DimitrisLai/BudgetDesk/releases/tag/v2.26.3)

## 2.026.2 Final · 25 December 2026

- Lock the active data folder, detect external file changes and recheck a planned expense after the delete prompt.
- Allocate reporting cents by month and transaction type consistently in CSV, search, categories and annual totals. Keep original debits unchanged.
- Default shared confirmations to No, protect data paths from log collisions and localize recovery guidance.
- Include 21 Windows suites, distinct skipped status, recorded build hashes and separate reports for local rebuilds.
- Include the 2.026.1 improvements to charge confirmations, category limits, filter reset, safe export and log fallback. Schema 8 and the normal data folder are unchanged.
- Preserve automatic backup order across identical Windows clock ticks and clock rollback. Limit rotation to automatic snapshot names.

[2.026.2 release notes](https://github.com/DimitrisLai/BudgetDesk/releases/tag/v2.26.2)

## 2.026 Final · December 2026

- Shipped the year-end edition with an itemized account-deletion review, editing paths and one-click removal of linked records. Transfer reversals and payee defaults are included in the review.
- Included the three offline guides and a first-quarter 2027 ideas file.

## 1.4.1 · Windows test build

- Review every linked record before deleting an account, including optional payee defaults and the opening balance. Review checkboxes are local to the dialog.


## 1.4.0 — 24 November 2026

- Added a term-deposit tab beside accounts, with a required maturity date, currency, opening balance and item color. Bank-funded deposits create a single transfer. Pre-existing deposits can start from a separate opening balance.
- Added two-way transfers, partial and early withdrawals, maturity status, history and CSV support. Regular and deposit balances contribute once to the overall total. Deposit movements preserve the income and expense reports.
- Added schema 8 migration, updated the English, Czech and Greek manuals, and added automated Windows coverage for term-deposit accounting, storage and forms.

## 1.3.0 — 22 November 2026

- Added 32 named swatches plus a theme default to the item editors for accounts, recurring payments, transactions, one-off plans, savings goals and templates. Each choice is saved per item and travels with the budget backup. Previously saved items start with their default appearance.
- Cards and rows use the selected color with theme-aware text. Pausing a recurring payment keeps its red status visible. Resuming restores its choice. Payments and template drafts inherit their source color at creation.
- Rebuilt the English, Greek and Czech offline guides with linked contents, screenshots in the corresponding language, a visual palette, worked examples, status tables, search, conversion and recovery instructions.

## 1.2.0 — 22 November 2026

- Choose English, Greek or Czech and a light or dark theme in Settings & backup. Both apply immediately, are saved per budget and travel with its backup.
- One-off plans can now book automatically at the scheduled local date and time. New plans start with this option enabled. Earlier plans remain manual until edited.
- The open app checks the next deadline and catches up at startup or on return. Automatic entries preserve the original due time. Manual payment records the confirmation time.
- Added print-ready English, Czech and Greek PDFs alongside the updated offline HTML manuals. The portable launch folder still contains the executable, its configuration, Manuals and Support.

## 1.1.1 — 18 November 2026

- Paused recurring payments now have a red card with white text and a bold leading Paused label. Selecting another payment or reopening the budget keeps the card red. Resume restores the active card colors.

## 1.1.0 — 18 November 2026

- Added local times to ledger entries, future expenses and recurring schedules. Paid and scheduled times are stored separately.
- Added per-purchase currency, editable conversion rate, account-amount preview, foreign splits and support throughout reports, templates, backups and CSV.
- Placed names before icons, separated account balances from their icons, and added alphabetic pickers with single-letter navigation.
- Added typed, three-state heading sorting across pages and reports.
- Provided complete offline English, Czech and Greek manuals and a compact Windows ZIP launch folder.
- Added schema 5 migration for old budgets and Windows regression checks for the new financial and interface behavior.

## 1.0.1 — Full release, 11 November 2026

- Removed the developer-only screenshot command and screen-capture calls from the public executable. UI screenshots remain in separate test programs.
- Changed CI startup checks to drive the actual app from a separate process, including empty/demo budgets, normal close, log fallback and the retired screenshot flag.
- Added a compiled-executable check for screen-capture API calls and native imports, alongside the existing Framework compatibility checks.
- Promoted the complete Windows-tested 1.0.1 candidate after the owner confirmed clean antivirus retests and requested publication.
- Preserved the exact reviewed application executable while updating documentation, rerunning Windows checks and verifying the final package and uploaded downloads.
- Added a separate manual-test launcher and numbered Greek acceptance checklist.
- Retained all budgeting features, data paths and schema 4.
- Updated the dated antivirus record with Malwarebytes' database-fix notice and the clean local rescan.

## 1.0.0 — First release

- Promoted the Windows-confirmed 0.1.9 feature set to 1.0.0.
- Updated assembly, manifest, window, launcher and diagnostic version identifiers.
- Kept all financial behaviour, data paths and schema 4 unchanged.
- Reworked the README for release use and included release notes, source-upload guidance and a project ignore file.
- Included the MIT license selected by the repository owner in the source and Windows package.
- Added automatic Windows compilation, native checks, ZIP/checksum creation and verified GitHub release publishing, without application-logic changes.
- Retained the categorized backlog for future versions.

## 0.1.9 — Templates, payees and all-history search

- Added paged management for quick-entry expense/income templates, optional amounts, split allocations and Save as template from an entry editor. Use template creates a fresh draft dated today, with current exchange rates and no financial effect until saved.
- Added payee names, remembered defaults, suggestions on blank new entries and a paged payee manager. Explicit choices, template defaults and existing financial fields are preserved. Renaming/deleting a profile keeps historical payee text.
- Added Search all history within Daily expenses: text across payee/description/account/category, account/category/type/date/amount filters, full-result metrics, paged editing and result export. Amount ranges use full native entry amounts; category totals use matching split shares.
- Added migration from schema 1–3 to schema 4, previous-file backups, template reference protection and safe clearing of unused payee defaults.
- Reorganized IDEAS.md into 29 unfinished ideas grouped by purpose, removing completed features and keeping rejected import/attachment work outside the roadmap.
- Included TEST-BEFORE-1.0.md for the final Windows check. This package remains version 0.1.9.

## 0.1.8 — Savings goals and split purchases

- Added a Savings goals tab with targets, currencies, saved allocations, progress bars, optional deadlines, remaining amounts and monthly suggestions. Add savings and allocation adjustments do not create financial transactions.
- Added a compact two-column split-purchase editor supporting all 20 categories without scrollbars. One expense is deducted once; its parts must sum exactly to its total.
- Updated category filters, monthly charts/budgets, category deletion protection and existing exports for split shares. Yearly totals continue to count each purchase once.
- Added schema-1/2 to schema-3 migration and exact previous-file backups on the first save. Older executables reject the newer format.
- Expanded IDEAS.md, retaining the original ideas and marking CSV import and receipt attachments as not wanted.
- Retained bank ordering, custom categories, one-off plans, compact cards, pagination and minimize/restore handling.

## 0.1.7 — Yearly overview and one-off plans

- Added Yearly overview alongside Monthly overview, with all 12 months, actual income/expense/net totals, separate pending-plan and bill columns, monthly drill-down and year CSV.
- Added + Future expense and a Future / planned list inside Daily expenses, with all-date visibility, filters, overdue status, editing, deletion and separate CSV.
- Plans stay undeducted until Record paid is saved with the actual payment date. Recording removes the plan and creates a single expense. Due dates do not automatically post one-off plans.
- Added schema-1 to schema-2 migration; the first save keeps the exact previous budget in automatic Backups. Schema 2 makes older executables reject the file instead of silently losing plans.
- Protected account/category references and account currency when used by plans. Current rates estimate plans; recorded expenses retain saved rates.
- Improved recurring forecasts for distant years and the supported calendar boundary.
- Retained account ordering, category creation, compact cards, pagination and minimize/restore behavior.

## 0.1.6 — Bank order and custom categories

- Added drag-and-drop ordering of account cards, including movement across wrapped rows and dropping into empty space to move last.
- Added a Display position field in the account editor as a numbered alternative.
- Saved account order is retained across reloads, backups and account selectors, using the existing ordered account list and schema.
- Added a direct + Category button on Daily expenses, with custom names, icons and optional budgets. The category manager remains available and the 20-category limit is retained.
- The drag loop completes before rebuilding its source controls; unrelated external drops are ignored.
- Retains compact account/payment grids, pagination and minimize/restore handling.

## 0.1.5 — Compact payments and restore layout

- Replaced the recurring-payment table with compact cards showing amount, next date, paying account, repeat interval and mode. Full details are available on hover.
- Kept selection, recording, editing, pause/resume and schedule deletion available.
- Fits all 20 accounts and all 20 recurring schedules on the first tab without scrollbars at the supported minimum size.
- Replaced large dashboard metrics with a slim grand-total strip; monthly spending and unrecorded bills are on Monthly overview. Other summary panels are smaller.
- Added Previous/Next buttons to transaction and category tables. Totals, filtering, edits and exports retain access to the full data.
- Replaced mutable dashboard table heights with viewport-based card layout, froze geometry while minimized, and added restore/activation layout refresh.
- Uses the same data location and schema as earlier versions.

## 0.1.4 — Refresh after saving an account

- Fixed the page rebuild after adding or editing accounts, so totals and recurring payments stay visible without restarting.
- Account layout now uses the actual viewport size and runs after the full page is constructed and docking has completed.
- Added a follow-up layout pass after the save dialog closes; callbacks for replaced pages are ignored.
- Added live form-save checks for all 20 accounts at normal and minimum sizes, including visibility of lower sections through every parent container.
- Keeps the compact cards, account order and existing budget data format.

## 0.1.3 — Compact accounts

- Reduced account-card width and height while retaining names, icons, balances and click-to-edit behavior.
- Replaced the scrolling account container with a grid that wraps into compact rows.
- The account section expands and contracts with the number of rows, keeping totals below the accounts.
- All 20 accounts stay visible at normal and minimum supported window sizes; resizing rearranges the existing grid.
- Added hover text for full account names and balances.
- Uses the same data location and schema as 0.1.2.

## 0.1.2 — Windows startup compatibility

- Corrected the missing String.TrimEnd(Char) method call to use the Windows-compatible character-array overload.
- Compiled against Microsoft's .NET Framework 4.5 reference assemblies and added an executable compatibility check.
- Windows launch confirmed by the user.

## 0.1.1 — Startup diagnostics

- Added early startup logging, visible errors and optional Windows rebuild commands.

## 0.1.0 — First preview

- Accounts, recurring payments, daily expenses, monthly reporting, income, transfers and backups.
