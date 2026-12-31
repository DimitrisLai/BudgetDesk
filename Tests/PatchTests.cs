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
    static BudgetData OneAccount()
    {
        var d = BudgetData.Empty();
        d.Accounts.Add(new Account { Id="a", Name="Synthetic account", Icon="Bank", Currency="CZK", OpeningBalance=500, OpeningDate="2025-01-01" });
        return d;
    }

    static void MomentsAndRates()
    {
        var d = OneAccount();
        d.TermDeposits.Add(new TermDeposit { Id="t", Name="Test", Icon="Bank", Currency="CZK", OpeningDate="2025-01-01", MaturityDate="2027-01-01" });
        var debit = new Entry { Id="01", Kind="Transfer", AccountId="t", ToAccountId="a", Amount=5, ReceivedAmount=5,
            RateToCzk=1, Date="2026-03-01", Description="Out" };
        var credit = new Entry { Id="02", Kind="Transfer", AccountId="a", ToAccountId="t", Amount=5, ReceivedAmount=5,
            RateToCzk=1, Date="2026-03-01", Description="In" };
        d.Entries.Add(debit);
        d.Entries.Add(credit);
        foreach (string t in new string[] { null, "", "00:00:00", "12:45:00" })
        {
            debit.Time=t; credit.Time=t=="12:45:00" ? t : "00:00:00";
            Ledger.Validate(d); d.Entries.Reverse(); Ledger.Validate(d);
            Check(debit.Time==t,"simultaneous term transfers use a single instant and preserve time " + (t ?? "null"));
        }
        debit.Time=null; credit.Time="00:00:01";
        Denied(()=>Ledger.Validate(d),"a genuinely earlier withdrawal is still rejected");
        d=OneAccount();
        var store=new BudgetStore(Path.Combine(root,"rates"));
        store.Save(d);
        byte[] before=File.ReadAllBytes(store.FilePath);
        d.BaseCurrency="EUR";
        foreach (decimal bad in new[]{0.0000000000000000000000000001m, 0.0000009m, 1.2345678m, 1000001m})
        {
            d.Rates["EUR"]=bad;
            string path=Path.Combine(root,"invalid-rate.json");
            File.WriteAllText(path,BudgetStore.Serialize(d));
            Denied(()=>store.Save(BudgetStore.ReadBackup(path)), "invalid import rejected before replacement " + bad);
        }
        Check(File.ReadAllBytes(store.FilePath).SequenceEqual(before),"failed restore leaves original bytes intact");
        d.Rates["EUR"]=0.000001m;
        Ledger.Validate(d);
        Check(Ledger.TotalBalance(d,new DateTime(2026,1,1))==500000000m,"minimum supported rate reports safely");
        Denied(()=>Ledger.ToBase(d,Decimal.MaxValue,"CZK"),"unsafe direct conversion has a controlled error");
        d.Rates["USD"]=1000000m;
        d.Accounts[0].Currency="USD";
        for(int i=0;i<40000;i++)
            d.Entries.Add(new Entry {Id="i"+i,Kind="Income",AccountId="a",Amount=999999999999m,RateToCzk=1000000m,Date="2026-01-01",Description="Large"});
        Denied(()=>Ledger.Validate(d),"cumulative converted amounts cannot overflow an overview");
        d.BaseCurrency="CZK";
        Ledger.Validate(d);
    }

    static void Expansion()
    {
        const int oldLimit=32*1024*1024;
        foreach(int delta in new[]{-1,0}) BudgetStore.CheckLength(BudgetStore.LimitBytes+delta);
        Denied(()=>BudgetStore.CheckLength(BudgetStore.LimitBytes+1L),"UTF-8 boundary permits 40 MiB exactly, rejects one more byte");
        var d=OneAccount();
        d.Categories.RemoveRange(8,d.Categories.Count-8);
        d.ExtendedCategoriesAdded=false;
        var encoding=new System.Text.UTF8Encoding(false);
        string title=new string('č',300);
        Func<int,Entry> expense = i => new Entry {Id=i.ToString("D6",CultureInfo.InvariantCulture), Kind="Expense", Amount=1,
            AccountId="a", CategoryId=d.Categories[0].Id, Description=title, Date="2025-04-04", RateToCzk=1};
        int cost=encoding.GetByteCount(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(expense(0)))+1;
        int n=(oldLimit-encoding.GetByteCount(BudgetStore.Serialize(d))+1)/cost;
        for(int i=0;i<n;i++) d.Entries.Add(expense(i));
        var store=new BudgetStore(Path.Combine(root,"expansion"));
        Directory.CreateDirectory(store.Folder);
        File.WriteAllText(store.FilePath,BudgetStore.Serialize(d),encoding);
        long oldSize=new FileInfo(store.FilePath).Length;
        var migrated=store.Load();
        store.Save(migrated);
        long newSize=new FileInfo(store.FilePath).Length;
        Check(oldSize<=oldLimit && newSize>oldLimit && newSize<=BudgetStore.LimitBytes,"UTF-8 migration across 32 MiB: "+oldSize+" to "+newSize);
        string output=Path.Combine(root,"expanded.json");
        BudgetStore.ExportBackup(migrated,output);
        var restored=BudgetStore.ReadBackup(output);
        Check(restored.Entries.Count==n && restored.Entries.Last().Description==title && restored.Categories.Count==migrated.Categories.Count,
            "expanded export can be reopened without losing multibyte descriptions or categories");
        long length=new FileInfo(output).Length;
        using(var tooBig=File.Create(Path.Combine(root,"oversize.json"))) tooBig.SetLength(BudgetStore.LimitBytes+1L);
        Denied(()=>BudgetStore.ReadBackup(Path.Combine(root,"oversize.json")),"oversized plain input has no protection overhead allowance");
        for(int i=n;i<n+n/3;i++) d.Entries.Add(expense(i));
        Denied(()=>BudgetStore.ExportBackup(d,output),"oversize export rejected");
        Denied(()=>store.Save(d),"oversize save rejected");
        Check(new FileInfo(output).Length==length && new FileInfo(store.FilePath).Length==newSize,"oversize writes leave existing files intact");
    }

    static void Migration()
    {
        var store=new BudgetStore(Path.Combine(root,"migrate"));
        Directory.CreateDirectory(store.Folder);
        var raw=File.ReadAllText(Path.Combine(samples,"06-Limits.fixture"));
        var legacy=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<BudgetData>(raw);
        Check(legacy.Categories.Count==20 && !legacy.ExtendedCategoriesAdded,"migration begins with exactly 20 original categories");
        legacy.Bills[0].AutoRecord=true;
        var due=new DateTime(2027,1,20,16,0,0);
        legacy.PlannedExpenses.Add(new PlannedExpense {Id="p", AccountId="B",Description="Due",CategoryId=legacy.Categories[0].Id,
            DueDate="2027-01-20",DueTime="15:31:00",AutoRecord=true,Amount=25});
        File.WriteAllText(store.FilePath,BudgetStore.Serialize(legacy));
        byte[] original=File.ReadAllBytes(store.FilePath);
        Check(!PrivacyConsent.Authorize(store,locked=>null) && !PrivacyConsent.Previous(store.Folder).HasValue &&
            File.ReadAllBytes(store.FilePath).SequenceEqual(original),"exit before consent never opens, migrates or posts");
        string path=Path.Combine(root,"before.json");
        store.ExportOriginal(path);
        Check(File.ReadAllBytes(path).SequenceEqual(original),"portable copy before consent preserves legacy JSON");
        Check(PrivacyConsent.Authorize(store,locked=>false),"explicit readable JSON choice");
        var changed=store.Load();
        Check(changed.Categories.Count==32 && changed.Categories.Take(20).Select(c=>c.Id).SequenceEqual(legacy.Categories.Select(c=>c.Id)) &&
            Ledger.PostDue(changed,due)==2,"20 to 32 categories with a recurring payment and a one-off plan due on first launch");
        string recovery=Path.Combine(store.Folder,"Recovery");
        File.WriteAllText(recovery,"blocked");
        bool blocked=false;
        try { store.Save(changed); } catch(IOException) { blocked=true; }
        Check(blocked && original.SequenceEqual(File.ReadAllBytes(store.FilePath)),"blocked recovery copy prevents live replacement");
        File.Delete(recovery);
        store.Save(changed);
        string pinned=Directory.GetFiles(recovery,"pre-update-*.json").Single();
        Denied(()=>BudgetStore.ExportBackup(changed,pinned),"export cannot overwrite pinned copy");
        for(int i=0;i<23;i++){changed.Accounts[0].OpeningBalance++;store.Save(changed);}
        var next=new BudgetStore(store.Folder);
        var reopened=next.Load();
        string later=Path.Combine(root,"after.json");
        BudgetStore.ExportBackup(reopened,later);
        Check(Directory.GetFiles(Path.Combine(store.Folder,"Backups")).Length==20 &&
            original.SequenceEqual(File.ReadAllBytes(pinned)),"original bytes survive 23 further saves and restart outside rotation");
        Check(Ledger.PostDue(reopened,due)==0 && reopened.Categories.Count==32 && reopened.Entries.Count==62 &&
            reopened.Entries.Count(e=>e.BillId=="b1")==1,"restart does not duplicate scheduled payments or added categories");
        Check(BudgetStore.ReadBackup(later).Entries.Count(e=>e.PlanId=="p")==1 && BudgetStore.ReadBackup(pinned).Entries.Count==60,
            "keep post-upgrade activity separately from the pre-migration file");
    }

    static void Protection()
    {
        var store=new BudgetStore(Path.Combine(root,"protected"));
        var blocked=new BudgetStore(Path.Combine(root,"blocked-consent"));
        Directory.CreateDirectory(PrivacyConsent.ReceiptPath(blocked.Folder));
        bool failed=false;
        try { PrivacyConsent.Authorize(blocked,locked=>true); }
        catch (IOException) { failed=true; }
        catch (UnauthorizedAccessException) { failed=true; }
        Check(failed && !File.Exists(blocked.FilePath) && !Directory.GetFiles(blocked.Folder,"*.tmp").Any(),
            "a receipt write failure cannot create a budget or leave a temporary choice");
        var d=OneAccount();
        d.Categories.RemoveRange(1,d.Categories.Count-1);
        d.Categories[0].Id="groceries";
        d.Entries.Add(new Entry {Id="e",Date="2026-10-10",Time="09:10:11",AccountId="a",Kind="Expense",CategoryId="groceries",
            Amount=12.34m,RateToCzk=1,Description="Synthetic receipt"});
        store.Save(d);
        var original=File.ReadAllBytes(store.FilePath);
        Check(PrivacyConsent.Authorize(store,locked=>true) && store.ProtectWrites,"Windows protection is an explicit choice");
        var data=store.Load();
        Check(store.NeedsProtection,"existing plain live data needs a protected write");
        store.Save(data);
        Check(ProfileProtection.HasMarker(store.FilePath) && !System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(store.FilePath)).Contains("Synthetic receipt"),
            "new live data is protected");
        Check(File.ReadAllBytes(Directory.GetFiles(Path.Combine(store.Folder,"Recovery")).Single()).SequenceEqual(original),
            "conversion retains the original exactly as stored");
        var reopen=new BudgetStore(store.Folder);
        Check(PrivacyConsent.Authorize(reopen,locked=>{throw new Exception("unexpected prompt");}) &&
            reopen.Load().Entries.Single().Amount==12.34m,"same profile reopens protected records");
        reopen.Save(data);
        string snapshot=Directory.GetFiles(Path.Combine(store.Folder,"Backups")).Single(ProfileProtection.HasMarker);
        Check(BudgetStore.ReadBackup(snapshot).Entries.Single().Description=="Synthetic receipt","protected rolling snapshot restores");
        byte[] bytes=File.ReadAllBytes(snapshot); bytes[bytes.Length-1]^=1; File.WriteAllBytes(snapshot,bytes);
        Denied(()=>BudgetStore.ReadBackup(snapshot),"altered protected snapshot is rejected");
        var portable=Path.Combine(root,"portable.json");
        BudgetStore.ExportBackup(reopen.Load(),portable);
        var fresh=new BudgetStore(Path.Combine(root,"fresh"));
        Directory.CreateDirectory(fresh.Folder);
        Check(!PrivacyConsent.Previous(fresh.Folder).HasValue && PrivacyConsent.Authorize(fresh,locked=>false),"new folder requests consent independently");
        fresh.Save(BudgetStore.ReadBackup(portable));
        Check(!ProfileProtection.HasMarker(fresh.FilePath) && fresh.Load().Entries.Single().Amount==12.34m,"portable export restores into a separate plain profile");
        foreach(string name in new[]{"03-FX.fixture","04-Delete.fixture","06-Limits.fixture","07-Calendar.fixture"})
        {
            var complex=BudgetStore.ReadBackup(Path.Combine(samples,name));
            reopen.Save(complex);
            BudgetStore.ExportBackup(reopen.Load(),portable);
            fresh.Save(BudgetStore.ReadBackup(portable));
            Check(BudgetStore.Serialize(complex)==BudgetStore.Serialize(fresh.Load()),"all fields survive protected storage and portable restore for "+name);
        }
        File.Delete(PrivacyConsent.ReceiptPath(store.Folder));
        Check(!PrivacyConsent.Authorize(new BudgetStore(store.Folder),locked=>false) && ProfileProtection.HasMarker(store.FilePath),
            "withdrawal and a later JSON choice cannot downgrade a protected file");
        File.WriteAllText(PrivacyConsent.ReceiptPath(store.Folder),"invalid");
        Check(!PrivacyConsent.Previous(store.Folder).HasValue,"invalid consent receipt requires a new decision");
    }

    // Readable, synthetic export produced by the Windows runner in Actions run 52996668160.
    // Copy the exact UTF-8 bytes to another machine without a DPAPI key or consent file.
    static void PortableRecovery()
    {
        const string exported =
            @"{""SchemaVersion"":8,""BaseCurrency"":""CZK"",""Language"":""en"",""Appearance"":""light""," +
            @"""Rates"":{""CZK"":1},""Accounts"":[{""ColorIndex"":0,""Id"":""a"",""Name"":""Synthetic account""," +
            @"""Icon"":""Bank"",""Currency"":""CZK"",""OpeningBalance"":500,""OpeningDate"":""2025-01-01""}]," +
            @"""TermDeposits"":[],""Categories"":[{""DefaultNameKey"":""Groceries"",""Id"":""groceries""," +
            @"""Name"":""Groceries"",""Icon"":""Basket"",""MonthlyBudgetCzk"":0}],""ExtendedCategoriesAdded"":true," +
            @"""Entries"":[{""ColorIndex"":0,""Id"":""e"",""Kind"":""Expense"",""Date"":""2026-10-10"",""Time"":""09:10:11""," +
            @"""ScheduledTime"":null,""PurchaseCurrency"":null,""ExchangeRate"":0,""AccountId"":""a""," +
            @"""ToAccountId"":null,""CategoryId"":""groceries"",""Description"":""Synthetic receipt"",""Payee"":null," +
            @"""Amount"":12.34,""ReceivedAmount"":0,""RateToCzk"":1,""BillId"":null,""ScheduledDate"":null," +
            @"""PlanId"":null,""Splits"":null}],""Bills"":[],""PlannedExpenses"":[],""Goals"":[],""Payees"":[]," +
            @"""Templates"":[],""ProcessedOccurrences"":[]}";
        string path=Path.Combine(root,"other-machine.json");
        File.WriteAllText(path,exported,new System.Text.UTF8Encoding(false));
        using(var sha=System.Security.Cryptography.SHA256.Create())
            Check(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant()==
                "2cc78e81fbe6b74ea5187f19683f5be4131bdc9bd13a0a0d20ad845481170bb9","portable export from another Windows runner has the original SHA-256");
        var target=new BudgetStore(Path.Combine(root,"recovered"));
        Directory.CreateDirectory(target.Folder);
        Check(PrivacyConsent.Authorize(target,locked=>true),"independent Windows profile can choose its own protection");
        target.Save(BudgetStore.ReadBackup(path));
        var data=target.Load();
        Check(ProfileProtection.HasMarker(target.FilePath) && data.Accounts.Single().Name=="Synthetic account" &&
            data.Entries.Single().Time=="09:10:11" && data.Entries.Single().CategoryId==data.Categories.Single().Id &&
            Ledger.TotalBalance(data,new DateTime(2026,12,31))==487.66m,"another machine restores and re-protects the portable budget");
        data.Entries.Add(new Entry {Id="new",Kind="Income",AccountId="a",Amount=10,RateToCzk=1,Date="2026-10-11",Description="New receipt"});
        target.Save(data);
        var later=Path.Combine(root,"after-transfer.json");
        BudgetStore.ExportBackup(target.Load(),later);
        Check(BudgetStore.ReadBackup(path).Entries.Count==1 && BudgetStore.ReadBackup(later).Entries.Count==2 &&
            Ledger.TotalBalance(BudgetStore.ReadBackup(later),new DateTime(2026,12,31))==497.66m,"fresh backup keeps new activity separate from original export");
    }

    static void PrivacyUi()
    {
        UiText.Language="en";
        var store=new BudgetStore(Path.Combine(root,"choice"));
        Directory.CreateDirectory(store.Folder);
        foreach(string action in new[]{"Decline","ConsentJson","ConsentWindows"})
        using(var timer=new Timer { Interval=125 })
        {
            Exception error=null;
            timer.Tick+=delegate {
                timer.Stop();
                var dialog=Application.OpenForms["PrivacyConsent"];
                try
                {
                    if(dialog==null) throw new Exception("Consent dialog missing");
                    var combo=(ComboBox)dialog.Controls.Find("ConsentLanguage",true).Single();
                    var notice=(TextBox)dialog.Controls.Find("PrivacyNotice",true).Single();
                    string first=notice.Text;
                    combo.SelectedIndex=1; string greek=notice.Text;
                    combo.SelectedIndex=2;
                    Check(first!=greek && greek!=notice.Text && first!=notice.Text,"consent notice switches languages for "+action);
                    ((Button)dialog.Controls.Find(action,true).Single()).PerformClick();
                }
                catch(Exception ex){ error=ex; if(dialog!=null) dialog.Close(); }
            };
            timer.Start();
            bool? answer=PrivacyConsent.Ask(store,action=="ConsentWindows");
            if(error!=null) throw error;
            Check((action=="Decline" ? !answer.HasValue : answer==(action=="ConsentWindows")) &&
                UiText.Language=="en","explicit consent action "+action);
        }
        using(var form=new MainForm(store,OneAccount(),false,true))
        {
            form.Commit(d=>d.Appearance="dark");
            Check(form.Text.Contains("CUSTOM DATA"),"custom title after appearance change");
            form.Commit(d=>d.Language="cs");
            Check(form.Text.Contains("CUSTOM DATA"),"custom title after language change");
            form.Commit(d=>{d.Language="en";d.Appearance="light";});
            Check(form.Text.Contains("CUSTOM DATA"),"custom title on second rebuild");
        }
    }

    static void PrivacyLogs()
    {
        string dir=Path.Combine(root,"log-test");
        Directory.CreateDirectory(dir);
        string current=Path.Combine(dir,"startup-20261231-000000-0000000-1.txt");
        StartupDiagnostics.Initialize(new[]{"--startup-log="+current});
        var error=Console.Error;
        try
        {
            Console.SetError(TextWriter.Null);
            StartupDiagnostics.Fail(new InvalidOperationException("private-synthetic-path-987"),false);
        }
        finally { Console.SetError(error); }
        var text=File.ReadAllText(current);
        Check(text.Contains("InvalidOperationException") && !text.Contains("private-synthetic-path-987"),"diagnostics omit raw exception text");
        for(int i=0;i<26;i++)
            File.WriteAllText(Path.Combine(dir,"startup-20260101-000000-"+i.ToString("D7")+"-1.txt"),"BudgetDesk 2.026.5 Final startup report");
        string unrelated=Path.Combine(dir,"startup-20251231-000000-0000000-1.txt");
        File.WriteAllText(unrelated,"keep");
        StartupDiagnostics.TrimLogs(dir,current);
        Check(Directory.GetFiles(dir).Length==21 && File.ReadAllText(unrelated)=="keep" && File.Exists(current),
            "log rotation retains 20 application reports and unrelated files");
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
        try { Storage(); Retention(); Plans(); Rounding(); MomentsAndRates(); Migration(); Protection(); PortableRecovery(); PrivacyUi(); PrivacyLogs(); Expansion(); Logs(); Console.WriteLine(checks+" patch checks passed."); return 0; }
        catch(Exception ex){ Console.Error.WriteLine("FAIL "+ex);return 1; }
        finally {Directory.Delete(root,true);}
    }
}
