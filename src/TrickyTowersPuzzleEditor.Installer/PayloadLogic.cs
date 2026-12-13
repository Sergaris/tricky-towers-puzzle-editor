using System;
using System.Collections.Generic;

namespace TrickyTowersPuzzleEditor.Installer
{
    /// <summary>
    /// Pure helpers for installer payload obtain (same approach as OTH-LAN PayloadLogic).
    /// </summary>
    public static class PayloadLogic
    {
        public static bool HashEquals(string actual, string expected)
        {
            if (string.IsNullOrEmpty(actual) || string.IsNullOrEmpty(expected)) return false;
            return actual.Equals(expected, StringComparison.OrdinalIgnoreCase);
        }

        public static string PickFirstMatching(
            string expectedSha,
            IReadOnlyList<(string label, string sha)> candidates,
            out string[] rejected)
        {
            var bad = new List<string>();
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    string label = candidates[i].label;
                    string sha = candidates[i].sha;
                    if (sha == null) continue;
                    if (HashEquals(sha, expectedSha))
                    {
                        rejected = bad.ToArray();
                        return label;
                    }
                    bad.Add(label);
                }
            }
            rejected = bad.ToArray();
            return null;
        }

        public static string MismatchMessage(string fileName, string sourceLabel, string actual, string expected)
        {
            return fileName + ": " + sourceLabel + " sha256 " + actual + " != expected " + expected;
        }
    }
}
