using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TrickyTowersPuzzleEditor.Installer
{
    /// <summary>Pure VDF helpers (testable without Windows registry).</summary>
    public static class SteamLogic
    {
        public static List<string> ParseLibraryPaths(string vdfText)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(vdfText)) return list;
            foreach (Match m in Regex.Matches(vdfText, "\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase))
            {
                string p = m.Groups[1].Value.Replace(@"\\", @"\");
                if (!string.IsNullOrEmpty(p)) list.Add(p.TrimEnd('\\', '/'));
            }
            return list;
        }

        public static Dictionary<string, string> ParseAcfFlat(string acfText)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(acfText)) return d;
            foreach (Match m in Regex.Matches(acfText, "^\\s*\"(\\w+)\"\\s+\"([^\"]*)\"", RegexOptions.Multiline))
            {
                if (!d.ContainsKey(m.Groups[1].Value))
                    d[m.Groups[1].Value] = m.Groups[2].Value;
            }
            return d;
        }
    }
}
