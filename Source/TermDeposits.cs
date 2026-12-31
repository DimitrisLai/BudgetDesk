using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace BudgetDesk
{
    public sealed partial class MainForm
    {
        private const int DepositsPageId = 5;
        private int depositsPageIndex;
        private DateTime depositsAsOf;

        private static Pick AccountOption(Account account)
        {
            string name = Icons.Named(account.Name, account.Icon) + "  (" + account.Currency + ")";
            if (account is TermDeposit) name += " · " + UiText.Get("Term deposit");
            return new Pick(account.Id, name);
        }

        private void DepositsPage()
        {
            depositsAsOf = DateTime.Today;
            var balances = Ledger.Balances(Data, depositsAsOf);
            decimal held = Ledger.TotalInBase(Data, Data.TermDeposits, balances);
            decimal total = held + Ledger.TotalInBase(Data, Data.Accounts, balances);
            TableLayoutPanel layout = PageLayout(78, 50, -1, 38);
            var metrics = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
            for (int i = 0; i < 3; i++) metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            metrics.Controls.Add(Metric(UiText.Get("Regular accounts"), Theme.MoneyText(total - held, Data.BaseCurrency),
                UiText.Get("Balances on the first tab"), false, "RegularAccountsTotal"), 0, 0);
            metrics.Controls.Add(Metric(UiText.Get("Term deposits"), Theme.MoneyText(held, Data.BaseCurrency),
                UiText.Get("Still held in deposits"), false, "TermDepositsTotal"), 1, 0);
            metrics.Controls.Add(Metric(UiText.Get("Grand total"), Theme.MoneyText(total, Data.BaseCurrency),
                UiText.Get("Accounts and term deposits"), true, "DepositsGrandTotal"), 2, 0);
            layout.Controls.Add(metrics, 0, 0);

            Button add = Theme.Button(UiText.Get("+ New deposit"), true);
            Button edit = Theme.Button(UiText.Get("Edit"), false);
            Button delete = Theme.Button(UiText.Get("Delete"), false);
            delete.Name = "DeleteTermDeposit"; delete.ForeColor = Theme.Red;
            Button fund = Theme.Button(UiText.Get("Transfer in"), false);
            Button withdraw = Theme.Button(UiText.Get("Transfer out"), false);
            add.Name = "NewTermDeposit"; edit.Name = "EditTermDeposit";
            fund.Name = "FundTermDeposit"; withdraw.Name = "WithdrawTermDeposit";
            string fullTitle = UiText.Get("Your term deposits");
            var toolbar = Section(fullTitle, "", edit, delete, fund, withdraw, add);
            var heading = toolbar.Controls.OfType<Label>().Single();
            heading.Name = "DepositsHeading";
            var actions = toolbar.Controls.OfType<FlowLayoutPanel>().Single();
            Action fitTitle = delegate {
                int space = toolbar.ClientSize.Width - actions.Width;
                string compact = UiText.Get("Term deposits");
                heading.Text = TextRenderer.MeasureText(fullTitle, heading.Font).Width <= space ? fullTitle :
                    TextRenderer.MeasureText(compact, heading.Font).Width <= space ? compact : "";
            };
            toolbar.SizeChanged += delegate { fitTitle(); };
            actions.SizeChanged += delegate { fitTitle(); };
            fitTitle();
            layout.Controls.Add(toolbar, 0, 1);

            var pager = new PagedGridPanel("TermDepositsPager");
            var grid = pager.Grid;
            Theme.Column(grid, "deposit", UiText.Get("Term deposit"), 36);
            Theme.Column(grid, "balance", UiText.Get("Balance"), 22);
            Theme.Column(grid, "maturity", UiText.Get("Maturity date"), 23);
            Theme.Column(grid, "status", UiText.Get("Status"), 19);
            var rows = new List<GridItem>();
            foreach (TermDeposit deposit in Data.TermDeposits.OrderBy(d => d.Name, UiText.Comparer))
            {
                decimal balance = balances[deposit.Id];
                DateTime maturity = Ledger.Day(deposit.MaturityDate);
                string state = UiText.Get(balance == 0 ? "Empty deposit" : maturity <= depositsAsOf ? "Matured" : "Locked");
                rows.Add(new GridItem(deposit.Id, Icons.Named(deposit.Name, deposit.Icon), Theme.MoneyText(balance, deposit.Currency),
                    maturity.ToString("d MMM yyyy", UiText.Culture), state) {
                    SortKeys = new object[] { deposit.Name, Ledger.ToBase(Data, balance, deposit.Currency), maturity, state },
                    ColorIndex = deposit.ColorIndex });
            }
            pager.SetRows(rows, false);
            pager.PageIndex = depositsPageIndex;
            pager.PageChanged += delegate { depositsPageIndex = pager.PageIndex; };
            layout.Controls.Add(pager, 0, 2);
            refreshPageLayout = pager.Reflow;
            string hint = rows.Count == 0 ? "Create a term deposit and choose its maturity date." :
                "At maturity, record the return transfer when the money reaches your account.";
            layout.Controls.Add(Theme.Label(UiText.Get(hint), 10, false, Theme.Muted), 0, 3);

            Func<TermDeposit> selected = delegate {
                Ledger.Require(grid.CurrentRow != null, "Select a term deposit first.");
                return Data.TermDeposits.First(d => d.Id == (string)grid.CurrentRow.Tag);
            };
            edit.Enabled = delete.Enabled = rows.Count > 0;
            fund.Enabled = withdraw.Enabled = rows.Count > 0 && Data.Accounts.Count > 0;
            add.Click += delegate { DepositEditor(null); };
            edit.Click += delegate { ActionSafely(delegate { DepositEditor(selected()); }); };
            delete.Click += delegate { ActionSafely(delegate { DeleteDeposit(selected(), this); }); };
            grid.CellDoubleClick += delegate(object sender, DataGridViewCellEventArgs e) {
                if (e.RowIndex >= 0) ActionSafely(delegate { DepositEditor(selected()); });
            };
            fund.Click += delegate { ActionSafely(delegate { TransferEditor(selected(), false, null); }); };
            withdraw.Click += delegate { ActionSafely(delegate { TransferEditor(selected(), true, null); }); };
        }

        private static NumericUpDown DepositMoney(string name, decimal value)
        {
            var field = Theme.Money(value);
            field.Name = name; field.Minimum = 0;
            return field;
        }

        private decimal ConvertedEstimate(decimal amount, string from, string to, decimal maximum)
        {
            try
            {
                decimal value = Decimal.Round(amount * Ledger.Rate(Data, from) / Ledger.Rate(Data, to), 2, MidpointRounding.AwayFromZero);
                return value <= maximum ? value : 0;
            }
            catch (OverflowException) { return 0; }
        }

        private bool DeleteDeposit(TermDeposit deposit, Form owner)
        {
            BudgetData snapshot = Data;
            DateTime day = DateTime.Today;
            var preview = BudgetStore.Clone(snapshot);
            Ledger.DeleteTermDeposit(preview, deposit.Id);
            Ledger.Validate(preview);
            int linked = snapshot.Entries.Count - preview.Entries.Count;
            var before = Ledger.Balances(snapshot, day);
            var after = Ledger.Balances(preview, day);
            var lines = new List<string> {
                UiText.Format("Delete “{0}” with a balance of {1}?", deposit.Name, Theme.MoneyText(before[deposit.Id], deposit.Currency)),
                "",
                UiText.Format("Opening balance removed: {0}", Theme.MoneyText(deposit.OpeningBalance, deposit.Currency)),
                UiText.Format("Linked transfers removed: {0}", linked),
                "",
                UiText.Get("Balances today before and after deletion")
            };
            foreach (Account bank in snapshot.Accounts.Where(a => before[a.Id] != after[a.Id]))
                lines.Add(bank.Name + "    " + Theme.MoneyText(before[bank.Id], bank.Currency) + " → " +
                    Theme.MoneyText(after[bank.Id], bank.Currency));
            lines.Add(UiText.Get("Grand total") + "    " + Theme.MoneyText(Ledger.TotalBalance(snapshot, day), snapshot.BaseCurrency)
                + " → " + Theme.MoneyText(Ledger.TotalBalance(preview, day), preview.BaseCurrency));
            using (var f = new Form {
                Name = "DepositDeletionReview", Text = UiText.Get("Delete term deposit"),
                StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false, MinimizeBox = false,
                MinimumSize = new System.Drawing.Size(530, 380), Size = new System.Drawing.Size(650, 435),
                AutoScaleMode = AutoScaleMode.Dpi, BackColor = Theme.Surface, ForeColor = Theme.Ink,
                Font = Theme.Font(10, false), Padding = new Padding(18) })
            {
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
                var details = new TextBox { Name = "DepositDeletionDetails", Dock = DockStyle.Fill,
                    ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = Theme.Canvas,
                    ForeColor = Theme.Ink, TabStop = false, Text = String.Join(Environment.NewLine, lines) };
                layout.Controls.Add(details, 0, 0);
                layout.Controls.Add(Theme.Label(UiText.Get("Use Delete to undo a mistaken record. This removes its entire transfer history. To record a real withdrawal, cancel and use Transfer out."), 10, true, Theme.Ink), 0, 1);
                var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Margin = Padding.Empty };
                var cancel = Theme.Button(UiText.Get("Cancel"), false); cancel.DialogResult = DialogResult.Cancel;
                var remove = Theme.Button(UiText.Get("Delete"), false); remove.Name = "ConfirmDeleteTermDeposit";
                remove.ForeColor = Theme.Red; remove.DialogResult = DialogResult.OK;
                actions.Controls.Add(cancel); actions.Controls.Add(remove);
                layout.Controls.Add(actions, 0, 2); f.Controls.Add(layout);
                f.AcceptButton = cancel; f.CancelButton = cancel; f.Shown += delegate { cancel.Focus(); };
                if (f.ShowDialog(owner) != DialogResult.OK) return false;
            }
            Ledger.Require(Object.ReferenceEquals(snapshot, Data) && DateTime.Today == day,
                "Balances changed. Open the deposit again to review the amounts.");
            Commit(d => Ledger.DeleteTermDeposit(d, deposit.Id));
            return true;
        }

        private void DepositEditor(TermDeposit existing)
        {
            bool creating = existing == null;
            var history = creating ? new List<Entry>() : Data.Entries.Where(e => e.Kind == "Transfer" &&
                (e.AccountId == existing.Id || e.ToAccountId == existing.Id)).ToList();
            var incoming = history.Where(e => e.ToAccountId == existing.Id)
                .OrderBy(e => e.Date, StringComparer.Ordinal).ThenBy(e => e.Time, StringComparer.Ordinal).ToList();
            bool choosePosting = incoming.Count != 0;
            using (var funding = Theme.Combo())
            using (var debitPanel = new Panel { Dock = DockStyle.Fill })
            using (var f = new Editor(UiText.Get(creating ? "New term deposit" : "Edit term deposit"), "", 42))
            {
                f.Hint.Name = "DepositHint";
                var name = Theme.Text(creating ? "" : existing.Name); name.MaxLength = 60; name.Name = "DepositName";
                var currency = Strings(Ledger.Currencies.Where(Data.Rates.ContainsKey), creating ? Data.BaseCurrency : existing.Currency);
                currency.Name = "DepositCurrency"; currency.Enabled = history.Count == 0;
                funding.Name = "DepositFunding";
                if (creating)
                {
                    funding.Items.Add(new Pick("", UiText.Get("Existing deposit balance")));
                    foreach (Account a in Data.Accounts.OrderBy(a => a.Name, UiText.Comparer)) funding.Items.Add(AccountOption(a));
                    Icons.Choose(funding, "");
                }
                else if (choosePosting)
                {
                    // Older budgets have no special "first transfer" marker. Show each posting explicitly.
                    funding.Items.Add(new Pick("", UiText.Get("Opening balance") + " · " +
                        Theme.MoneyText(existing.OpeningBalance, existing.Currency)));
                    foreach (Entry e in incoming)
                    {
                        Account source = Data.Accounts.Single(a => a.Id == e.AccountId);
                        funding.Items.Add(new Pick(e.Id, source.Name + " · " + Theme.MoneyText(e.ReceivedAmount, existing.Currency)
                            + " · " + e.Date + " " + e.Time + " · #" + funding.Items.Count));
                    }
                    Icons.Choose(funding, existing.OpeningBalance == 0 ? incoming[0].Id : "");
                }
                var opening = DatePicker(creating ? DateTime.Today : Ledger.Day(existing.OpeningDate));
                opening.Name = "DepositOpeningDate"; opening.MaxDate = DateTime.Today;
                var maturity = DatePicker(creating ? DateTime.Today.AddYears(1) : Ledger.Day(existing.MaturityDate)); maturity.Name = "DepositMaturity";
                var amount = DepositMoney("DepositOpeningAmount", creating ? 0 : existing.OpeningBalance);
                var debit = DepositMoney("DepositFundingDebit", 0);
                var depositCode = Theme.Label("", 10, true, Theme.Muted);
                var debitCode = Theme.Label("", 10, true, Theme.Muted);
                var debitRow = PaymentMoment.Row(debit, debitCode, 62);
                var noDebit = Theme.Label(UiText.Get("No debit"), 10, true, Theme.Teal);
                debitPanel.Controls.Add(debitRow); debitPanel.Controls.Add(noDebit);
                var icon = Icons.Picker(creating ? "Shield" : existing.Icon);
                Entry posting = null;
                Account bank = null;
                bool updating = false;
                decimal originalCredit = creating ? 0 : existing.OpeningBalance;
                decimal originalBalance = creating ? 0 : Ledger.Balance(Data, existing.Id, DateTime.Today);
                // Balance calculations scan the ledger. Reuse the result while only the amount changes.
                BudgetData checkedData = null;
                DateTime checkedDate = DateTime.MinValue;
                decimal available = 0;
                Action preview = delegate {
                    if (updating) return;
                    string code = Icons.Selected(currency);
                    f.Hint.ForeColor = Theme.Muted;
                    if (bank == null)
                    {
                        f.Hint.Text = UiText.Get(creating ?
                            "No account will be debited. This amount adds to your grand total. If it is already in a regular account, select that account below." :
                            "Correct the opening balance here. Recorded transfers stay unchanged.");
                    }
                    else
                    {
                        DateTime date = posting == null ? opening.Value.Date : Ledger.Day(posting.Date);
                        if (checkedDate != date || !Object.ReferenceEquals(checkedData, Data))
                        {
                            available = Ledger.FundingAvailable(Data, bank.Id, date, posting);
                            checkedData = Data; checkedDate = date;
                        }
                        bool shortfall = debit.Value > available && (posting == null || debit.Value > posting.Amount);
                        f.Hint.ForeColor = shortfall ? Theme.Red : Theme.Muted;
                        f.Hint.Text = UiText.Format("Available on {0} before this transfer: {1}", date.ToString("d MMM yyyy", UiText.Culture),
                            Theme.MoneyText(available, bank.Currency)) + Environment.NewLine +
                            UiText.Get(shortfall ? "Insufficient funds in this account." : creating ?
                                "Saving will transfer money from the selected account." :
                                "Editing this transfer also changes the source account.");
                    }
                    if (!creating)
                        f.Hint.Text += Environment.NewLine + UiText.Get("Balance") + "    " +
                            Theme.MoneyText(originalBalance, existing.Currency) + " → " +
                            Theme.MoneyText(originalBalance + (posting == null || Ledger.Day(posting.Date) <= DateTime.Today
                                ? amount.Value - originalCredit : 0), code);
                };
                Action refresh = delegate {
                    if (updating) return;
                    updating = true;
                    string code = Icons.Selected(currency);
                    depositCode.Text = code; debitCode.Text = bank == null ? "" : bank.Currency;
                    debitRow.Visible = bank != null; noDebit.Visible = bank == null;
                    debit.Enabled = bank != null && bank.Currency != code;
                    // Retain the booked FX debit, including any negotiated rate, when editing.
                    debit.Value = bank == null ? 0 : bank.Currency == code ? amount.Value : posting != null ?
                        posting.Amount : ConvertedEstimate(amount.Value, code, bank.Currency, debit.Maximum);
                    updating = false;
                    preview();
                };
                Action chooseFunding = delegate {
                    if (updating) return;
                    updating = true;
                    checkedData = null;
                    string id = Icons.Selected(funding);
                    if (creating)
                    {
                        bank = Data.Accounts.FirstOrDefault(a => a.Id == id);
                        if (bank != null) Icons.Choose(currency, bank.Currency);
                    }
                    else
                    {
                        posting = incoming.FirstOrDefault(e => e.Id == id);
                        bank = posting == null ? null : Data.Accounts.Single(a => a.Id == posting.AccountId);
                        originalCredit = posting == null ? existing.OpeningBalance : posting.ReceivedAmount;
                        amount.Value = originalCredit;
                    }
                    updating = false;
                    refresh();
                };
                funding.SelectedIndexChanged += delegate {
                    if (updating) return;
                    if (choosePosting && (amount.Value != originalCredit || (posting != null && debit.Value != posting.Amount)) &&
                        MessageBox.Show(f, UiText.Get("Discard the amount change and select another record?"), f.Text,
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question, ConfirmationDefault) != DialogResult.Yes)
                    {
                        updating = true; Icons.Choose(funding, posting == null ? "" : posting.Id); updating = false;
                        return;
                    }
                    chooseFunding();
                };
                currency.SelectedIndexChanged += delegate { refresh(); };
                amount.ValueChanged += delegate {
                    if (posting != null && debit.Enabled) preview(); else refresh();
                };
                debit.ValueChanged += delegate { preview(); };
                opening.ValueChanged += delegate { preview(); };
                chooseFunding();
                f.Field(UiText.Get("Deposit name"), name);
                f.Field(UiText.Get("Icon"), icon);
                var color = f.ColorField(creating ? 0 : existing.ColorIndex);
                if (creating || choosePosting) f.Field(UiText.Get(creating ? "Funding source" : "Record to edit"), funding);
                f.Field(UiText.Get("Currency"), currency);
                f.Field(UiText.Get(choosePosting ? "Amount" : "Opening amount"), PaymentMoment.Row(amount, depositCode, 62));
                if (creating || choosePosting) f.Field(UiText.Get("Debit from account"), debitPanel);
                f.Field(UiText.Get("Starting date"), opening);
                f.Field(UiText.Get("Maturity date"), maturity);
                if (!creating)
                {
                    var delete = f.AuxiliaryButton(UiText.Get("Delete"), delegate {
                        if (DeleteDeposit(existing, f)) f.Close();
                    });
                    delete.Name = "DeleteFromDepositEditor"; delete.ForeColor = Theme.Red;
                }
                f.Finish(delegate {
                    // Commit pending typed input before reading the derived debit (including Enter to save).
                    decimal credit = amount.Value;
                    decimal charge = bank != null && bank.Currency == Icons.Selected(currency) ? credit : debit.Value;
                    Commit(d => {
                        TermDeposit deposit = creating ? new TermDeposit { Id = Ledger.NewId() } : d.TermDeposits.First(t => t.Id == existing.Id);
                        deposit.Name = name.Text.Trim(); deposit.Icon = Icons.Selected(icon); deposit.ColorIndex = color.Index;
                        deposit.Currency = Icons.Selected(currency); deposit.OpeningDate = Ledger.Iso(opening.Value);
                        deposit.MaturityDate = Ledger.Iso(maturity.Value);
                        if (creating) d.TermDeposits.Add(deposit);
                        if (bank == null) deposit.OpeningBalance = credit;
                        else
                        {
                            Account source = d.Accounts.Single(a => a.Id == bank.Id);
                            if (posting == null)
                                Ledger.SaveTransfer(d, null, source, deposit, opening.Value,
                                    opening.Value.Date == DateTime.Today ? Ledger.Clock(DateTime.Now) : null,
                                    charge, credit, deposit.Name, color.Index);
                            else
                                Ledger.SaveTransfer(d, posting.Id, source, deposit, Ledger.Day(posting.Date), posting.Time,
                                    charge, credit, posting.Description, posting.ColorIndex);
                        }
                    });
                });
                f.ShowDialog(this);
            }
        }

        private void TransferEditor(TermDeposit pinned, bool outgoing, Entry existing)
        {
            using (var f = new Editor(UiText.Get(existing == null ? "New transfer" : "Edit transfer"),
                UiText.Get("Enter the amounts actually sent and received. Both balances update together. Transfers are excluded from income and expenses."), 43))
            {
                var from = AccountChoices(existing != null ? existing.AccountId : pinned != null && outgoing ? pinned.Id : "", false, pinned == null || outgoing);
                from.Name = "TransferFrom"; from.Enabled = pinned == null || !outgoing;
                var to = Theme.Combo(); to.Name = "TransferTo"; to.Enabled = pinned == null || outgoing;
                var moment = new PaymentMoment(DateTime.Now, existing == null ? null : existing.Date,
                    existing == null ? null : existing.Time, true, "TransferDate");
                var sent = DepositMoney("TransferSent", existing == null ? 0 : existing.Amount);
                var received = DepositMoney("TransferReceived", existing == null ? 0 : existing.ReceivedAmount);
                var fromCode = Theme.Label("", 10, true, Theme.Muted); var toCode = Theme.Label("", 10, true, Theme.Muted);
                var early = new CheckBox { Name = "ConfirmEarlyWithdrawal", Text = UiText.Get("Confirm early withdrawal"), Dock = DockStyle.Fill };
                var memo = Theme.Text(existing == null ? pinned == null ? "" : pinned.Name : existing.Description);
                Func<Account> source = () => Data.AllAccounts.First(a => a.Id == Icons.Selected(from));
                Func<Account> target = () => Data.AllAccounts.First(a => a.Id == Icons.Selected(to));
                Action updateEarly = delegate {
                    var deposit = source() as TermDeposit;
                    early.Enabled = deposit != null && moment.Value.Date < Ledger.Day(deposit.MaturityDate);
                    early.Checked = early.Enabled && existing != null && existing.AccountId == deposit.Id && existing.Date == Ledger.Iso(moment.Value);
                };
                Action updateAmounts = delegate {
                    if (to.SelectedItem == null) return;
                    string a = source().Currency, b = target().Currency;
                    fromCode.Text = a; toCode.Text = b; received.Enabled = a != b;
                    received.Value = ConvertedEstimate(sent.Value, a, b, received.Maximum);
                };
                Action destinations = delegate {
                    Account a = source(); string preferred = Icons.Selected(to);
                    to.Items.Clear();
                    IEnumerable<Account> choices = a is TermDeposit ? Data.Accounts : Data.AllAccounts;
                    foreach (Account other in choices.Where(x => x.Id != a.Id).OrderBy(x => x.Name, UiText.Comparer))
                        to.Items.Add(AccountOption(other));
                    if (pinned != null && !outgoing) preferred = pinned.Id;
                    Icons.Choose(to, preferred);
                    updateAmounts(); updateEarly();
                };
                destinations();
                if (existing != null) {
                    Icons.Choose(to, existing.ToAccountId); updateAmounts();
                    received.Value = existing.ReceivedAmount;
                }
                from.SelectedIndexChanged += delegate { destinations(); }; to.SelectedIndexChanged += delegate { updateAmounts(); };
                sent.ValueChanged += delegate { updateAmounts(); }; moment.Date.ValueChanged += delegate { updateEarly(); };
                f.Field(UiText.Get("From account"), from); f.Field(UiText.Get("Transfer to"), to);
                f.Field(UiText.Get("Date / time"), moment.Control);
                f.Field(UiText.Get("Amount sent"), PaymentMoment.Row(sent, fromCode, 62));
                f.Field(UiText.Get("Amount received"), PaymentMoment.Row(received, toCode, 62));
                f.Field(UiText.Get("Before maturity"), early);
                f.Field(UiText.Get("Description"), memo);
                var color = f.ColorField(existing != null ? existing.ColorIndex : pinned != null ? pinned.ColorIndex : 0);
                f.Finish(delegate {
                    Ledger.Require(!early.Enabled || early.Checked, "Confirm the early withdrawal before saving.");
                    Commit(d => {
                        var a = d.AllAccounts.First(x => x.Id == Icons.Selected(from));
                        var b = d.AllAccounts.First(x => x.Id == Icons.Selected(to));
                        Ledger.SaveTransfer(d, existing == null ? null : existing.Id, a, b, moment.Value, moment.ClockValue,
                            sent.Value, received.Value, memo.Text.Trim(), color.Index);
                    });
                    if (pageIndex == 1 && existing == null) {
                        selectedMonth = new DateTime(moment.Value.Year, moment.Value.Month, 1);
                        showPlans = allHistory = false; entriesPageIndex = 0;
                        accountFilter = categoryFilter = searchText = ""; kindFilter = "All types";
                        ShowPage(1);
                    }
                });
                f.ShowDialog(this);
            }
        }
    }
}
