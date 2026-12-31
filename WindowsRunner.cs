// Compiled only by Check-Windows.cmd. Requires an interactive Windows desktop.
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;

internal static class WindowsRunner
{
    static readonly string[] suites = {
        "FrameworkCompatibilityTests","StartupSmokeTests","PatchTests","LedgerTests","ReviewTests",
        "SampleTests","FinalTests","FinalUiTests","AccountDeletionTests","AccountLayoutTests",
        "AccountRefreshTests","GoalSplitTests","OrderCategoryTests","QuickEntryTests",
        "Release110Tests","Release120Tests","Release130Tests","ScrollFreeTests","TermDepositTests",
        "UiSmokeTests","YearPlanTests"
    };
    static StreamWriter log;
    static readonly object gate = new object();
    static void Write(string line) { lock(gate) { log.WriteLine(line); Console.WriteLine(line); } }
    static string Hash(string path)
    {
        using (var sha=SHA256.Create())
        using (var input=File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
    }
    static string Q(string value) { return "\"" + value + "\""; }
    static void Run(string file, string arguments)
    {
        var info = new ProcessStartInfo(file, arguments) { UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true };
        using (var child = new Process { StartInfo=info }) {
            DataReceivedEventHandler receive = delegate(object sender, DataReceivedEventArgs e) { if(e.Data!=null) Write(e.Data); };
            child.OutputDataReceived += receive;
            child.ErrorDataReceived += receive;
            child.Start(); child.BeginOutputReadLine(); child.BeginErrorReadLine();
            if (!child.WaitForExit(300000)) { child.Kill(); child.WaitForExit(); throw new TimeoutException(Path.GetFileName(file)); }
            child.WaitForExit();
            if (child.ExitCode != 0) throw new Exception(Path.GetFileName(file)+" exit "+child.ExitCode);
        }
    }
    static void CheckPackage()
    {
        string root=Path.GetFullPath("..").TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
        var seen=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadAllLines("SHA256SUMS.txt")) {
            string path=Path.GetFullPath(Path.Combine(root,line.Substring(66).Replace('/',Path.DirectorySeparatorChar)));
            if (!path.StartsWith(root,StringComparison.OrdinalIgnoreCase) || !seen.Add(path) ||
                Hash(path)!=line.Substring(0,64)) throw new InvalidDataException("Package mismatch: "+Path.GetFileName(path));
        }
        foreach(string dir in new[]{"Source","Tests","TestData"})
            foreach(var file in Directory.GetFiles(dir)) if (!seen.Contains(Path.GetFullPath(file)))
                throw new InvalidDataException("Unexpected file: "+Path.GetFileName(file));
        if(!seen.Contains(Path.GetFullPath(Path.Combine("..","BudgetDesk.exe"))) || !seen.Contains(Path.GetFullPath(Path.Combine("..","BudgetDesk.exe.config"))))
            throw new InvalidDataException("Missing executable or configuration in manifest.");
        Write("Verified manifest files: "+seen.Count);
    }
    [STAThread] static int Main(string[] args)
    {
        if(args.Length!=3 || !File.Exists(args[0]) || (args[2]!="packaged" && args[2]!="rebuilt")) return 2;
        bool rebuilt=args[2]=="rebuilt";
        string target=Path.GetFullPath(rebuilt ? "BudgetDesk.rebuilt.exe" : Path.Combine("..","BudgetDesk.exe"));
        string result=rebuilt ? "Windows-rebuilt-results.txt" : "Windows-results.txt";
        string id=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N");
        try {
            if(File.Exists(result)) File.Move(result,Path.GetFileNameWithoutExtension(result)+"-"+id+".txt");
            using(log=new StreamWriter(new FileStream(result,FileMode.CreateNew,FileAccess.Write,FileShare.Read),new UTF8Encoding(true))) {
                log.AutoFlush=true;
                try {
                    Write("BudgetDesk 2.026.5 Final  |  "+args[2]+"  |  run "+id);
                    Write("UTC "+DateTime.UtcNow.ToString("o")+"  |  OS "+Environment.OSVersion+"  |  CLR "+Environment.Version);
                    Write("Windows build "+Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuildNumber","unknown"));
                    Write("Framework Release "+Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full","Release","unknown"));
                    Write("Locale "+CultureInfo.CurrentCulture.Name+"  |  UI "+CultureInfo.CurrentUICulture.Name+"  |  x64 OS "+Environment.Is64BitOperatingSystem);
                    using(var g=Graphics.FromHwnd(IntPtr.Zero)) Write("Desktop DPI visible to test host "+g.DpiX+" x "+g.DpiY);
                    Write("Compiler "+FileVersionInfo.GetVersionInfo(args[0]).FileVersion);
                    Write("Expected suites ("+suites.Length+"): "+String.Join(", ",suites));
                    Write("EXE SHA256 "+Hash(target)); Write("Manifest SHA256 "+Hash("SHA256SUMS.txt"));
                    CheckPackage();
                    if(rebuilt && Hash(target+".config")!=Hash(Path.Combine("..","BudgetDesk.exe.config"))) throw new Exception("Rebuilt configuration mismatch.");
                    string image=Hash(target);
                    if(!Directory.GetFiles("Tests","*.cs").Select(x=>Path.GetFileNameWithoutExtension(x)).OrderBy(x=>x).SequenceEqual(suites.OrderBy(x=>x)))
                        throw new Exception("Suite inventory changed.");
                    foreach (string name in suites) {
                        bool actual=name=="StartupSmokeTests" || name=="FrameworkCompatibilityTests";
                        Write("["+name+"] "+(actual ? "Target EXE" : "Compiled source and test data"));
                        string binary=Path.Combine(args[1],name+".exe");
                        Run(args[0],"/nologo /target:exe /platform:anycpu /optimize+ /langversion:5 /codepage:65001 /main:"+name+" /out:"+Q(binary)+
                            @" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Security.dll /reference:System.Web.Extensions.dll /reference:System.Windows.Forms.dll /reference:System.Xml.dll Source\*.cs Tests\"+name+".cs");
                        string input="";
                        if(actual) input=Q(target);
                        if(name=="FrameworkCompatibilityTests" && rebuilt) input+=" --rebuilt "+image;
                        if(name=="SampleTests" || name=="FinalTests" || name=="FinalUiTests" || name=="PatchTests") input=Q(Path.GetFullPath("TestData"));
                        if(actual && Hash(target)!=image) throw new Exception("The target executable changed during the run.");
                        Run(binary,input);
                        Write("SUITE PASS "+name);
                    }
                    if(Hash(target)!=image) throw new Exception("The target executable changed.");
                    CheckPackage();
                    Write("PASS - All "+suites.Length+" suites completed successfully ("+args[2]+"). UTC "+DateTime.UtcNow.ToString("o"));
                    return 0;
                } catch(Exception e) { Write("FAIL - "+e.Message); return 1; }
            }
        } catch(Exception e) { Console.Error.WriteLine("Unable to run Windows checks: "+e.Message); return 1; }
    }
}
