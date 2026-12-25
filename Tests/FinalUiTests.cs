using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Collections.Generic;
using BudgetDesk;
internal static class FinalUiTests
{
    static int ok;
    static void Check(bool success,string purpose)
    {
        if(!success)throw new Exception(purpose);
        Console.WriteLine("PASS "+purpose);ok++;
    }
    static void Press(ComboBox picker,char letter)
    {
        typeof(NamePicker).GetMethod("OnKeyPress",BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(picker,new object[]{new KeyPressEventArgs(letter)});
    }
    // JSON object member order has no meaning. Keep every key, value, type and array position.
    static void SameSnapshot(object a,object b,string path)
    {
        var left=a as IDictionary<string,object>;var right=b as IDictionary<string,object>;
        if(left!=null && right!=null)
        {
            if(left.Count!=right.Count)throw new Exception("Different member count at "+path);
            foreach(var pair in left)
            {
                object value;
                if(!right.TryGetValue(pair.Key,out value))throw new Exception("Missing member "+path+"."+pair.Key);
                SameSnapshot(pair.Value,value,path+"."+pair.Key);
            }
            return;
        }
        var x=a as object[];var y=b as object[];
        if(x!=null && y!=null)
        {
            if(x.Length!=y.Length)throw new Exception("Different item count at "+path);
            for(int i=0;i<x.Length;i++)SameSnapshot(x[i],y[i],path+"["+i+"]");
            return;
        }
        if(!Object.Equals(a,b))throw new Exception("Different value at "+path);
    }
    static void ListReview(BudgetData d)
    {
        var before=BudgetStore.Serialize(d);
        foreach(var lang in new[]{"el","cs","en"})
        {
            UiText.Language=lang;
            using(var f=new AccountDeletionReview(()=>d,"B",include=>{throw new Exception("unexpected deletion");}))
            {
                f.Show();Application.DoEvents();
                var pager=(PagedGridPanel)f.Controls.Find("AccountReferences",true).Single();
                var grid=pager.Grid;
                Check(pager.ItemCount==80 && pager.PageCount>1,lang+" 139 all 80 links shown in paginated dialog");
                var tags=new HashSet<string>();
                foreach(int page in new[]{0,pager.PageCount-1})
                {
                    pager.PageIndex=page;
                    foreach(DataGridViewRow row in grid.Rows)
                    {
                        if(!((string)row.Tag).StartsWith("e:"))continue;
                        tags.Add((string)row.Tag);
                        typeof(DataGridView).GetMethod("OnCellContentClick",BindingFlags.Instance|BindingFlags.NonPublic)
                            .Invoke(grid,new object[]{new DataGridViewCellEventArgs(0,row.Index)});
                        break;
                    }
                }
                var marks=new HashSet<string>();var links=new HashSet<string>();
                for(int i=pager.PageCount-1;i>=0;i--)
                {
                    pager.PageIndex=i;
                    foreach(DataGridViewRow row in grid.Rows)
                    {
                        links.Add((string)row.Tag);
                        if((bool)row.Cells[0].Value)marks.Add((string)row.Tag);
                    }
                }
                Check(links.Count==80 && marks.Count>0 && marks.SetEquals(tags),lang+" 139 checkbox state follows item IDs");
                f.CancelButton.PerformClick();
                decimal balance=Ledger.TotalBalance(d,new DateTime(2026,12,31));
                Check(balance==8170,lang+" 139 cancel keeps 8170, actual "+balance);
                var after=BudgetStore.Serialize(d);
                var json=new JavaScriptSerializer();
                SameSnapshot(json.DeserializeObject(before),json.DeserializeObject(after),lang+" 139 budget");
                Check(f.DialogResult==DialogResult.Cancel,lang+" 139 cancelled and all budget values unchanged");
                if(before!=after)Console.WriteLine("INFO Equivalent JSON with different serialized representation in "+lang);
            }
        }
    }
    // Windows uses an owned, native MessageBox outside Application.OpenForms.
    // Only inspect the active window on this test thread and verify its owner.
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,uint command);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window,StringBuilder text,int max);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window,StringBuilder text,int max);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string kind,string text);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool PostMessage(IntPtr window,uint message,IntPtr wParam,IntPtr lParam);
    static bool CloseOwnedWarning(Form editor)
    {
        var dialog=GetActiveWindow();
        const uint GW_OWNER=4,WM_CLOSE=0x10;
        if(dialog==IntPtr.Zero || GetWindow(dialog,GW_OWNER)!=editor.Handle)return false;
        var kind=new StringBuilder(64);var title=new StringBuilder(256);
        GetClassName(dialog,kind,kind.Capacity);GetWindowText(dialog,title,title.Capacity);
        if(kind.ToString()!="#32770" || title.ToString()!=UiText.Get("Please check"))return false;
        string expected=UiText.Get("This planned expense has already been recorded or removed.");
        if(FindWindowEx(dialog,IntPtr.Zero,"Static",expected)==IntPtr.Zero)return false;
        return PostMessage(dialog,WM_CLOSE,IntPtr.Zero,IntPtr.Zero);
    }
    static void StaleEditor(BudgetData d,string folder)
    {
        var store=new BudgetStore(folder);
        var due=DateTime.Now.AddSeconds(5);
        var plan=new PlannedExpense{Id="test20",Description="Auto-20",AccountId="B",CategoryId="c0",Amount=20,AutoRecord=true,DueDate=Ledger.Iso(due),DueTime=Ledger.Clock(due)};
        d.PlannedExpenses.Add(plan);store.Save(d);
        using(var main=new MainForm(store,d,false))
        using(var timer=new Timer{Interval=100})
        {
            main.Show();Application.DoEvents();
            Exception fail=null;
            bool fired=false,warning=false,keys=false;
            timer.Tick+=delegate {
                var dialogs=Application.OpenForms.Cast<Form>().Where(f=>f!=main).ToArray();
                var editor=dialogs.OfType<Editor>().FirstOrDefault();
                try
                {
                    if(DateTime.Now>due.AddSeconds(10))throw new Exception("timed out waiting for stale dialog");
                    if(editor==null)return;
                    if(!keys)
                    {
                        keys=true;
                        var picker=(ComboBox)editor.Controls.Find("PlanAccount",true).Single();
                        Press(picker,'C');Check(Icons.Selected(picker)=="C","144 C selects Cash");
                        Press(picker,'B');Check(Icons.Selected(picker)=="B","144 B selects Bank");
                        Check(editor.CancelButton!=null && editor.AcceptButton!=null && editor.CancelButton!=editor.AcceptButton,"144 editor has independent save and cancel controls");
                        ((NumericUpDown)editor.Controls.Find("PlanAmount",true).Single()).Value=900;
                    }
                    if(main.Data.Entries.Count==0)return;
                    Check(editor.Visible && main.Data.PlannedExpenses.Count==0,"064 automatic posting while the edit dialog remains open");
                    fired=true;
                    timer.Stop();
                    using(var alertTimer=new Timer{Interval=120})
                    {
                        alertTimer.Tick+=delegate {
                            var alert=Application.OpenForms.Cast<Form>().LastOrDefault(x=>x!=main && x!=editor);
                            if(alert==null)
                            {
                                if(Environment.OSVersion.Platform==PlatformID.Win32NT && CloseOwnedWarning(editor))
                                {
                                    warning=true;alertTimer.Stop();return;
                                }
                                if(DateTime.Now>due.AddSeconds(12))
                                {
                                    Console.Error.WriteLine("FAIL No matching stale-plan warning owned by editor");
                                    Environment.Exit(2);
                                }
                                return;
                            }
                            warning=alert.Text==UiText.Get("Please check");
                            alertTimer.Stop();
                            alert.Close();
                        };
                        alertTimer.Start();
                        editor.AcceptButton.PerformClick();
                    }
                    if(!editor.IsDisposed)editor.Close();
                }
                catch(Exception ex)
                {
                    fail=ex;timer.Stop();foreach(var f in dialogs.Reverse())f.Close();
                }
            };
            timer.Start();
            typeof(MainForm).GetMethod("PlannedExpenseEditor",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(main,new object[]{plan});
            timer.Stop();if(fail!=null)throw fail;
            var saved=store.Load();
            Check(warning && fired && saved.Entries.Single().Amount==20 && saved.PlannedExpenses.Count==0 &&
                main.Data.Entries.Single().Amount==20 && Ledger.Balance(saved,"B",due)==9980,"064 stale edit shows warning and cannot reinsert or change debit");
            main.Close();
        }
    }
    [STAThread] public static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        var tmp=Path.Combine(Path.GetTempPath(),"BudgetDesk-extra-"+Guid.NewGuid().ToString("N"));
        try
        {
            ListReview(BudgetStore.ReadBackup(Path.Combine(args[0],"06-Limits.fixture")));
            StaleEditor(BudgetStore.ReadBackup(Path.Combine(args[0],"01-Accounts.fixture")),tmp);
            Console.WriteLine(ok+" final dialog checks passed.");return 0;
        }
        catch(Exception ex){Console.Error.WriteLine("FAIL "+ex);return 1;}
        finally {if(Directory.Exists(tmp))Directory.Delete(tmp,true);}
    }
}
