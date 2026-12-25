# BudgetDesk 2.026.2 Final

[**Download for Windows**](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.2/BudgetDesk_v2.26.2_Windows.zip) · [SHA-256](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.2/SHA256SUMS.txt) · [Οδηγίες στα ελληνικά](https://github.com/DimitrisLai/BudgetDesk/blob/v2.26.2/START-HERE-EL.md)

This maintenance release protects saved budgets, handles a payment that becomes due during cancellation, and brings CSV totals into line with the on-screen reports. It keeps the existing data format (schema 8).

## Update safely

1. In your current version, use **Settings & backup → Export backup**. Save the JSON separately and close every copy of BudgetDesk.
2. Extract **BudgetDesk_v2.26.2_Windows.zip** into a new writable folder. Open **BudgetDesk.exe** with its configuration file beside it. GitHub’s automatic source archives are for developers.
3. Final opens the existing stable budget in `%LOCALAPPDATA%\BudgetDesk\Data`. Compare balances and recent payments. Automatic entries that came due while the app was closed can appear on opening.

The separate RC1 budget stays in its own folder. If you entered real transactions there, first export both budgets separately. Restore replaces the whole open budget. It does not merge them. Use **Support/Test-Sandbox.cmd** to inspect a copy before making any changes to your regular budget.

## What changed and why

| Problem | Behavior in 2.026.2 |
| --- | --- |
| Two windows could reach the same data through different folder names. | The app holds an exclusive folder lock and checks whether the saved file changed before replacing it. On a conflict, it stops the save. Reopen and verify the last edit. |
| A scheduled expense could post while its delete prompt was open. | Confirmation checks the current plan again. If it has already posted, the app warns you and keeps the entry in history. |
| Converting every CSV line separately could introduce a rounding difference. | Monthly totals, annual summaries, categories and CSV use the same allocation of cents. Four separate 1 CZK expenses at 26 CZK/EUR total €0.15 in both places. The account debit stays 4 CZK. |
| Pressing Enter could accept a destructive prompt. | Standard Yes/No confirmations default to **No**, including transaction deletion and restore. |
| A custom startup log could occupy the name of a missing data file. | The logger reserves the budget and lock filenames and falls back to another location. |
| Key recovery instructions appeared only in English. | Startup and recovery guidance is available in English, Greek and Czech. OS error details may use the system language. |
| Skipped checks could look successful. | The Windows check reports a separate skip status and records run ID, environment, hashes and suite results. Rebuilt executables have their own results. |

Users upgrading from **2.026 Final** also get the intervening fixes for foreign-currency debit confirmations, exact category limits after renaming, filters after restore or deletion, staged exports and startup log fallback.

**Automatic backups.** Rapid saves can share a Windows timestamp. Backup names now advance in order even when the clock repeats or goes backwards. The rotation keeps the 20 most recent automatic snapshots and excludes unrelated filenames.

## Verification

The Windows package includes the source, three illustrated offline manuals, synthetic examples, per-file checksums and test logs. See **Support/Tests/Windows-CI-summary.txt** for the release build and executable hash. Run **Support/Check-Windows.cmd** to repeat the 21 suites locally. The EXE is unsigned. Keep normal protection enabled.

## Ελληνικά

Πριν από την αναβάθμιση, κράτησε αντίγραφο JSON και κλείσε την προηγούμενη έκδοση. Αποσυμπίεσε το αρχείο Windows σε νέο φάκελο και άνοιξε το **BudgetDesk.exe**. Η Final ανοίγει τον κανονικό σου προϋπολογισμό. Οι καταχωρίσεις της RC1 παραμένουν χωριστά. Δες τις [αναλυτικές αλλαγές και τα παραδείγματα](https://github.com/DimitrisLai/BudgetDesk/blob/v2.26.2/START-HERE-EL.md) πριν κάνεις επαναφορά.
