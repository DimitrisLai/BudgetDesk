# BudgetDesk 2.026.4 Final

[**Download for Windows**](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.4/BudgetDesk_v2.26.4_Windows.zip) · [SHA-256](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.4/SHA256SUMS.txt) · [Οδηγίες στα ελληνικά](https://github.com/DimitrisLai/BudgetDesk/blob/v2.26.4/START-HERE-EL.md)

## Expense categories

- In **Daily expenses → + Expense**, click **+** beside **Expense category**. Enter a name, choose one of **36 icons** and optionally set a monthly budget. Save to select it immediately. The payee, amount and other fields stay filled in. The new category is saved separately, even if you later cancel the expense.
- New budgets start with **20 categories**. The 12 additions are **Charity, Gas / Fuel, Car Expenses, Parking, Clothing, Education, Holidays, Gifts, Sports, Pets, Internet** and **Postage & Delivery**. When opening an existing budget, BudgetDesk adds missing categories once. It checks English, Greek and Czech names and common alternatives such as Gas and Fuel. Existing categories retain their names, budgets and transaction links.
- Manage up to **100 categories** under **Daily expenses → Categories**. Choose **Edit selected** to rename a category or remove an unused one. Type the first letter to jump through a picker.
- **Split purchase** shows up to 20 categories per tab. Amounts on every tab count toward one receipt and one charge. The limits for regular accounts and recurring payments remain 20 each.

## Update safely

1. In your current version, use **Settings & backup → Export backup**. Save the JSON separately and close every copy of BudgetDesk.
2. Extract **BudgetDesk_v2.26.4_Windows.zip** into a new writable folder. Open **BudgetDesk.exe** with its configuration file beside it. GitHub’s automatic source archives are for developers.
3. Final opens the existing stable budget in `%LOCALAPPDATA%\BudgetDesk\Data`. Compare balances and recent payments. Automatic entries that came due while the app was closed can appear on opening.

The data folder and schema 8 are unchanged. No import is needed when updating from 2.026.3 Final under the same Windows account. Keep your original JSON backup. **Older versions cannot open a budget with more than 20 categories.** The 2.026.3 RC1 sandbox remains separate.

## Verification

The Windows package includes the source, three illustrated offline manuals, synthetic examples, per-file checksums and test logs. See **Support/Tests/Windows-CI-summary.txt** for the release build and executable hash. Run **Support/Check-Windows.cmd** to repeat the 21 suites locally. The EXE is unsigned. Keep normal protection enabled.

## Ελληνικά

Στο **Νέο έξοδο** πάτησε το **+** δίπλα στην **Κατηγορία εξόδου**. Γράψε όνομα, διάλεξε ένα από τα 36 εικονίδια και βάλε μηνιαίο όριο αν θέλεις. Η νέα κατηγορία επιλέγεται αμέσως και η φόρμα κρατά όσα έγραψες. Μπορείς να έχεις έως 100 κατηγορίες. Οι 12 νέες επιλογές περιλαμβάνουν καύσιμα, έξοδα αυτοκινήτου, φιλανθρωπία και μεταφορικά. Ο επιμερισμός αθροίζει όλες τις καρτέλες.

Κράτησε αντίγραφο JSON και κλείσε την προηγούμενη έκδοση. Κάνε εξαγωγή του ZIP σε νέο φάκελο. Η 2.026.4 Final ανοίγει αυτόματα τον κανονικό προϋπολογισμό. Οι παλιότερες εκδόσεις δεν ανοίγουν προϋπολογισμό με πάνω από 20 κατηγορίες.

## Česky

U pole **Kategorie výdaje** klikněte na **+**. Zadejte název, vyberte jednu z 36 ikon a případně měsíční rozpočet. Po uložení se nová kategorie vybere a vyplněné údaje zůstanou ve formuláři. Můžete mít až 100 kategorií. Mezi 12 novými najdete také pohonné hmoty, náklady na auto, charitu a poštovné. Rozdělení nákupu sčítá částky ze všech karet.

Před aktualizací uložte zálohu JSON a zavřete starší verzi. Rozbalte celý ZIP do nové složky. Verze 2.026.4 Final otevře běžný rozpočet automaticky. Starší verze neotevřou rozpočet s více než 20 kategoriemi.
