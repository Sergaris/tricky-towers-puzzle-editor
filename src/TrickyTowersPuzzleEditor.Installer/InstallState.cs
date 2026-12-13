using System;
using System.Collections.Generic;

namespace TrickyTowersPuzzleEditor.Installer
{
    public class InstallState
    {
        public string ModVersion { get; set; }
        public string BepInExVersion { get; set; }
        public string BuildId { get; set; }
        public DateTime InstalledAt { get; set; }
        public string BackupDir { get; set; }
        public List<string> Created { get; set; } = new List<string>();
        public List<string> Replaced { get; set; } = new List<string>();
        /// <summary>Legacy field from ≤0.1.3 — ignored on uninstall (must never recursive-delete BepInEx).</summary>
        public List<string> OwnedDirs { get; set; } = new List<string>();
        public bool KeptExistingBepInEx { get; set; }
    }
}
