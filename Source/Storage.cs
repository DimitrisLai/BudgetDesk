using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace BudgetDesk
{
    public sealed class BudgetStore
    {
        public string Folder { get; private set; }
        public string FilePath { get { return Path.Combine(Folder, "budget.json"); } }
        public BudgetStore(string folder) { Folder = folder; }

        // A persistent empty file is the lock anchor. Ownership ends with the handle,
        // including after a crash. Never delete or replace the anchor on release.
        internal static FileStream AcquireWriter(string folder)
        {
            Directory.CreateDirectory(folder);
            FileStream handle = new FileStream(Path.Combine(folder, ".budgetdesk.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            try { handle.Lock(0, 1); return handle; }
            catch { handle.Dispose(); throw; }
        }

        // null means that no live file was present when this store started.
        // Fingerprint the actual bytes read, including the BOM and legacy schema.
        private string revision;
        private static string Fingerprint(byte[] bytes)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(bytes));
        }
        private void CheckRevision()
        {
            string disk = null;
            try {
                using (var input = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    disk = Convert.ToBase64String(sha.ComputeHash(input));
            }
            catch (FileNotFoundException) { }
            if (disk != revision)
                throw new BudgetException(UiText.Get("The budget file changed outside this window. Nothing was saved. Close BudgetDesk and reopen the budget before editing."));
        }
        static JavaScriptSerializer Serializer()
        { return new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024, RecursionLimit = 80 }; }
        public static string Serialize(BudgetData d) { return Serializer().Serialize(d); }
        public static BudgetData Parse(string json)
        {
            BudgetData d;
            try { d = Serializer().Deserialize<BudgetData>(json); }
            catch (Exception ex) { throw new BudgetException(UiText.Get("The file could not be read as Budget Desk data. ") + ex.Message); }
            // Schema 4 prevents older apps from silently dropping payees or templates.
            // Loading migrates in memory; the first save keeps the old file in Backups.
            if (d != null && d.SchemaVersion == 1)
            {
                if (d.PlannedExpenses == null) d.PlannedExpenses = new List<PlannedExpense>();
                d.SchemaVersion = 2;
            }
            if (d != null && d.SchemaVersion == 2)
            {
                if (d.Goals == null) d.Goals = new List<SavingsGoal>();
                d.SchemaVersion = 3;
            }
            if (d != null && d.SchemaVersion == 3)
            {
                if (d.Payees == null) d.Payees = new List<PayeeProfile>();
                if (d.Templates == null) d.Templates = new List<QuickEntryTemplate>();
                d.SchemaVersion = 4;
            }
            // Older entries retain a date only and are denominated in their own account currency.
            if (d != null && d.SchemaVersion == 4) d.SchemaVersion = 5;
            // Previous one-off plans were manual, even when they had a due time.
            if (d != null && d.SchemaVersion == 5)
            {
                d.Language = "en"; d.Appearance = "light";
                if (d.PlannedExpenses != null)
                    foreach (PlannedExpense plan in d.PlannedExpenses.Where(p => p != null)) plan.AutoRecord = false;
                d.SchemaVersion = 6;
            }
            // Missing color fields in earlier budgets deserialize to zero (theme default).
            if (d != null && d.SchemaVersion == 6) d.SchemaVersion = 7;
            if (d != null && d.SchemaVersion == 7)
            {
                d.TermDeposits = new List<TermDeposit>();
                d.SchemaVersion = 8;
            }
            Ledger.Validate(d);
            if (!d.ExtendedCategoriesAdded)
            {
                BudgetData.AddStarterCategories(d);
                Ledger.Validate(d);
            }
            return d;
        }
        public static BudgetData Clone(BudgetData d) { return Parse(Serialize(d)); }
        public BudgetData Load()
        {
            if (!File.Exists(FilePath)) { revision = null; return BudgetData.Empty(); }
            using (var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length > 32 * 1024 * 1024)
                {
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                        revision = Convert.ToBase64String(sha.ComputeHash(stream));
                    throw new BudgetException(UiText.Get("Select a Budget Desk JSON backup under 32 MB."));
                }
                byte[] bytes = new byte[(int)stream.Length];
                using (var reader = new BinaryReader(stream, Encoding.UTF8, true))
                {
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int n = reader.Read(bytes, offset, bytes.Length - offset);
                        if (n == 0) throw new EndOfStreamException();
                        offset += n;
                    }
                }
                revision = Fingerprint(bytes);
                using (var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, true))
                    return Parse(reader.ReadToEnd());
            }
        }
        public static BudgetData ReadBackup(string path)
        {
            FileInfo info = new FileInfo(path);
            Ledger.Require(info.Exists && info.Length <= 32 * 1024 * 1024, "Select a Budget Desk JSON backup under 32 MB.");
            return Parse(File.ReadAllText(path, Encoding.UTF8));
        }
        // A Windows clock tick can span several saves. Keep the existing file
        // format but advance past the newest on-disk timestamp even after restart.
        private const string BackupStamp = "yyyyMMdd-HHmmss-fffffff";
        private static IEnumerable<FileInfo> Snapshots(string folder)
        {
            return new DirectoryInfo(folder).GetFiles("budget-*.json")
                .Where(f => System.Text.RegularExpressions.Regex.IsMatch(f.Name,
                    @"^budget-[0-9]{8}-[0-9]{6}-[0-9]{7}-[0-9a-f]{6}\.json$"))
                .OrderByDescending(f => f.Name, StringComparer.Ordinal);
        }
        internal static string NextBackupPath(string folder, DateTime utc)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var old in Snapshots(folder))
            {
                DateTime stamp;
                if (!DateTime.TryParseExact(old.Name.Substring(7, 23), BackupStamp, culture,
                    System.Globalization.DateTimeStyles.None, out stamp)) continue;
                if (stamp.Ticks >= utc.Ticks) utc = stamp.AddTicks(1);
                break;
            }
            return Path.Combine(folder, "budget-" + utc.ToString(BackupStamp, culture) +
                "-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".json");
        }

        public void Save(BudgetData d)
        {
            Ledger.Validate(d);
            Directory.CreateDirectory(Folder);
            string temp = Path.Combine(Folder, "writing-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(Serialize(d));
                Ledger.Require(bytes.Length <= 32 * 1024 * 1024, "This budget has reached the 32 MB file limit. Export a backup before archiving old history.");
                using (FileStream fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { fs.Write(bytes, 0, bytes.Length); fs.Flush(true); }
                string nextRevision = Fingerprint(bytes);
                CheckRevision();
                if (revision != null)
                {
                    string backups = Path.Combine(Folder, "Backups"); Directory.CreateDirectory(backups);
                    string backup = NextBackupPath(backups, DateTime.UtcNow);
                    File.Replace(temp, FilePath, backup);
                    revision = nextRevision;
                    // Cleanup failure must not report a successfully committed save as a failed write.
                    try
                    {
                        foreach (FileInfo old in Snapshots(backups).Skip(20)) old.Delete();
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                else { File.Move(temp, FilePath); revision = nextRevision; }
            }
            finally { if (File.Exists(temp)) { try { File.Delete(temp); } catch (IOException) { } } }
        }
        public static void ExportBackup(BudgetData d, string path)
        {
            Ledger.Validate(d);
            WriteExport(path, ".json", Serialize(d), false);
        }
        internal static void ExportCsv(string path, string csv)
        {
            WriteExport(path, ".csv", csv, true);
        }
        private static void WriteExport(string path, string extension, string content, bool bom)
        {
            string target = Path.GetFullPath(path);
            Ledger.Require(String.Equals(Path.GetExtension(target), extension, StringComparison.OrdinalIgnoreCase),
                "Choose a file with the correct export extension.");
            Ledger.Require(!String.Equals(Path.GetFileName(target), "budget.json", StringComparison.OrdinalIgnoreCase),
                "Choose a different file name. budget.json is reserved for live data.");
            // Write alongside the destination. A failed write must not truncate an earlier backup.
            string temp = Path.Combine(Path.GetDirectoryName(target), "export-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(bom)))
                {
                    writer.Write(content);
                    writer.Flush();
                    stream.Flush(true);
                }
                if (File.Exists(target)) File.Replace(temp, target, null);
                else File.Move(temp, target);
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        static string Cell(string value)
        {
            value = value ?? "";
            string trimmed = value.TrimStart();
            if (trimmed.Length > 0 && "=+-@\t\r".IndexOf(trimmed[0]) >= 0) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        public static string Csv(BudgetData d, DateTime month)
        { return EntriesCsv(d, Ledger.MonthEntries(d, month)); }
        public static string YearCsv(BudgetData d, int year)
        { return EntriesCsv(d, Ledger.YearEntries(d, year)); }
        public static string SearchCsv(BudgetData d, EntrySearch query)
        { return EntriesCsv(d, Ledger.SearchEntries(d, query)); }
        static string EntriesCsv(BudgetData d, IEnumerable<Entry> entries)
        {
            StringBuilder s = new StringBuilder("Date,Type,Description,Category,From account,Amount,Currency,To account,Received amount,Destination currency,Reporting amount,Reporting currency,Payee,Time,Account amount,Account currency,Account units per purchase unit,Original due date,Original due time\r\n");
            var reporting = new ReportingRows(d, d.Entries);
            foreach (Entry e in ReportingRows.Ordered(entries))
            {
                Account a = d.AllAccounts.First(x => x.Id == e.AccountId);
                Account target = d.AllAccounts.FirstOrDefault(x => x.Id == e.ToAccountId);
                Category c = d.Categories.FirstOrDefault(x => x.Id == e.CategoryId);
                string purchaseCurrency = e.PurchaseCurrency ?? a.Currency;
                string categoryText = Ledger.HasSplits(e) ? "Split: " + String.Join("; ", e.Splits.Select(p => d.Categories.First(x => x.Id == p.CategoryId).Name + "=" + p.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + purchaseCurrency)) : c == null ? "" : c.Name;
                string[] cells = { e.Date, e.Kind, e.Description, categoryText, a.Name,
                    e.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), purchaseCurrency,
                    target == null ? "" : target.Name, e.Kind == "Transfer" ? e.ReceivedAmount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : "",
                    target == null ? "" : target.Currency,
                    e.Kind == "Transfer" ? "" : reporting.Amount(e).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), d.BaseCurrency, e.Payee ?? "", e.Time,
                    Ledger.AccountAmount(e.Amount, e.ExchangeRate).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), a.Currency,
                    e.ExchangeRate == 0 ? "" : e.ExchangeRate.ToString(System.Globalization.CultureInfo.InvariantCulture), e.ScheduledDate, e.ScheduledTime };
                s.AppendLine(String.Join(",", cells.Select(Cell)));
            }
            return s.ToString();
        }
        public static string PlansCsv(BudgetData d)
        {
            StringBuilder s = new StringBuilder("Due date,Description,Category,Account,Amount,Currency,Estimated reporting amount,Reporting currency,Status,Due time,Account amount,Account currency,Account units per purchase unit\r\n");
            foreach (PlannedExpense p in d.PlannedExpenses.OrderBy(x => x.DueDate).ThenBy(x => x.DueTime).ThenBy(x => x.Id))
            {
                Account a = d.Accounts.First(x => x.Id == p.AccountId);
                Category c = d.Categories.First(x => x.Id == p.CategoryId);
                string[] cells = { p.DueDate, p.Description, c.Name, a.Name, p.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), p.PurchaseCurrency ?? a.Currency,
                    Ledger.PlanInBase(d, p).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), d.BaseCurrency, p.AutoRecord ? "Scheduled - automatic" : "Planned - not deducted", p.DueTime,
                    Ledger.AccountAmount(p.Amount, p.ExchangeRate).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), a.Currency,
                    p.ExchangeRate == 0 ? "" : p.ExchangeRate.ToString(System.Globalization.CultureInfo.InvariantCulture) };
                s.AppendLine(String.Join(",", cells.Select(Cell)));
            }
            return s.ToString();
        }
    }
}
