using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.CompilerServices;

[assembly: AssemblyTitle("BudgetDesk")]
[assembly: AssemblyDescription("Offline personal accounts, recurring payments and daily expenses")]
[assembly: AssemblyCompany("Dimitris L.")]
[assembly: AssemblyProduct("BudgetDesk")]
[assembly: AssemblyInformationalVersion("2.026.5 Final")]
[assembly: AssemblyVersion("2.26.5.0")]
[assembly: AssemblyFileVersion("2.26.5.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.5", FrameworkDisplayName = ".NET Framework 4.5")]

namespace BudgetDesk
{
    internal static class Program
    {
        private static bool uiFailed;

        // Stable versions share Data. Keep demo and release-candidate budgets separate.
        internal static string DefaultFolder(bool demo)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BudgetDesk", demo ? "Demo" : "Data");
        }

        [STAThread]
        private static int Main(string[] args)
        {
            // Keep the entry point independent of WinForms. Run must be JITted
            // inside this try, so a missing UI assembly also produces a report.
            try
            {
                string systemLanguage = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                UiText.Language = systemLanguage == "el" || systemLanguage == "cs" ? systemLanguage : "en";
                StartupDiagnostics.Initialize(args);
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e) {
                    StartupDiagnostics.Fail(e.ExceptionObject as Exception ?? new Exception("Unhandled runtime failure."), false);
                };
                return Run(args);
            }
            catch (Exception ex)
            {
                StartupDiagnostics.Fail(ex, true);
                return 1;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Run(string[] args)
        {
            StartupDiagnostics.Stage("Initialize Windows controls");
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e) {
                uiFailed = true;
                StartupDiagnostics.Fail(e.Exception, true);
                Application.Exit();
            };
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool demo = args.Contains("--demo");
            string customData = args.FirstOrDefault(a => a.StartsWith("--data-dir="));
            string folder = customData != null ? customData.Substring(11) : DefaultFolder(demo);
            StartupDiagnostics.Stage("Acquire budget lock");
            bool acquired;
            string lockName;
            // Framework has TrimEnd(char[]); Mono's runtime also exposes
            // TrimEnd(char), which must never be bound into this Windows build.
            string canonicalFolder = Path.GetFullPath(folder).TrimEnd(new char[] { Path.DirectorySeparatorChar }).ToUpperInvariant();
            using (SHA256 sha = SHA256.Create())
                lockName = "BudgetDesk-" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(canonicalFolder))).Replace("-", "").Substring(0, 24);
            using (Mutex mutex = new Mutex(true, lockName, out acquired))
            {
                if (!acquired) {
                    StartupDiagnostics.Stage("Budget is already open in another process");
                    MessageBox.Show(UiText.Get("Budget Desk is already open. Switch to its existing window."), "Budget Desk"); return 0;
                }
                try
                {
                    FileStream writer;
                    try { writer = BudgetStore.AcquireWriter(folder); }
                    catch (IOException) {
                        MessageBox.Show(UiText.Get("Cannot lock the budget folder. Close other copies of BudgetDesk and check folder access."), "BudgetDesk");
                        return 1;
                    }
                    using (writer)
                    {
                        var store = new BudgetStore(folder);
                        StartupDiagnostics.Stage("Privacy choice");
                        if (!PrivacyConsent.Authorize(store, locked => PrivacyConsent.Ask(store, locked))) return 0;
                        StartupDiagnostics.Stage("Load saved budget");
                        BudgetData data;
                        if (demo && !File.Exists(store.FilePath)) { data = Ledger.Demo(DateTime.Today); store.Save(data); }
                        else
                        {
                            try { data = store.Load(); }
                            catch (Exception ex)
                            {
                                MessageBox.Show(UiText.Get("The budget could not be opened. The original file is unchanged.") + "\n\n" + ex.Message + "\n\n" + UiText.Get("Choose a JSON backup in the next window or cancel to exit. Automatic backups are in the following folder.") + "\n" + Path.Combine(folder, "Backups"), UiText.Get("Budget Desk recovery"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                                using (OpenFileDialog dialog = new OpenFileDialog { Title = UiText.Get("Choose a Budget Desk backup"), Filter = UiText.Get("Budget Desk backup (*.json)|*.json"), InitialDirectory = Path.Combine(folder, "Backups") })
                                {
                                    if (dialog.ShowDialog() != DialogResult.OK) return 1;
                                    data = BudgetStore.ReadBackup(dialog.FileName);
                                    Directory.CreateDirectory(folder);
                                    if (File.Exists(store.FilePath)) File.Copy(store.FilePath, Path.Combine(folder, "unreadable-" + DateTime.UtcNow.Ticks + ".json"));
                                    store.Save(data);
                                }
                            }
                        }
                        StartupDiagnostics.Stage("Build main window");
                        using (MainForm form = new MainForm(store, data, demo, customData != null))
                        {
                            form.Shown += delegate { StartupDiagnostics.Stage("Window shown"); };
                            StartupDiagnostics.Stage("Open main window");
                            Application.Run(form);
                        }
                        StartupDiagnostics.Stage(uiFailed ? "Exit after UI failure" : "Window closed normally");
                        return uiFailed ? 1 : 0;
                    }
                }
                finally { mutex.ReleaseMutex(); }
            }
        }
    }
}
