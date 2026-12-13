using HarmonyLib;
using TrickyTowersPuzzleEditor.Core;

namespace TrickyTowersPuzzleEditor.Patches
{
    /// <summary>
    /// Prefix Leaderboard.RegisterScore(IUser, float).
    /// Skips only while EditedRunGate is active. Cleanup clears the gate after Puzzle _FinishGame
    /// so Race / Survival / online RegisterScore are never skipped (B1).
    /// </summary>
    [HarmonyPatch(typeof(Leaderboard), "RegisterScore")]
    internal static class LeaderboardGuard
    {
        private static bool Prefix(IUser user, float newScore)
        {
            if (!RunState.EditedRunGate.ShouldSkipRegisterScore()) return true;
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[leaderboard] skipped RegisterScore for edited Puzzle run score=" + newScore);
            return false;
        }
    }
}
