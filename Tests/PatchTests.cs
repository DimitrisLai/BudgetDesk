using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Globalization;
using System.Collections.Generic;
using BudgetDesk;

internal static class PatchTests
{
    static int checks;
    static string samples, root;
    static BudgetData Data() { return BudgetStore.ReadBackup(Path.Combine(samples, "01-Accounts.fixture")); }
    static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
        Console.WriteLine("PASS " + description); checks++;
    }
    static void Denied(Action operation, string description)
    {
        bool denied = false;
        try { operation(); } catch (BudgetException) { denied = true; }
        Check(denied, description);
    }
    static void Storage()
    {
        string folder = Path.Combine(root, "store");
        using (var first = BudgetStore.AcquireWriter(folder))
        {
            bool refused = false;
            try { using (BudgetStore.AcquireWriter(Path.Combine(folder, "."))) { } }
            catch (IOException) { refused = true; }
            Check(refused, "same-folder second writer is refused");
            using (var other = BudgetStore.AcquireWriter(Path.Combine(root, "other")))
                Check(other.CanWrite, "independent folder may open concurrently");
        }
        using (var reopened = BudgetStore.AcquireWriter(folder))
            Check(reopened.CanWrite, "persistent lock file can be reused after release");

        var store = new BudgetStore(folder);
        var rival = new BudgetStore(folder);
        var data = Data(); var missing = rival.Load();
        store.Save(data);
        Denied(() => rival.Save(missing), "new file created after load survives");
        var old = rival.Load(); data.Accounts[0].OpeningBalance += 100; store.Save(data);
        string previous = File.ReadAllText(store.FilePath);
        Denied(() => rival.Save(old), "stale writer cannot overwrite external update");
        Check(File.ReadAllText(store.FilePath) == previous && !Directory.GetFiles(folder, "*.tmp").Any(), "conflict preserves bytes and cleans temp");
        old = rival.Load(); rival.Save(old);
        Check(rival.Load().Accounts[0].OpeningBalance == 10100, "fresh reload permits saving");
        File.Delete(store.FilePath);
        Denied(() => rival.Save(old), "external deletion detected");
        File.WriteAllText(store.FilePath, "bad");
        Denied(() => rival.Load(), "unreadable JSON rejected");
        rival.Save(data);
        Check(Directory.GetFiles(Path.Combine(folder, "Backups")).Any(p => File.ReadAllText(p) == "bad"), "explicit recovery retains unreadable file");
        Check(Program.DefaultFolder(false)==Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BudgetDesk","Data") && Program.DefaultFolder(true) != Program.DefaultFolder(false), "Final shares the stable data path and keeps demo data separate");
    }
    static void Retention()
    {
        string folder = Path.Combine(root, "rolling");
        string backups = Path.Combine(folder, "Backups");
        Directory.CreateDirectory(backups);
        var now = new DateTime(2090, 12, 31, 23, 59, 59, DateTimeKind.Utc).AddTicks(9999999);
        string a = BudgetStore.NextBackupPath(backups, now);
        File.WriteAllText(a, "old");
        string b = BudgetStore.NextBackupPath(backups, now);
        Check(String.CompareOrdinal(a,b)<0 && Path.GetFileName(b).StartsWith("budget-20910101-000000-0000000-"), "same-tick rotation advances across a year boundary");
        string manual = Path.Combine(backups, "budget-000-manual.json");
        File.WriteAllText(manual,"keep");
        var store = new BudgetStore(folder);
        var d=Data();
        for(int i=0;i<26;i++)
        {
            d.Accounts[0].OpeningBalance = 10000 + i;
            store.Save(d);
        }
        var values=Directory.GetFiles(backups,"budget-*.json").Where(f=>f!=manual)
            .OrderBy(f=>f,StringComparer.Ordinal).Select(f=>BudgetStore.ReadBackup(f).Accounts[0].OpeningBalance);
        Check(values.SequenceEqual(Enumerable.Range(5,20).Select(i=>10000m+i)), "clock rollback keeps exactly the newest 20 states in order");
        Check(File.ReadAllText(manual)=="keep","retention excludes manually named JSON in the backup directory");
    }
    static void Plans()
    {
        var d = Data();
        d.PlannedExpenses.Add(new PlannedExpense { Id="once", AccountId="B", CategoryId=d.Categories[0].Id, DueDate="2026-12-24", DueTime="18:00:00", Description="test", Amount=30, AutoRecord=true });
        Ledger.Validate(d);
        var pending=BudgetStore.Clone(d);
        Ledger.DeletePlan(pending, "once");
        Check(pending.PlannedExpenses.Count == 0 && !pending.Entries.Any(), "valid cancellation leaves ledger unchanged");
        DateTime now=new DateTime(2026,12,24,18,0,1);
        Check(Ledger.PostDue(d, now)==1, "automatic posting wins while confirmation is open");
        var before=BudgetStore.Serialize(d);
        Denied(()=>Ledger.DeletePlan(d,"once"), "stale confirmation is rejected");
        Check(before==BudgetStore.Serialize(d) && Ledger.PostDue(d,now)==0 && Ledger.Balance(d,"B",now)==9970, "one debit remains after stale deletion");
        Check(MainForm.ConfirmationDefault == MessageBoxDefaultButton.Button2, "No is default for general Yes/No prompts");
    }
    static decimal CsvTotal(string s, string kind)
    {
        return s.Split(new[]{"\r\n","\n"},StringSplitOptions.RemoveEmptyEntries).Skip(1)
            .Select(line => line.Split(',')).Where(c=>c[1].Trim('"')==kind)
            .Sum(c=>Decimal.Parse(c[10].Trim('"'),CultureInfo.InvariantCulture));
    }
    static void Rounding()
    {
        var d=Data(); d.BaseCurrency="EUR"; d.Rates["EUR"]=26;
        var date = new DateTime(2026,12,5);
        for(int i=0;i<4;i++) d.Entries.Add(new Entry{Id="X"+i,Kind="Expense",Date="2026-12-05",Description="row"+i,Amount=1,AccountId="B",CategoryId=d.Categories[0].Id,RateToCzk=1});
        Ledger.Validate(d);
        Check(Ledger.MonthTotal(d,date,"Expense")==0.15m && CsvTotal(BudgetStore.Csv(d,date),"Expense")==0.15m, "four 1 CZK charges at 26 sum to EUR 0.15 including CSV");
        Check(Ledger.Balance(d,"B",date)==9996m, "underlying CZK debit unchanged");
        Check(CsvTotal(BudgetStore.SearchCsv(d,new EntrySearch{Text="row3"}),"Expense")==0.03m,"filtered export retains allocated cents");
        d.Entries.Reverse();
        Check(CsvTotal(BudgetStore.SearchCsv(d,new EntrySearch{Text="row3"}),"Expense")==0.03m,"allocation independent of insertion order");
        for (int i=0;i<260;i++)
        {
            d.Entries.Add(new Entry {Id="Y"+i,Kind="Expense",Date="2026-11-02",Description="small",Amount=.01m,AccountId="B",CategoryId=d.Categories[0].Id,RateToCzk=1});
            d.Entries.Add(new Entry {Id="I"+i,Kind="Income",Date="2026-12-02",Description="small",Amount=.01m,AccountId="B",RateToCzk=1});
        }
        Ledger.Validate(d);
        Check(CsvTotal(BudgetStore.YearCsv(d,2026),"Income")==.10m && Ledger.YearTotal(d,2026,"Income")==.10m, "small income amounts accumulated separately");
        Check(CsvTotal(BudgetStore.YearCsv(d,2026),"Expense")==.25m && Ledger.YearTotal(d,2026,"Expense")==.25m, "year, months, tiny expenses and export agree");
        var item=d.Entries.Single(e=>e.Id=="X3");
        item.Splits=new List<ExpenseSplit>{new ExpenseSplit{CategoryId=d.Categories[0].Id,Amount=.60m},new ExpenseSplit{CategoryId=d.Categories[1].Id,Amount=.40m}};
        item.CategoryId=null;
        foreach(decimal quote in new[]{0m,25.005m})
        {
            item.PurchaseCurrency=quote==0?null:"EUR"; item.ExchangeRate=quote;
            Ledger.Validate(d);
            var report=new ReportingRows(d,d.Entries);
            decimal sum=d.Categories.Sum(c=>report.Category(item,c.Id));
            Check(sum==report.Amount(item) && Ledger.YearTotal(d,2026,"Expense")==CsvTotal(BudgetStore.YearCsv(d,2026),"Expense"), "split reconciles in reporting cents at quote "+quote);
        }
    }
    static void Logs()
    {
        string path=Path.Combine(root,"budget.json");
        StartupDiagnostics.Initialize(new[]{"--startup-log="+path});
        Check(!File.Exists(path),"custom log cannot create budget.json");
        File.WriteAllText(path,"intact");
        StartupDiagnostics.Initialize(new[]{"--startup-log="+path});
        Check(File.ReadAllText(path)=="intact","custom log cannot overwrite an existing budget");
        Check(StartupDiagnostics.Reserved("BUDGET.JSON. ") && StartupDiagnostics.Reserved("budget.json:stream") && StartupDiagnostics.Reserved(".budgetdesk.lock"), "reserved names include Windows suffixes and lock");
        foreach (string lang in new[]{"cs","el"})
        {
            UiText.Language=lang;
            var messages=new[]{"BudgetDesk could not start or continue.","The budget could not be opened. The original file is unchanged.","Choose a JSON backup in the next window or cancel to exit. Automatic backups are in the following folder.","This plan has already been recorded or removed. Nothing was deleted. Check Recorded entries.","The budget file changed outside this window. Nothing was saved. Close BudgetDesk and reopen the budget before editing."};
            Check(messages.All(m=>UiText.Get(m)!=m),lang+" localized recovery, conflicts and stale plans");
        }
    }
    [STAThread] public static int Main(string[] args)
    {
        samples=args[0]; root=Path.Combine(Path.GetTempPath(),"budget-patch-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try { Storage(); Retention(); Plans(); Rounding(); Logs(); Console.WriteLine(checks+" patch checks passed."); return 0; }
        catch(Exception ex){ Console.Error.WriteLine("FAIL "+ex);return 1; }
        finally {Directory.Delete(root,true);}
    }
}
