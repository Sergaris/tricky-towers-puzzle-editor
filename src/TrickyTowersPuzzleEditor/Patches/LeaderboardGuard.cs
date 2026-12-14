using HarmonyLib;
using TrickyTowersPuzzleEditor.Core;
using TrickyTowersPuzzleEditor.LocalScore;
using TrickyTowersPuzzleEditor.Logic;

namespace TrickyTowersPuzzleEditor.Patches
{
    /// <summary>
    /// Prefix Leaderboard.RegisterScore(IUser, float).
    /// Skips only while EditedRunGate is active. On skip: record once to the local mod scoreboard.
    /// Cleanup clears the gate after Puzzle _FinishGame so Race / Survival / online are never skipped.
    /// </summary>
    [HarmonyPatch(typeof(Leaderboard), "RegisterScore")]
    internal static class LeaderboardGuard
    {
        private static bool Prefix(IUser user, float newScore)
        {
            if (!RunState.EditedRunGate.ShouldSkipRegisterScore()) return true;

            // Dedupe: game may call RegisterScore ~3 times per finish.
            bool first = RunState.EditedRunGate.TryConsumeSkipLog();
            if (first)
            {
                if (Plugin.ProbeLogging.Value)
                    Plugin.Log.LogInfo("[leaderboard] skipped RegisterScore for edited Puzzle run score=" + newScore);
                TryRecordLocal(newScore);
            }
            return false;
        }

        private static void TryRecordLocal(float newScore)
        {
            try
            {
                if (Plugin.LocalLeaderboardEnabled == null || !Plugin.LocalLeaderboardEnabled.Value)
                    return;

                float prevBest = LocalScoreStore.PeekBestBeforeRecord();
                GridSpec grid = Plugin.CurrentGrid();
                var entry = LocalScoreStore.RecordRun(
                    newScore,
                    RunState.MaxLevelReached,
                    RunState.ObstaclesPlacedTotal,
                    grid.MaxAbsX,
                    Plugin.UseLowerPlacement,
                    Plugin.CurrentFallFactor(),
                    Plugin.ExtraObstacleEveryNLevels != null ? Plugin.ExtraObstacleEveryNLevels.Value : ObstacleCount.DefaultEveryN,
                    Plugin.MaxObstaclesPerLevelUp != null ? Plugin.MaxObstaclesPerLevelUp.Value : ObstacleCount.DefaultCap,
                    PluginInfo.Version);

                RunState.LastLocalRecord = entry;
                RunState.LastLocalBest = LocalScoreboard.BestScore(LocalScoreStore.Get());
                RunState.LastLocalIsNewBest = LocalScoreStore.WasNewBest(entry, prevBest);
                Editor.EditorBehaviour.NotifyLocalScoreRecorded();
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("[local-lb] record failed (non-fatal): " + e.Message);
            }
        }
    }
}
