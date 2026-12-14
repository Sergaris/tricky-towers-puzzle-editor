using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace TrickyTowersPuzzleEditor.Installer
{
    static class Program
    {
        const string SingleInstanceName = @"Local\TrickyTowersPuzzleEditor.Setup.SingleInstance";
        static Mutex _instanceMutex;
        static bool _ownsInstanceMutex;

        public static bool IsAdmin()
        {
            try
            {
                return new WindowsPrincipal(WindowsIdentity.GetCurrent())
                    .IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        /// <summary>Release before UAC elevate so the elevated child can acquire the same mutex.</summary>
        public static void ReleaseSingleInstance()
        {
            if (!_ownsInstanceMutex || _instanceMutex == null) return;
            try { _instanceMutex.ReleaseMutex(); } catch { }
            try { _instanceMutex.Dispose(); } catch { }
            _instanceMutex = null;
            _ownsInstanceMutex = false;
        }

        static bool TryAcquireSingleInstance()
        {
            bool createdNew;
            try
            {
                _instanceMutex = new Mutex(true, SingleInstanceName, out createdNew);
            }
            catch
            {
                createdNew = false;
                _instanceMutex = null;
            }
            if (!createdNew)
            {
                try { if (_instanceMutex != null) _instanceMutex.Dispose(); } catch { }
                _instanceMutex = null;
                _ownsInstanceMutex = false;
                return false;
            }
            _ownsInstanceMutex = true;
            return true;
        }

        static void ShowAlreadyRunning()
        {
            string msg = UiText.T(
                "Уже запущен другой экземпляр Setup (установка или удаление). Дождитесь завершения и повторите.",
                "Another Setup instance is already running (install or uninstall). Wait for it to finish, then try again.");
            string title = UiText.T("Tricky Towers Puzzle Editor — Setup", "Tricky Towers Puzzle Editor — Setup");
            try
            {
                if (Environment.UserInteractive)
                    MessageBox.Show(msg, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch { }
            try { Console.Error.WriteLine(msg); } catch { }
            try { Log.Err(msg); } catch { }
        }

        /// <summary>Same exe, same arguments, elevated (UAC). 1223 = user cancelled.</summary>
        public static int Elevate(string[] args)
        {
            // Drop the mutex so the elevated process can start (parent WaitForExit).
            ReleaseSingleInstance();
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

            if (!TryAcquireSingleInstance())
            {
                ShowAlreadyRunning();
                return 2;
            }

            try
            {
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
            finally
            {
                ReleaseSingleInstance();
            }
        }
    }
}
