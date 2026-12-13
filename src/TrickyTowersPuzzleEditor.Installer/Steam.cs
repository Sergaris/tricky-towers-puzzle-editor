using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TrickyTowersPuzzleEditor.Installer
{
    static class Steam
    {
        public static string SteamRoot()
        {
            if (OperatingSystem.IsWindows())
            {
                foreach (var (hive, key, val) in new (Microsoft.Win32.RegistryKey, string, string)[]
                {
                    (Microsoft.Win32.Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath"),
                    (Microsoft.Win32.Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"),
                    (Microsoft.Win32.Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath"),
                })
                {
                    try
                    {
                        object o = hive.OpenSubKey(key)?.GetValue(val);
                        if (o is string p && Directory.Exists(p))
                            return Path.GetFullPath(p.Replace('/', '\\'));
                    }
                    catch { }
                }
            }
            string def = @"C:\Program Files (x86)\Steam";
            return Directory.Exists(def) ? def : null;
        }

        public static List<string> Libraries(string steamRoot)
        {
            var libs = new List<string>();
            if (steamRoot == null) return libs;
            libs.Add(steamRoot);
            string vdf = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdf))
                libs.AddRange(SteamLogic.ParseLibraryPaths(File.ReadAllText(vdf)));
            return libs.Select(p => p.TrimEnd('\\', '/')).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static Dictionary<string, string> ReadAcf(string acfPath)
        {
            return SteamLogic.ParseAcfFlat(File.ReadAllText(acfPath));
        }

        public record GameInstall(string Library, string Dir, string AcfPath, string BuildId, string StateFlags);

        public static string ResolveGameDir(string picked, string gameExe, string folderName)
        {
            if (string.IsNullOrWhiteSpace(picked)) return null;
            try
            {
                picked = picked.Trim().Trim('"');
                if (File.Exists(picked) && Path.GetFileName(picked).Equals(gameExe, StringComparison.OrdinalIgnoreCase))
                    picked = Path.GetDirectoryName(picked);
                string[] candidates =
                {
                    picked,
                    Path.Combine(picked, folderName),
                    Path.Combine(picked, "common", folderName),
                    Path.Combine(picked, "steamapps", "common", folderName)
                };
                foreach (string c in candidates)
                {
                    if (Directory.Exists(c) && File.Exists(Path.Combine(c, gameExe)))
                        return Path.GetFullPath(c);
                }
            }
            catch { }
            return null;
        }

        static IEnumerable<string> CandidateLibraries()
        {
            foreach (string l in Libraries(SteamRoot())) yield return l;
            DriveInfo[] drives;
            try { drives = DriveInfo.GetDrives(); }
            catch { yield break; }
            foreach (DriveInfo d in drives)
            {
                bool ok;
                try { ok = d.DriveType == DriveType.Fixed && d.IsReady; }
                catch { ok = false; }
                if (!ok) continue;
                foreach (string rel in new[] { "SteamLibrary", "Steam", @"Program Files (x86)\Steam", @"Program Files\Steam", @"Games\Steam", @"Games\SteamLibrary" })
                    yield return Path.Combine(d.RootDirectory.FullName, rel);
            }
        }

        public static GameInstall Find(int appId, string gameExe, string folderName)
        {
            foreach (string lib in CandidateLibraries().Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string acf = Path.Combine(lib, "steamapps", "appmanifest_" + appId + ".acf");
                try { if (!File.Exists(acf)) continue; }
                catch { continue; }
                Dictionary<string, string> a = ReadAcf(acf);
                string installdir = a.ContainsKey("installdir") ? a["installdir"] : folderName;
                string dir = Path.Combine(lib, "steamapps", "common", installdir);
                if (Directory.Exists(dir) && File.Exists(Path.Combine(dir, gameExe)))
                {
                    return new GameInstall(
                        lib, dir, acf,
                        a.ContainsKey("buildid") ? a["buildid"] : null,
                        a.ContainsKey("StateFlags") ? a["StateFlags"] : null);
                }
            }
            return null;
        }

        public static string BuildIdFor(string gameDir, int appId)
        {
            try
            {
                string acf = Path.GetFullPath(Path.Combine(gameDir, "..", "..", "appmanifest_" + appId + ".acf"));
                if (!File.Exists(acf)) return null;
                Dictionary<string, string> a = ReadAcf(acf);
                return a.ContainsKey("buildid") ? a["buildid"] : null;
            }
            catch { return null; }
        }
    }
}
