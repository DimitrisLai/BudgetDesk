using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using BudgetDesk;
internal static class SampleTests
{
    static int ok;
    static void Check(bool good,string message)
    {
        if(!good) throw new Exception(message);
        Console.WriteLine("PASS "+message); ok++;
    }
    [STAThread] static int Main(string[] args)
    {
        string work = Path.Combine(Path.GetTempPath(), "budgetdesk-samples-"+Ledger.NewId());
        try {
            Application.EnableVisualStyles();
            var folder=args[0];
            var store=new BudgetStore(work);
            var expected=new decimal[]{0,11000,12000,11000,11770,11770,8170,11195,12000};
            for(int i=0;i<expected.Length;i++) {
                var path=Directory.GetFiles(folder,"0"+i+"-*.fixture").Single();
                var data=BudgetStore.ReadBackup(path);
                store.Save(data); var d = store.Load();
                Check(d.SchemaVersion==8 && Ledger.TotalBalance(d,DateTime.Today)==expected[i] && Ledger.PostDue(d,DateTime.Now)==0, "round trip, total & no auto postings "+Path.GetFileName(path));
                using (var form=new MainForm(store,d,false))
                {
                    form.Show(); Application.DoEvents();
                    foreach(int n in new int[]{0,5,1,2,3,4}) { form.ShowPage(n); Application.DoEvents(); }
                    form.Close();
                }
                Check(true,"all six tabs open for sample "+i);
                if (i==3) {
                    Ledger.RecordNext(d,d.Bills.Single(),DateTime.Now);
                    Ledger.RecordPlanned(d,"p1",DateTime.Now,DateTime.Now);
                    Check(Ledger.Balance(d,"B",DateTime.Today)==9700,"FX example posts 250 and 50 CZK");
                }
                if (i==4) {
                    var r = new AccountReferences(d,"B");
                    Check(r.BlockingCount==10 && r.Defaults.Count==1 && r.Entries.Count==7,"10 dependencies, 1 separate default");
                    Ledger.DeleteAccount(d,"B",true); Ledger.Validate(d);
                    Check(Ledger.TotalBalance(d,DateTime.Today)==970 && d.Payees.Single().DefaultAccountId==null && d.Goals.Count==1,"bulk removal retains 970 CZK, profile and goal");
                }
                if (i==5) Check(Ledger.DepositBalanceError(d,"B")!=null,"deletion blocked for linked deposit");
                if (i==6) Check(d.Bills.Count==20 && d.Accounts.Count==20 && d.Categories.Count==20 && d.Entries.Count==60 && Ledger.YearTotal(d,2026,"Expense")==1830,"limits and multi-page totals");
                if (i==7) Check(Ledger.PlannedTotal(d,new DateTime(2027,1,1),new DateTime(2027,12,31))==372 && Ledger.PlannedTotal(d,new DateTime(2028,2,1),new DateTime(2028,2,29))==60,"anchored month and leap day totals");
            }
            bool bad=false;
            try { BudgetStore.ReadBackup(Path.Combine(folder,"09-Invalid.fixture")); } catch(BudgetException) { bad=true; }
            Check(bad && Ledger.TotalBalance(store.Load(),DateTime.Today)==12000,"invalid sample fails before mutation");
            Console.WriteLine(ok+" fixture checks passed."); return 0;
        } catch(Exception e) { Console.Error.WriteLine(e);return 1; }
        finally { if(Directory.Exists(work))Directory.Delete(work,true); }
    }
}
