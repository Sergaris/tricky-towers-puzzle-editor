using System;
using System.Globalization;
using System.IO;
using TrickyTowersPuzzleEditor.Layouts;
using TrickyTowersPuzzleEditor.Logic;

namespace TrickyTowersPuzzleEditor.LocalScore
{
    /// <summary>
    /// Plugin IO for the local mod scoreboard. Pure ranking/JSON lives in Logic.LocalScoreboard.
    /// File: BepInEx/config/sergaris.trickytowers.puzzleeditor.scores.json (atomic write).
    /// </summary>
    internal static class LocalScoreStore
    {
        public const string FileName = "sergaris.trickytowers.puzzleeditor.scores.json";

        private static LocalScoreboardDocument _cache;
        private static bool _loaded;

        public static string FilePath
        {
            get
            {
                try
                {
                    return Path.Combine(PathsCompat.ConfigPath, FileName);
                }
                catch
                {
                    return FileName;
                }
            }
        }

        public static LocalScoreboardDocument Get()
        {
            if (_loaded && _cache != null) return _cache;
            _cache = LoadOrFresh();
            _loaded = true;
            return _cache;
        }

        public static void Invalidate()
        {
            _loaded = false;
            _cache = null;
        }

        public static LocalScoreEntry RecordRun(
            float score,
            int level,
            int obstaclesPlaced,
            float maxAbsX,
            bool lowerPlacement,
            float fallFactor,
            int everyN,
            int cap,
            string modVersion)
        {
            LocalScoreboardDocument doc = Get();
            float prevBest = LocalScoreboard.BestScore(doc);
            var entry = new LocalScoreEntry
            {
                Score = score,
                WhenLocal = DateTime.Now.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
                Level = level,
                ObstaclesPlaced = obstaclesPlaced,
                MaxAbsX = maxAbsX,
                LowerPlacement = lowerPlacement,
                FallSpeedFactor = fallFactor,
                ExtraEveryN = everyN,
                MaxObstacles = cap,
                ModVersion = modVersion ?? PluginInfo.Version
            };
            LocalScoreboard.AddRun(doc, entry);
            TrySave(doc);
            return entry;
        }

        public static bool WasNewBest(LocalScoreEntry entry, float previousBest)
        {
            if (entry == null) return false;
            return entry.Score > previousBest + 0.01f;
        }

        public static float PeekBestBeforeRecord()
        {
            return LocalScoreboard.BestScore(Get());
        }

        private static LocalScoreboardDocument LoadOrFresh()
        {
            string path = FilePath;
            try
            {
                if (!File.Exists(path))
                    return LocalScoreboard.Empty();
                string json = File.ReadAllText(path);
                string err;
                LocalScoreboardDocument doc = LocalScoreboard.TryDeserialize(json, out err);
                if (doc != null) return doc;
                BackupCorrupt(path, err);
                return LocalScoreboard.Empty();
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[local-lb] load failed: " + e.Message + " — starting fresh");
                try { BackupCorrupt(path, e.Message); } catch { }
                return LocalScoreboard.Empty();
            }
        }

        private static void BackupCorrupt(string path, string reason)
        {
            try
            {
                if (!File.Exists(path)) return;
                string bak = path + ".corrupt-" + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
                File.Copy(path, bak, true);
                Plugin.Log.LogWarning("[local-lb] corrupt/missing parse (" + reason + "); backed up to " + bak);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[local-lb] backup failed: " + e.Message);
            }
        }

        private static void TrySave(LocalScoreboardDocument doc)
        {
            string path = FilePath;
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                string json = LocalScoreboard.Serialize(doc);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(path))
                {
                    // Atomic replace: delete then move (Mono/.NET 3.5 friendly).
                    string bak = path + ".bak";
                    try { if (File.Exists(bak)) File.Delete(bak); } catch { }
                    try { File.Replace(tmp, path, bak); }
                    catch
                    {
                        File.Delete(path);
                        File.Move(tmp, path);
                    }
                    try { if (File.Exists(bak)) File.Delete(bak); } catch { }
                }
                else
                {
                    File.Move(tmp, path);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[local-lb] save failed (non-fatal): " + e.Message);
            }
        }
    }
}
