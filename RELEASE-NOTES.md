# BudgetDesk 2.026.3 Final

[**Download for Windows**](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.3/BudgetDesk_v2.26.3_Windows.zip) · [SHA-256](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.3/SHA256SUMS.txt) · [Οδηγίες στα ελληνικά](https://github.com/DimitrisLai/BudgetDesk/blob/v2.26.3/START-HERE-EL.md)

## Term deposits

**New deposit** previously selected the first regular account. This could trigger an insufficient balance warning even when you only wanted to record a deposit held separately.

- Leave **Existing deposit balance** selected to add separate funds to your total without an account debit.
- If the money is already included in a regular account, choose it under **Funding source**. You can see the available balance on the selected starting date. A transfer of 4,000 CZK from a 10,000 CZK account leaves 6,000 CZK in the account, 4,000 CZK in the deposit and 10,000 CZK overall.
- Use **Edit** to correct the opening balance, or select an incoming transfer under **Record to edit**. A transfer correction changes both sides of the existing entry. Check both amounts for foreign currency transfers. Deposits with a transfer history keep their currency.
- Use **Delete** on the list or in the editor to undo a mistaken deposit. Review the balances and number of linked transfers first. Confirming removes the deposit and all its linked transfers. **Cancel** is the default.
- To record an actual withdrawal, use **Transfer out**. This keeps the history. All changes are local to BudgetDesk.

## Update safely

1. In your current version, use **Settings & backup → Export backup**. Save the JSON separately and close every copy of BudgetDesk.
2. Extract **BudgetDesk_v2.26.3_Windows.zip** into a new writable folder. Open **BudgetDesk.exe** with its configuration file beside it. GitHub’s automatic source archives are for developers.
3. Final opens the existing stable budget in `%LOCALAPPDATA%\BudgetDesk\Data`. Compare balances and recent payments. Automatic entries that came due while the app was closed can appear on opening.

The separate RC1 budget stays in its own folder. If you entered real transactions there, first export both budgets separately. Restore replaces the whole open budget. It does not merge them. Use **Support/Test-Sandbox.cmd** to inspect a copy before making any changes to your regular budget.

The data format remains at schema 8. The 2.026.2 Final budget opens automatically under the same Windows account. The deposit chapter on page 6 of each offline manual includes the updated controls.

## Verification

The Windows package includes the source, three illustrated offline manuals, synthetic examples, per-file checksums and test logs. See **Support/Tests/Windows-CI-summary.txt** for the release build and executable hash. Run **Support/Check-Windows.cmd** to repeat the 21 suites locally. The EXE is unsigned. Keep normal protection enabled.

## Ελληνικά

Η **Νέα κατάθεση** ξεκινά χωρίς χρέωση λογαριασμού. Αν τα χρήματα μετρούν ήδη σε λογαριασμό, επίλεξέ τον στην **Πηγή χρημάτων**. Η **Επεξεργασία** διορθώνει το αρχικό ποσό ή μια συγκεκριμένη μεταφορά. Η **Διαγραφή** δείχνει τις αλλαγές στα υπόλοιπα και αφαιρεί μαζί όλες τις συνδεδεμένες μεταφορές. Για πραγματική ανάληψη επίλεξε **Επιστροφή σε λογαριασμό**.

Κράτησε αντίγραφο JSON και κλείσε την προηγούμενη έκδοση. Η Final ανοίγει αυτόματα τα δεδομένα της 2.026.2 Final. Οι αλλαγές της RC1 παραμένουν χωριστά.

## Česky

U nového termínovaného vkladu se ve výchozím nastavení nic neodečítá z běžného účtu. Pokud na něm částku již evidujete, vyberte jej jako zdroj. Volba **Upravit** opraví počáteční zůstatek nebo vybraný příchozí převod. Před smazáním vkladu zkontrolujte změny zůstatků. Odstraní se také všechny související převody. Pro skutečný výběr použijte **Převést na účet**.

Uložte zálohu JSON a zavřete předchozí verzi. Verze Final automaticky otevře data verze 2.026.2 Final. Změny z RC1 zůstávají oddělené.
