# BudgetDesk – Personal Finance: Privacy Policy

**Effective 31 December 2026 · BudgetDesk 2.026.5 Final for Windows**
**Publisher: DimLai** · [Project and source code](https://github.com/DimitrisLai/BudgetDesk)

## English

### Information used by BudgetDesk

BudgetDesk is an offline Windows application for personal and household budgeting. To provide its features, it processes the information you enter or import, including account labels, balances, transactions, payees, categories, schedules, term deposits, savings goals and currency preferences. It also stores your preferences.

### Consent and protection

Before opening your records, importing them or posting scheduled payments, BudgetDesk asks for consent for this folder. Before you decide it can create a lock, write technical logs and check the file header for Windows protection. You can explicitly export the original as readable JSON. Exit leaves your budget unchanged. A local receipt stores the notice version, time and choice. Its filename uses a hash of the Windows user, domain, computer and folder. A missing or outdated receipt prompts again. **Privacy** lets you withdraw consent and close the app. It removes the receipt and leaves existing files in place.

- **Windows protection** uses Windows DPAPI for the current user. After conversion, new saves and snapshots made from protected files need the original Windows profile. Anyone using that profile may have access. Loss of the profile can mean loss of access. Keep an up-to-date portable export in a safe, separate location. Withdrawal does not decrypt the file.
- **Readable JSON** uses no app encryption. Manual JSON and CSV exports are always readable. Keep your device, user account, file permissions and backup destination secure. Other software, including sync services, can copy files you place in shared folders.
- When replacing a file for migration or protection, BudgetDesk preserves the exact original in **Recovery**. It may still be readable, as may the previous versions in **Backups**. Recovery copies stay until removed separately. Automatic backups normally rotate after 20 versions.

### Diagnostics

Each start attempts to create a local report, even on success or if you exit before consent. Reports record the app version, UTC times, OS, runtime, process bitness, stages and, on errors, exception type and code. The app excludes financial fields, raw exception messages and stack traces from these reports. Earlier logs may contain paths or other details. The normal folder is `%LOCALAPPDATA%\BudgetDesk\Logs`. BudgetDesk tries to retain 20 automatic reports there. A requested `--startup-log` path or a temporary fallback can be used. Custom and temporary logs and the extra technical reports created by the optional support scripts require separate cleanup. With the app closed you may delete reports you no longer need.

BudgetDesk does not require an online account, connect to bank accounts, use advertising or analytics trackers, or send your budgeting information or diagnostic logs to the publisher or to third parties. The publisher does not operate a server that receives your BudgetDesk data.

### Local storage and your choices

Your budget and settings are stored on your device in the application's local data folder. BudgetDesk keeps local backup snapshots and lets you export and restore backups. The location may differ between the Microsoft Store and standalone versions because Windows manages packaged app storage. Exported JSON backups and CSV reports are saved to locations you choose. These files may contain financial information; protect them and do not share them unintentionally.

Your information remains on your device until you delete it, remove the relevant data or backups, or use an operating-system action that removes the application's data. Uninstalling the Microsoft Store version may remove its package-specific data. Keep a separate backup before uninstalling or switching versions. Separately exported files are not automatically deleted by uninstalling the app.

You can review, correct, export and delete information using the application's features and local files. The publisher has no remote copy of your budget to access or erase.

### Support and distribution

If you choose to contact the publisher via the [GitHub Issues page](https://github.com/DimitrisLai/BudgetDesk/issues), information you voluntarily post may be visible to others. Do not include real financial records, account numbers, credentials or other sensitive information; use anonymized examples and review diagnostic files before sharing them. GitHub and Microsoft Store are separate services with their own privacy practices. Microsoft may process information in connection with Store acquisition, installation and updates under its own policies.

### Changes and contact

This policy may be updated when BudgetDesk's behavior changes. For questions about the application or its privacy practices, use the [BudgetDesk project support page](https://github.com/DimitrisLai/BudgetDesk/issues).

## Ελληνικά

### Πληροφορίες που χρησιμοποιεί το BudgetDesk

Το BudgetDesk είναι εφαρμογή Windows για προσωπικό και οικογενειακό προϋπολογισμό που λειτουργεί χωρίς σύνδεση στο διαδίκτυο. Επεξεργάζεται τα δεδομένα που καταχωρίζεις ή εισάγεις, όπως ονόματα λογαριασμών, υπόλοιπα, συναλλαγές, δικαιούχους, κατηγορίες, προγραμματισμένες πληρωμές, προθεσμιακές καταθέσεις, στόχους αποταμίευσης και προτιμήσεις νομισμάτων. Αποθηκεύει επίσης τις προτιμήσεις σου.

### Συγκατάθεση και προστασία

Πριν ανοίξει τις εγγραφές, εισαγάγει δεδομένα ή καταχωρίσει προγραμματισμένες πληρωμές, το BudgetDesk ζητά συγκατάθεση για τον συγκεκριμένο φάκελο. Μέχρι να αποφασίσεις μπορεί να δημιουργήσει αρχείο κλειδώματος, να γράψει τεχνικά διαγνωστικά και να ελέγξει την κεφαλίδα του αρχείου για προστασία Windows. Μπορείς να ζητήσεις εξαγωγή του αρχικού σε αναγνώσιμο JSON. Η έξοδος αφήνει τον προϋπολογισμό ανέπαφο. Τοπικά αποθηκεύονται η έκδοση της ενημέρωσης απορρήτου, η στιγμή και η επιλογή σου. Το όνομα του αρχείου προκύπτει από ψηφιακό αποτύπωμα του χρήστη Windows, του τομέα, του υπολογιστή και του φακέλου. Αν λείπει ή είναι παλιό, θα ερωτηθείς ξανά. Από το **Απόρρητο** μπορείς να ανακαλέσεις τη συγκατάθεση και να κλείσεις την εφαρμογή. Διαγράφεται η επιλογή, ενώ τα αρχεία παραμένουν.

- Η **προστασία Windows** χρησιμοποιεί το DPAPI για τον τρέχοντα χρήστη. Μετά τη μετατροπή, οι νέες αποθηκεύσεις και τα αντίγραφα προστατευμένων αρχείων χρειάζονται το αρχικό προφίλ Windows. Όποιος χρησιμοποιεί αυτό το προφίλ ενδέχεται να έχει πρόσβαση. Αν το χάσεις, ίσως χάσεις την πρόσβαση. Φύλαξε χωριστά και με ασφάλεια μια πρόσφατη φορητή εξαγωγή. Η ανάκληση δεν αποκρυπτογραφεί το αρχείο.
- Στο **αναγνώσιμο JSON** η εφαρμογή δεν εφαρμόζει κρυπτογράφηση. Οι χειροκίνητες εξαγωγές JSON και CSV είναι πάντα αναγνώσιμες. Προστάτεψε τη συσκευή, τον λογαριασμό χρήστη, την πρόσβαση στα αρχεία και τη θέση αντιγράφων. Υπηρεσίες συγχρονισμού μπορεί να αντιγράψουν αρχεία από κοινόχρηστους φακέλους.
- Κατά την αντικατάσταση για αναβάθμιση δεδομένων ή ενεργοποίηση προστασίας, το ακριβές αρχικό αρχείο παραμένει στο **Recovery** μέχρι να το διαγράψεις χωριστά. Ίσως παραμένει αναγνώσιμο, όπως και παλιότερες εκδόσεις στο **Backups**. Συνήθως διατηρούνται τα 20 πιο πρόσφατα αυτόματα αντίγραφα.

### Διαγνωστικά

Σε κάθε εκκίνηση γίνεται προσπάθεια να γραφτεί τοπική αναφορά, ακόμη και αν η εφαρμογή ξεκινήσει κανονικά ή αποχωρήσεις πριν συναινέσεις. Περιλαμβάνει έκδοση εφαρμογής, ώρες UTC, λειτουργικό, περιβάλλον εκτέλεσης, αρχιτεκτονική διεργασίας, στάδια και, σε σφάλμα, τύπο και κωδικό εξαίρεσης. Από αυτές τις αναφορές εξαιρούνται τα οικονομικά πεδία, το πλήρες μήνυμα σφάλματος και η στοίβα κλήσεων. Παλιές αναφορές μπορεί να περιέχουν διαδρομές και άλλες λεπτομέρειες. Η εφαρμογή προσπαθεί να διατηρεί 20 αυτόματες αναφορές στο `%LOCALAPPDATA%\BudgetDesk\Logs`. Μπορεί να χρησιμοποιηθεί η θέση που ορίζεις με `--startup-log` ή εναλλακτικά ο προσωρινός φάκελος. Οι αναφορές εκεί και τα επιπλέον τεχνικά αρχεία των προαιρετικών εργαλείων υποστήριξης χρειάζονται χωριστή διαγραφή. Με κλειστή την εφαρμογή μπορείς να διαγράψεις όσες δεν χρειάζεσαι.

Δεν απαιτεί ηλεκτρονικό λογαριασμό, δεν συνδέεται με τραπεζικούς λογαριασμούς, δεν χρησιμοποιεί διαφημίσεις ή εργαλεία παρακολούθησης και δεν αποστέλλει τα οικονομικά δεδομένα ή τα διαγνωστικά αρχεία στον δημιουργό ή σε τρίτους. Ο δημιουργός δεν διαθέτει διακομιστή που λαμβάνει τα δεδομένα σου από το BudgetDesk.

### Τοπική αποθήκευση και επιλογές σου

Ο προϋπολογισμός και οι ρυθμίσεις αποθηκεύονται στη συσκευή σου, στον τοπικό φάκελο δεδομένων της εφαρμογής. Η εφαρμογή διατηρεί τοπικά αντίγραφα ασφαλείας και επιτρέπει εξαγωγή και επαναφορά τους. Η θέση αποθήκευσης ενδέχεται να διαφέρει μεταξύ της έκδοσης Microsoft Store και της αυτόνομης έκδοσης. Τα αρχεία JSON και CSV που εξάγεις αποθηκεύονται εκεί όπου επιλέγεις. Προστάτευσε αυτά τα αρχεία, καθώς μπορεί να περιέχουν οικονομικές πληροφορίες.

Τα δεδομένα παραμένουν στη συσκευή μέχρι να τα διαγράψεις ή να αφαιρεθούν από λειτουργία του συστήματος. Η απεγκατάσταση της έκδοσης Microsoft Store ενδέχεται να αφαιρέσει δεδομένα που ανήκουν στο πακέτο. Κράτησε ανεξάρτητο αντίγραφο ασφαλείας πριν από απεγκατάσταση ή αλλαγή έκδοσης. Τα χωριστά εξαγόμενα αρχεία δεν διαγράφονται αυτόματα με την απεγκατάσταση.

Μπορείς να ελέγχεις, να διορθώνεις, να εξάγεις και να διαγράφεις τις πληροφορίες σου μέσω της εφαρμογής και των τοπικών αρχείων της. Ο δημιουργός δεν διαθέτει απομακρυσμένο αντίγραφο των δεδομένων σου.

### Υποστήριξη, διανομή και αλλαγές

Αν επικοινωνήσεις μέσω των [GitHub Issues](https://github.com/DimitrisLai/BudgetDesk/issues), οι πληροφορίες που δημοσιεύεις ενδέχεται να είναι ορατές σε άλλους. Μην κοινοποιείς πραγματικές οικονομικές εγγραφές, αριθμούς λογαριασμών, κωδικούς ή άλλα ευαίσθητα στοιχεία. Χρησιμοποίησε ανωνυμοποιημένα δείγματα. Το Microsoft Store και το GitHub είναι ανεξάρτητες υπηρεσίες με δικές τους πολιτικές απορρήτου. Η Microsoft μπορεί να επεξεργάζεται πληροφορίες στο πλαίσιο της απόκτησης, εγκατάστασης και ενημέρωσης της εφαρμογής.

Η πολιτική μπορεί να ενημερωθεί εφόσον αλλάξει η λειτουργία της εφαρμογής. Για ερωτήσεις ή θέματα απορρήτου, χρησιμοποίησε τη [σελίδα υποστήριξης](https://github.com/DimitrisLai/BudgetDesk/issues).

## Čeština

### Informace zpracovávané aplikací BudgetDesk

BudgetDesk je offline aplikace pro Windows určená ke správě osobního a domácího rozpočtu. Zpracovává údaje, které zadáte nebo importujete, například názvy účtů, zůstatky, transakce, příjemce plateb, kategorie, plánované platby, termínované vklady, cíle spoření a nastavení měn. Ukládá také vaše předvolby.

### Souhlas a ochrana

Před otevřením záznamů, importem dat či automatickým zaúčtováním plateb požádá BudgetDesk o souhlas pro danou složku. Před rozhodnutím může vytvořit soubor zámku, zapisovat technické protokoly a zkontrolovat v hlavičce souboru ochranu Windows. Na vlastní žádost můžete exportovat původní data do čitelného JSON. Při ukončení zůstane rozpočet beze změn. Místní záznam obsahuje verzi oznámení, čas a volbu. Název souboru vychází z otisku uživatele Windows, domény, počítače a složky. Při chybějícím či zastaralém záznamu se aplikace zeptá znovu. Volba **Soukromí** umožní odvolat souhlas a zavřít aplikaci. Odebere se záznam souhlasu, stávající soubory zůstanou.

- **Ochrana Windows** používá DPAPI pro aktuálního uživatele. Po převodu potřebujete k otevření nově uložených dat a záloh chráněných souborů původní profil Windows. Kdo ho používá, může získat přístup. Při ztrátě profilu můžete přijít o přístup. Uložte si aktuální přenositelný export na bezpečné samostatné místo. Odvolání souhlasu soubory nedešifruje.
- **Čitelný JSON** aplikace nešifruje. Ruční exporty JSON a CSV jsou vždy čitelné. Chraňte zařízení, účet, přístup k souborům a místo pro zálohy. Synchronizační služby mohou kopírovat soubory ze sdílených složek.
- Při nahrazení souboru kvůli migraci nebo zapnutí ochrany zůstane přesná původní kopie ve složce **Recovery** až do samostatného odstranění. Stejně jako starší verze ve složce **Backups** může být čitelná. Aplikace běžně uchovává 20 posledních automatických záloh.

### Diagnostika

Při každém spuštění se aplikace pokusí vytvořit místní protokol i při úspěchu nebo ukončení před udělením souhlasu. Obsahuje verzi aplikace, časy UTC, systém, běhové prostředí, bitovou verzi procesu, fáze a při chybě typ a kód výjimky. Finanční pole, úplné chybové zprávy a zásobník volání do těchto protokolů neukládá. Starší protokoly mohou obsahovat cesty či další podrobnosti. Aplikace se snaží uchovat 20 automatických protokolů ve složce `%LOCALAPPDATA%\BudgetDesk\Logs`. Může použít cestu zadanou pomocí `--startup-log` nebo náhradní dočasnou složku. Vlastní a dočasné protokoly i další technické soubory volitelných nástrojů podpory se odstraňují zvlášť. Po zavření aplikace můžete nepotřebné protokoly smazat.

Aplikace nevyžaduje online účet, nepřipojuje se k bankovním účtům, nepoužívá reklamu ani analytické sledování a neodesílá údaje o rozpočtu ani diagnostické protokoly vydavateli nebo třetím stranám. Vydavatel neprovozuje server, který by přijímal data aplikace BudgetDesk.

### Místní úložiště a vaše volby

Rozpočet a nastavení jsou uloženy ve vašem zařízení ve složce dat aplikace. BudgetDesk uchovává místní zálohy a umožňuje jejich export a obnovení. Umístění dat se může mezi verzí z Microsoft Store a samostatnou verzí lišit. Exportované zálohy JSON a přehledy CSV se ukládají do umístění podle vašeho výběru. Chraňte je, protože mohou obsahovat finanční údaje.

Údaje zůstávají ve vašem zařízení, dokud je neodstraníte nebo nejsou odstraněny při správě dat operačním systémem. Odinstalování verze z Microsoft Store může odstranit data příslušného balíčku. Před odinstalováním nebo přechodem na jinou verzi si vytvořte samostatnou zálohu. Samostatně exportované soubory nejsou při odinstalování automaticky odstraněny.

Své údaje můžete prohlížet, opravovat, exportovat a mazat pomocí aplikace nebo jejích místních souborů. Vydavatel nemá vzdálenou kopii vašeho rozpočtu, ke které by mohl přistupovat nebo ji smazat.

### Podpora, distribuce a změny

Pokud se rozhodnete kontaktovat vydavatele prostřednictvím [GitHub Issues](https://github.com/DimitrisLai/BudgetDesk/issues), zveřejněné informace mohou být viditelné ostatním. Nesdílejte skutečné finanční záznamy, čísla účtů, hesla ani jiné citlivé údaje; používejte anonymizované příklady a před sdílením zkontrolujte diagnostické protokoly. Microsoft Store a GitHub jsou samostatné služby s vlastními zásadami ochrany osobních údajů. Microsoft může zpracovávat informace související se získáním, instalací a aktualizací aplikace.

Tyto zásady mohou být aktualizovány při změně funkcí aplikace. Dotazy k ochraně soukromí zasílejte prostřednictvím [stránky podpory](https://github.com/DimitrisLai/BudgetDesk/issues).
