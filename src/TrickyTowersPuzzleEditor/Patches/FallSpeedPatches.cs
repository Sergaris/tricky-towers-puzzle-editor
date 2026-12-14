using System;
using System.Reflection;
using HarmonyLib;
using TrickyTowersPuzzleEditor.Core;
using TrickyTowersPuzzleEditor.Logic;

namespace TrickyTowersPuzzleEditor.Patches
{
    /// <summary>
    /// Separate Harmony ID from the editor/safety groups. Captures the Endless Puzzle
    /// DropSpeedController and scales only the height-acceleration term.
    /// </summary>
    internal static class FallSpeedRuntime
    {
        /// <summary>True after the speed Harmony group installed successfully (Plugin).</summary>
        internal static bool SpeedPatchesActive;

        internal static DropSpeedController PuzzleController;
        internal static float StartSpeed = FallSpeed.DefaultStartSpeed;
        internal static FieldInfo DropSpeedModelField;
        internal static FieldInfo StartSpeedField;
        internal static FieldInfo DropSpeedControllerField;
        internal static float LastLoggedModdedSpeed = float.NaN;

        internal static void EnsureReflection()
        {
            if (DropSpeedModelField == null)
                DropSpeedModelField = AccessTools.Field(typeof(DropSpeedController), "_dropSpeedModel");
            if (StartSpeedField == null)
                StartSpeedField = AccessTools.Field(typeof(DropSpeedController), "_startSpeed");
            if (DropSpeedControllerField == null)
                DropSpeedControllerField = AccessTools.Field(typeof(AbstractGameMode), "_dropSpeedController");
        }

        internal static void Capture(EndlessPuzzleGameMode mode)
        {
            EnsureReflection();
            try
            {
                if (DropSpeedControllerField == null || mode == null) return;
                object ctl = DropSpeedControllerField.GetValue(mode);
                PuzzleController = ctl as DropSpeedController;
                LastLoggedModdedSpeed = float.NaN;
                if (PuzzleController != null && StartSpeedField != null)
                {
                    object s = StartSpeedField.GetValue(PuzzleController);
                    if (s is float) StartSpeed = (float)s;
                }
                if (Plugin.ProbeLogging.Value)
                    Plugin.Log.LogInfo("[speed] captured EndlessPuzzle DropSpeedController start=" + StartSpeed);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[speed] capture failed: " + e.Message);
                PuzzleController = null;
            }
        }

        /// <summary>Call from Cleanup BEFORE ClearEdited so Update cannot remake into Race/Survival.</summary>
        internal static void ReleasePuzzleController()
        {
            PuzzleController = null;
        }

        /// <summary>
        /// Remake when gate was wiped (GameTypeCtor ordering) but Puzzle controller is still live.
        /// Depends on gate Active, not a sticky per-controller bool (round-7 B1).
        /// </summary>
        internal static void MaybeMarkEdited(float factor)
        {
            if (!EditedRunMarkPolicy.ShouldRemakeOnSpeedUpdate(
                    RunState.EditedRunGate.Active, factor, PuzzleController != null))
                return;
            RunState.MarkEdited();
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[speed] factor=" + factor + " → marked run edited (gate was inactive)");
        }
    }

    /// <summary>Postfix EndlessPuzzleGameMode._Init — grab DropSpeedController.</summary>
    [HarmonyPatch(typeof(EndlessPuzzleGameMode), "_Init")]
    internal static class FallSpeedInitPatch
    {
        private static void Postfix(EndlessPuzzleGameMode __instance)
        {
            FallSpeedRuntime.Capture(__instance);
            FallSpeedRuntime.MaybeMarkEdited(Plugin.CurrentFallFactor());
        }
    }

    /// <summary>Postfix DropSpeedController.Update — scale height increase only.</summary>
    [HarmonyPatch(typeof(DropSpeedController), "Update")]
    internal static class FallSpeedUpdatePatch
    {
        private static void Postfix(DropSpeedController __instance)
        {
            if (FallSpeedRuntime.PuzzleController == null) return;
            if (!object.ReferenceEquals(__instance, FallSpeedRuntime.PuzzleController)) return;

            float factor = Plugin.CurrentFallFactor();
            FallSpeedRuntime.MaybeMarkEdited(factor);
            if (!EditedRunGate.ShouldMarkForSpeed(factor)) return;

            FallSpeedRuntime.EnsureReflection();
            if (FallSpeedRuntime.DropSpeedModelField == null) return;
            try
            {
                DataModelFloat model = FallSpeedRuntime.DropSpeedModelField.GetValue(__instance) as DataModelFloat;
                if (model == null) return;
                float vanilla = model.value;
                float modded = FallSpeed.Scale(vanilla, FallSpeedRuntime.StartSpeed, factor);
                model.value = modded;

                // Info when speed moves by ≥0.5 (or first sample) — verification only (round-10).
                float last = FallSpeedRuntime.LastLoggedModdedSpeed;
                float delta = float.IsNaN(last) ? 999f : (modded - last);
                if (delta < 0f) delta = -delta;
                if (float.IsNaN(last) || delta >= 0.5f)
                {
                    float start = FallSpeedRuntime.StartSpeed;
                    float h = (vanilla - start) * 10f;
                    Plugin.Log.LogInfo(string.Format(
                        "[speed] H={0:F1} vanilla={1:F2} (=2+H/10) modded={2:F2} factor={3:F2}",
                        h, vanilla, modded, factor));
                    FallSpeedRuntime.LastLoggedModdedSpeed = modded;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[speed] scale failed: " + e.Message);
            }
        }
    }
}
