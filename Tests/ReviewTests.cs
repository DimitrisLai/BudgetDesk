using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using BudgetDesk;

internal static class ReviewTests
{
    private static int passed;
    private static IEnumerable<Control> Tree(Control parent)
    { foreach (Control child in parent.Controls) { yield return child; foreach (Control nested in Tree(child)) yield return nested; } }
    private static void Check(bool condition, string message)
    { if (!condition) throw new Exception(message); passed++; Console.WriteLine("PASS " + message); }
    private static Control Field(Form editor, string label)
    {
        foreach (TableLayoutPanel table in Tree(editor).OfType<TableLayoutPanel>().Where(x => x.ColumnCount == 2))
            for (int row = 0; row < table.RowCount; row++)
            {
                Label name = table.GetControlFromPosition(0, row) as Label;
                if (name != null && name.Text == label) return table.GetControlFromPosition(1, row);
            }
        throw new Exception("Missing field " + label);
    }
    private static void Dialog(MainForm main, Action open, Action<Form> edit, bool save)
    {
        Exception failure = null;
        using (Timer timer = new Timer { Interval = 80 })
        {
            timer.Tick += delegate {
                timer.Stop(); Form editor = Application.OpenForms.Cast<Form>().Last(x => x != main);
                try { edit(editor); if (save) Tree(editor).OfType<Button>().Single(x => x.Text == "Save").PerformClick(); else editor.Close(); }
                catch (Exception ex) { failure = ex; editor.Close(); }
            };
            timer.Start(); open();
        }
        if (failure != null) throw failure; Application.DoEvents();
    }
    private static void Equal(object a, object b, string name)
    {
        if (!Object.Equals(a,b)) { Console.WriteLine("FAIL " + name + " (expected " + b + ", got " + a + ")"); failed++; }
        else Check(true,name);
    }
    private static int failed;
    private static void Reject(Action action, string message)
    {
        try { action(); } catch (BudgetException) { Check(true,message); return; }
        Equal(false,true,message);
    }
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static void EditBudget(MainForm form, decimal? amount)
    {
        Dialog(form, delegate {
            typeof(MainForm).GetMethod("CategoryEditor", Instance).Invoke(form, new object[] {form.Data.Categories[0],form});
        }, delegate(Form editor) {
            Field(editor,"Category name").Text = "Local budget";
            if(amount.HasValue) ((NumericUpDown)Field(editor,"Monthly budget (EUR)")).Value = amount.Value;
        }, true);
    }
    // A small desktop can fit fewer than six rows. Walk the actual pages,
    // requiring every expected ID exactly once before asserting the count.
    private static int VisibleHistory(MainForm form)
    {
        Application.DoEvents();
        var pager = Tree(form).OfType<PagedGridPanel>().Single(x => x.Name == "EntriesPager");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int start = pager.PageIndex, count = pager.PageCount;
        pager.PageIndex = 0;
        var next = Tree(pager).OfType<Button>().Single(b => b.Name == "EntriesPagerNext");
        for (int page = 0; page < count; page++)
        {
            if (pager.PageIndex != page || next.Enabled != (page + 1 < count))
                throw new Exception("History page navigation mismatch.");
            foreach (DataGridViewRow row in pager.Grid.Rows)
                if (!row.Visible || row.Tag == null || !seen.Add((string)row.Tag))
                    throw new Exception("Invisible, unidentified or duplicated history row.");
            if (next.Enabled) { next.PerformClick(); Application.DoEvents(); }
        }
        pager.PageIndex = start;
        if (seen.Count != pager.ItemCount || !seen.SetEquals(form.Data.Entries.Select(e => e.Id)))
            throw new Exception("History after clearing filters does not match the recorded entries.");
        Console.WriteLine("History verified across " + count + " page(s) with " + seen.Count + " distinct rows.");
        return seen.Count;
    }
    private static void UiRegression(string folder)
    {
        var d = Ledger.Demo(DateTime.Today);
        d.Rates["EUR"] = 26; d.BaseCurrency = "EUR";
        d.Categories[0].MonthlyBudgetCzk = 1000;
        var store = new BudgetStore(folder);
        store.Save(d);
        using (var form = new MainForm(store,d,false))
        {
            form.Show(); Application.DoEvents(); form.ShowPage(1); Application.DoEvents();
            EditBudget(form,null);
            Equal(store.Load().Categories[0].MonthlyBudgetCzk,1000m,"renaming in EUR preserves the exact CZK limit");
            EditBudget(form,40m);
            Equal(store.Load().Categories[0].MonthlyBudgetCzk,1040m,"an intentional EUR limit edit is converted to CZK");
            var account = typeof(MainForm).GetField("accountFilter",Instance);
            var category = typeof(MainForm).GetField("categoryFilter",Instance);
            var grid = typeof(MainForm).GetField("entriesGrid",Instance);
            string id = form.Data.Accounts[1].Id;
            account.SetValue(form,id); form.ShowPage(1);
            Equal(((DataGridView)grid.GetValue(form)).Rows.Count,0,"valid empty account filter is respected");
            form.ShowPage(0); form.Commit(x => Ledger.DeleteAccount(x,id)); form.ShowPage(1);
            Equal(account.GetValue(form),"","deleting a filtered account clears its hidden ID");
            Equal(VisibleHistory(form),6,"other transactions remain visible after account deletion");
            account.SetValue(form,""); string categoryId = form.Data.Categories.Last().Id;
            category.SetValue(form,categoryId);
            form.Commit(x => Ledger.DeleteCategory(x,categoryId));
            Equal(category.GetValue(form),"","deleting a filtered category clears its hidden ID");
            Equal(VisibleHistory(form),6,"other transactions remain visible after category deletion");
            account.SetValue(form,form.Data.Accounts[0].Id); category.SetValue(form,form.Data.Categories[0].Id);
            form.ShowPage(1); Equal(((DataGridView)grid.GetValue(form)).Rows.Count,1,"valid paired filters keep their selection");
            typeof(MainForm).GetMethod("DisplayBudget",Instance).Invoke(form,new object[]{Ledger.Demo(DateTime.Today)});
            Equal(VisibleHistory(form),6,"restoring a different budget clears stale filters");
            typeof(MainForm).GetField("allHistory",Instance).SetValue(form,true);
            typeof(MainForm).GetField("searchText",Instance).SetValue(form,"never found");
            typeof(MainForm).GetField("kindFilter",Instance).SetValue(form,"Transfer");
            typeof(MainForm).GetField("historyAmountRange",Instance).SetValue(form,true);
            typeof(MainForm).GetField("historyMinimum",Instance).SetValue(form,50000m);
            typeof(MainForm).GetField("historyDateRange",Instance).SetValue(form,true);
            typeof(MainForm).GetField("planWhen",Instance).SetValue(form,"Overdue");
            form.ShowPage(1);
            Check(((DataGridView)grid.GetValue(form)).Rows.Count==0,"old search hides all demo entries before restore");
            typeof(MainForm).GetMethod("DisplayRestoredBudget",Instance).Invoke(form,new object[]{BudgetStore.Clone(form.Data)});
            Equal(VisibleHistory(form),6,"restore clears text, kind and amount restrictions even when IDs match");
            Equal(typeof(MainForm).GetField("historyDateRange",Instance).GetValue(form),false,"restore clears date filter");
            Equal(typeof(MainForm).GetField("planWhen",Instance).GetValue(form),"All dates","restore clears plans filter");
            form.Close();
        }
    }
    private static void ExportRegression(string folder)
    {
        var store = new BudgetStore(folder); var d = BudgetData.Empty(); store.Save(d);
        var other = Ledger.Demo(DateTime.Today);
        Reject(() => BudgetStore.ExportBackup(other, store.FilePath),"an export cannot overwrite the live budget");
        Equal(store.Load().Accounts.Count,0,"the original live file is intact");
        string path = Path.Combine(folder,"export.json");
        BudgetStore.ExportBackup(other,path);
        Equal(BudgetStore.ReadBackup(path).Accounts.Count,3,"a JSON export is readable");
        BudgetStore.ExportBackup(d,path);
        Equal(BudgetStore.ReadBackup(path).Accounts.Count,0,"an explicit replacement of an export works");
        Reject(() => BudgetStore.ExportBackup(other,Path.Combine(folder,"bad.exe")),"backup rejects an unrelated file type");
        Reject(() => BudgetStore.ExportCsv(store.FilePath,"bad"),"CSV cannot replace a live JSON file");
        Reject(() => BudgetStore.ExportCsv(path,"bad"),"CSV cannot replace a saved JSON backup");
        Equal(store.Load().Accounts.Count,0,"live budget remains readable after blocked CSV export");
        Equal(BudgetStore.ReadBackup(path).Accounts.Count,0,"stored JSON remains readable after blocked CSV export");
        string csv = Path.Combine(folder,"test.CSV");
        BudgetStore.ExportCsv(csv,"αβγ,Žluťoučký");
        Equal(File.ReadAllText(csv),"αβγ,Žluťoučký","CSV keeps Greek and Czech text");
        Equal(BitConverter.ToString(File.ReadAllBytes(csv),0,3),"EF-BB-BF","export retains Excel-compatible UTF-8 header");
        BudgetStore.ExportCsv(csv,"second export");
        Equal(File.ReadAllText(csv),"second export","confirmed CSV replacement succeeds");
        var blocked = Path.Combine(folder,"existing.csv");
        Directory.CreateDirectory(blocked);
        bool raised = false;
        try { BudgetStore.ExportCsv(blocked,"fail"); }
        catch (IOException) { raised=true; } catch (UnauthorizedAccessException) { raised=true; }
        Check(raised && Directory.Exists(blocked) && !Directory.GetFiles(folder,"*.tmp").Any(),"failed export cleans up its temporary file");
        Reject(() => BudgetStore.ExportBackup(other,Path.Combine(folder,"BuDgEt.JsOn")),"reserved live name is checked case-insensitively");
        for (int i=0;i<24;i++) { other.Accounts[0].OpeningBalance = 10000+i; store.Save(other); }
        var backups = Directory.GetFiles(Path.Combine(folder,"Backups"),"budget-*.json");
        Equal(backups.Length,20,"automatic backup rotation holds the last 20 snapshots");
        Check(backups.Any(p=>BudgetStore.ReadBackup(p).Accounts[0].OpeningBalance == 10022m),"previous balance is recoverable");
    }
    private static void FxRegression()
    {
        foreach (var culture in new[] {"el-GR","cs-CZ","en-GB"})
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
            string expected = Theme.MoneyText(10m,"EUR") + " → " + Theme.MoneyText(250m,"CZK");
            Equal(Theme.PurchaseText(10m,"EUR",25m,"CZK"),expected,"payment displays purchase and debit in "+culture);
            Equal(Theme.PurchaseText(10m,null,0m,"CZK"),Theme.MoneyText(10m,"CZK"),"domestic charge shown once in "+culture);
            var d = Ledger.Demo(DateTime.Today); var b = d.Bills[0];
            b.Amount = 1m; b.PurchaseCurrency = "EUR"; b.ExchangeRate = 25.005m;
            d.Rates["EUR"] = 26;
            decimal before = Ledger.Balance(d,b.AccountId,DateTime.Today);
            Ledger.RecordNext(d,b,DateTime.Now); Ledger.Validate(d);
            decimal debit = before - Ledger.Balance(d,b.AccountId,DateTime.Today);
            Equal(debit,25.01m,"stored quote and half-cent rounding in "+culture);
            Check(Theme.PurchaseText(b.Amount,b.PurchaseCurrency,b.ExchangeRate,"CZK").EndsWith(Theme.MoneyText(debit,"CZK")),"shown charge agrees with actual posting in "+culture);
        }
        Check(Path.GetFileName(Program.DefaultFolder(false))=="Data" &&
            Path.GetFileName(Program.DefaultFolder(true))=="Demo","daily and demo startup use separate folders");
    }
    [STAThread]
    static int Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        var dir = Path.Combine(Path.GetTempPath(),"budgetdesk-rc-"+Ledger.NewId());
        try {
            UiRegression(Path.Combine(dir,"ui")); ExportRegression(Path.Combine(dir,"export")); FxRegression();
            Console.WriteLine(passed+" review checks passed, "+failed+" failed.");
            return failed == 0 ? 0 : 1;
        } catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { if(Directory.Exists(dir)) Directory.Delete(dir,true); }
    }
}
