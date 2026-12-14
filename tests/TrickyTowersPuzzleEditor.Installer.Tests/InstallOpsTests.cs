using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TrickyTowersPuzzleEditor.Installer;
using Xunit;

namespace TrickyTowersPuzzleEditor.Installer.Tests
{
    public class InstallOpsTests : IDisposable
    {
        readonly string _root;

        public InstallOpsTests()
        {
            _root = Path.Combine(Path.GetTempPath(), "ttpe-installops-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        public void Dispose()
        {
            try { Directory.Delete(_root, true); } catch { }
        }

        static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text, Encoding.UTF8);
        }

        InstallState NewState(string game)
        {
            string backup = Path.Combine(game, "TrickyTowersPuzzleEditor", "backup-test");
            Directory.CreateDirectory(backup);
            return new InstallState
            {
                ModVersion = "0.1.4",
                BepInExVersion = "5.4.23.6",
                InstalledAt = DateTime.UtcNow,
                BackupDir = backup,
                Created = new List<string>(),
                Replaced = new List<string>(),
                OwnedDirs = new List<string> { "BepInEx" } // legacy poison — must be ignored
            };
        }

        [Fact]
        public void Uninstall_does_not_delete_user_plugins_or_layouts()
        {
            string game = Path.Combine(_root, "game1");
            Directory.CreateDirectory(game);
            Write(Path.Combine(game, "TrickyTowers.exe"), "exe");

            var st = NewState(game);
            var plan = new List<(string rel, Action<string> write)>
            {
                ("winhttp.dll", p => File.WriteAllText(p, "doorstop")),
                ("BepInEx/core/BepInEx.dll", p => File.WriteAllText(p, "bep")),
                ("BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll", p => File.WriteAllText(p, "plugin-v1")),
            };
            InstallOps.ApplyPlan(game, st, plan, _ => { }, previous: null);

            // User data that must survive uninstall
            Write(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll"), "other-mod");
            Write(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts/mine.json"), "{\"blocks\":[]}");
            Write(Path.Combine(game, "BepInEx/config/sergaris.trickytowers.puzzleeditor.scores.json"), "{\"version\":1,\"entries\":[]}");
            Write(Path.Combine(game, "BepInEx/LogOutput.log"), "log line");

            Assert.True(InstallOps.UninstallFromState(game, st, out _));

            Assert.True(File.Exists(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll")));
            Assert.True(File.Exists(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts/mine.json")));
            Assert.True(File.Exists(Path.Combine(game, "BepInEx/config/sergaris.trickytowers.puzzleeditor.scores.json")));
            Assert.True(File.Exists(Path.Combine(game, "BepInEx/LogOutput.log")));
            Assert.False(File.Exists(Path.Combine(game, "BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll")));
            Assert.False(File.Exists(Path.Combine(game, "winhttp.dll")));
            // Empty plugin folder removed; BepInEx itself kept because user files remain
            Assert.True(Directory.Exists(Path.Combine(game, "BepInEx")));
            Assert.True(Directory.Exists(Path.Combine(game, "BepInEx/plugins/Other")));
        }

        [Fact]
        public void Update_in_place_preserves_user_files_and_replaces_plugin()
        {
            string game = Path.Combine(_root, "game2");
            Directory.CreateDirectory(game);
            var st = NewState(game);

            var plan1 = new List<(string rel, Action<string> write)>
            {
                ("BepInEx/core/BepInEx.dll", p => File.WriteAllText(p, "bep")),
                ("BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll", p => File.WriteAllText(p, "plugin-v1")),
            };
            InstallOps.ApplyPlan(game, st, plan1, _ => { }, previous: null);

            Write(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll"), "other-mod");
            Write(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts/mine.json"), "layout-v1");

            // Simulate update: same state object, new plan (overwrite plugin) — NO uninstall
            var previous = st;
            var plan2 = new List<(string rel, Action<string> write)>
            {
                ("BepInEx/core/BepInEx.dll", p => File.WriteAllText(p, "bep")),
                ("BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll", p => File.WriteAllText(p, "plugin-v2")),
            };
            InstallOps.ApplyPlan(game, st, plan2, _ => { }, previous);

            Assert.Equal("plugin-v2", File.ReadAllText(Path.Combine(game, "BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll")));
            Assert.Equal("other-mod", File.ReadAllText(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll")));
            Assert.Equal("layout-v1", File.ReadAllText(Path.Combine(game, "BepInEx/config/TrickyTowersPuzzleEditor/layouts/mine.json")));
        }

        [Fact]
        public void Legacy_OwnedDirs_ignored_by_uninstall_path()
        {
            string game = Path.Combine(_root, "game3");
            Directory.CreateDirectory(game);
            var st = NewState(game);
            st.OwnedDirs = new List<string> { "BepInEx" };
            st.Created.Add("BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll");
            Write(Path.Combine(game, "BepInEx/plugins/TrickyTowersPuzzleEditor/TrickyTowersPuzzleEditor.dll"), "plugin");
            Write(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll"), "other");
            Write(Path.Combine(game, "BepInEx/config/x.cfg"), "cfg");

            // UninstallFromState must not honor OwnedDirs
            Assert.True(InstallOps.UninstallFromState(game, st, out _));
            Assert.True(File.Exists(Path.Combine(game, "BepInEx/plugins/Other/OtherMod.dll")));
            Assert.True(File.Exists(Path.Combine(game, "BepInEx/config/x.cfg")));
            Assert.True(Directory.Exists(Path.Combine(game, "BepInEx")));
        }

        [Fact]
        public void ProbeBepInEx_winhttp_only_is_not_keep()
        {
            string game = Path.Combine(_root, "game4");
            Directory.CreateDirectory(game);
            Write(Path.Combine(game, "winhttp.dll"), "foreign");
            InstallOps.BepProbe p = InstallOps.ProbeBepInEx(game);
            Assert.Equal(InstallOps.BepPresence.WinHttpOnly, p.Presence);
            Assert.False(p.KeepExisting);
        }

        [Fact]
        public void ProbeBepInEx_with_core_dll_is_present()
        {
            string game = Path.Combine(_root, "game5");
            // Minimal fake PE (MZ + PE) marked as i386 so Probe does not warn x64
            byte[] pe = BuildMinimalPe(InstallOps.PeMachineI386);
            string dll = Path.Combine(game, "BepInEx/core/BepInEx.dll");
            Directory.CreateDirectory(Path.GetDirectoryName(dll));
            File.WriteAllBytes(dll, pe);
            File.WriteAllText(Path.Combine(game, "winhttp.dll"), "doorstop");

            InstallOps.BepProbe p = InstallOps.ProbeBepInEx(game);
            Assert.Equal(InstallOps.BepPresence.Present, p.Presence);
            Assert.True(p.KeepExisting);
            Assert.Equal(InstallOps.PeMachineI386, p.PeMachine);
        }

        [Fact]
        public void ProbeBepInEx_x64_core_warns()
        {
            string game = Path.Combine(_root, "game6");
            byte[] pe = BuildMinimalPe(InstallOps.PeMachineAmd64);
            string dll = Path.Combine(game, "BepInEx/core/BepInEx.dll");
            Directory.CreateDirectory(Path.GetDirectoryName(dll));
            File.WriteAllBytes(dll, pe);
            File.WriteAllText(Path.Combine(game, "winhttp.dll"), "doorstop");

            InstallOps.BepProbe p = InstallOps.ProbeBepInEx(game);
            Assert.Equal(InstallOps.BepPresence.PresentX64, p.Presence);
            Assert.True(p.KeepExisting); // keep folder, but warn
        }

        [Fact]
        public void ApplyPlan_persists_after_each_file_via_save_callback()
        {
            string game = Path.Combine(_root, "game7");
            Directory.CreateDirectory(game);
            var st = NewState(game);
            int saves = 0;
            var plan = new List<(string rel, Action<string> write)>
            {
                ("a.txt", p => File.WriteAllText(p, "a")),
                ("b.txt", p => File.WriteAllText(p, "b")),
            };
            InstallOps.ApplyPlan(game, st, plan, _ => { saves++; }, previous: null);
            Assert.Equal(2, saves);
            Assert.Equal(2, st.Created.Count);
        }

        static byte[] BuildMinimalPe(ushort machine)
        {
            // MZ header + e_lfanew + PE signature + Machine
            var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true))
            {
                bw.Write((ushort)0x5A4D); // MZ
                bw.Write(new byte[0x3A]); // pad to 0x3C
                bw.Write(0x40); // e_lfanew
                while (ms.Length < 0x40) bw.Write((byte)0);
                bw.Write(0x00004550); // PE\0\0
                bw.Write(machine);
                bw.Write(new byte[64]);
            }
            return ms.ToArray();
        }
    }
}
