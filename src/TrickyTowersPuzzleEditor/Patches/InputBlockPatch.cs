using TrickyTowersPuzzleEditor.Core;
using HarmonyLib;

namespace TrickyTowersPuzzleEditor.Patches
{
    /// <summary>
    /// Prefix global::InputManager._HandleInput.
    /// Signature: private void _HandleInput(AbstractInputMethod, string, string, float).
    /// Returns false while an editor session is open (unless temporarily passing through for pause menu),
    /// or while the local leaderboard panel is consuming the cursor (round-9 nit).
    /// </summary>
    [HarmonyPatch(typeof(InputManager), "_HandleInput")]
    internal static class InputBlockPatch
    {
        private static bool Prefix()
        {
            if (RunState.LocalLeaderboardBlocksInput) return false;
            if (!RunState.SessionOpen) return true;
            if (RunState.PassInputThrough) return true;
            return false;
        }
    }
}
