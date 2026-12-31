# BudgetDesk 2.026.5 Final

[**Download for Windows**](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.5/BudgetDesk_v2.26.5_Windows.zip) · [SHA-256](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.5/SHA256SUMS.txt) · [Ελληνικές οδηγίες](https://github.com/DimitrisLai/BudgetDesk/blob/v2.26.5/START-HERE-EL.md) · [Privacy / Απόρρητο / Soukromí](https://github.com/DimitrisLai/BudgetDesk/blob/v2.26.5/PRIVACY.md)

## Update safely

1. Export a separate JSON backup from the current app, close it and extract the entire Windows ZIP to a new folder. Open **BudgetDesk.exe** with its configuration beside it. The standalone app reuses your normal local folder. A routine update needs no import.
2. On first opening a folder you can export the original or exit before processing. Choose **Windows protection** for new saves tied to your current Windows profile or **readable JSON** without app encryption. **Privacy** lets you withdraw consent and close. Existing protected files stay protected.
3. Check balances, recent entries and automatic payments. Keep a fresh portable JSON export outside the app folder. Protect it separately. Manual JSON and CSV exports, previous backups and original recovery copies can be readable. Restore replaces the open budget, including later changes. Test in **Support/Test-Sandbox.cmd** first.

## Fixes and safeguards

- Missing times and explicit midnight now count together in term deposit history. A withdrawal that really happened before funding is still rejected.
- Adding starter categories could make a previously valid budget exceed the old 32 MiB cap. BudgetDesk now checks the expanded UTF-8 JSON against the same 40 MiB limit for reading, saving, export and restore.
- Unsupported rates and unsafe reporting totals fail validation before replacement. Reporting rates must be between 0.000001 and 1000000 with at most six decimal places.
- A verified original is kept under **Recovery** when first replacing a file for migration, conversion to Windows protection or crossing 20 categories. It remains separate from the 20 rotating backups. This cannot recover an original that was already removed by a previous version.
- Every launch attempts a local technical report. Automatic reports normally rotate after 20. Raw exception messages and stack traces are omitted. **CUSTOM DATA** stays visible after theme and language changes.

Older versions cannot read protected files. Versions through 2.026.3 cannot read more than 20 categories. Avoid downgrading. Keep a copy with your latest transactions alongside your pre-update backup. [Recovery and verification](https://github.com/DimitrisLai/BudgetDesk/blob/v2.26.5/UPGRADE-RECOVERY.md)

This is the standalone GitHub build. Its Windows executable is unsigned. Microsoft Store upgrade checks remain separate.

## Ελληνικά

Πρώτα εξήγαγε αντίγραφο JSON και κλείσε την παλιά εφαρμογή. Αποσυμπίεσε όλο το ZIP σε νέο φάκελο και άνοιξε το **BudgetDesk.exe**. Η κανονική αναβάθμιση βρίσκει τον υπάρχοντα προϋπολογισμό. Στην πρώτη εκκίνηση διάλεξε προστασία μέσω του προφίλ Windows ή αναγνώσιμο JSON. Κράτησε χωριστά και μια πρόσφατη εξαγωγή JSON για μεταφορά σε άλλο υπολογιστή. Οι εξαγωγές και τα παλιά αντίγραφα μπορεί να διαβάζονται ελεύθερα.

Διορθώθηκαν ο έλεγχος ώρας στις προθεσμιακές, το όριο μεγέθους μετά την προσθήκη κατηγοριών, οι ακραίες ισοτιμίες, η περιγραφή και το περιεχόμενο των διαγνωστικών και η ένδειξη CUSTOM DATA. Το αρχικό αντίγραφο μετατροπής διατηρείται χωριστά στο **Recovery**. Η επαναφορά παλιού αντιγράφου αντικαθιστά και τις νεότερες κινήσεις.

## Česky

Nejdříve exportujte zálohu JSON a zavřete starší verzi. Celý ZIP rozbalte do nové složky a otevřete **BudgetDesk.exe**. Běžná aktualizace najde původní rozpočet. Při prvním spuštění vyberte ochranu pomocí profilu Windows nebo čitelný JSON. Uložte si také aktuální samostatný export JSON pro přenos na jiný počítač. Exporty a starší kopie mohou být čitelné.

Opravili jsme kontrolu času u termínovaných vkladů, limit velikosti po doplnění kategorií, kontrolu extrémních kurzů, popis a rozsah diagnostiky i označení CUSTOM DATA. Původní kopie před převodem zůstává zvlášť ve složce **Recovery**. Obnovením staré zálohy přepíšete i novější záznamy.
