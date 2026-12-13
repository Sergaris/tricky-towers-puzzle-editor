using HarmonyLib;
using TrickyTowersPuzzleEditor.Core;

namespace TrickyTowersPuzzleEditor.Patches
{
    /// <summary>
    /// Prefix global::InputManager._HandleInput.
    /// Signature: private void _HandleInput(AbstractInputMethod, string, string, float).
    /// Returns false while an editor session is open (unless temporarily passing through for pause menu).
    /// </summary>
    [HarmonyPatch(typeof(InputManager), "_HandleInput")]
    internal static class InputBlockPatch
    {
        private static bool Prefix()
        {
            if (!RunState.SessionOpen) return true;
            if (RunState.PassInputThrough) return true;
            return false;
        }
    }
}
