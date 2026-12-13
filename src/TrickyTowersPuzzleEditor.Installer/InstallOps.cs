using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TrickyTowersPuzzleEditor.Installer
{
    /// <summary>
    /// Pure filesystem install/uninstall (testable without WinForms / Payload).
    /// Uninstall never recursively deletes BepInEx — only manifest files, then empty dirs bottom-up.
    /// </summary>
    public static class InstallOps
    {
        public const ushort PeMachineI386 = 0x014C;
        public const ushort PeMachineAmd64 = 0x8664;

        public enum BepPresence
        {
            /// <summary>No usable BepInEx folder — installer should embed/extract full x86 pack.</summary>
            Absent,
            /// <summary>BepInEx/core/BepInEx.dll present and looks like 32-bit (or arch unknown), doorstop present.</summary>
            Present,
            /// <summary>BepInEx folder present but core DLL is 64-bit — keep folder, warn (plugin won't load).</summary>
            PresentX64,
            /// <summary>winhttp.dll alone without BepInEx/ — treat as absent for packing purposes.</summary>
            WinHttpOnly,
            /// <summary>core DLL present but winhttp.dll (doorstop) missing — broken; offer full install.</summary>
            PresentBroken
        }

        public sealed class BepProbe
        {
            public BepPresence Presence;
            public ushort? PeMachine;
            public string Message;
            /// <summary>True when a foreign BepInEx tree should be left alone (plugin-only plan). Broken/absent → false.</summary>
            public bool KeepExisting
            {
                get { return Presence == BepPresence.Present || Presence == BepPresence.PresentX64; }
            }
        }

        /// <summary>
        /// Whether Install should skip re-extracting BepInEx.
        /// Setup-owned BepInEx (previous.KeptExistingBepInEx == false) must be refreshed in place on update —
        /// otherwise the plugin-only plan drops winhttp/core via ApplyPlan orphan cleanup (round-5 B1).
        /// </summary>
        public static bool ShouldKeepExistingBepInEx(bool probeKeepExisting, InstallState previous)
        {
            return probeKeepExisting && (previous == null || previous.KeptExistingBepInEx);
        }

        /// <summary>Read PE Machine from a .NET/native DLL (COFF header). Returns null if not a PE.</summary>
        public static ushort? ReadPeMachine(string path)
        {
            try
            {
                using (FileStream fs = File.OpenRead(path))
                using (BinaryReader br = new BinaryReader(fs))
                {
                    if (br.ReadUInt16() != 0x5A4D) return null; // MZ
                    fs.Seek(0x3C, SeekOrigin.Begin);
                    int e_lfanew = br.ReadInt32();
                    if (e_lfanew <= 0 || e_lfanew > fs.Length - 6) return null;
                    fs.Seek(e_lfanew, SeekOrigin.Begin);
                    if (br.ReadUInt32() != 0x00004550) return null; // PE\0\0
                    return br.ReadUInt16();
                }
            }
            catch { return null; }
        }

        public static BepProbe ProbeBepInEx(string gameDir)
        {
            string bepDir = Path.Combine(gameDir, "BepInEx");
            string coreDll = Path.Combine(bepDir, "core", "BepInEx.dll");
            bool hasWinHttp = File.Exists(Path.Combine(gameDir, "winhttp.dll"));

            if (!Directory.Exists(bepDir) || !File.Exists(coreDll))
            {
                if (hasWinHttp && !Directory.Exists(bepDir))
                {
                    return new BepProbe
                    {
                        Presence = BepPresence.WinHttpOnly,
                        Message = "winhttp.dll found without BepInEx/ — treating as no BepInEx (will install full x86 pack; existing winhttp backed up if overwritten)."
                    };
                }
                return new BepProbe
                {
                    Presence = BepPresence.Absent,
                    Message = "No BepInEx installation detected."
                };
            }

            if (!hasWinHttp)
            {
                return new BepProbe
                {
                    Presence = BepPresence.PresentBroken,
                    PeMachine = ReadPeMachine(coreDll),
                    Message = "BepInEx/core/BepInEx.dll found but winhttp.dll (doorstop) is missing — treating as broken; will install full x86 pack."
                };
            }

            ushort? machine = ReadPeMachine(coreDll);
            if (machine == PeMachineAmd64)
            {
                return new BepProbe
                {
                    Presence = BepPresence.PresentX64,
                    PeMachine = machine,
                    Message = "Existing BepInEx looks x64 (PE machine 0x8664). Tricky Towers is 32-bit — this plugin will not load. Install BepInEx 5.x x86, or remove the x64 pack first."
                };
            }

            return new BepProbe
            {
                Presence = BepPresence.Present,
                PeMachine = machine,
                Message = machine == PeMachineI386
                    ? "Existing BepInEx x86 found — keeping it; only adding/updating the plugin."
                    : "Existing BepInEx found (arch " + (machine.HasValue ? "0x" + machine.Value.ToString("X") : "unknown") + ") — keeping it; only adding/updating the plugin."
            };
        }

        /// <summary>
        /// Apply a write plan. On update (existing state), overwrites in place — no prior uninstall.
        /// Persists state via <paramref name="save"/> after every file.
        /// </summary>
        public static void ApplyPlan(
            string gameDir,
            InstallState st,
            IReadOnlyList<(string rel, Action<string> write)> plan,
            Action<InstallState> save,
            InstallState previous)
        {
            var planRels = new HashSet<string>(plan.Select(p => p.rel), StringComparer.OrdinalIgnoreCase);

            // Drop files from a previous install that are no longer in the plan (in-place update cleanup).
            if (previous != null)
            {
                foreach (string rel in previous.Created.ToList())
                {
                    if (planRels.Contains(rel)) continue;
                    string p = Path.Combine(gameDir, rel);
                    if (File.Exists(p)) File.Delete(p);
                    st.Created.RemoveAll(x => string.Equals(x, rel, StringComparison.OrdinalIgnoreCase));
                    save(st);
                }
                foreach (string rel in previous.Replaced.ToList())
                {
                    if (planRels.Contains(rel)) continue;
                    try
                    {
                        string bak = Path.Combine(previous.BackupDir ?? st.BackupDir, rel);
                        if (File.Exists(bak))
                            File.Copy(bak, Path.Combine(gameDir, rel), true);
                    }
                    catch { /* keep going */ }
                    st.Replaced.RemoveAll(x => string.Equals(x, rel, StringComparison.OrdinalIgnoreCase));
                    save(st);
                }
            }

            foreach ((string rel, Action<string> write) in plan)
            {
                string dst = Path.Combine(gameDir, rel);
                bool alreadyOursCreated = st.Created.Any(x => string.Equals(x, rel, StringComparison.OrdinalIgnoreCase));
                bool alreadyOursReplaced = st.Replaced.Any(x => string.Equals(x, rel, StringComparison.OrdinalIgnoreCase));

                if (File.Exists(dst))
                {
                    if (!alreadyOursCreated && !alreadyOursReplaced)
                    {
                        string bak = Path.Combine(st.BackupDir, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(bak));
                        File.Copy(dst, bak, true);
                        st.Replaced.Add(rel);
                    }
                    // else: we own it — overwrite in place, keep existing Created/Replaced classification
                }
                else if (!alreadyOursCreated && !alreadyOursReplaced)
                {
                    st.Created.Add(rel);
                }

                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                write(dst);
                save(st);
            }
        }

        /// <summary>
        /// Remove Created files, restore Replaced from backup, then delete only empty directories bottom-up.
        /// Never recursively deletes BepInEx or any OwnedDirs.
        /// </summary>
        public static bool UninstallFromState(string gameDir, InstallState st, out string error)
        {
            error = null;
            bool ok = true;
            var touched = new List<string>();

            foreach (string rel in st.Created ?? new List<string>())
            {
                try
                {
                    string p = Path.Combine(gameDir, rel);
                    if (File.Exists(p)) File.Delete(p);
                    touched.Add(rel);
                }
                catch (Exception e)
                {
                    ok = false;
                    error = "delete " + rel + ": " + e.Message;
                }
            }

            foreach (string rel in st.Replaced ?? new List<string>())
            {
                try
                {
                    string bak = Path.Combine(st.BackupDir, rel);
                    string dst = Path.Combine(gameDir, rel);
                    if (File.Exists(bak))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        File.Copy(bak, dst, true);
                    }
                    touched.Add(rel);
                }
                catch (Exception e)
                {
                    ok = false;
                    error = "restore " + rel + ": " + e.Message;
                }
            }

            RemoveEmptyDirsBottomUp(gameDir, touched);
            return ok;
        }

        /// <summary>Remove empty ancestor directories of the given relative file paths, deepest first. Never deletes gameDir itself.</summary>
        public static void RemoveEmptyDirsBottomUp(string gameDir, IEnumerable<string> relativeFilePaths)
        {
            string root = Path.GetFullPath(gameDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var dirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string rel in relativeFilePaths)
            {
                string full = Path.GetFullPath(Path.Combine(gameDir, rel));
                string dir = Path.GetDirectoryName(full);
                while (!string.IsNullOrEmpty(dir))
                {
                    string fullDir = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (string.Equals(fullDir, root, StringComparison.OrdinalIgnoreCase)) break;
                    if (!fullDir.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                        && !fullDir.StartsWith(root + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        break;
                    dirs.Add(fullDir);
                    dir = Path.GetDirectoryName(fullDir);
                }
            }

            foreach (string d in dirs.OrderByDescending(x => x.Length))
            {
                try
                {
                    if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any())
                        Directory.Delete(d, false);
                }
                catch { /* not empty or locked */ }
            }
        }
    }
}
