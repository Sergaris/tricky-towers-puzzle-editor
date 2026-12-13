using System;
using System.IO;
using TrickyTowersPuzzleEditor.Logic;

namespace TrickyTowersPuzzleEditor.Layouts
{
    /// <summary>
    /// Loads/saves layout JSON under BepInEx/config/TrickyTowersPuzzleEditor/layouts/.
    /// Uses Logic.LayoutJson (schema matches SPEC); never throws to callers — logs and returns null/false.
    /// </summary>
    internal static class LayoutStore
    {
        public static string LayoutsDirectory
        {
            get
            {
                string config = PathsCompat.ConfigPath;
                return Path.Combine(Path.Combine(config, "TrickyTowersPuzzleEditor"), "layouts");
            }
        }

        public static string PathFor(string layoutName)
        {
            string safe = SanitizeName(layoutName);
            return Path.Combine(LayoutsDirectory, safe + ".json");
        }

        public static LayoutDocument TryLoad(string layoutName, out string error)
        {
            bool unused;
            return TryLoad(layoutName, out error, out unused);
        }

        public static LayoutDocument TryLoad(string layoutName, out string error, out bool missingFile)
        {
            error = null;
            missingFile = false;
            try
            {
                string path = PathFor(layoutName);
                if (!File.Exists(path))
                {
                    missingFile = true;
                    error = "Layout file not found: " + path;
                    return null;
                }
                string json = File.ReadAllText(path);
                return LayoutJson.Deserialize(json);
            }
            catch (Exception e)
            {
                error = e.Message;
                Plugin.Log.LogWarning("[layouts] load failed: " + e.Message);
                return null;
            }
        }

        public static bool TrySave(string layoutName, LayoutDocument doc, out string error)
        {
            error = null;
            try
            {
                Directory.CreateDirectory(LayoutsDirectory);
                string path = PathFor(layoutName);
                string json = LayoutJson.Serialize(doc);
                File.WriteAllText(path, json);
                Plugin.Log.LogInfo("[layouts] saved " + path);
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                Plugin.Log.LogWarning("[layouts] save failed: " + e.Message);
                return false;
            }
        }

        public static string SanitizeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "default";
            var chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                char c = chars[i];
                if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.'))
                    chars[i] = '_';
            }
            return new string(chars);
        }
    }

    /// <summary>BepInEx Paths.ConfigPath with a safe fallback.</summary>
    internal static class PathsCompat
    {
        public static string ConfigPath
        {
            get
            {
                try
                {
                    return BepInEx.Paths.ConfigPath;
                }
                catch
                {
                    return Path.Combine("BepInEx", "config");
                }
            }
        }
    }
}
