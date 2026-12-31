using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace BudgetDesk
{
    // A consent decision belongs to this user and directory, never to imported JSON.
    internal static class PrivacyConsent
    {
        private const string Version = "2026-12-31.1";
        internal const string ExportWarning = "This export is readable without Windows protection. Save it in a safe location outside the app folder. Continue?";
        internal static string ReceiptPath(string folder)
        {
            string context = Environment.UserDomainName + "|" + Environment.UserName + "|" +
                Environment.MachineName + "|" + Path.GetFullPath(folder).TrimEnd(new char[] { Path.DirectorySeparatorChar }).ToUpperInvariant();
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                string id = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(context))).Replace("-", "").Substring(0, 24);
                return Path.Combine(folder, ".budgetdesk-consent-" + id + ".txt");
            }
        }

        internal static bool? Previous(string folder)
        {
            string path = ReceiptPath(folder);
            if (!File.Exists(path) || new FileInfo(path).Length > 256) return null;
            var parts = File.ReadAllLines(path);
            DateTime timestamp;
            if (parts.Length != 3 || parts[0] != Version ||
                !DateTime.TryParseExact(parts[2], "o", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out timestamp)) return null;
            if (parts[1] == "Windows") return true;
            if (parts[1] == "JSON") return false;
            return null;
        }

        internal static void Record(string folder, bool protect)
        {
            string path = ReceiptPath(folder);
            string temp = Path.Combine(folder, "choice-" + Ledger.NewId() + ".tmp");
            try
            {
                File.WriteAllLines(temp, new[] { Version, protect ? "Windows" : "JSON", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) });
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                if (Previous(folder) != protect) throw new IOException(UiText.Get("Your choice could not be saved."));
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        internal static bool Authorize(BudgetStore store, Func<bool, bool?> choose)
        {
            bool? decision = Previous(store.Folder);
            bool alreadyProtected = ProfileProtection.HasMarker(store.FilePath);
            if (!decision.HasValue || (alreadyProtected && !decision.Value))
            {
                decision = choose(alreadyProtected);
                if (!decision.HasValue || (alreadyProtected && !decision.Value)) return false;
                Record(store.Folder, decision.Value);
            }
            store.ProtectWrites = decision.Value;
            return true;
        }

        internal static bool ConfirmExport(IWin32Window owner)
        {
            return MessageBox.Show(owner, UiText.Get(ExportWarning), UiText.Get("Privacy"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        internal static bool? Ask(BudgetStore store, bool alreadyProtected)
        {
            bool? decision = null;
            string originalLanguage = UiText.Language;
            try
            {
                using (var f = new Form { Name = "PrivacyConsent", Text = "BudgetDesk", ClientSize = new Size(720, 535),
                    MinimumSize = new Size(620, 480), StartPosition = FormStartPosition.CenterScreen, Padding = new Padding(22),
                    BackColor = Theme.Surface, Font = Theme.Font(10, false), AutoScaleMode = AutoScaleMode.Dpi, MinimizeBox = false })
                {
                    var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Margin = Padding.Empty };
                    foreach (int height in new[] { 48, 0, 44, 44, 51 })
                        layout.RowStyles.Add(new RowStyle(height == 0 ? SizeType.Percent : SizeType.Absolute, height == 0 ? 100 : height));
                    var title = Theme.Label("", 15, true, Theme.Ink);
                    var language = Theme.Combo(); language.Name = "ConsentLanguage";
                    language.Items.AddRange(new object[] { "English", "Ελληνικά", "Čeština" });
                    var header = PaymentMoment.Row(title, language, 138);
                    var notice = new TextBox { Name = "PrivacyNotice", Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, ReadOnly = true,
                        Multiline = true, WordWrap = true, ScrollBars = ScrollBars.Vertical, Font = Theme.Font(10.5f, false),
                        ForeColor = Theme.Ink, BackColor = Theme.Surface, Margin = new Padding(0, 9, 0, 9) };
                    var protect = Theme.Button("", true); protect.Name = "ConsentWindows"; protect.Dock = DockStyle.Fill;
                    var plain = Theme.Button("", false); plain.Name = "ConsentJson"; plain.Dock = DockStyle.Fill;
                    plain.Enabled = !alreadyProtected;
                    var export = Theme.Button("", false); export.Name = "ExportOriginal"; export.Enabled = File.Exists(store.FilePath);
                    var cancel = Theme.Button("", false); cancel.Name = "Decline"; cancel.DialogResult = DialogResult.Cancel;
                    var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
                    actions.Controls.Add(cancel); actions.Controls.Add(export);
                    layout.Controls.Add(header, 0, 0); layout.Controls.Add(notice, 0, 1);
                    layout.Controls.Add(protect, 0, 2); layout.Controls.Add(plain, 0, 3); layout.Controls.Add(actions, 0, 4);
                    f.Controls.Add(layout);
                    f.CancelButton = cancel;
                    language.SelectedIndexChanged += delegate {
                        UiText.Language = new[] { "en", "el", "cs" }[language.SelectedIndex];
                        title.Text = UiText.Get("Your financial data");
                        notice.Text = UiText.Get("BudgetDesk uses your accounts, amounts, payees and imported records locally for reports, scheduled entries and automatic backups. Nothing is sent to us. Startup logs record technical details.") +
                            "\r\n\r\n" + UiText.Get("Windows protection ties new saves and snapshots to this Windows profile. Losing access can make them unreadable. Keep a recent portable JSON export elsewhere. Older app versions cannot read protected files.") +
                            "\r\n\r\n" + UiText.Get("Readable JSON has no app encryption. Existing files, original recovery copies and manual JSON or CSV exports can remain readable. Protect them separately.") +
                            "\r\n\r\n" + UiText.Get("Your choice covers this folder, including imports and automatic entries. Use Privacy to withdraw it. Exit leaves your budget unchanged.");
                        notice.SelectionStart = 0;
                        protect.Text = UiText.Get("I agree — use Windows protection");
                        plain.Text = alreadyProtected ? UiText.Get("This file already uses Windows protection") : UiText.Get("I agree — use readable JSON");
                        export.Text = UiText.Get("Export original JSON"); export.Width = Math.Max(200, export.Text.Length * 10);
                        cancel.Text = UiText.Get("Exit");
                    };
                    language.SelectedIndex = originalLanguage == "el" ? 1 : originalLanguage == "cs" ? 2 : 0;
                    export.Click += delegate {
                        if (!ConfirmExport(f)) return;
                        using (var dialog = new SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = "BudgetDesk-before-update.json" })
                        {
                            if (dialog.ShowDialog(f) != DialogResult.OK) return;
                            try { store.ExportOriginal(dialog.FileName); MessageBox.Show(f, UiText.Get("Backup exported.")); }
                            catch (Exception ex) { MessageBox.Show(f, ex.Message, UiText.Get("Privacy")); }
                        }
                    };
                    protect.Click += delegate { decision = true; f.DialogResult = DialogResult.OK; };
                    plain.Click += delegate { decision = false; f.DialogResult = DialogResult.OK; };
                    f.Shown += delegate { language.Focus(); };
                    return f.ShowDialog() == DialogResult.OK ? decision : null;
                }
            }
            finally { UiText.Language = originalLanguage; }
        }
    }
}
