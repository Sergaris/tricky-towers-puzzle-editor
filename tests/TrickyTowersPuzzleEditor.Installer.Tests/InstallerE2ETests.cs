using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using TrickyTowersPuzzleEditor.Installer;
using Xunit;

namespace TrickyTowersPuzzleEditor.Installer.Tests
{
    /// <summary>End-to-end via real Installer.Install/Uninstall (not ApplyPlan alone).</summary>
    public class InstallerE2ETests : IDisposable
    {
        readonly string _root;
        readonly string _bepZip;
        readonly byte[] _pluginV1;
        readonly byte[] _pluginV2;
        readonly byte[] _notices;
        readonly JsonElement _manifest;

        public InstallerE2ETests()
        {
            _root = Path.Combine(Path.GetTempPath(), "ttpe-e2e-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _bepZip = Path.Combine(_root, "BepInEx_win_x86_fake.zip");
            WriteFakeBepinexZip(_bepZip);
            _pluginV1 = Encoding.UTF8.GetBytes("plugin-v1");
            _pluginV2 = Encoding.UTF8.GetBytes("plugin-v2");
            _notices = Encoding.UTF8.GetBytes("THIRD-PARTY notices test");
            _manifest = JsonDocument.Parse(@"{
  ""modVersion"": ""0.1.5"",
  ""steamAppId"": 437920,
  ""gameExe"": ""TrickyTowers.exe"",
  ""gameFolderName"": ""Tricky Towers"",
  ""pluginRelativePath"": ""BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll"",
  ""stateDirName"": ""TrickyTowersPuzzleEditor"",
  ""bepinex"": {
    ""version"": ""5.4.23.6"",
    ""arch"": ""x86"",
    ""zip"": ""BepInEx_win_x86_fake.zip"",
    ""url"": ""https://example.invalid/bep.zip"",
    ""sha256"": ""00""
  }
}").RootElement;
        }

        public void Dispose()
        {
            try { Directory.Delete(_root, true); } catch { }
        }

        InstallPayload Payload(byte[] plugin)
        {
            return new InstallPayload
            {
                GetEmbedded = name =>
                {
                    if (name == "TrickyTowersPuzzleEditor.dll") return plugin;
                    if (name == "THIRD-PARTY-NOTICES.md") return _notices;
                    return null;
                },
                GetBepinexZipPath = (_, work) =>
                {
                    string dest = Path.Combine(work, "bep.zip");
                    File.Copy(_bepZip, dest, true);
                    return dest;
                }
            };
        }

        Installer Make(string game, byte[] plugin = null)
        {
            return new Installer(game, _manifest, gameRunning: () => false, payload: Payload(plugin ?? _pluginV1));
        }

        static void WriteFakeBepinexZip(string path)
        {
            byte[] pe = BuildMinimalPe(InstallOps.PeMachineI386);
            using (var zs = new FileStream(path, FileMode.Create))
            using (var za = new ZipArchive(zs, ZipArchiveMode.Create))
            {
                void Put(string name, byte[] data)
                {
                    using (Stream s = za.CreateEntry(name).Open())
                        s.Write(data, 0, data.Length);
                }
                Put("winhttp.dll", Encoding.UTF8.GetBytes("doorstop-proxy"));
                Put("doorstop_config.ini", Encoding.UTF8.GetBytes("enabled=true"));
                Put(".doorstop_version", Encoding.UTF8.GetBytes("4.4.0"));
                Put("changelog.txt", Encoding.UTF8.GetBytes("fake"));
                Put("BepInEx/core/BepInEx.dll", pe);
                Put("BepInEx/core/0Harmony.dll", Encoding.UTF8.GetBytes("harmony"));
            }
        }

        static byte[] BuildMinimalPe(ushort machine)
        {
            var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true))
            {
                bw.Write((ushort)0x5A4D);
                bw.Write(new byte[0x3A]);
                bw.Write(0x40);
                while (ms.Length < 0x40) bw.Write((byte)0);
                bw.Write(0x00004550);
                bw.Write(machine);
                bw.Write(new byte[64]);
            }
            return ms.ToArray();
        }

        static string Snapshot(string dir)
        {
            if (!Directory.Exists(dir)) return "";
            var lines = new List<string>();
            foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
            {
                string rel = Path.GetRelativePath(dir, f).Replace('\\', '/');
                if (rel.StartsWith("TrickyTowersPuzzleEditor/", StringComparison.Ordinal)) continue; // state dir
                byte[] bytes = File.ReadAllBytes(f);
                lines.Add(rel + "\t" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)));
            }
            return string.Join("\n", lines);
        }

        [Fact]
        public void Install_twice_keeps_winhttp_core_and_plugin()
        {
            string game = Path.Combine(_root, "twice");
            Directory.CreateDirectory(game);
            File.WriteAllText(Path.Combine(game, "TrickyTowers.exe"), "exe");

            Assert.True(Make(game, _pluginV1).Install());
            Assert.True(File.Exists(Path.Combine(game, "winhttp.dll")));
            Assert.True(File.Exists(Path.Combine(game, "BepInEx/core/BepInEx.dll")));
            Assert.Equal("plugin-v1", File.ReadAllText(Path.Combine(game, "BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll")));

            // Reinstall / update — the friend scenario that wiped BepInEx in 0.1.4
            Assert.True(Make(game, _pluginV2).Install());
            Assert.True(File.Exists(Path.Combine(game, "winhttp.dll")), "winhttp.dll must survive reinstall");
            Assert.True(File.Exists(Path.Combine(game, "BepInEx/core/BepInEx.dll")), "core/BepInEx.dll must survive reinstall");
            Assert.True(File.Exists(Path.Combine(game, "BepInEx/core/0Harmony.dll")));
            Assert.Equal("plugin-v2", File.ReadAllText(Path.Combine(game, "BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll")));
            InstallState st = Make(game).LoadState();
            Assert.NotNull(st);
            Assert.False(st.KeptExistingBepInEx);
        }

        [Fact]
        public void Install_update_uninstall_restores_identical_tree()
        {
            string game = Path.Combine(_root, "cycle");
            Directory.CreateDirectory(game);
            File.WriteAllText(Path.Combine(game, "TrickyTowers.exe"), "exe");
            string before = Snapshot(game);

            var inst = Make(game, _pluginV1);
            Assert.True(inst.Install());
            Assert.True(Make(game, _pluginV2).Install());
            Assert.True(Make(game).Uninstall());

            Assert.Equal(before, Snapshot(game));
            Assert.Null(Make(game).LoadState());
        }

        [Fact]
        public void Preexisting_BepInEx_kept_across_update_and_user_files_survive()
        {
            string game = Path.Combine(_root, "preexist");
            Directory.CreateDirectory(game);
            File.WriteAllText(Path.Combine(game, "TrickyTowers.exe"), "exe");
            // Foreign BepInEx (x86 PE + doorstop)
            byte[] pe = BuildMinimalPe(InstallOps.PeMachineI386);
            string core = Path.Combine(game, "BepInEx/core/BepInEx.dll");
            Directory.CreateDirectory(Path.GetDirectoryName(core));
            File.WriteAllBytes(core, pe);
            File.WriteAllText(Path.Combine(game, "winhttp.dll"), "foreign-doorstop");
            Directory.CreateDirectory(Path.Combine(game, "BepInEx/plugins/Other"));
            Directory.CreateDirectory(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts"));
            File.WriteAllText(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll"), "other-mod");
            File.WriteAllText(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts/mine.json"), "layout-v1");

            Assert.True(Make(game, _pluginV1).Install());
            InstallState st1 = Make(game).LoadState();
            Assert.True(st1.KeptExistingBepInEx);
            Assert.Equal("foreign-doorstop", File.ReadAllText(Path.Combine(game, "winhttp.dll")));
            Assert.True(File.ReadAllBytes(core).SequenceEqual(pe));

            Assert.True(Make(game, _pluginV2).Install());
            Assert.Equal("foreign-doorstop", File.ReadAllText(Path.Combine(game, "winhttp.dll")));
            Assert.True(File.ReadAllBytes(core).SequenceEqual(pe));
            Assert.Equal("other-mod", File.ReadAllText(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll")));
            Assert.Equal("layout-v1", File.ReadAllText(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts/mine.json")));
            Assert.Equal("plugin-v2", File.ReadAllText(Path.Combine(game, "BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll")));

            Assert.True(Make(game).Uninstall());
            Assert.Equal("other-mod", File.ReadAllText(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll")));
            Assert.Equal("layout-v1", File.ReadAllText(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts/mine.json")));
            Assert.Equal("foreign-doorstop", File.ReadAllText(Path.Combine(game, "winhttp.dll")));
            Assert.False(File.Exists(Path.Combine(game, "BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll")));
        }

        [Fact]
        public void Own_install_user_files_survive_reinstall_and_uninstall()
        {
            string game = Path.Combine(_root, "userdata");
            Directory.CreateDirectory(game);
            File.WriteAllText(Path.Combine(game, "TrickyTowers.exe"), "exe");

            Assert.True(Make(game, _pluginV1).Install());
            Directory.CreateDirectory(Path.Combine(game, "BepInEx/plugins/Other"));
            Directory.CreateDirectory(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts"));
            File.WriteAllText(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll"), "other-mod");
            File.WriteAllText(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts/mine.json"), "layout-v1");
            File.WriteAllText(Path.Combine(game, "BepInEx/LogOutput.log"), "log");
            // Local mod leaderboard — user data, must survive update/uninstall like layouts.
            string scoresPath = Path.Combine(game, "BepInEx/config/sergaris.trickytowers.puzzleeditor.scores.json");
            File.WriteAllText(scoresPath, "{\"version\":1,\"entries\":[]}");

            Assert.True(Make(game, _pluginV2).Install());
            Assert.True(File.Exists(Path.Combine(game, "winhttp.dll")));
            Assert.True(File.Exists(Path.Combine(game, "BepInEx/core/BepInEx.dll")));
            Assert.Equal("other-mod", File.ReadAllText(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll")));
            Assert.Equal("layout-v1", File.ReadAllText(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts/mine.json")));
            Assert.Equal("{\"version\":1,\"entries\":[]}", File.ReadAllText(scoresPath));

            Assert.True(Make(game).Uninstall());
            Assert.Equal("other-mod", File.ReadAllText(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll")));
            Assert.Equal("layout-v1", File.ReadAllText(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts/mine.json")));
            Assert.Equal("log", File.ReadAllText(Path.Combine(game, "BepInEx/LogOutput.log")));
            Assert.Equal("{\"version\":1,\"entries\":[]}", File.ReadAllText(scoresPath));
            Assert.False(File.Exists(Path.Combine(game, "winhttp.dll")));
            Assert.False(File.Exists(Path.Combine(game, "BepInEx/core/BepInEx.dll")));
        }

        [Fact]
        public void Partial_failure_rolls_back_to_original_tree()
        {
            string game = Path.Combine(_root, "partial");
            Directory.CreateDirectory(game);
            File.WriteAllText(Path.Combine(game, "TrickyTowers.exe"), "exe");
            string before = Snapshot(game);

            var inst = Make(game, _pluginV1);
            int n = 0;
            inst.BeforeWriteFile = _ =>
            {
                if (++n == 3) throw new IOException("simulated write failure");
            };
            Assert.False(inst.Install());
            Assert.Equal(before, Snapshot(game));
            Assert.Null(Make(game).LoadState());
        }

        [Fact]
        public void ShouldKeepExisting_formula()
        {
            Assert.True(InstallOps.ShouldKeepExistingBepInEx(true, null));
            Assert.False(InstallOps.ShouldKeepExistingBepInEx(false, null));
            Assert.False(InstallOps.ShouldKeepExistingBepInEx(true, new InstallState { KeptExistingBepInEx = false }));
            Assert.True(InstallOps.ShouldKeepExistingBepInEx(true, new InstallState { KeptExistingBepInEx = true }));
        }

        [Fact]
        public void Probe_missing_winhttp_is_broken_not_keep()
        {
            string game = Path.Combine(_root, "broken");
            string core = Path.Combine(game, "BepInEx/core/BepInEx.dll");
            Directory.CreateDirectory(Path.GetDirectoryName(core));
            File.WriteAllBytes(core, BuildMinimalPe(InstallOps.PeMachineI386));
            InstallOps.BepProbe p = InstallOps.ProbeBepInEx(game);
            Assert.Equal(InstallOps.BepPresence.PresentBroken, p.Presence);
            Assert.False(p.KeepExisting);
        }
    }
}
