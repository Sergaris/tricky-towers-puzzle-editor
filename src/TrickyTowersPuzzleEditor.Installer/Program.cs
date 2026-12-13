using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

namespace TrickyTowersPuzzleEditor.Installer
{
    static class Program
    {
        public static bool IsAdmin()
        {
            try
            {
                return new WindowsPrincipal(WindowsIdentity.GetCurrent())
                    .IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        /// <summary>Same exe, same arguments, elevated (UAC). 1223 = user cancelled.</summary>
        public static int Elevate(string[] args)
        {
            try
            {
                var psi = new ProcessStartInfo(Environment.ProcessPath, string.Join(" ", args.Select(Quote)))
                {
                    UseShellExecute = true,
                    Verb = "runas"
                };
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit();
                    return p.ExitCode;
                }
            }
            catch (Win32Exception e) when (e.NativeErrorCode == 1223)
            {
                return 1223;
            }
        }

        static string Quote(string a)
        {
            if (a.Length > 0 && a.IndexOfAny(new[] { ' ', '"', '\t' }) < 0) return a;
            return "\"" + a.Replace("\"", "\\\"") + (a.EndsWith("\\") ? "\\" : "") + "\"";
        }

        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int pid);

        [STAThread]
        static int Main(string[] args)
        {
            UiText.FromArgs(args);

            // asInvoker by default; elevate only when writing the game folder requires it
            // (CLI probes before install/uninstall; GUI elevates on UnauthorizedAccessException).

            if (args.Length > 0 && (args[0] == "install" || args[0] == "uninstall" || args[0] == "verify"))
            {
                try { AttachConsole(-1); } catch { }
                if (!args.Contains("--yes"))
                    args = args.Append("--yes").ToArray();
                return Cli.Run(args);
            }

            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += (_, e) => MainForm.Crash(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, e) => MainForm.Crash(e.ExceptionObject as Exception);
            var form = new MainForm(args);
            Application.Run(form);
            return form.ExitCode;
        }
    }
}
