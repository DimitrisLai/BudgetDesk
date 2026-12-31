using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using BudgetDesk;

internal static class TermDepositTests
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++; Console.WriteLine("PASS " + message);
    }

    private static BudgetData Sample()
    {
        var d = BudgetData.Empty();
        d.Rates["EUR"] = 25m;
        d.Accounts.Add(new Account { Id = "bank", Name = "Test Bank", Icon = "Bank",
            Currency = "CZK", OpeningBalance = 10000, OpeningDate = "2020-01-01" });
        return d;
    }

    private static void Reject(BudgetData data, Action<BudgetData> change, string message)
    {
        var d = BudgetStore.Clone(data);
        try { change(d); Ledger.Validate(d); }
        catch (BudgetException) { Check(true, message); return; }
        throw new Exception(message);
    }

    private static void Accounting(string folder)
    {
        var d = Sample();
        var bank = d.Accounts[0];
        DateTime start = new DateTime(2024, 1, 2), maturity = start.AddMonths(3);
        var deposit = new TermDeposit { Id = "term", Name = "Spring deposit", Icon = "Shield",
            OpeningDate = Ledger.Iso(start), MaturityDate = Ledger.Iso(maturity), Currency = "CZK", ColorIndex = 7 };
        var serializer = new JavaScriptSerializer();
        var legacy = serializer.Deserialize<Dictionary<string, object>>(BudgetStore.Serialize(d));
        legacy["SchemaVersion"] = 7; legacy.Remove("TermDeposits");
        string oldJson = serializer.Serialize(legacy);
        var store = new BudgetStore(folder); Directory.CreateDirectory(folder); File.WriteAllText(store.FilePath, oldJson);
        var migrated = store.Load();
        Check(migrated.SchemaVersion == 8 && migrated.TermDeposits.Count == 0 && Ledger.TotalBalance(migrated,start) == 10000 &&
            File.ReadAllText(store.FilePath) == oldJson,"schema 7 opens with unchanged balances and the original file intact");
        store.Save(migrated);
        Check(Directory.GetFiles(Path.Combine(folder,"Backups")).Any(path => File.ReadAllText(path) == oldJson),"first new save preserves the old JSON");
        d.TermDeposits.Add(deposit);
        Ledger.SaveTransfer(d,null,bank,deposit,start,"11:30:00",4000,4000,deposit.Name,7); Ledger.Validate(d);
        Check(Ledger.Balance(d,"bank",start) == 6000 && Ledger.TermDepositTotal(d,start) == 4000 &&
            Ledger.TotalBalance(d,start) == 10000 && d.Entries.Count == 1,"funding creates one transfer and counts the principal once");
        Check(Ledger.Balance(d,"term",start.AddDays(-1)) == 0 && Ledger.Balance(d,"bank",start.AddDays(-1)) == 10000,"balances respect the opening and posting dates");
        Check(Ledger.MonthTotal(d,start,"Income") == 0 && Ledger.MonthTotal(d,start,"Expense") == 0 &&
            Ledger.YearTotal(d,start.Year,"Income") == 0 && Ledger.YearTotal(d,start.Year,"Expense") == 0,"principal is excluded from both reports");
        Check(Ledger.PostDue(d,maturity.AddDays(5)) == 0 && Ledger.Balance(d,"term",maturity) == 4000 &&
            d.Entries.Count == 1,"maturity leaves funds in place until an actual return is recorded");
        Ledger.SaveTransfer(d,null,deposit,bank,maturity,null,1500,1500,"Part return",0); Ledger.Validate(d);
        Check(Ledger.Balance(d,"bank",maturity) == 7500 && Ledger.Balance(d,"term",maturity) == 2500,"partial return credits the selected regular account");
        string id = d.Entries.Last().Id;
        Ledger.SaveTransfer(d,id,deposit,bank,maturity,null,1000,1000,"Corrected",7); Ledger.Validate(d);
        Check(d.Entries.Count == 2 && Ledger.Balance(d,"term",maturity) == 3000 && Ledger.TotalBalance(d,maturity)==10000,"editing a return changes its original posting");
        Reject(d,x => { x.Entries.Last().Date = Ledger.Iso(start); x.Entries.Last().Time = "10:00:00"; },
            "a backdated withdrawal cannot use principal credited later on the same day");
        Reject(d,x => {
            x.TermDeposits.Add(new TermDeposit { Id = "other", Name = "Second term", Icon = "Shield", Currency = "CZK",
                OpeningDate = Ledger.Iso(start), MaturityDate = Ledger.Iso(maturity) });
            x.Entries.Last().ToAccountId = "other";
        },"term-to-term transfers require a regular account as the counterparty");
        Reject(d,x => x.Entries.RemoveAt(0),"deleting the source funding cannot invalidate a subsequent withdrawal");
        Reject(d,x => x.Entries.Last().Amount = x.Entries.Last().ReceivedAmount = 4100,"withdrawals cannot overdraw the deposit");
        Reject(d,x => x.TermDeposits[0].MaturityDate = "2024-01-01","maturity cannot precede opening");
        Reject(d,x => x.TermDeposits[0].Id = "bank","bank and deposit identifiers cannot collide");
        Reject(d,x => x.Entries.Last().Kind = "Income","a deposit cannot be used as a spending or income account");
        Reject(d,x => Ledger.DeleteAccount(x,"bank"),"a bank used in a deposit transfer keeps its history");
        Reject(d,x => Ledger.SaveTransfer(x,null,x.Accounts[0],x.TermDeposits[0],start,null,7000,7000,"",0),"funding rejects more than the bank balance as of the posting date");
        var search = new EntrySearch { AccountId = "term", Text = "Spring", Kind = "Transfer" };
        Check(Ledger.SearchEntries(d,search).Count() == 2 && BudgetStore.SearchCsv(d,search).Contains("Spring deposit") &&
            BudgetStore.Csv(d,start).Contains("Test Bank") && BudgetStore.YearCsv(d,start.Year).Contains("Corrected"),"search and all CSV paths resolve both transfer endpoints");
        deposit.Currency = "EUR"; d.Entries.Clear();
        Ledger.SaveTransfer(d,null,bank,deposit,start,null,2500,100,"FX funding",7);
        Ledger.SaveTransfer(d,null,deposit,bank,maturity,null,10,249,"FX return",7); Ledger.Validate(d);
        d.Rates["EUR"] = 26;
        Check(Ledger.Balance(d,"term",maturity)==90 && Ledger.Balance(d,"bank",maturity)==7749 &&
            Ledger.TermDepositTotal(d,maturity)==2340 && Ledger.TotalBalance(d,maturity)==10089,"FX revalues remaining principal and preserves both booked amounts");
        Check(BudgetStore.YearCsv(d,start.Year).Contains("\"100.00\",\"EUR\""),"CSV retains the received currency and amount");
        string backup = Path.Combine(folder,"export.json"); BudgetStore.ExportBackup(d,backup); store.Save(d);
        Check(BudgetStore.Serialize(BudgetStore.ReadBackup(backup))==BudgetStore.Serialize(store.Load()) &&
            store.Load().TermDeposits.Single().MaturityDate == Ledger.Iso(maturity),"backup, restore and restart round-trip maturity, colors and both sides of transfers");
    }

    private static T Named<T>(Control root, string name) where T : Control
    { return (T)root.Controls.Find(name,true).Single(); }

    private static IEnumerable<Control> Children(Control root)
    {
        foreach (Control child in root.Controls) {
            yield return child;
            foreach (Control nested in Children(child)) yield return nested;
        }
    }

    private static void Modal(Action open, Action<Form> action)
    {
        Exception error = null;
        using (var timer = new Timer { Interval = 100 })
        {
            timer.Tick += delegate {
                timer.Stop(); var form = Application.OpenForms.Cast<Form>().Last();
                try { action(form); } catch (Exception ex) { error = ex; form.Close(); }
            };
            timer.Start(); open();
        }
        if (error != null) throw error;
        Application.DoEvents();
    }

    private static void SelectDeposit(MainForm main, string id)
    {
        var grid = Named<DataGridView>(main,"TermDepositsPagerGrid");
        grid.CurrentCell = grid.Rows.Cast<DataGridViewRow>().Single(r => (string)r.Tag == id).Cells[0];
    }

    private static void Corrections(string folder)
    {
        var store = new BudgetStore(folder);
        var d = Sample();
        var today = DateTime.Today;
        d.Accounts[0].Name = "Test Wallet";
        d.Accounts[0].OpeningBalance = 100;
        d.Accounts.Add(new Account { Id="other", Name="Savings", Currency="CZK", Icon="Bank",
            OpeningDate="2020-01-01", OpeningBalance=500000 });
        using (var main = new MainForm(store,d,false))
        {
            main.Size=new Size(1000,700); main.Show(); main.ShowPage(5); Application.DoEvents();
            Check(!Named<Button>(main,"DeleteTermDeposit").Enabled,"empty list cannot delete anything");
            Modal(Named<Button>(main,"NewTermDeposit").PerformClick, f=>{
                var funding = Named<ComboBox>(f,"DepositFunding");
                var amount = Named<NumericUpDown>(f,"DepositOpeningAmount");
                var debit = Named<NumericUpDown>(f,"DepositFundingDebit");
                var hint = Named<Label>(f,"DepositHint");
                Named<TextBox>(f,"DepositName").Text = "Standalone";
                amount.Value = 120000;
                Check(Icons.Selected(funding)=="" && !debit.Visible && hint.Text.Contains("No account"),
                    "new deposit defaults to independent funds without a debit");
                Icons.Choose(funding,"bank");
                Check(debit.Visible && debit.Value==120000 && hint.ForeColor==Theme.Red &&
                    hint.Text.Contains(Theme.MoneyText(100,"CZK")),"selected account shows its own shortfall, independent of total assets");
                Icons.Choose(funding,"other");
                Check(hint.ForeColor!=Theme.Red && hint.Text.Contains(Theme.MoneyText(500000,"CZK")),
                    "switching to a funded account updates availability");
                var open = Named<DateTimePicker>(f,"DepositOpeningDate");
                open.Value = new DateTime(2019,12,30);
                Check(hint.ForeColor==Theme.Red && hint.Text.Contains(Theme.MoneyText(0,"CZK")),
                    "starting date changes recompute the available source balance");
                open.Value = today;
                Check(hint.ForeColor!=Theme.Red && hint.Text.Contains(Theme.MoneyText(500000,"CZK")),
                    "changing the date back restores the correct preview");
                Icons.Choose(funding,"");
                Check(!debit.Visible && debit.Value==0 && amount.Value==120000,"switching back removes the debit without clearing the amount");
                f.AcceptButton.PerformClick();
            });
            string own=main.Data.TermDeposits.Single().Id;
            Check(main.Data.Entries.Count==0 && Ledger.TotalBalance(main.Data,today)==620100 &&
                Ledger.Balance(main.Data,"bank",today)==100,"120000 CZK saves without debiting the wallet or recording income");
            Modal(Named<Button>(main,"EditTermDeposit").PerformClick, f=>{
                Named<NumericUpDown>(f,"DepositOpeningAmount").Value=120100;
                Modal(Named<Button>(f,"DeleteFromDepositEditor").PerformClick, confirm=>{
                    Check(confirm.AcceptButton==confirm.CancelButton,"cancel is the default in the delete review");
                    confirm.CancelButton.PerformClick();
                });
                Check(f.Visible && Named<NumericUpDown>(f,"DepositOpeningAmount").Value==120100,
                    "cancelling deletion keeps the editor and its unsaved amount");
                f.AcceptButton.PerformClick();
            });
            Check(Ledger.Balance(store.Load(),own,today)==120100,"independent amount correction survives reload");
            Modal(Named<Button>(main,"NewTermDeposit").PerformClick, f=>{
                Named<TextBox>(f,"DepositName").Text="Test small";
                Icons.Choose(Named<ComboBox>(f,"DepositFunding"),"bank");
                Named<NumericUpDown>(f,"DepositOpeningAmount").Value=40;
                f.AcceptButton.PerformClick();
            });
            var first=main.Data.Entries.Single();
            string dep=first.ToAccountId;
            SelectDeposit(main,dep);
            Modal(Named<Button>(main,"EditTermDeposit").PerformClick, f=>{
                var amount=Named<NumericUpDown>(f,"DepositOpeningAmount");
                Check(amount.Enabled && amount.Value==40 && Icons.Selected(Named<ComboBox>(f,"DepositFunding"))==first.Id,
                    "locked deposit shows its actual 40 CZK transfer for editing");
                amount.Value=98;
                Check(Named<NumericUpDown>(f,"DepositFundingDebit").Value==98 && Named<Label>(f,"DepositHint").ForeColor!=Theme.Red,
                    "an existing debit is added back once for the availability check");
                f.AcceptButton.PerformClick();
            });
            Check(main.Data.Entries.Single().Id==first.Id && main.Data.Entries.Single().Time==first.Time &&
                Ledger.Balance(main.Data,"bank",today)==2 && Ledger.Balance(main.Data,dep,today)==98 &&
                Ledger.TotalBalance(main.Data,today)==620200,"40 to 98 updates the original transfer, same ID and time, no double count");
            Reject(main.Data,x=>Ledger.SaveTransfer(x,first.Id,x.Accounts[0],x.TermDeposits.Single(t=>t.Id==dep),
                today,first.Time,101,101,"",0),"a correction exceeding the complete source balance is still rejected");
            main.Commit(x=>{
                var locked=x.TermDeposits.Single(t=>t.Id==dep);
                Ledger.SaveTransfer(x,null,locked,x.Accounts[1],today,"23:59:59",10,10,"Part return",0);
                Ledger.SaveTransfer(x,null,x.Accounts[1],x.TermDeposits.Single(t=>t.Id==own),today,null,200,200,"Keep this",0);
            });
            var keep = main.Data.Entries.Last();
            SelectDeposit(main,own);
            Modal(Named<Button>(main,"EditTermDeposit").PerformClick, f=>{
                Check(Named<NumericUpDown>(f,"DepositOpeningAmount").Value==120100,"opening amount stays editable after a top-up");
                Named<NumericUpDown>(f,"DepositOpeningAmount").Value=120000;
                f.AcceptButton.PerformClick();
            });
            Check(Ledger.Balance(main.Data,own,today)==120200 && main.Data.Entries.Last().Id==keep.Id,
                "correcting the opening balance preserves later funding");
            SelectDeposit(main,dep);
            Modal(Named<Button>(main,"EditTermDeposit").PerformClick,f=>{
                Named<NumericUpDown>(f,"DepositOpeningAmount").Value=90;
                f.AcceptButton.PerformClick();
            });
            Check(Ledger.Balance(main.Data,dep,today)==80 && Ledger.Balance(main.Data,"bank",today)==10,
                "a partial withdrawal remains posted after correcting the initial transfer");
            main.Commit(x=>{
                var locked=x.TermDeposits.Single(t=>t.Id==dep);
                Ledger.SaveTransfer(x,null,x.Accounts[1],locked,today,"15:30:00",12,12,"Second credit",3);
            });
            string topup = main.Data.Entries.Last().Id;
            SelectDeposit(main,dep);
            Modal(Named<Button>(main,"EditTermDeposit").PerformClick,f=>{
                Icons.Choose(Named<ComboBox>(f,"DepositFunding"),topup);
                var amount=Named<NumericUpDown>(f,"DepositOpeningAmount");
                Check(amount.Value==12 && Named<Label>(f,"DepositHint").Text.Contains(Theme.MoneyText(499810,"CZK")),
                    "selecting another transfer loads its own amount and bank availability");
                amount.Value=22; f.AcceptButton.PerformClick();
            });
            Entry edited = main.Data.Entries.Single(e=>e.Id==topup);
            Check(edited.Amount==22 && edited.Description=="Second credit" && edited.ColorIndex==3 &&
                edited.Time=="15:30:00" && main.Data.Entries.Single(e=>e.Id==first.Id).Amount==90 &&
                Ledger.Balance(main.Data,dep,today)==102,"editing a second deposit transfer preserves metadata and all other entries");
            SelectDeposit(main,dep);
            var prior = File.ReadAllText(store.FilePath);
            Modal(Named<Button>(main,"DeleteTermDeposit").PerformClick,f=>{
                string details=Named<TextBox>(f,"DepositDeletionDetails").Text;
                Check(details.Contains("Test small") && details.Contains("Test Wallet") && details.Contains("Savings") &&
                    details.Contains("Linked transfers removed: 3") && details.Contains(Theme.MoneyText(102,"CZK")),
                    "review identifies the selected record, both affected accounts, balance and linked transfer count");
                f.CancelButton.PerformClick();
            });
            Check(File.ReadAllText(store.FilePath)==prior,"cancelling a deletion preserves the saved file byte for byte");
            Modal(Named<Button>(main,"DeleteTermDeposit").PerformClick,f=>Named<Button>(f,"ConfirmDeleteTermDeposit").PerformClick());
            var reloaded = store.Load();
            Check(reloaded.TermDeposits.Single().Id==own && reloaded.Entries.Single().Id==keep.Id &&
                Ledger.Balance(reloaded,"bank",today)==100 && Ledger.Balance(reloaded,"other",today)==499800 &&
                Ledger.TotalBalance(reloaded,today)==620100,"deleting a locked deposit reverses only its own transfers and survives reopening");
            Check(Directory.GetFiles(Path.Combine(folder,"Backups")).Any(path=>File.ReadAllText(path)==prior),
                "automatic backup retains the budget immediately before deletion");
            Modal(Named<Button>(main,"EditTermDeposit").PerformClick,f=>{
                Modal(Named<Button>(f,"DeleteFromDepositEditor").PerformClick,
                    confirm=>Named<Button>(confirm,"ConfirmDeleteTermDeposit").PerformClick());
            });
            Check(!store.Load().TermDeposits.Any() && !main.Data.Entries.Any() && Ledger.TotalBalance(main.Data,today)==500100,
                "delete in Edit removes independent principal and unwinds a later transfer");
            main.Close();
        }
    }

    private static void Windows(string folder)
    {
        var store = new BudgetStore(folder); var today = DateTime.Today;
        using (var main = new MainForm(store,Sample(),false))
        {
            main.Size = new Size(1000,700); main.Show(); Application.DoEvents();
            var nav = main.Controls.OfType<TableLayoutPanel>().Single().GetControlFromPosition(0,1) as TableLayoutPanel;
            Button termTab = (Button)nav.GetControlFromPosition(1,0);
            Check(termTab.Text=="Term deposits" && nav.GetControlFromPosition(0,0).Text=="Accounts & bills" &&
                nav.Controls.Cast<Control>().All(c=>c.Visible && c.Right<=nav.ClientSize.Width),"all six tabs fit at 1000 × 700 with deposits second");
            termTab.PerformClick();
            Modal(Named<Button>(main,"NewTermDeposit").PerformClick, f=>{
                Icons.Choose(Named<ComboBox>(f,"DepositFunding"),"bank");
                Named<TextBox>(f,"DepositName").Text="Test term"; Named<NumericUpDown>(f,"DepositOpeningAmount").Value=4000;
                f.AcceptButton.PerformClick();
            });
            string id = main.Data.TermDeposits.Single().Id;
            Check(main.Data.Entries.Count==1 && Ledger.Balance(main.Data,"bank",today)==6000 &&
                Ledger.Balance(main.Data,id,today)==4000 && main.Data.TermDeposits[0].OpeningBalance==0,"one Save creates a bank-funded deposit atomically");
            Check(Named<DataGridView>(main,"TermDepositsPagerGrid").Rows[0].Cells["status"].Value.ToString()=="Locked" &&
                Named<Label>(main,"DepositsGrandTotal").Text==Theme.MoneyText(10000,"CZK"),"deposit page shows the locked state and combined total");
            Modal(Named<Button>(main,"WithdrawTermDeposit").PerformClick, f=>{
                Named<NumericUpDown>(f,"TransferSent").Value=500;
                var confirm=Named<CheckBox>(f,"ConfirmEarlyWithdrawal");
                Check(confirm.Enabled && !confirm.Checked,"a withdrawal before maturity presents explicit confirmation");
                confirm.Checked=true; f.AcceptButton.PerformClick();
            });
            Check(Ledger.Balance(main.Data,id,today)==3500 && main.Data.Entries.Count==2,"confirmed early withdrawal reduces locked funds exactly once");
            Modal(Named<Button>(main,"EditTermDeposit").PerformClick, f=>{
                Named<DateTimePicker>(f,"DepositMaturity").Value=today; f.AcceptButton.PerformClick();
            });
            Check(Named<DataGridView>(main,"TermDepositsPagerGrid").Rows[0].Cells["status"].Value.ToString()=="Matured" &&
                Ledger.Balance(main.Data,id,today)==3500,"on the maturity date the status changes and the funds remain visible");
            Modal(Named<Button>(main,"FundTermDeposit").PerformClick, f=>{
                Named<NumericUpDown>(f,"TransferSent").Value=600; f.CancelButton.PerformClick();
            });
            Check(main.Data.Entries.Count==2 && Ledger.Balance(main.Data,id,today)==3500,"cancelling a transfer leaves balances and history intact");
            Modal(Named<Button>(main,"WithdrawTermDeposit").PerformClick, f=>{
                Named<NumericUpDown>(f,"TransferSent").Value=3500;
                Check(!Named<CheckBox>(f,"ConfirmEarlyWithdrawal").Enabled,"matured principal can be returned directly");
                f.AcceptButton.PerformClick();
            });
            main.ShowPage(0);
            Check(Named<Label>(main,"GrandTotalAmount").Text==Theme.MoneyText(10000,"CZK") && main.Data.Entries.Count==3 &&
                Ledger.Balance(main.Data,"bank",today)==10000,"a full return restores the bank balance and the first-page grand total");
            main.ShowPage(1);
            Check(Named<DataGridView>(main,"EntriesPagerGrid").Rows.Count==3,"daily history displays outgoing and incoming term transfers");
            Named<Button>(main,"AllHistoryView").PerformClick();
            var grid = Named<DataGridView>(main,"EntriesPagerGrid");
            string lastReturn = main.Data.Entries.Last().Id;
            grid.CurrentCell = grid.Rows.Cast<DataGridViewRow>().Single(row => (string)row.Tag == lastReturn).Cells[0];
            Modal(Children(main).OfType<Button>().Single(button => button.Text == "Edit selected").PerformClick, f=>{
                Named<NumericUpDown>(f,"TransferSent").Value=3000; f.AcceptButton.PerformClick();
            });
            Check(main.Data.Entries.Count==3 && main.Data.Entries.Single(e=>e.Id==lastReturn).Amount==3000 &&
                Ledger.Balance(main.Data,id,today)==500 && Ledger.TotalBalance(main.Data,today)==10000,
                "editing a deposit transfer from all-history updates the selected posting and both balances");
            main.ShowPage(5);
            Modal(Named<Button>(main,"NewTermDeposit").PerformClick, f=>{
                Named<TextBox>(f,"DepositName").Text="Existing EUR";
                Icons.Choose(Named<ComboBox>(f,"DepositFunding"),""); Icons.Choose(Named<ComboBox>(f,"DepositCurrency"),"EUR");
                Named<NumericUpDown>(f,"DepositOpeningAmount").Value=100; f.AcceptButton.PerformClick();
            });
            Check(main.Data.Entries.Count==3 && Ledger.TotalBalance(main.Data,today)==12500,"a pre-existing EUR deposit adds its opening balance without debiting a second account");
            Modal(Named<Button>(main,"NewTermDeposit").PerformClick, f=>{
                Named<TextBox>(f,"DepositName").Text="New EUR";
                Icons.Choose(Named<ComboBox>(f,"DepositFunding"),"bank");
                Icons.Choose(Named<ComboBox>(f,"DepositCurrency"),"EUR");
                Named<NumericUpDown>(f,"DepositOpeningAmount").Value=20;
                var debit=Named<NumericUpDown>(f,"DepositFundingDebit");
                Check(debit.Enabled && debit.Value==500,"FX funding displays the estimated bank debit in the bank currency");
                debit.Value=510; f.AcceptButton.PerformClick();
            });
            var fx=main.Data.TermDeposits.Single(t=>t.Name=="New EUR");
            Check(main.Data.Entries.Last().Amount==510 && main.Data.Entries.Last().ReceivedAmount==20 &&
                Ledger.Balance(main.Data,fx.Id,today)==20,"one-step FX funding saves the actual bank debit and deposit credit");
            SelectDeposit(main,fx.Id);
            Modal(Named<Button>(main,"EditTermDeposit").PerformClick, f=>{
                var amount=Named<NumericUpDown>(f,"DepositOpeningAmount");
                var debit=Named<NumericUpDown>(f,"DepositFundingDebit");
                Check(amount.Value==20 && debit.Value==510 && debit.Enabled,"editing FX starts with the actual posted amounts");
                amount.Value=21;
                Check(debit.Value==510,"credit corrections do not silently reprice an FX debit");
                debit.Value=520; f.AcceptButton.PerformClick();
            });
            Check(main.Data.Entries.Last().Amount==520 && main.Data.Entries.Last().ReceivedAmount==21 &&
                Ledger.Balance(main.Data,fx.Id,today)==21 && Ledger.Balance(main.Data,"bank",today)==8980,
                "editing FX saves both corrected amounts on the same transfer");
            SelectDeposit(main,id);
            Modal(Named<Button>(main,"EditTermDeposit").PerformClick, f=>{
                Icons.Choose(Named<ComboBox>(f,"DepositFunding"),"");
                Named<NumericUpDown>(f,"DepositOpeningAmount").Value=50;
                f.CancelButton.PerformClick();
            });
            Check(Ledger.Balance(main.Data,id,today)==500,"cancelling an amount change leaves all prior postings intact");
            main.Commit(d=>{d.Language="el"; d.Appearance="dark";});
            Check(Named<DataGridView>(main,"TermDepositsPagerGrid").Columns["maturity"].HeaderText=="Ημερομηνία λήξης" &&
                Named<DataGridView>(main,"TermDepositsPagerGrid").BackgroundColor==Theme.Surface,"Greek deposit controls work in dark mode");
            main.Commit(d=>d.Language="cs");
            Check(Named<DataGridView>(main,"TermDepositsPagerGrid").Columns["deposit"].HeaderText=="Termínovaný vklad","Czech deposit controls use the banking terminology");
            foreach (string language in new[]{"cs","el","en"})
            {
                main.Commit(d=>d.Language=language);
                Application.DoEvents();
                var del=Named<Button>(main,"DeleteTermDeposit");
                Check(del.Text==UiText.Get("Delete") && del.Visible && del.Enabled && del.Right<=del.Parent.ClientSize.Width,
                    language+" delete button is available at 1000 x 700");
                var heading = Named<Label>(main,"DepositsHeading");
                Check(heading.Text.Length==0 || TextRenderer.MeasureText(heading.Text,heading.Font).Width <=
                    heading.Parent.ClientSize.Width - del.Parent.Width,language+" title fits beside the deposit actions");
                Modal(Named<Button>(main,"NewTermDeposit").PerformClick, f=>{
                    var hint=Named<Label>(f,"DepositHint");
                    Check(hint.Text.StartsWith(language=="el" ? "Το ποσό" : language=="cs" ? "Částka" : "No account"),
                        language+" independent funding explanation");
                    f.CancelButton.PerformClick();
                });
            }
            main.Close();
        }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        string folder=Path.Combine(Path.GetTempPath(),"BudgetDesk-Term-"+Guid.NewGuid().ToString("N"));
        try {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Accounting(Path.Combine(folder,"ledger")); Windows(Path.Combine(folder,"ui"));
            Corrections(Path.Combine(folder,"corrections"));
            Console.WriteLine(checks+" term-deposit checks passed."); return 0;
        } catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { if(Directory.Exists(folder)) Directory.Delete(folder,true); }
    }
}
