using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace TrickyTowersPuzzleEditor.Installer
{
    static class Payload
    {
        public static JsonDocument Manifest()
        {
            return JsonDocument.Parse(typeof(Payload).Assembly.GetManifestResourceStream("installer.json"));
        }

        public static string Sha256(string file)
        {
            using (FileStream f = File.OpenRead(file))
            using (SHA256 s = SHA256.Create())
                return Convert.ToHexString(s.ComputeHash(f)).ToLowerInvariant();
        }

        public static string Sha256(byte[] bytes)
        {
            using (SHA256 s = SHA256.Create())
                return Convert.ToHexString(s.ComputeHash(bytes)).ToLowerInvariant();
        }

        public static byte[] Embedded(string name)
        {
            using (Stream s = typeof(Payload).Assembly.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        /// <summary>Embedded → next to exe → download. Always sha256-verified (OTH-LAN approach; avoids truncated embed bug).</summary>
        public static string Obtain(string resourceName, string fileName, string url, string sha256, string workDir)
        {
            string dest = Path.Combine(workDir, fileName);
            var blobs = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            var candidates = new List<(string label, string sha)>();

            byte[] embedded = Embedded(resourceName);
            if (embedded != null)
            {
                blobs["embedded"] = embedded;
                candidates.Add(("embedded", Sha256(embedded)));
            }

            string localPath = Path.Combine(AppContext.BaseDirectory, fileName);
            if (File.Exists(localPath))
            {
                byte[] local = File.ReadAllBytes(localPath);
                blobs["local"] = local;
                candidates.Add(("local", Sha256(local)));
            }

            string early = PayloadLogic.PickFirstMatching(sha256, candidates, out _);
            if (early == null)
            {
                Log.Info(fileName + ": downloading " + url);
                using (HttpClient http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) })
                {
                    byte[] downloaded = http.GetByteArrayAsync(url).GetAwaiter().GetResult();
                    blobs["download"] = downloaded;
                    candidates.Add(("download", Sha256(downloaded)));
                }
            }

            string pick = PayloadLogic.PickFirstMatching(sha256, candidates, out string[] rejected);
            foreach (string r in rejected)
            {
                string actual = blobs.ContainsKey(r) ? Sha256(blobs[r]) : "?";
                Log.Warn(PayloadLogic.MismatchMessage(fileName, r, actual, sha256) + " — falling back");
            }

            if (pick == null)
                throw new InvalidDataException(fileName + ": sha256 mismatch for every source (expected " + sha256 + ")");

            File.WriteAllBytes(dest, blobs[pick]);
            Log.Info(fileName + ": using " + pick + " copy");
            Log.Ok(fileName + ": sha256 verified (" + blobs[pick].Length + " bytes)");
            return dest;
        }
    }
}
