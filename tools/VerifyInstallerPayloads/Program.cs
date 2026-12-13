using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

/// <summary>
/// Post-build check: embedded bepinex.zip must match manifest/installer.json sha256,
/// and the plugin + installer.json resources must be present.
/// Usage: VerifyInstallerPayloads &lt;Setup.dll-or-exe&gt; &lt;installer.json&gt; [source-bepinex.zip]
/// When source zip is given, also compares size + sha256 of the embedded resource to that file.
/// </summary>
static class Program
{
    static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("Usage: VerifyInstallerPayloads <assembly.dll|Setup.exe> <installer.json> [source-bepinex.zip]");
            return 2;
        }
        string asmPath = Path.GetFullPath(args[0]);
        string manifestPath = Path.GetFullPath(args[1]);
        string sourceZip = args.Length >= 3 ? Path.GetFullPath(args[2]) : null;
        if (!File.Exists(asmPath)) { Console.Error.WriteLine("missing assembly: " + asmPath); return 1; }
        if (!File.Exists(manifestPath)) { Console.Error.WriteLine("missing manifest: " + manifestPath); return 1; }

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
        JsonElement bx = doc.RootElement.GetProperty("bepinex");
        string wantBep = bx.GetProperty("sha256").GetString()?.ToLowerInvariant();

        string loadPath = asmPath;
        if (asmPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            string sibling = Path.ChangeExtension(asmPath, ".dll");
            if (File.Exists(sibling)) loadPath = sibling;
            else
            {
                Console.Error.WriteLine(
                    "VerifyInstallerPayloads: pass the managed TrickyTowersPuzzleEditor-Setup.dll (bin/.../win-x64/), not only the single-file exe.");
                return 1;
            }
        }

        Assembly asm = Assembly.LoadFrom(loadPath);
        var names = new HashSet<string>(asm.GetManifestResourceNames() ?? Array.Empty<string>(), StringComparer.Ordinal);
        Console.WriteLine("VerifyInstallerPayloads: " + loadPath);
        Console.WriteLine("  resources: " + string.Join(", ", names));

        int fails = 0;
        fails += Check(asm, names, "bepinex.zip", wantBep, required: true);

        if (!names.Contains("TrickyTowersPuzzleEditor.dll"))
        {
            Console.Error.WriteLine("  TrickyTowersPuzzleEditor.dll: MISSING embedded plugin");
            fails++;
        }
        else
            Console.WriteLine("  TrickyTowersPuzzleEditor.dll: present (" + ResourceLen(asm, "TrickyTowersPuzzleEditor.dll") + " bytes)");

        if (!names.Contains("installer.json"))
        {
            Console.Error.WriteLine("  installer.json: MISSING");
            fails++;
        }
        else
            Console.WriteLine("  installer.json: present");

        if (!names.Contains("THIRD-PARTY-NOTICES.md"))
            Console.WriteLine("  THIRD-PARTY-NOTICES.md: (not embedded — warn)");
        else
            Console.WriteLine("  THIRD-PARTY-NOTICES.md: present (" + ResourceLen(asm, "THIRD-PARTY-NOTICES.md") + " bytes)");

        if (sourceZip != null)
        {
            if (!File.Exists(sourceZip))
            {
                Console.Error.WriteLine("  source zip missing: " + sourceZip);
                fails++;
            }
            else
            {
                byte[] sourceBytes = File.ReadAllBytes(sourceZip);
                string sourceSha = Sha(sourceBytes);
                byte[] emb = Read(asm, "bepinex.zip");
                string embSha = Sha(emb);
                Console.WriteLine("  source zip: size=" + sourceBytes.Length + " sha256=" + sourceSha);
                Console.WriteLine("  embedded:   size=" + emb.Length + " sha256=" + embSha);
                if (sourceBytes.Length != emb.Length || !sourceSha.Equals(embSha, StringComparison.OrdinalIgnoreCase))
                {
                    Console.Error.WriteLine("  bepinex.zip: embedded payload != source zip (truncated/corrupt embed?)");
                    fails++;
                }
                else
                    Console.WriteLine("  bepinex.zip: embedded matches source zip byte-for-byte (via sha256+size)");
            }
        }

        if (fails != 0)
        {
            Console.Error.WriteLine("VerifyInstallerPayloads: " + fails + " failure(s)");
            return 1;
        }
        Console.WriteLine("VerifyInstallerPayloads: OK");
        return 0;
    }

    static int Check(Assembly asm, HashSet<string> names, string resource, string wantSha, bool required)
    {
        if (!names.Contains(resource))
        {
            if (!required) { Console.WriteLine("  " + resource + ": absent"); return 0; }
            Console.Error.WriteLine("  " + resource + ": MISSING (required)");
            return 1;
        }
        byte[] bytes = Read(asm, resource);
        string got = Sha(bytes);
        int len = bytes.Length;
        if (string.IsNullOrEmpty(wantSha))
        {
            Console.Error.WriteLine("  " + resource + ": no expected sha256 in manifest");
            return 1;
        }
        if (!got.Equals(wantSha, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("  " + resource + ": FAIL size=" + len + " sha256=" + got + " expected=" + wantSha);
            return 1;
        }
        Console.WriteLine("  " + resource + ": OK size=" + len + " sha256=" + got);
        return 0;
    }

    static byte[] Read(Assembly asm, string name)
    {
        using Stream s = asm.GetManifestResourceStream(name);
        if (s == null) return Array.Empty<byte>();
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return ms.ToArray();
    }

    static long ResourceLen(Assembly asm, string name) => Read(asm, name).Length;

    static string Sha(byte[] bytes)
    {
        using SHA256 s = SHA256.Create();
        return Convert.ToHexString(s.ComputeHash(bytes)).ToLowerInvariant();
    }
}
