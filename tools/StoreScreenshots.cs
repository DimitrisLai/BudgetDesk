using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading;
using System.Globalization;
using BudgetDesk;

internal static class StoreScreenshots
{
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", SetLastError=true)] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
    static void WaitForPaint(MainForm form)
    {
        for (int i=0; i<10; i++) { form.PerformLayout(); Application.DoEvents(); Thread.Sleep(45); }
        form.Refresh(); Application.DoEvents();
    }
    static string T(string lang,string en,string el,string cs) { return lang=="el"?el:lang=="cs"?cs:en; }
    static BudgetData Sample(string lang)
    {
        DateTime now=DateTime.Today; DateTime start=new DateTime(now.Year,now.Month,1);
        var d=Ledger.Demo(now);
        d.Language=lang; d.Appearance="light";
        string[][] names={
            new[]{"Everyday account","Καθημερινός λογαριασμός","Běžný účet"},
            new[]{"Rainy day savings","Αποθεματικό ασφαλείας","Finanční rezerva"},
            new[]{"Euro wallet","Πορτοφόλι ευρώ","Eurová peněženka"},
            new[]{"Salary","Μισθός","Výplata"},
            new[]{"Weekly groceries","Εβδομαδιαία ψώνια","Týdenní nákup"},
            new[]{"Lunch with friends","Γεύμα με φίλους","Oběd s přáteli"},
            new[]{"Fuel","Καύσιμα","Pohonné hmoty"},
            new[]{"Pharmacy","Φαρμακείο","Lékárna"},
            new[]{"Coffee on the way","Καφές στο χέρι","Káva s sebou"},
            new[]{"Rent & utilities","Ενοίκιο και πάγια","Nájem a energie"},
            new[]{"Mobile plan","Κινητή τηλεφωνία","Mobilní tarif"},
            new[]{"Streaming","Συνδρομή streaming","Streamovací služba"},
            new[]{"Car insurance","Ασφάλεια αυτοκινήτου","Pojištění auta"},
            new[]{"Car service","Σέρβις αυτοκινήτου","Servis auta"},
            new[]{"Birthday gift","Δώρο γενεθλίων","Dárek k narozeninám"},
            new[]{"Emergency fund","Ταμείο έκτακτης ανάγκης","Nouzový fond"},
            new[]{"Summer holiday","Καλοκαιρινές διακοπές","Letní dovolená"},
            new[]{"Local supermarket","Τοπικό σούπερ μάρκετ","Místní supermarket"},
            new[]{"Lunch","Γεύμα","Oběd"}};
        Func<string,string> translate = v => { if(String.IsNullOrEmpty(v)) return v; var n=names.FirstOrDefault(x=>x[0]==v);return n==null?v:T(lang,n[0],n[1],n[2]);};
        foreach(var a in d.Accounts) a.Name=translate(a.Name);
        foreach(var e in d.Entries) { e.Description=translate(e.Description);e.Payee=translate(e.Payee);e.Time="12:30:00"; }
        foreach(var b in d.Bills) b.Name=translate(b.Name);
        foreach(var p in d.PlannedExpenses) p.Description=translate(p.Description);
        foreach(var g in d.Goals) g.Name=translate(g.Name);
        foreach(var p in d.Payees) p.Name=translate(p.Name);
        foreach(var t in d.Templates) {t.Name=translate(t.Name);t.Payee=translate(t.Payee);t.Description=translate(t.Description);}
        for (int i=0;i<d.Accounts.Count;i++) d.Accounts[i].ColorIndex=new[]{3,12,17}[i];
        for (int i=0;i<d.Bills.Count;i++) d.Bills[i].ColorIndex=new[]{9,12,20,25}[i];
        for (int i=0;i<d.Goals.Count;i++) d.Goals[i].ColorIndex=new[]{10,18}[i];
        d.TermDeposits.Add(new TermDeposit{Id=Ledger.NewId(),Name=T(lang,"6-month savings deposit","Εξάμηνη κατάθεση","Vklad na 6 měsíců"),Icon="Bank",Currency="CZK",OpeningBalance=80000m,OpeningDate=Ledger.Iso(start.AddMonths(-2)),MaturityDate=Ledger.Iso(start.AddMonths(4)),ColorIndex=12});
        d.TermDeposits.Add(new TermDeposit{Id=Ledger.NewId(),Name=T(lang,"EUR term deposit","Προθεσμιακή σε EUR","Termínovaný vklad EUR"),Icon="Bank",Currency="EUR",OpeningBalance=1200m,OpeningDate=Ledger.Iso(start.AddMonths(-1)),MaturityDate=Ledger.Iso(start.AddMonths(5)),ColorIndex=17});
        // Earlier fictional transactions make the annual overview informative.
        var main=d.Accounts[0]; main.OpeningDate=Ledger.Iso(new DateTime(now.Year,1,1));
        for (int m=1;m<now.Month;m++){
            DateTime date=new DateTime(now.Year,m,1);
            d.Entries.Add(new Entry{Id=Ledger.NewId(),Kind="Income",AccountId=main.Id,Date=Ledger.Iso(date),Time="09:00:00",Description=T(lang,"Monthly salary","Μηνιαίος μισθός","Měsíční výplata"),Amount=36000,RateToCzk=1});
            d.Entries.Add(new Entry{Id=Ledger.NewId(),Kind="Expense",AccountId=main.Id,CategoryId=d.Categories[6].Id,Date=Ledger.Iso(date.AddDays(4)),Time="10:00:00",Description=T(lang,"Housing and bills","Στέγαση και λογαριασμοί","Bydlení a účty"),Amount=16000+350*(m%4),RateToCzk=1});
            d.Entries.Add(new Entry{Id=Ledger.NewId(),Kind="Expense",AccountId=main.Id,CategoryId=d.Categories[0].Id,Date=Ledger.Iso(date.AddDays(10)),Time="12:00:00",Description=T(lang,"Groceries","Τρόφιμα","Potraviny"),Amount=5100+200*(m%5),RateToCzk=1});
            d.Entries.Add(new Entry{Id=Ledger.NewId(),Kind="Expense",AccountId=main.Id,CategoryId=d.Categories[2].Id,Date=Ledger.Iso(date.AddDays(14)),Time="13:00:00",Description=T(lang,"Transport","Μετακινήσεις","Doprava"),Amount=2900+120*(m%3),RateToCzk=1});
        }
        Ledger.Validate(d); return d;
    }
    [STAThread] static int Main(string[] args)
    {
        try {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string output=Path.GetFullPath(args[0]);Directory.CreateDirectory(output);
            string[] pages={"01-accounts-and-bills","02-daily-expenses","03-monthly-overview","04-yearly-overview","05-savings-goals","06-term-deposits"};
            foreach(string lang in new[]{"en","el","cs"}){
                string folder=Path.Combine(output,lang);Directory.CreateDirectory(folder);
                var data=Sample(lang);
                using(var form=new MainForm(new BudgetStore(Path.Combine(Path.GetTempPath(),"BudgetDesk-StoreScreenshots-"+Guid.NewGuid().ToString("N"))),data,true)){
                    form.FormBorderStyle=FormBorderStyle.None;
                    form.StartPosition=FormStartPosition.Manual;
                    form.Location=Point.Empty;form.ClientSize=new Size(1600,900);
                    form.Show();
                    form.MaximumSize=new Size(1600,900);
                    form.ClientSize=new Size(1600,900);
                    Console.WriteLine("Before native resize: "+form.ClientSize+" screen "+Screen.PrimaryScreen.Bounds);
                    bool resized=SetWindowPos(form.Handle,IntPtr.Zero,0,0,1600,900,0x14);
                    WaitForPaint(form);
                    Console.WriteLine("After native resize: "+form.ClientSize+" result "+resized);
                    // A non-interactive CI desktop can limit the top-level window to 1024 pixels.
                    // If that happens, render the original WinForms content at the requested viewport,
                    // without changing any app code or replacing any native controls.
                    Panel viewport=null;
                    if(form.ClientSize.Width!=1600||form.ClientSize.Height!=900){
                        var shell=form.Controls[0];form.Controls.Remove(shell);
                        viewport=new Panel{Size=new Size(1600,900),BackColor=form.BackColor};
                        viewport.Controls.Add(shell);shell.Dock=DockStyle.Fill;
                        viewport.CreateControl();viewport.PerformLayout();
                    }
                    for(int i=0;i<pages.Length;i++){
                        form.ShowPage(i);WaitForPaint(form);
                        Control capture=viewport==null?(Control)form:viewport;
                        capture.PerformLayout();capture.Refresh();Application.DoEvents();
                        if(capture.ClientSize.Width!=1600||capture.ClientSize.Height!=900)throw new Exception("Unexpected viewport "+capture.ClientSize);
                        using(var bm=new Bitmap(1600,900,PixelFormat.Format32bppRgb)){
                            using(Graphics g=Graphics.FromImage(bm)){
                                g.Clear(form.BackColor);IntPtr dc=g.GetHdc();bool ok;
                                try{ok=PrintWindow(capture.Handle,dc,3);} finally{g.ReleaseHdc(dc);}
                                Console.WriteLine(lang+" "+pages[i]+" PrintWindow "+ok);
                            }
                            bm.Save(Path.Combine(folder,pages[i]+"-print.png"),ImageFormat.Png);
                        }
                        using(var bm=new Bitmap(1600,900,PixelFormat.Format32bppRgb)){
                            capture.DrawToBitmap(bm,new Rectangle(0,0,1600,900));
                            bm.Save(Path.Combine(folder,pages[i]+"-draw.png"),ImageFormat.Png);
                        }
                        Console.WriteLine("Captured "+lang+"/"+pages[i]);
                    }
                    if(viewport!=null)viewport.Dispose();
                    form.Close();
                }
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}