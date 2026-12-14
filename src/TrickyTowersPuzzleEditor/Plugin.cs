using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TrickyTowersPuzzleEditor.Logic;
using UnityEngine;

namespace TrickyTowersPuzzleEditor
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    [BepInProcess("TrickyTowers.exe")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<string> Mode;
        internal static ConfigEntry<string> LayoutName;
        internal static ConfigEntry<bool> LowerPlacement;
        /// <summary>Obsolete alias kept so old cfg files still load; Prefer LowerPlacement.</summary>
        internal static ConfigEntry<bool> ExtendedArea;
        internal static ConfigEntry<float> MaxAbsX;
        internal static ConfigEntry<int> ExtraObstacleEveryNLevels;
        internal static ConfigEntry<int> MaxObstaclesPerLevelUp;
        internal static ConfigEntry<float> FallSpeedAccelerationFactor;
        internal static ConfigEntry<bool> ReplayAutoConfirm;
        internal static ConfigEntry<bool> ProbeLogging;
        internal static ConfigEntry<bool> ProbeOnly;
        internal static ConfigEntry<bool> LocalLeaderboardEnabled;
        internal static ConfigEntry<KeyCode> LocalLeaderboardToggleKey;

        private Harmony _harmonySafety;
        private Harmony _harmonyEditor;
        private Harmony _harmonySpeed;
        private bool _safetyActive;
        private bool _editorActive;
        private bool _speedActive;

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "Master switch. false = the plugin installs no patches at all.");
            Mode = Config.Bind("General", "Mode", "Live",
                "Live | LiveRecord | Replay");
            LayoutName = Config.Bind("General", "LayoutName", "default",
                "Layout file name under BepInEx/config/TrickyTowersPuzzleEditor/layouts/<name>.json");

            MaxAbsX = Config.Bind("Editor", "MaxAbsX", GridSpec.DefaultMaxAbsX,
                new ConfigDescription(
                    "Half-width of placement columns (normalised to Floor(clamp)+0.5). Default 18.5 → 38 columns; 6.5 → v0.1.5's 14.",
                    new AcceptableValueRange<float>(GridSpec.MinMaxAbsX, GridSpec.CapMaxAbsX)));
            LowerPlacement = Config.Bind("Editor", "LowerPlacement", true,
                "Allow rows below the vanilla tower-top rowMin when free (camera-clamped). Replaces ExtendedArea.");
            ExtendedArea = Config.Bind("Editor", "ExtendedArea", false,
                "Deprecated — use LowerPlacement. Kept for cfg compatibility.");
            ExtraObstacleEveryNLevels = Config.Bind("Editor", "ExtraObstacleEveryNLevels", ObstacleCount.DefaultEveryN,
                new ConfigDescription(
                    "Every N levels add +1 placeable obstacle (0 = always 4).",
                    new AcceptableValueRange<int>(0, ObstacleCount.MaxEveryN)));
            MaxObstaclesPerLevelUp = Config.Bind("Editor", "MaxObstaclesPerLevelUp", ObstacleCount.DefaultCap,
                new ConfigDescription(
                    "Cap on obstacles per level-up (minimum treated as 4).",
                    new AcceptableValueRange<int>(ObstacleCount.MinCap, ObstacleCount.MaxCap)));

            FallSpeedAccelerationFactor = Config.Bind("Gameplay", "FallSpeedAccelerationFactor", FallSpeed.DefaultFactor,
                new ConfigDescription(
                    "Scales only the tower-height increase of fall speed (1.0 = vanilla). Fast-drop unchanged. ≠1 marks the run edited.",
                    new AcceptableValueRange<float>(FallSpeed.MinFactor, FallSpeed.MaxFactor)));

            ReplayAutoConfirm = Config.Bind("Editor", "ReplayAutoConfirm", false,
                "In Replay mode, auto-confirm when all prefilled cells are valid.");
            ProbeLogging = Config.Bind("Debug", "ProbeLogging", true,
                "Log editor open/confirm and GeneratePositions probes.");
            ProbeOnly = Config.Bind("Debug", "ProbeOnly", false,
                "If true: keep vanilla obstacle placement, only log GeneratePositions + prefab collider bounds (no editor).");

            LocalLeaderboardEnabled = Config.Bind("LocalLeaderboard", "Enabled", true,
                "Record modded Endless Puzzle runs to a local JSON leaderboard (not Steam).");
            LocalLeaderboardToggleKey = Config.Bind("LocalLeaderboard", "ToggleKey", KeyCode.F2,
                "Hotkey to toggle the local mod leaderboard panel (works in menus and during Puzzle).");

            if (!Enabled.Value)
            {
                Log.LogInfo("Disabled in config; no patches installed.");
                return;
            }

            // Host for F2 local-lb before the first editor session (round-7 m2).
            try { Editor.EditorBehaviour.EnsureExists(); }
            catch (Exception e) { Log.LogWarning("[hud] EnsureExists failed: " + e.Message); }

            // Safety core first (all-or-nothing). Editor and speed only if core is up (round-7 B2).
            if (!InstallSafetyCore())
            {
                Log.LogError("Safety core failed — editor and speed patches NOT installed (Steam guard required).");
                LogActiveGroups();
                return;
            }

            InstallEditorPatches();
            InstallSpeedPatches();
            LogActiveGroups();
        }

        private void LogActiveGroups()
        {
            Log.LogInfo(string.Format(
                "{0} {1} patch groups: safety={2} editor={3} speed={4} (Mode={5}{6})",
                PluginInfo.Name, PluginInfo.Version,
                _safetyActive ? "ON" : "OFF",
                _editorActive ? "ON" : "OFF",
                _speedActive ? "ON" : "OFF",
                Mode.Value,
                ProbeOnly.Value ? " ProbeOnly=true" : ""));
        }

        /// <summary>
        /// LeaderboardGuard + Cleanup + PlayCtor + GameTypeCtor — must all succeed or none.
        /// Without this, speed scaling must not run (modified score on Steam) and a stuck gate
        /// must not leak into online RegisterScore.
        /// </summary>
        private bool InstallSafetyCore()
        {
            _safetyActive = false;
            try
            {
                _harmonySafety = new Harmony(PluginInfo.Guid + ".safety");
                Type[] types =
                {
                    typeof(Patches.LeaderboardGuard),
                    typeof(Patches.CleanupPatch),
                    typeof(Patches.PlayControllerCtorPatch),
                    typeof(Patches.LeaderboardGameTypeCtorPatch),
                    typeof(Patches.OnlineMultiplayerGameTypeCtorPatch),
                    typeof(Patches.LocalMultiplayerGameTypeCtorPatch),
                };
                foreach (Type t in types)
                {
                    try
                    {
                        _harmonySafety.CreateClassProcessor(t).Patch();
                    }
                    catch (Exception e)
                    {
                        Log.LogError("[safety] patch failed for " + t.Name + ": " + e.Message);
                        try { _harmonySafety.UnpatchSelf(); } catch { }
                        _harmonySafety = null;
                        return false;
                    }
                }
                _safetyActive = true;
                return true;
            }
            catch (Exception e)
            {
                Log.LogError("[safety] install failed: " + e);
                try { if (_harmonySafety != null) _harmonySafety.UnpatchSelf(); } catch { }
                _harmonySafety = null;
                return false;
            }
        }

        private void InstallEditorPatches()
        {
            if (!_safetyActive) return;
            _editorActive = false;
            try
            {
                _harmonyEditor = new Harmony(PluginInfo.Guid + ".editor");
                // SpawnBlocks + InputBlock are coupled — all-or-nothing (round-9 m4).
                Type[] required =
                {
                    typeof(Patches.SpawnBlocksPatch),
                    typeof(Patches.InputBlockPatch),
                };
                foreach (Type t in required)
                {
                    try
                    {
                        _harmonyEditor.CreateClassProcessor(t).Patch();
                    }
                    catch (Exception e)
                    {
                        Log.LogError("[editor] REQUIRED patch failed for " + t.Name + ": " + e.Message
                            + " — unpatching editor group (editor=OFF)");
                        try { _harmonyEditor.UnpatchSelf(); } catch { }
                        _harmonyEditor = null;
                        _editorActive = false;
                        return;
                    }
                }
                // Probe is optional / non-fatal.
                try
                {
                    _harmonyEditor.CreateClassProcessor(typeof(Patches.GeneratePositionsProbe)).Patch();
                }
                catch (Exception e)
                {
                    Log.LogWarning("[editor] GeneratePositionsProbe failed (non-fatal): " + e.Message);
                }
                _editorActive = true;
            }
            catch (Exception e)
            {
                Log.LogError("Failed to install editor patches (safety still active): " + e);
                try { if (_harmonyEditor != null) _harmonyEditor.UnpatchSelf(); } catch { }
                _harmonyEditor = null;
                _editorActive = false;
            }
        }

        private void InstallSpeedPatches()
        {
            Patches.FallSpeedRuntime.SpeedPatchesActive = false;
            _speedActive = false;
            if (!_safetyActive) return;
            try
            {
                _harmonySpeed = new Harmony(PluginInfo.Guid + ".speed");
                Type[] types =
                {
                    typeof(Patches.FallSpeedInitPatch),
                    typeof(Patches.FallSpeedUpdatePatch),
                };
                foreach (Type t in types)
                {
                    try
                    {
                        _harmonySpeed.CreateClassProcessor(t).Patch();
                    }
                    catch (Exception e)
                    {
                        Log.LogError("[speed] patch failed for " + t.Name + ": " + e.Message);
                        try { _harmonySpeed.UnpatchSelf(); } catch { }
                        _harmonySpeed = null;
                        Patches.FallSpeedRuntime.SpeedPatchesActive = false;
                        _speedActive = false;
                        Log.LogError("[speed] speed group aborted (editor/safety still active)");
                        return;
                    }
                }
                Patches.FallSpeedRuntime.SpeedPatchesActive = true;
                _speedActive = true;
            }
            catch (Exception e)
            {
                Log.LogError("Failed to install speed patches (editor/safety still active): " + e);
                try { if (_harmonySpeed != null) _harmonySpeed.UnpatchSelf(); } catch { }
                _harmonySpeed = null;
                Patches.FallSpeedRuntime.SpeedPatchesActive = false;
                _speedActive = false;
            }
        }

        private void OnDestroy()
        {
            try { if (_harmonySpeed != null) _harmonySpeed.UnpatchSelf(); } catch { }
            try { if (_harmonyEditor != null) _harmonyEditor.UnpatchSelf(); } catch { }
            try { if (_harmonySafety != null) _harmonySafety.UnpatchSelf(); } catch { }
            Patches.FallSpeedRuntime.SpeedPatchesActive = false;
            Editor.EditorSession.ForceClose();
        }

        internal static EditorMode ParseMode()
        {
            string m = Mode != null ? Mode.Value : "Live";
            if (string.Equals(m, "LiveRecord", StringComparison.OrdinalIgnoreCase))
                return EditorMode.LiveRecord;
            if (string.Equals(m, "Replay", StringComparison.OrdinalIgnoreCase))
                return EditorMode.Replay;
            return EditorMode.Live;
        }

        /// <summary>True when LowerPlacement is on (falls back to legacy ExtendedArea if needed).</summary>
        internal static bool UseLowerPlacement
        {
            get
            {
                if (LowerPlacement != null) return LowerPlacement.Value;
                return ExtendedArea != null && ExtendedArea.Value;
            }
        }

        internal static GridSpec CurrentGrid()
        {
            float raw = MaxAbsX != null ? MaxAbsX.Value : GridSpec.DefaultMaxAbsX;
            float norm = ObstacleGrid.NormalizeMaxAbsX(raw);
            if (MaxAbsX != null && Math.Abs(raw - norm) > 0.001f)
                Log.LogInfo("[editor] MaxAbsX clamped/normalised " + raw + " → " + norm);
            return GridSpec.FromMaxAbsX(norm);
        }

        internal static float CurrentFallFactor()
        {
            float raw = FallSpeedAccelerationFactor != null ? FallSpeedAccelerationFactor.Value : FallSpeed.DefaultFactor;
            return FallSpeed.ClampFactor(raw);
        }

        internal static int CurrentTargetObstacles(int level)
        {
            int every = ExtraObstacleEveryNLevels != null ? ExtraObstacleEveryNLevels.Value : ObstacleCount.DefaultEveryN;
            int cap = MaxObstaclesPerLevelUp != null ? MaxObstaclesPerLevelUp.Value : ObstacleCount.DefaultCap;
            return ObstacleCount.ForLevel(level, every, cap);
        }
    }
}
