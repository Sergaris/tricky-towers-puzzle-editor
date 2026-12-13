using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace TrickyTowersPuzzleEditor.Installer
{
    /// <summary>CLI: TrickyTowersPuzzleEditor-Setup install|uninstall|verify [--game DIR] [--yes] [--force-elevate]</summary>
    static class Cli
    {
        public static int Run(string[] args)
        {
            JsonElement manifest = Payload.Manifest().RootElement;
            int appId = manifest.GetProperty("steamAppId").GetInt32();
            string gameExe = manifest.GetProperty("gameExe").GetString();
            string folderName = manifest.GetProperty("gameFolderName").GetString();
            Log.Info("Tricky Towers Puzzle Editor Setup " + manifest.GetProperty("modVersion").GetString()
                + "  (log: " + Log.PathOnDisk + ")");

            string Arg(string name)
            {
                int i = Array.IndexOf(args, name);
                return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
            }

            string cmd = args.FirstOrDefault(a => !a.StartsWith("--") && a != Arg("--game") && a != Arg("--lang"));

            string gameDir = null;
            if (Arg("--game") is string ga)
                gameDir = Steam.ResolveGameDir(ga, gameExe, folderName) ?? ga;
            if (gameDir == null)
            {
                Steam.GameInstall g = Steam.Find(appId, gameExe, folderName);
                if (g == null)
                {
                    Log.Err("Tricky Towers (app " + appId + ") not found in any Steam library. Use --game \"<folder>\".");
                    return Pause(args, 2);
                }
                gameDir = g.Dir;
                Log.Info("Game: " + g.Dir + "  (library " + g.Library + ", Steam buildid " + g.BuildId + ", StateFlags " + g.StateFlags + ")");
            }
            if (!Directory.Exists(gameDir))
            {
                Log.Err("Folder not found: " + gameDir);
                return Pause(args, 2);
            }
            if (!File.Exists(Path.Combine(gameDir, gameExe)))
            {
                Log.Err("No " + gameExe + " in " + gameDir);
                return Pause(args, 2);
            }

            // Elevate only when the game folder is not writable (e.g. Program Files).
            if ((cmd == "install" || cmd == "uninstall")
                && !Program.IsAdmin()
                && (args.Contains("--force-elevate") || !Installer.CanWrite(gameDir)))
            {
                Log.Info("Need administrator rights to write the game folder; requesting elevation…");
                return Program.Elevate(args);
            }

            var inst = new Installer(gameDir, manifest);
            if (cmd == null)
            {
                InstallState st = inst.LoadState();
                Console.WriteLine(st == null
                    ? "\nStatus: not installed"
                    : "\nStatus: installed " + st.ModVersion + " (" + st.InstalledAt + ")");
                Console.Write("[1] Install/Update  [2] Uninstall  [Q] Quit > ");
                cmd = (Console.ReadLine() ?? "").Trim() switch
                {
                    "1" => "install",
                    "2" => "uninstall",
                    _ => "quit"
                };
            }

            try
            {
                switch (cmd)
                {
                    case "install":
                        return Pause(args, inst.Install() ? 0 : 1);
                    case "uninstall":
                        return Pause(args, inst.Uninstall() ? 0 : 1);
                    case "verify":
                        Log.Info("Game folder: " + gameDir);
                        Log.Info("BepInEx present: " + inst.BepInExPresent());
                        Log.Info("Our install state: " + (inst.LoadState() != null ? "yes" : "no"));
                        return Pause(args, 0);
                    case "quit":
                        return 0;
                    default:
                        Log.Err("usage: TrickyTowersPuzzleEditor-Setup [install|uninstall|verify] [--game DIR] [--yes]");
                        return 2;
                }
            }
            catch (UnauthorizedAccessException e)
            {
                Log.Err(e.Message);
                if (!Program.IsAdmin())
                {
                    Log.Info("Retrying elevated…");
                    return Program.Elevate(args);
                }
                return Pause(args, 1);
            }
        }

        static int Pause(string[] args, int code)
        {
            if (!args.Contains("--yes") && !Console.IsInputRedirected)
            {
                Console.WriteLine("Press Enter to exit.");
                Console.ReadLine();
            }
            return code;
        }
    }
}
