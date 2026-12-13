using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;

namespace TrickyTowersPuzzleEditor.Installer
{
    /// <summary>Optional hooks so Install/Uninstall can be exercised in unit tests without WinForms embeds.</summary>
    public sealed class InstallPayload
    {
        public Func<string, byte[]> GetEmbedded;
        public Func<JsonElement, string, string> GetBepinexZipPath;
    }

    public class Installer
    {
        readonly string _game;
        readonly JsonElement _m;
        readonly Func<bool> _gameRunning;
        readonly InstallPayload _payload;

        string StateDirName
        {
            get
            {
                if (_m.TryGetProperty("stateDirName", out JsonElement s) && s.GetString() is string n && n.Length > 0)
                    return n;
                return "TrickyTowersPuzzleEditor";
            }
        }

        string StateDir { get { return Path.Combine(_game, StateDirName); } }
        string StatePath { get { return Path.Combine(StateDir, "install-state.json"); } }

        public static readonly string[] BepInExTopLevel =
        {
            "BepInEx", "winhttp.dll", "doorstop_config.ini", ".doorstop_version", "changelog.txt"
        };

        /// <summary>Test hook: invoked with relative path before each planned write. May throw to simulate partial failure.</summary>
        public Action<string> BeforeWriteFile { get; set; }

        public Installer(string gameDir, JsonElement manifest, Func<bool> gameRunning = null, InstallPayload payload = null)
        {
            _game = gameDir;
            _m = manifest;
            _gameRunning = gameRunning ?? (() => Process.GetProcessesByName("TrickyTowers").Any());
            _payload = payload;
        }

        public string GameDir { get { return _game; } }

        public bool GameRunning() { return _gameRunning(); }

        /// <summary>True when a usable BepInEx folder exists (not a lone winhttp.dll / broken doorstop).</summary>
        public bool BepInExPresent()
        {
            return InstallOps.ProbeBepInEx(_game).KeepExisting;
        }

        public InstallOps.BepProbe ProbeBepInEx()
        {
            return InstallOps.ProbeBepInEx(_game);
        }

        public InstallState LoadState()
        {
            if (!File.Exists(StatePath)) return null;
            return JsonSerializer.Deserialize<InstallState>(File.ReadAllText(StatePath));
        }

        public static bool CanWrite(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string t = Path.Combine(dir, ".ttpe-write-test-" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(t, "x");
                File.Delete(t);
                return true;
            }
            catch
            {
                return false;
            }
        }

        byte[] EmbeddedOrThrow(string name)
        {
            byte[] bytes = _payload?.GetEmbedded != null
                ? _payload.GetEmbedded(name)
                : Payload.Embedded(name);
            return bytes;
        }

        string ObtainBepinexZip(JsonElement bx, string workDir)
        {
            if (_payload?.GetBepinexZipPath != null)
                return _payload.GetBepinexZipPath(bx, workDir);
            return Payload.Obtain(
                "bepinex.zip",
                bx.GetProperty("zip").GetString(),
                bx.GetProperty("url").GetString(),
                bx.GetProperty("sha256").GetString(),
                workDir);
        }

        public bool Install(Action<int, string> progress = null)
        {
            void P(int pct, string what)
            {
                try { if (progress != null) progress(pct, what); } catch { }
            }

            P(2, UiText.T("Проверка", "Checking"));
            if (GameRunning())
            {
                Log.Err(UiText.T("Сначала закройте игру (Tricky Towers).", "Close the game (Tricky Towers) first."));
                return false;
            }

            if (!CanWrite(_game))
                throw new UnauthorizedAccessException("No write access to game folder: " + _game);

            P(10, UiText.T("Подготовка файлов", "Preparing files"));
            JsonElement bx = _m.GetProperty("bepinex");
            string work = Directory.CreateTempSubdirectory("ttpe-").FullName;

            // Load previous state BEFORE keepBep — Setup-owned BepInEx must be refreshed on update.
            InstallState previous = LoadState();

            InstallOps.BepProbe probe = InstallOps.ProbeBepInEx(_game);
            Log.Info(probe.Message);
            if (probe.Presence == InstallOps.BepPresence.PresentX64)
                Log.Warn(probe.Message);
            if (probe.Presence == InstallOps.BepPresence.WinHttpOnly)
                Log.Warn(probe.Message);
            if (probe.Presence == InstallOps.BepPresence.PresentBroken)
                Log.Warn(probe.Message);

            bool keepBep = InstallOps.ShouldKeepExistingBepInEx(probe.KeepExisting, previous);
            if (probe.KeepExisting && previous != null && !previous.KeptExistingBepInEx)
            {
                Log.Info("BepInEx was installed by this Setup previously — refreshing full pack in place (not treating as foreign).");
            }

            string bepZip = null;
            if (!keepBep)
                bepZip = ObtainBepinexZip(bx, work);

            byte[] pluginDll = EmbeddedOrThrow("TrickyTowersPuzzleEditor.dll");
            if (pluginDll == null || pluginDll.Length == 0)
                throw new InvalidOperationException("plugin not embedded");

            byte[] notices = EmbeddedOrThrow("THIRD-PARTY-NOTICES.md");

            string pluginRel = _m.GetProperty("pluginRelativePath").GetString()
                .Replace('/', Path.DirectorySeparatorChar);
            string noticesRel = Path.Combine(Path.GetDirectoryName(pluginRel) ?? "BepInEx/plugins/TrickyTowersPuzzleEditor",
                "THIRD-PARTY-NOTICES.md");

            // In-place update: reuse prior Created/Replaced + BackupDir so we never wipe user data.
            InstallState st;
            if (previous != null)
            {
                Log.Info("Updating in place (no full uninstall) from " + previous.ModVersion + " → " + _m.GetProperty("modVersion").GetString());
                st = previous;
                st.ModVersion = _m.GetProperty("modVersion").GetString();
                st.BepInExVersion = bx.GetProperty("version").GetString();
                st.BuildId = Steam.BuildIdFor(_game, _m.GetProperty("steamAppId").GetInt32());
                st.InstalledAt = DateTime.Now;
                st.KeptExistingBepInEx = keepBep;
                if (string.IsNullOrEmpty(st.BackupDir) || !Directory.Exists(st.BackupDir))
                {
                    st.BackupDir = Path.Combine(StateDir, "backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                    Directory.CreateDirectory(st.BackupDir);
                }
                st.OwnedDirs = new List<string>();
            }
            else
            {
                st = new InstallState
                {
                    ModVersion = _m.GetProperty("modVersion").GetString(),
                    BepInExVersion = bx.GetProperty("version").GetString(),
                    BuildId = Steam.BuildIdFor(_game, _m.GetProperty("steamAppId").GetInt32()),
                    InstalledAt = DateTime.Now,
                    BackupDir = Path.Combine(StateDir, "backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")),
                    KeptExistingBepInEx = keepBep,
                    OwnedDirs = new List<string>()
                };
                Directory.CreateDirectory(st.BackupDir);
            }

            Directory.CreateDirectory(StateDir);
            Save(st);

            using (ZipArchive za = bepZip != null ? ZipFile.OpenRead(bepZip) : null)
            {
                var plan = new List<(string rel, Action<string> write)>();
                if (za != null)
                {
                    foreach (ZipArchiveEntry e in za.Entries.Where(e => !string.IsNullOrEmpty(e.Name)))
                    {
                        ZipArchiveEntry entry = e;
                        string rel = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                        plan.Add((rel, dst =>
                        {
                            if (BeforeWriteFile != null) BeforeWriteFile(rel);
                            entry.ExtractToFile(dst, true);
                        }));
                    }
                }
                plan.Add((pluginRel, dst =>
                {
                    if (BeforeWriteFile != null) BeforeWriteFile(pluginRel);
                    File.WriteAllBytes(dst, pluginDll);
                }));
                if (notices != null && notices.Length > 0)
                {
                    plan.Add((noticesRel, dst =>
                    {
                        if (BeforeWriteFile != null) BeforeWriteFile(noticesRel);
                        File.WriteAllBytes(dst, notices);
                    }));
                }

                try
                {
                    P(20, UiText.T("Копирование файлов", "Copying files"));
                    InstallOps.ApplyPlan(_game, st, plan, Save, previous);
                    P(90, UiText.T("Копирование файлов", "Copying files"));
                    Log.Ok("Wrote " + plan.Count + " files (" + st.Created.Count + " tracked new, " + st.Replaced.Count + " replaced+backed up)");
                }
                catch (UnauthorizedAccessException)
                {
                    Save(st);
                    throw;
                }
                catch (Exception e)
                {
                    Log.Err("Install failed: " + e.Message + ". Rolling back tracked files.");
                    Save(st);
                    Uninstall();
                    return false;
                }

                Save(st);
                P(100, UiText.T("Готово", "Done"));
                Log.Ok("Installed Tricky Towers Puzzle Editor " + st.ModVersion
                    + (keepBep ? " (plugin only; existing BepInEx kept)." : " with BepInEx " + st.BepInExVersion + "."));
                return true;
            }
        }

        void Save(InstallState st)
        {
            Directory.CreateDirectory(StateDir);
            File.WriteAllText(StatePath, JsonSerializer.Serialize(st, new JsonSerializerOptions { WriteIndented = true }));
        }

        public bool Uninstall(Action<int, string> progress = null)
        {
            void P(int pct, string what)
            {
                try { if (progress != null) progress(pct, what); } catch { }
            }

            P(5, UiText.T("Удаление", "Removing"));
            if (GameRunning())
            {
                Log.Err(UiText.T("Сначала закройте игру (Tricky Towers).", "Close the game (Tricky Towers) first."));
                return false;
            }

            InstallState st = LoadState();
            if (st == null)
            {
                Log.Warn("No install state found; nothing to roll back.");
                return true;
            }

            if (!CanWrite(_game) && !CanWrite(StateDir))
                throw new UnauthorizedAccessException("No write access to game folder: " + _game);

            if (st.OwnedDirs != null && st.OwnedDirs.Count > 0)
                Log.Info("Ignoring legacy OwnedDirs (" + string.Join(", ", st.OwnedDirs) + "); uninstall is file-manifest only.");

            bool ok = InstallOps.UninstallFromState(_game, st, out string err);
            if (!ok && err != null) Log.Err(err);

            if (ok)
            {
                try { Directory.Delete(StateDir, true); }
                catch (Exception e) { Log.Warn("could not remove " + StateDir + ": " + e.Message); }
                Log.Ok("Uninstalled: only files this installer added were removed or restored (user configs/layouts/other mods kept).");
            }
            else
            {
                Log.Err("Rollback incomplete; state kept in " + StatePath + ". Fix the errors and run uninstall again (or Steam > Verify integrity).");
            }
            P(100, UiText.T("Готово", "Done"));
            return ok;
        }
    }
}
