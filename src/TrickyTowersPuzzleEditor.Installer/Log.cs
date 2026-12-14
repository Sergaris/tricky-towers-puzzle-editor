using System;
using System.IO;

namespace TrickyTowersPuzzleEditor.Installer
{
    static class Log
    {
        static readonly string FilePath = MakePath();
        public static string PathOnDisk { get { return FilePath; } }
        public static event Action<string, string> Line;

        static string MakePath()
        {
            // Milliseconds so concurrent install/uninstall attempts get distinct log files (round-10).
            string name = "TrickyTowersPuzzleEditor-Setup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".log";
            string[] dirs =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrickyTowersPuzzleEditor", "logs"),
                AppContext.BaseDirectory,
                Path.GetTempPath()
            };
            foreach (string dir in dirs)
            {
                try
                {
                    Directory.CreateDirectory(dir);
                    string p = Path.Combine(dir, name);
                    File.AppendAllText(p, "");
                    return p;
                }
                catch { }
            }
            return Path.Combine(Path.GetTempPath(), name);
        }

        static void W(string lvl, string msg)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + " " + lvl + " " + msg;
            try { Console.WriteLine(line); } catch { }
            try { File.AppendAllText(FilePath, line + Environment.NewLine); } catch { }
            try { if (Line != null) Line(lvl.Trim(), line); } catch { }
        }

        public static void Info(string m) { W("INFO ", m); }
        public static void Ok(string m) { W("OK   ", m); }
        public static void Warn(string m) { W("WARN ", m); }
        public static void Err(string m) { W("ERROR", m); }
    }
}
