using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using BudgetDesk;

// Deterministic acceptance cases for the distributed samples. No default profile is opened.
internal static class FinalTests
{
    static int passed;
    static string samples, temp;
    static DateTime day = new DateTime(2026,11,21,21,15,0);
    static BudgetData Open(string name) { return BudgetStore.ReadBackup(Path.Combine(samples,name+".fixture")); }
    static void Check(bool ok,string name)
    {
        if (!ok) throw new Exception(name);
        passed++;
        Console.WriteLine("PASS "+name);
    }
    static void Deny(Action a,string name)
    {
        try { a(); } catch(BudgetException) { Check(true,name); return; }
        throw new Exception("Unexpected acceptance: "+name);
    }
    static Entry Add(BudgetData d,string id,string kind,string account,decimal amount)
    {
        var e = new Entry { Id=id, Kind=kind, Date=Ledger.Iso(day), Time="12:30:00", AccountId=account,
            CategoryId=kind=="Expense"?"c0":null, Description=id, Amount=amount,
            RateToCzk=Ledger.Rate(d,d.AllAccounts.Single(x=>x.Id==account).Currency) };
        d.Entries.Add(e);
        return e;
    }
    static decimal Bal(BudgetData d, string id) { return Ledger.Balance(d,id,day); }
    static void Totals(BudgetData d,decimal bank,decimal cash,decimal total,string name)
    {
        Ledger.Validate(d);
        Check(Bal(d,"B")==bank && Bal(d,"C")==cash && Ledger.TotalBalance(d,day)==total,name);
    }
    static string Transfer(BudgetData d,string from,string to,decimal sent,decimal rec,string id=null)
    {
        Ledger.SaveTransfer(d,id,d.AllAccounts.Single(x=>x.Id==from),d.AllAccounts.Single(x=>x.Id==to),day,
            "12:45:00",sent,rec,"Transfer",0);
        return id??d.Entries.Last().Id;
    }
    static void Csv(string name,string body,int size)
    {
        BudgetStore.ExportCsv(Path.Combine(temp,name+".csv"),body);
        Check(body.TrimEnd().Split('\n').Length==size+1,name+" CSV row count "+size);
    }
    static void Transactions()
    {
        var d=Open("01-Accounts");
        var e=Add(d,"item","Expense","B",300);var income=Add(d,"pay","Income","B",2000);
        Deny(()=>Transfer(d,"B","B",500,500),"021 reject self-transfer");
        Totals(d,11700,1000,12700,"021 starting balances");
        string tr=Transfer(d,"B","C",500,500);
        Totals(d,11200,1500,12700,"022 transfer keeps total");
        Transfer(d,"B","C",600,600,tr); Totals(d,11100,1600,12700,"023 edit transfer in place");
        Transfer(d,"B","C",500,500,tr);
        var parts=new List<ExpenseSplit> {new ExpenseSplit{CategoryId="c0",Amount=600},new ExpenseSplit{CategoryId="c2",Amount=399}};
        Deny(()=>Ledger.ValidateExpenseParts(d,parts,1000),"024 reject split mismatch");
        parts[1].Amount=400;
        var split=Add(d,"market","Expense","C",1000);split.CategoryId=null;split.Splits=parts;
        Totals(d,11200,500,11700,"025 single 600 + 400 purchase");
        var copy=BudgetStore.Clone(d);copy.Entries.Last().Splits=null;copy.Entries.Last().CategoryId="c0";
        Ledger.Validate(copy); Check(Ledger.CategoryExpenseAmount(copy.Entries.Last(),"c0")==1000,"026 restore one category");
        e.Amount=350; Totals(d,11150,500,11650,"027 edit 300 to 350");
        var candidate=BudgetStore.Clone(d);candidate.Entries.RemoveAt(0);
        Check(d.Entries.Count==4 && Bal(d,"B")==11150,"028 discard uncommitted changes");
        d.Entries.Remove(e);Totals(d,11500,500,12000,"029 delete expense");
        Check(Ledger.MonthTotal(d,day,"Expense")==1000 && Ledger.MonthTotal(d,day,"Income")==2000 &&
            Ledger.CategoryExpenseInBase(d,split,"c0")==600 && Ledger.CategoryExpenseInBase(d,split,"c2")==400,"030 monthly split and income");
        d.Categories[0].MonthlyBudgetCzk=500;
        Check(Ledger.CategoryExpenseInBase(d,split,"c0")-d.Categories[0].MonthlyBudgetCzk==100 && Bal(d,"B")==11500,"031 budget exceeded by 100");
        Deny(()=>Ledger.DeleteCategory(d,"c0"),"032 in-use category");
        d.Entries.RemoveAll(x=>x.Id==tr);Totals(d,12000,0,12000,"033 reverse transfer");
        d.Entries.Remove(income);Totals(d,10000,0,10000,"033 reverse income");
    }
    static void History()
    {
        var d=Open("02-Ledger");
        Check(Ledger.SearchEntries(d,new EntrySearch()).Count()==3,"034 all history");
        foreach(var q in new[]{"market Praha","Αγορά"})
            Check(Ledger.SearchEntries(d,new EntrySearch{Text=q}).Single().Id=="tx3","035 search "+q);
        var date=new DateTime(2026,11,3);
        Check(Ledger.SearchEntries(d,new EntrySearch{From=date,Through=date}).Count()==3 &&
            !Ledger.SearchEntries(d,new EntrySearch{From=date.AddDays(1)}).Any(),"036 inclusive dates");
        Check(Ledger.SearchEntries(d,new EntrySearch{AccountId="C",Kind="Transfer"}).Single().Id=="tx2","037 destination filter");
        var single=Ledger.SearchEntries(d,new EntrySearch{CategoryId="c0",MinimumAmount=1000,MaximumAmount=1000}).Single();
        Check(Ledger.CategoryExpenseInBase(d,single,"c0")==600,"038 600 of 1000");
        Check(!Ledger.SearchEntries(d,new EntrySearch{MinimumAmount=501,MaximumAmount=999}).Any(),"039 unmatched range");
        Deny(()=>Ledger.SearchEntries(d,new EntrySearch{MinimumAmount=999,MaximumAmount=501}).ToList(),"039 reversed range");
        Csv("month",BudgetStore.Csv(d,day),3);
        Csv("history",BudgetStore.SearchCsv(d,new EntrySearch{Text="Market"}),1);
        single.Description="Edited";
        Check(d.Entries.Count==3 && !Ledger.SearchEntries(d,new EntrySearch{Text="Praha"}).Any(),"041 edit and refresh search");
        foreach(var value in new[]{"=1+1","-2+2","@SUM(A1)","+123","   =1+1"})
        {
            single.Description=value;
            Check(BudgetStore.Csv(d,day).Contains("\"'"+value+"\""),"132 formula prefix "+value);
        }
    }
    static void Currency()
    {
        var d=Open("03-FX");
        Ledger.RecordNext(d,d.Bills.First(),day);
        Totals(d,9750,1000,10750,"046 EUR rent at stored quote 25");
        Csv("fx",BudgetStore.Csv(d,day),1);
        Ledger.RecordPlanned(d,"p1",day,day);
        Totals(d,9700,1000,10700,"047 plan posts 50");
        var x=Add(d,"manual","Expense","B",10);x.PurchaseCurrency="EUR";x.ExchangeRate=25.50m;
        Totals(d,9445,1000,10445,"050 receipt quote 25.50");
        x=Add(d,"round","Expense","B",1);x.PurchaseCurrency="EUR";x.ExchangeRate=25.005m;
        Totals(d,9419.99m,1000,10419.99m,"051 half-cent round away from zero");
        d=Open("01-Accounts");
        Deny(()=>Ledger.Rate(d,"GBP"),"052 missing rate");
        Ledger.AddAccount(d,new Account{Id="E",Name="Euro",OpeningBalance=100,OpeningDate="2025-01-01",Currency="EUR",Icon="Bank"});
        Check(Ledger.TotalBalance(d,day)==13500,"053 opening EUR");
        Add(d,"coffee","Expense","E",10);
        Totals(d,10000,1000,13250,"053 spend 10 EUR");
        d.Rates["EUR"]=26;
        Totals(d,10000,1000,13340,"054 change current quote");
        string tr=Transfer(d,"B","E",2600,100);
        Totals(d,7400,1000,13340,"055 reciprocal transfer");
        Transfer(d,"B","E",2600,99,tr);
        Totals(d,7400,1000,13314,"056 edit received amount");
        Check(Ledger.MonthTotal(d,day,"Expense")==250 && Bal(d,"E")==189,"056 historical expense retained");
        foreach(var q in new Dictionary<string,decimal>{{"USD",23},{"GBP",30},{"CHF",27},{"PLN",6}})
        {
            d.Rates[q.Key]=q.Value;
            Ledger.Validate(d);
            Check(Ledger.ToBase(d,1,q.Key)==q.Value,"057 conversion "+q.Key);
        }
    }
    static PlannedExpense Plan(string name,decimal amount,DateTime due)
    {
        return new PlannedExpense { Id=name,AccountId="B",CategoryId="c0",Description=name,Amount=amount,DueDate=Ledger.Iso(due),DueTime=Ledger.Clock(due),AutoRecord=true };
    }
    static void Schedule()
    {
        var d=Open("01-Accounts");
        var store=new BudgetStore(Path.Combine(temp,"schedule"));
        var manual=Plan("Manual-900",900,day.Date.AddDays(1).AddHours(15).AddMinutes(30));
        manual.AutoRecord=false;d.PlannedExpenses.Add(manual);
        Check(Bal(d,"B")==10000 && Ledger.OneOffTotal(d,day,day.AddDays(2))==900,"058 manual forecast without debit");
        manual.DueDate=Ledger.Iso(day.AddDays(-1));
        Check(Ledger.PlanOverdue(manual,day) && Ledger.PostDue(d,day)==0 && Bal(d,"B")==10000,"059 manual overdue");
        Ledger.RecordPlanned(d,manual.Id,day,day);
        Check(d.PlannedExpenses.Count==0 && Bal(d,"B")==9100 && d.Entries.Single().Date==Ledger.Iso(day),"060 pay 900 once");
        d.Entries.Clear();store.Save(d);d=store.Load();
        Check(Bal(d,"B")==10000 && !d.PlannedExpenses.Any(),"061 deleted payment does not reinstate plan");
        d.PlannedExpenses.Add(Plan("Auto-70",70,day));
        Check(Ledger.PostDue(d,day.AddSeconds(-1))==0 && Bal(d,"B")==10000,"062 21:14:59 waits");
        Check(Ledger.PostDue(d,day)==1 && Bal(d,"B")==9930 && d.Entries.Single().Time=="21:15:00","062 exactly 21:15:00");
        d.PlannedExpenses.Add(Plan("Auto-80",80,day.AddMinutes(2)));
        store.Save(d);d=store.Load();
        Check(Ledger.PostDue(d,day.AddMinutes(3))==1 && Bal(d,"B")==9850,"063 missed 80 on reopen");
        d.PlannedExpenses.Add(Plan("Auto-20",20,day.AddMinutes(4)));
        Ledger.PostDue(d,day.AddMinutes(4));
        Deny(()=>Ledger.RecordPlanned(d,"Auto-20",day,day),"064 stale request cannot post twice");
        Check(d.Entries.Count==3 && Bal(d,"B")==9830,"064 one Auto-20");
        var unpaid=Plan("unpaid",90,day.AddDays(3));d.PlannedExpenses.Add(unpaid);
        d.PlannedExpenses.Remove(unpaid);
        Check(Bal(d,"B")==9830 && Ledger.OneOffTotal(d,day,day.AddDays(5))==0,"065 cancel unpaid plan");
        d=Open("01-Accounts");
        var monthly=new RecurringBill{Id="manual200",Name="Monthly-200",Icon="Bolt",AccountId="B",CategoryId="c0",Amount=200,AnchorDate=Ledger.Iso(day.AddDays(1)),DueTime="10:00:00",Interval=1,Unit="Months",Enabled=true,AutoRecord=false};
        d.Bills.Add(monthly);
        Check(Bal(d,"B")==10000 && Ledger.PostDue(d,day.AddDays(2))==0,"066 manual bill never auto-debits");
        Ledger.RecordNext(d,monthly,day);
        Check(Bal(d,"B")==9800 && Ledger.DueDate(monthly)==day.Date.AddDays(1).AddMonths(1),"067 early payment and next month");
        monthly.Amount=220;monthly.Interval=3;monthly.ColorIndex=9;
        Check(d.Entries.Single().Amount==200 && monthly.Amount==220,"068 old transaction still 200");
        monthly.Enabled=false;store.Save(d);d=store.Load();
        Check(!d.Bills.First().Enabled && Ledger.PlannedTotal(d,day,day.AddYears(1))==0,"069 paused after reload and excluded from forecast");
        var b=new RecurringBill{Id="monthly",Name="Auto-50",Icon="Bolt",AccountId="B",CategoryId="c0",Amount=50,AnchorDate=Ledger.Iso(day.AddDays(-1)),DueTime="10:00:00",Interval=1,Unit="Months",Enabled=true,AutoRecord=true};
        d.Bills.Add(b);
        Check(Ledger.PostDue(d,day)==1 && Bal(d,"B")==9750,"070 catch up Auto-50");
        d.Entries.RemoveAll(e=>e.BillId==b.Id);store.Save(d);d=store.Load();
        Check(Ledger.PostDue(d,day)==0 && Bal(d,"B")==9800,"071 removed bill entry stays removed");
        var daily=new RecurringBill{Id="daily",Name="Auto-10",Icon="Bolt",AccountId="B",CategoryId="c0",Amount=10,AnchorDate=Ledger.Iso(day.AddDays(-2)),DueTime="09:00:00",Interval=1,Unit="Days",Enabled=false,AutoRecord=true};
        d.Bills.Add(daily);
        Check(Ledger.PostDue(d,day)==0 && Bal(d,"B")==9800,"072 paused schedule does not catch up");
        daily.Enabled=true;
        Check(Ledger.PostDue(d,day)==3 && Bal(d,"B")==9770 && d.Entries.Where(x=>x.BillId=="daily").Select(x=>x.Date).Distinct().Count()==3,"073 three different days");
        store.Save(d);d=store.Load();
        Check(Ledger.PostDue(d,day)==0 && Bal(d,"B")==9770,"073 no replay after restart");
        d.Bills.Clear();Ledger.Validate(d);
        Check(Bal(d,"B")==9770,"074 remove rule without removing history");
        daily.Unit="Weeks";daily.Interval=2;
        Check(Ledger.Occurrence(daily,1)==day.Date.AddDays(12),"075 every 14 days");
        daily.Unit="Years";daily.Interval=1;
        Check(Ledger.Occurrence(daily,1)==day.Date.AddDays(-2).AddYears(1),"075 next year");
        daily.NextIndex=0;daily.Id="annual";daily.Amount=1;daily.AutoRecord=false;daily.AnchorDate=Ledger.Iso(day);
        d.Bills.Add(daily);Ledger.RecordNext(d,daily,day);
        var fortnight=BudgetStore.Clone(d).Bills.Single();fortnight.Unit="Weeks";fortnight.Interval=2;fortnight.Id="fortnight";fortnight.NextIndex=0;
        d.Bills.Add(fortnight);Ledger.RecordNext(d,fortnight,day);Ledger.Validate(d);
        Check(Ledger.DueDate(fortnight)==day.Date.AddDays(14) && Ledger.DueDate(daily)==day.Date.AddYears(1) && Bal(d,"B")==9768,"075 two manual payments, balance 9768");
        d=Open("01-Accounts");daily.Id="test10";daily.Amount=10;daily.AutoRecord=true;daily.Unit="Months";daily.AnchorDate=Ledger.Iso(day);daily.NextIndex=0;daily.DueTime=Ledger.Clock(day);
        d.Bills.Add(daily);d.PlannedExpenses.Add(Plan("Auto-20",20,day));
        Check(Ledger.PostDue(d,day)==2 && Ledger.PostDue(d,day)==0 && Bal(d,"B")==9970,"062+070 simultaneous plan and bill exactly once");
    }
    static TermDeposit Term(string name,decimal amount,string currency)
    {
        return new TermDeposit{Id=name,Name=name,Icon="Bank",Currency=currency,OpeningBalance=amount,OpeningDate="2025-01-01",MaturityDate="2030-01-01"};
    }
    static void Deposits()
    {
        var d=Open("01-Accounts"); d.TermDeposits.Add(Term("T",0,"CZK"));
        Deny(()=>Transfer(d,"B","T",10001,10001),"077 funding above available balance");
        Transfer(d,"B","T",4000,4000);Totals(d,6000,1000,11000,"078 deposit included once");
        string tr=Transfer(d,"T","B",1500,1500);Totals(d,7500,1000,11000,"081 return funds");
        var copy=BudgetStore.Clone(d);Transfer(copy,"T","B",2501,2501);
        Deny(()=>Ledger.Validate(copy),"082 overdraw term");
        Transfer(d,"C","T",500,500);Totals(d,7500,500,11000,"083 additional funding");
        Transfer(d,"T","B",1000,1000,tr);Totals(d,7000,500,11000,"084 correct return amount");
        Check(Bal(d,"T")==3500 && Ledger.MonthTotal(d,day,"Expense")==0 && Ledger.MonthTotal(d,day,"Income")==0,"084 return excluded from monthly flow");
        d.TermDeposits.Add(Term("Existing",200,"CZK"));Totals(d,7000,500,11200,"086 add existing term without income");
        Deny(()=>Transfer(d,"Existing","T",50,50),"087 term to term blocked");
        d=Open("01-Accounts");d.TermDeposits.Add(Term("TE",0,"EUR"));Transfer(d,"B","TE",2500,100);
        Totals(d,7500,1000,11000,"088 100 EUR term with CZK funding");
    }
    static void Deletion()
    {
        var d=Open("04-Delete");
        var store=new BudgetStore(Path.Combine(temp,"deletion"));
        store.Save(d);
        Totals(d,6500,1270,11770,"089 deletion sample");
        var links=new AccountReferences(d,"B");
        Check(links.BlockingCount==10 && links.Entries.Count==7 && links.Defaults.Count==1,"091+093 7 movements, 3 rules/templates, 1 removable default");
        var copy=BudgetStore.Clone(d);copy.PlannedExpenses.Single().AccountId="C";
        Ledger.Validate(copy);Check(new AccountReferences(copy,"B").BlockingCount==9,"097 move plan to Cash");
        Deny(()=>Ledger.DeleteAccount(d,"B"),"096 ordinary delete protected");
        Ledger.DeleteAccount(d,"B",true);store.Save(d);d=store.Load();
        Check(d.Accounts.Count==1 && Bal(d,"C")==970 && Bal(d,"T")==0 && Ledger.TotalBalance(d,day)==970,"098 remove linked items in one save");
        Check(d.Entries.Single().Description=="Keep" && d.Goals.Single().Name=="Trip" && d.Templates.Count+d.Bills.Count+d.PlannedExpenses.Count==0 &&
            d.Payees.Single().DefaultAccountId==null && d.Payees.Single().DefaultCategoryId!=null,"099 preserve independent records and clear payee default");
        var backup=Directory.GetFiles(Path.Combine(store.Folder,"Backups"),"budget-*.json").Single();
        store.Save(BudgetStore.ReadBackup(backup));d=store.Load();
        Check(d.Entries.Count==8 && new AccountReferences(d,"B").BlockingCount==10 && Ledger.TotalBalance(d,day)==11770,"100 restore full pre-delete snapshot");
        d=Open("05-Blocked");string before=BudgetStore.Serialize(d);
        Deny(()=>Ledger.DeleteAccount(d,"B",true),"101 negative term balance prevented");
        Check(BudgetStore.Serialize(d)==before,"101 blocked operation leaves all records unchanged");
        d.Entries.RemoveAll(x=>x.Id=="tx9");Ledger.DeleteAccount(d,"B",true);Ledger.Validate(d);
        Check(Bal(d,"C")==970 && Bal(d,"T")==0,"102 reconcile return first");
    }
    static void Shortcuts()
    {
        var d=Open("01-Accounts");var e=Add(d,"Shopping","Expense","C",100);
        e.Payee="Test Market";Ledger.RememberPayee(d,e.Payee,e.AccountId,e.CategoryId);
        var payee=Ledger.FindPayee(d,"test market");
        Check(Bal(d,"C")==900 && payee.DefaultAccountId=="C" && payee.DefaultCategoryId=="c0","104+105 Test Market defaults");
        var weekly=Ledger.TemplateFromEntry(new Entry { Kind="Expense", Amount=70,Description="Weekly",AccountId="B",CategoryId="c0" });
        d.Templates.Add(weekly);Ledger.Validate(d);
        Check(Bal(d,"B")==10000 && d.Entries.Count==1,"107 template alone posts nothing");
        weekly.Amount=null;Ledger.Validate(d);
        Check(Ledger.TemplateDraft(d,weekly.Id,day).Amount==0 && d.Entries.Count==1,"108 variable draft and cancel");
        var draft=Ledger.TemplateDraft(d,weekly.Id,day);draft.Amount=120;d.Entries.Add(draft);Ledger.Validate(d);
        Check(Bal(d,"B")==9880 && draft.Date==Ledger.Iso(day),"109 Weekly 120");
        var splits=new List<ExpenseSplit>{new ExpenseSplit{CategoryId="c0",Amount=200},new ExpenseSplit{CategoryId="c2",Amount=300}};
        var split=Ledger.TemplateFromEntry(new Entry{Kind="Expense",AccountId="B",Amount=500,Description="Split",Splits=splits});
        d.Templates.Add(split);d.Entries.Add(Ledger.TemplateDraft(d,split.Id,day));Ledger.Validate(d);
        Check(Bal(d,"B")==9380 && d.Entries.Count==3 && d.Entries.Last().Splits.Count==2,"110 split template 200 and 300");
        var income=Ledger.TemplateFromEntry(new Entry{Kind="Income",AccountId="B",Amount=620,Description="Income"});
        d.Templates.Add(income);d.Entries.Add(Ledger.TemplateDraft(d,income.Id,day));
        Check(Bal(d,"B")==10000 && !Ledger.HasSplits(d.Entries.Last()) && d.Entries.Last().Kind=="Income","111 income template +620");
        payee.Name="Renamed";d.Payees.Remove(payee);d.Templates.Remove(weekly);Ledger.Validate(d);
        Check(d.Entries.First().Payee=="Test Market" && d.Entries.Contains(draft) && Ledger.TotalBalance(d,day)==10900,"112 keep historical name and payments");
    }
    static void GoalsCalendar()
    {
        var d=Open("01-Accounts");
        var g=new SavingsGoal{Id="g",Name="Trip",TargetAmount=10000,Currency="CZK",Icon="Shield"};
        d.Goals.Add(g);Ledger.AddGoalSavings(d,g.Id,1000);Ledger.Validate(d);
        Check(Ledger.GoalPercent(g)==10 && Ledger.GoalRemaining(g)==9000 && Ledger.TotalBalance(d,day)==11000,"113+114 goal independent of bank");
        g.TargetDate=Ledger.Iso(day.AddMonths(2));
        Check(Ledger.GoalMonthlyAmount(g,day)==3000,"115 three monthly contributions");
        d.Goals.Add(new SavingsGoal{Id="e",Name="Trip EUR",TargetAmount=100,SavedAmount=20,Currency="EUR",Icon="Shield"});
        Ledger.Validate(d);
        Check(d.Goals.Sum(x=>Ledger.ToBase(d,x.TargetAmount,x.Currency))==12500 && d.Goals.Sum(x=>Ledger.ToBase(d,x.SavedAmount,x.Currency))==1500,"116 combined EUR and CZK goals");
        Ledger.AddGoalSavings(d,g.Id,9000);d=BudgetStore.Clone(d);
        Check(Ledger.GoalPercent(d.Goals.First())==100,"117 goal completed after reload");
        d.Goals.RemoveAt(0);Totals(d,10000,1000,11000,"118 delete goal without bank effect");
        d=Open("07-Calendar");
        Check(Ledger.YearTotal(d,2025,"Income")==10 && Ledger.YearTotal(d,2026,"Income")==200 && Ledger.YearTotal(d,2026,"Expense")==15,"119+120 2026 net 185");
        Check(Ledger.OneOffTotal(d,new DateTime(2026,1,1),new DateTime(2026,12,31))==900,"120 plans separate");
        var b=d.Bills.First();
        Check(Ledger.Occurrence(b,1)==new DateTime(2027,2,28) && Ledger.Occurrence(b,2)==new DateTime(2027,3,31),"123 Jan 31 to Feb 28 to Mar 31");
        Check(Ledger.PlannedTotal(d,new DateTime(2027,1,1),new DateTime(2027,12,31))==372 && Ledger.PlannedTotal(d,new DateTime(2028,2,1),new DateTime(2028,2,29))==60,"124 leap and non-leap totals");
        b=d.Bills.Last();
        for(int i=1;i<=4;i++) { Ledger.RecordNext(d,b,day);Check(Ledger.DueDate(b)==new DateTime(2028+i,2,i==4?29:28),"125 leap recurrence "+(2028+i)); }
        d=Open("07-Calendar");
        Csv("year",BudgetStore.YearCsv(d,2026),2);Csv("plans",BudgetStore.PlansCsv(d),2);
    }
    static void LimitsRestore()
    {
        var d=Open("06-Limits");
        Check(d.Accounts.Count==20 && d.Categories.Count==32 && d.Bills.Count==20,"134 full sample");
        Deny(()=>Ledger.AddAccount(d,new Account()),"135 account 21");
        Deny(()=>Ledger.AddBill(d,new RecurringBill()),"135 rule 21");
        while (d.Categories.Count < 100) Ledger.AddCategory(d,new Category { Id=Ledger.NewId(), Name="Extra "+d.Categories.Count, Icon="Other" });
        Ledger.Validate(d);
        Deny(()=>Ledger.AddCategory(d,new Category()),"135 category 101");
        Csv("allrows",BudgetStore.SearchCsv(d,new EntrySearch{Text="ROW-"}),60);
        Check(Ledger.SearchEntries(d,new EntrySearch{Text="ROW-045"}).Single().Amount==45,"138 search past first page");
        Check(new AccountReferences(d,"B").BlockingCount==80 && Ledger.TotalBalance(d,day)==8170,"139 80 links with total 8170");
        Deny(()=>BudgetStore.ExportBackup(d,Path.Combine(temp,"wrong.csv")),"133 reject JSON with CSV suffix");
        Deny(()=>BudgetStore.ExportCsv(Path.Combine(temp,"wrong.json"),"invalid"),"133 reject CSV with JSON suffix");
        var file=Path.Combine(temp,"personal.json");var store=new BudgetStore(Path.Combine(temp,"restore"));
        d=Open("04-Delete");store.Save(d);BudgetStore.ExportBackup(d,file);var saved=File.ReadAllText(file);
        Add(d,"later","Expense","C",40);store.Save(d);
        var candidate=BudgetStore.ReadBackup(file);
        Check(Ledger.TotalBalance(store.Load(),day)==11730 && Ledger.TotalBalance(candidate,day)==11770,"148+149 preview does not replace");
        store.Save(candidate);
        Check(store.Load().Entries.Count==8 && Ledger.TotalBalance(store.Load(),day)==11770,"150 restore and reopen");
        Deny(()=>BudgetStore.ExportBackup(d,store.FilePath),"151 live file name");
        Deny(()=>BudgetStore.ExportCsv(store.FilePath,"invalid"),"133 wrong CSV suffix");
        BudgetStore.ExportBackup(d,file);Check(File.ReadAllText(file)!=saved && Ledger.TotalBalance(BudgetStore.ReadBackup(file),day)==11730,"152 verified replacement");
        Deny(()=>Open("09-Invalid"),"153 invalid sample");
        Check(Ledger.TotalBalance(store.Load(),day)==11770,"153 failed import leaves original");
        d=Open("08-Legacy-v7");
        Check(d.SchemaVersion==8 && d.Entries.Count==3 && Ledger.TotalBalance(d,day)==12000,"154 schema 7 to 8");
        var exported=File.ReadAllText(file);
        for(int i=1;i<=25;i++) { d.Accounts.First().OpeningBalance=10000+i;store.Save(d); }
        var backups=Directory.GetFiles(Path.Combine(store.Folder,"Backups"),"budget-*.json");
        Check(backups.Length==20 && backups.Select(p=>BudgetStore.ReadBackup(p).Accounts.First().OpeningBalance).OrderBy(n=>n).SequenceEqual(Enumerable.Range(5,20).Select(n=>10000m+n)) && File.ReadAllText(file)==exported,"155 newest 20 retained and manual backup unchanged");
        Check(Ledger.TotalBalance(store.Load(),day)==12025,"155 rotated backup reload");
        store.Save(Open("02-Ledger"));d=store.Load();
        Totals(d,11500,500,12000,"156 restore ledger in isolated folder and reopen");
        Check(Ledger.SearchEntries(d,new EntrySearch()).Count()==3,"156 three transactions after reset");
    }
    public static int Main(string[] args)
    {
        samples=args[0];
        temp=Path.Combine(Path.GetTempPath(),"BudgetDesk-final-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            Transactions();History();Currency();Schedule();Deposits();Deletion();Shortcuts();GoalsCalendar();LimitsRestore();
            if(args.Length>1) foreach(string csv in Directory.GetFiles(temp,"*.csv")) File.Copy(csv,Path.Combine(args[1],Path.GetFileName(csv)));
            Console.WriteLine(passed+" acceptance checks passed.");return 0;
        }
        catch(Exception ex){Console.Error.WriteLine("FAIL "+ex);return 1;}
        finally {Directory.Delete(temp,true);}
    }
}
