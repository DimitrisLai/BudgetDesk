using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace BudgetDesk
{
    internal static class StartupDiagnostics
    {
        private static readonly object Sync = new object();
        private static string logPath;
        private static string stage = "Enter application";

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int MessageBoxW(IntPtr owner, string text, string caption, uint flags);

        internal static void Initialize(string[] args)
        {
            logPath = null;
            string requested = null;
            foreach (string arg in args)
            {
                if (arg.StartsWith("--startup-log=", StringComparison.Ordinal)) requested = arg.Substring(14);
            }
            string defaultFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BudgetDesk", "Logs");
            string name = "startup-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + "-" + Process.GetCurrentProcess().Id + ".txt";
            string[] candidates = { requested, Path.Combine(defaultFolder, name), Path.Combine(Path.GetTempPath(), "BudgetDesk-" + name) };
            foreach (string candidate in candidates)
            {
                if (String.IsNullOrWhiteSpace(candidate)) continue;
                try
                {
                    string full = Path.GetFullPath(candidate);
                    // Reserve live data and lock names for every profile, even through
                    // folder aliases. Never create a directory with a reserved name.
                    if (Array.Exists(full.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                        part => Reserved(part))) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(full));
                    // Never overwrite an existing file passed as a startup log.
                    using (var output = new StreamWriter(new FileStream(full, FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(false)))
                        output.Write("BudgetDesk 2.026.5 Final startup report\r\n" +
                        "UTC: " + DateTime.UtcNow.ToString("o") + "\r\n" +
                        "OS: " + Environment.OSVersion + "\r\n" +
                        "CLR: " + Environment.Version + "\r\n" +
                        "Process: " + (IntPtr.Size == 8 ? "64-bit" : "32-bit") + "\r\n" +
                        "Budget data and account balances are not included.\r\n");
                    logPath = full;
                    if (candidate == candidates[1]) TrimLogs(defaultFolder, full);
                    break;
                }
                catch (Exception) { /* A read-only program folder must not prevent startup. */ }
            }
            Stage("Enter application");
        }

        // A custom log path and the shared temporary directory are never swept.
        internal static void TrimLogs(string folder, string current)
        {
            try
            {
                var files = new DirectoryInfo(folder).GetFiles("startup-*.txt");
                Array.Sort(files, (a, b) => StringComparer.Ordinal.Compare(b.Name, a.Name));
                int keep = 19;
                foreach (var file in files)
                {
                    if (String.Equals(current, file.FullName, StringComparison.OrdinalIgnoreCase) ||
                        !System.Text.RegularExpressions.Regex.IsMatch(file.Name, @"^startup-[0-9]{8}-[0-9]{6}-[0-9]{7}-[0-9]+\.txt$")) continue;
                    try
                    {
                        if ((file.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        using (var reader = file.OpenText())
                        {
                            var prefix = new char[64];
                            string first = new string(prefix, 0, reader.ReadBlock(prefix, 0, prefix.Length));
                            if (!first.StartsWith("BudgetDesk ", StringComparison.Ordinal) || !first.Contains(" Final startup report")) continue;
                        }
                        if (--keep < 0) file.Delete();
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (Exception) { /* Log retention must never prevent startup. */ }
        }

        internal static bool Reserved(string part)
        {
            string name = part.Split(':')[0].TrimEnd(new char[] { ' ', '.' });
            return String.Equals(name, "budget.json", StringComparison.OrdinalIgnoreCase) ||
                String.Equals(name, ".budgetdesk.lock", StringComparison.OrdinalIgnoreCase);
        }
        internal static void Stage(string value)
        {
            stage = value;
            Write(DateTime.UtcNow.ToString("HH:mm:ss.fff") + "  " + value);
        }

        private static void Write(string text)
        {
            try
            {
                lock (Sync)
                {
                    if (logPath != null) File.AppendAllText(logPath, text + "\r\n", new UTF8Encoding(false));
                }
            }
            catch (Exception) { }
        }

        internal static void Fail(Exception error, bool showDialog)
        {
            // Do not persist exception messages, stack traces, inner exceptions or paths.
            string details = "FAILED during: " + stage + "\r\n" + error.GetType().Name + " (0x" + error.HResult.ToString("X8") + ")";
            Write(details);
            try { Console.Error.WriteLine(details); } catch (Exception) { }
            if (!showDialog) return;
            string message = UiText.Get("BudgetDesk could not start or continue.") + "\r\n\r\n" + error.Message +
                "\r\n\r\n" + UiText.Get("Step") + "  " + UiText.Get(stage) +
                (logPath == null ? "" : "\r\n\r\n" + UiText.Get("Diagnostic report") + "\r\n" + logPath +
                "\r\n\r\n" + UiText.Get("Check the report for personal information before sharing it with support."));
            try
            {
                // A native dialog still works when System.Windows.Forms cannot load.
                if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                    MessageBoxW(IntPtr.Zero, message, UiText.Get("BudgetDesk startup error"), 0x00000010 | 0x00010000 | 0x00040000);
            }
            catch (Exception) { }
        }
    }
}
