# BudgetDesk 2.026.3 Final

Track the money in your wallet, bank accounts and term deposits in one offline Windows app. Record a purchase in the currency on the receipt, see which bills are coming up, and check where your money went at the end of the month. Your budget stays in a local JSON file. Available in English, Greek and Czech.

[![Download for Windows · 2.026.3 Final ZIP](https://img.shields.io/badge/Download_for_Windows-2.026.3_Final_ZIP-086862?style=for-the-badge)](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.3/BudgetDesk_v2.26.3_Windows.zip)

[Release notes and checksums](https://github.com/DimitrisLai/BudgetDesk/releases/tag/v2.26.3) · [Οδηγίες στα ελληνικά](START-HERE-EL.md) · [Manuals](#user-manuals) · [Windows checks](#build-and-verification)

[**21 suites passed on Windows**](https://github.com/DimitrisLai/BudgetDesk/actions/runs/52935600705) on 31 December 2026, including 75 term deposit checks and four launches of the packaged application. [Download verification and SHA-256](VALIDATION.md)

## What's new in Term deposits

- **New deposit** starts with **Existing deposit balance**. Use it for money already held separately. If that money is in a regular account, select that account to avoid counting it twice. The form shows its available balance on the starting date.
- **Edit** corrects an opening balance or a specific incoming transfer, even while the deposit is locked. The preview shows the new balance. An edited transfer updates both sides without duplicating the transaction.
- **Delete** is available on the list and in the editor. Review the balances before confirming. Deletion removes the deposit and its linked transfers. Use **Transfer out** for a real withdrawal to keep its history.

[See the examples and upgrade instructions](RELEASE-NOTES.md) · [Windows build and checksums](VALIDATION.md)

## Before you delete an account

Open an account card and choose **Delete account** for an itemized review of entries, recurring payments, plans, templates and payee defaults. Each row shows its editing location. Close to handle records separately or choose **Delete account and all linked records** to remove them together. Checkboxes track your review. See the offline manuals, page 15.

## Start or update

On Windows 10 or 11, extract the entire ZIP and open **BudgetDesk/BudgetDesk.exe**. The application uses .NET Framework 4.5 or later. The launch folder contains the executable, its configuration, **Manuals** and **Support**.

To update, open the previous version, export a JSON backup in **Settings & backup**, then close the old window. Extract the new ZIP into a new folder. Your normal budget opens from `%LOCALAPPDATA%\BudgetDesk\Data`. This version keeps schema 8. Older budgets without term deposits start with an empty deposit list. Saved item colors carry over. One-off plans retain their recording settings. Old transactions keep their original dates and values, with unknown times left blank. Keep the pre-update backup if you need to reopen your budget in an older version.

**If you used 2.026.3 RC1**, its separate test budget is untouched. Export the two budgets separately if you entered real data in both. Restore replaces the open budget. Review a copy in the sandbox before transferring any missing transactions.

## User manuals

The three illustrated user guides work offline. Each has a linked contents page, chapters on the six tabs, backups and account deletion, a named color palette, examples and screenshots from its own interface language. Open a PDF for reading or printing, or the HTML edition for navigation. Both are included in **Manuals**.

- English · [PDF](Manuals/English.pdf) · [HTML](Manuals/English.html)
- Česky · [PDF](Manuals/Cesky.pdf) · [HTML](Manuals/Cesky.html)
- Ελληνικά · [PDF](Manuals/Ellinika.pdf) · [HTML](Manuals/Ellinika.html)

## Daily use

- Choose **Item color** while creating or editing an account, recurring payment, daily transaction, future expense, savings goal or template. Choose one of 32 named swatches or **Default color**, then save the item. Cards and individual rows show a tint and a color stripe. Paused recurring payments retain their red status until resumed. A plan or template copies its color to the new transaction.
- In **Settings & backup**, choose English, Ελληνικά or Čeština and a light or dark appearance. Select **Save** to apply both to the open budget. The JSON backup includes these preferences.
- **Future / planned** automatically books new one-off expenses at their scheduled local time. Clear **Automatic recording** for a manual reminder. With the budget closed or the computer asleep, overdue automatic payments are recorded on return using the scheduled timestamp. Manual **Record paid** uses the confirmation time.
- **Accounts & bills** shows the account cards in your chosen display order, the combined balance and up to 20 recurring schedules with manual, automatic and paused states. Paused payments have a red card with a bold Paused label. Resuming restores the active card colors.
- **Term deposits**, beside Accounts & bills, tracks principal, opening dates and maturities. Fund a new deposit from an account or enter money already held separately. Record transfers and partial or full withdrawals in either direction. Both tabs include deposits in the grand total. Maturity updates the status and leaves principal in place until you record its return.
- **Daily expenses** records expenses, income and transfers with local dates and times. Add splits, use templates, remember a payee, find entries across the full history and keep unpaid plans separately.
- **Amount / currency** starts with the selected account's currency. Select a different receipt currency and check the account charge before saving. For example, paying 20 EUR from a CZK account at 25 CZK per EUR deducts 500 CZK. A later change in rates preserves the booked charge.
- **Monthly overview** shows income, spending, net and category budgets. **Yearly overview** opens a month on double-click. CSV exports include all matching pages.
- **Savings goals** tracks money set aside, progress, remaining amounts and optional deadlines. Record any actual transfer between accounts separately.
- Names appear before icons. Account, category and icon pickers are alphabetical and support single-letter navigation. Table headings cycle through ascending, descending and original order. Sorting works across pages.

## Try a separate budget

In the Windows ZIP, **Support/Test-Sandbox.cmd** opens a separate empty test budget. **Support/Try-Demo.cmd** opens sample data. Use the [Greek checklist](WINDOWS-CHECKLIST-EL.md) or [English checklist](WINDOWS-CHECKLIST.md). The 2.026.3 sandbox uses `%LOCALAPPDATA%\BudgetDesk\Manual-Tests-2.26.3` and shows **CUSTOM DATA** in the window title. **Settings & backup** offers JSON export/restore and access to the current data folder with up to twenty previous saves.

## Build and verification

The Windows release workflow builds the executable against the .NET Framework 4.5 reference assemblies, runs 21 suites and verifies both the ZIP and its checksums before publishing. Two suites inspect or launch the EXE. The other 19 compile the application source into test programs. See the [release workflow runs](https://github.com/DimitrisLai/BudgetDesk/actions/workflows/release.yml) and the evidence inside the ZIP under `Support/Tests/Windows-CI-*.txt`.

To repeat the checks, extract the full Windows package and run `Support/Check-Windows.cmd`. A successful run ends with **PASS - All 21 suites completed successfully (packaged)** and writes `Support/Windows-results.txt`. A skipped run is separate from success. Use `Support/Check-Windows.cmd /rebuilt` for a fresh local rebuild with a separate report.

The EXE is unsigned. Use the published ZIP checksum to check the download. Keep a separate JSON backup. [Release notes](RELEASE-NOTES.md) · [Version history](CHANGELOG.md) · [Build guide](GITHUB-PUBLISHING.md) · [Ideas for 2027](BudgetDesk_Q1_2027.md) · [MIT license](LICENSE)
