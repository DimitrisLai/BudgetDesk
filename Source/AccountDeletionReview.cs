using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BudgetDesk
{
    internal sealed class AccountDeletionReview : Form
    {
        private readonly Func<BudgetData> current;
        private readonly string accountId;
        private readonly PagedGridPanel pager = new PagedGridPanel("AccountReferences");
        private readonly Label summary = Theme.Label("", 11, true, Theme.Ink);
        private readonly TextBox detail = new TextBox();
        private readonly Button remove = Theme.Button(UiText.Get("Delete account"), false);
        private readonly Action<bool> delete;
        private bool includesRecords;
        private readonly Dictionary<string, GridItem> byKey = new Dictionary<string, GridItem>();
        private readonly Dictionary<string, string> details = new Dictionary<string, string>();
        private BudgetData displayed;

        internal AccountDeletionReview(Func<BudgetData> current, string accountId, Action<bool> delete)
        {
            this.current = current;
            this.accountId = accountId;
            this.delete = delete;
            Name = "AccountDeletionReview";
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MinimumSize = new Size(780, 480);
            Size = new Size(990, 580);
            BackColor = Theme.Surface;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(12) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            Controls.Add(layout);
            summary.Name = "AccountDeletionSummary";
            summary.AutoSize = true;
            summary.Margin = new Padding(0, 0, 0, 8);
            layout.Controls.Add(summary, 0, 0);
            var grid = pager.Grid;
            grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "seen", HeaderText = UiText.Get("Reviewed"),
                Width = 92, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, SortMode = DataGridViewColumnSortMode.Programmatic });
            Theme.Column(grid, "kind", UiText.Get("Type"), 22);
            Theme.Column(grid, "date", UiText.Get("Date / time"), 22);
            Theme.Column(grid, "item", UiText.Get("Description"), 34);
            Theme.Column(grid, "amount", UiText.Get("Amount"), 22);
            Theme.Column(grid, "location", UiText.Get("Where to edit"), 32);
            grid.CellContentClick += delegate(object sender, DataGridViewCellEventArgs e) {
                if (e.ColumnIndex == 0 && e.RowIndex >= 0) Toggle(grid.Rows[e.RowIndex]);
            };
            grid.KeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.KeyCode == Keys.Space && grid.CurrentRow != null) {
                    Toggle(grid.CurrentRow); e.Handled = e.SuppressKeyPress = true;
                }
            };
            pager.PageChanged += delegate { ShowDetail(); };
            grid.CellClick += delegate { ShowDetail(); };
            grid.CurrentCellChanged += delegate { ShowDetail(); };
            layout.Controls.Add(pager, 0, 1);
            detail.Name = "ReferenceDetails";
            detail.AccessibleName = UiText.Get("Details");
            detail.Multiline = true; detail.ReadOnly = true; detail.Dock = DockStyle.Fill;
            detail.ScrollBars = ScrollBars.Vertical; detail.Font = Theme.Font(10, false);
            detail.BackColor = Theme.Canvas; detail.ForeColor = Theme.Ink;
            layout.Controls.Add(detail, 0, 2);
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            var close = Theme.Button(UiText.Get("Close"), false);
            close.DialogResult = DialogResult.Cancel; CancelButton = close; AcceptButton = close;
            remove.Name = "ConfirmAccountDeletion"; remove.ForeColor = Theme.Red;
            remove.AutoSize = true;
            remove.Click += delegate {
                if (current() != displayed)
                {
                    Reload();
                    if (DialogResult == DialogResult.None) summary.Text = UiText.Get("The budget changed. Review the updated list before deleting.") + Environment.NewLine + summary.Text;
                    return;
                }
                try
                {
                    this.delete(includesRecords);
                    DialogResult = DialogResult.OK;
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, UiText.Get("Please check"), MessageBoxButtons.OK, MessageBoxIcon.Information); }
            };
            buttons.Controls.Add(close); buttons.Controls.Add(remove); layout.Controls.Add(buttons, 0, 3);
            Shown += delegate { close.Focus(); };
            Reload();
        }

        private void Toggle(DataGridViewRow row)
        {
            GridItem item;
            if (row.Tag == null || !byKey.TryGetValue((string)row.Tag, out item)) return;
            bool seen = !(bool)item.Cells[0];
            item.Cells[0] = item.SortKeys[0] = row.Cells[0].Value = seen;
        }

        private void ShowDetail()
        {
            string text;
            var row = pager.Grid.CurrentRow;
            detail.Text = row != null && row.Tag != null && details.TryGetValue((string)row.Tag, out text) ? text : "";
        }

        private static string Join(params string[] parts)
        { return String.Join(" · ", parts.Where(p => !String.IsNullOrWhiteSpace(p))); }

        private void Reload()
        {
            displayed = current();
            var account = displayed.Accounts.FirstOrDefault(a => a.Id == accountId);
            if (account == null) { DialogResult = DialogResult.Cancel; return; }
            var links = new AccountReferences(displayed, accountId);
            var accounts = displayed.AllAccounts.ToDictionary(a => a.Id);
            var categories = displayed.Categories.ToDictionary(c => c.Id, c => c.DisplayName);
            Func<string,string> category = id => id != null && categories.ContainsKey(id) ? categories[id] : "";
            var rows = new List<GridItem>();
            var marked = new HashSet<string>(byKey.Values.Where(i => (bool)i.Cells[0]).Select(i => i.Id));
            byKey.Clear(); details.Clear();
            foreach (var e in links.Entries.OrderByDescending(x => x.Date, StringComparer.Ordinal).ThenByDescending(x => x.Time, StringComparer.Ordinal))
            {
                string name = Join(e.Description, e.Payee, category(e.CategoryId));
                string money = Theme.PurchaseText(e.Amount, e.PurchaseCurrency, e.ExchangeRate, accounts[e.AccountId].Currency);
                if (e.Kind == "Transfer")
                {
                    var to = accounts[e.ToAccountId];
                    name = Join(accounts[e.AccountId].Name + " → " + to.Name, name);
                    money += " → " + Theme.MoneyText(e.ReceivedAmount, to.Currency);
                }
                if (Ledger.HasSplits(e)) name = Join(name, String.Join(" + ", e.Splits.Select(s => category(s.CategoryId))));
                Add(rows, "e", e.Id, UiText.Get(e.Kind), e.Date, e.Time, name, money, e.Amount, "Search all history");
            }
            foreach (var b in links.Bills.OrderBy(b => b.Name, UiText.Comparer))
            {
                Add(rows, "b", b.Id, UiText.Get("Recurring payments"), Ledger.Iso(Ledger.DueDate(b)), b.DueTime,
                    Join(b.Name, b.Enabled ? "" : UiText.Get("Paused"), category(b.CategoryId)), Theme.PurchaseText(b.Amount, b.PurchaseCurrency, b.ExchangeRate, account.Currency), b.Amount, "Recurring payments");
            }
            foreach (var p in links.Plans.OrderBy(p => p.DueDate, StringComparer.Ordinal))
            {
                Add(rows, "p", p.Id, UiText.Get("Planned expenses"), p.DueDate, p.DueTime, Join(p.Description, category(p.CategoryId)),
                    Theme.PurchaseText(p.Amount, p.PurchaseCurrency, p.ExchangeRate, account.Currency), p.Amount, "Future / planned");
            }
            foreach (var t in links.Templates.OrderBy(t => t.Name, UiText.Comparer))
            {
                string code = t.PurchaseCurrency ?? account.Currency;
                Add(rows, "t", t.Id, UiText.Get("Templates"), null, null, Join(t.Name, UiText.Get(t.Kind), t.Description, t.Payee, category(t.CategoryId)),
                    t.Amount.HasValue ? Theme.MoneyText(t.Amount.Value,code) : UiText.Get("Amount entered on use"),
                    t.Amount, "Templates");
            }
            foreach (var p in links.Defaults.OrderBy(p => p.Name, UiText.Comparer))
                Add(rows, "d", p.Id, UiText.Get("Optional default"), null, null, p.Name, "", null, "Payees");
            foreach (var row in rows)
            {
                row.Cells[0] = row.SortKeys[0] = marked.Contains(row.Id);
                byKey.Add(row.Id, row);
            }
            Text = UiText.Get("Delete account") + " · " + account.Name;
            includesRecords = links.BlockingCount > 0;
            string opening = Theme.MoneyText(account.OpeningBalance, account.Currency);
            string header = includesRecords
                ? UiText.Format("Delete {0}, its opening balance of {1} and all {2} linked records?", account.Name, opening, links.BlockingCount)
                : UiText.Format("Delete {0} and its opening balance of {1}?", account.Name, opening);
            if (links.Entries.Any(e => e.Kind == "Transfer")) header += " " + UiText.Get("Removing transfers also reverses their effect on the other accounts.");
            if (links.Defaults.Count > 0) header += " " + UiText.Format("Payee defaults cleared on deletion: {0}.", links.Defaults.Count);
            if (rows.Count > 0) header += Environment.NewLine + UiText.Get("Select a row for details. Checkboxes only mark what you have reviewed.");
            string problem = includesRecords ? Ledger.DepositBalanceError(displayed, accountId) : null;
            summary.Text = problem == null ? header : header + Environment.NewLine + problem;
            remove.Text = UiText.Get(includesRecords ? "Delete account and all linked records" : "Delete account");
            remove.Enabled = problem == null;
            pager.SetRows(rows, false);
            ShowDetail();
        }

        private void Add(List<GridItem> rows, string prefix, string id, string kind, string date, string time,
            string name, string money, decimal? amount, string location)
        {
            string key = prefix + ":" + id;
            string when = date == null ? "—" : Ledger.DateLabel(date, time);
            string tab = location == "Recurring payments" ? "Accounts & bills" : "Daily expenses";
            string path = UiText.Get(tab) + " → " + UiText.Get(location);
            rows.Add(new GridItem(key, false, kind, when, String.IsNullOrWhiteSpace(name) ? "—" : name, money, path) {
                SortKeys = new object[] { false, kind, date == null ? DateTime.MinValue : Ledger.Moment(date,time), name, amount, path }
            });
            string action = UiText.Get("Delete");
            if (location == "Recurring payments") action = UiText.Get("Open the payment card") + " → " + UiText.Get("Delete schedule");
            if (location == "Payees") action = UiText.Get("Edit") + " → " + UiText.Get("Default account");
            details.Add(key, Join(kind, when, name, money) + Environment.NewLine +
                UiText.Get("Where to edit") + ": " + path + " → " + action + "    ·    ID: " + id);
        }
    }
}
