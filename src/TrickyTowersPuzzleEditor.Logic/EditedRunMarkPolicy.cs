namespace TrickyTowersPuzzleEditor.Logic
{
    /// <summary>
    /// Pure decisions for when a fall-speed factor must (re)mark the edited-run gate.
    /// Models the real ctor order: ModeInit → PlayCtor → GameTypeCtor(clear) → Update×N → Finish → Cleanup.
    /// </summary>
    public static class EditedRunMarkPolicy
    {
        /// <summary>
        /// After GameTypeCtor ClearEdited: remake only for Endless Puzzle when speed patches
        /// are installed and factor ≠ 1.
        /// </summary>
        public static bool ShouldRemakeAfterGameTypeClear(
            bool isEndlessPuzzleMode,
            float fallSpeedFactor,
            bool speedPatchesActive)
        {
            if (!isEndlessPuzzleMode) return false;
            if (!speedPatchesActive) return false;
            return EditedRunGate.ShouldMarkForSpeed(fallSpeedFactor);
        }

        /// <summary>
        /// On DropSpeedController.Update for the captured Puzzle controller: remake when the
        /// gate was wiped (e.g. GameTypeCtor ordering) but the controller is still live.
        /// After Cleanup, puzzleControllerLive must be false so Race/Survival cannot remake.
        /// </summary>
        public static bool ShouldRemakeOnSpeedUpdate(
            bool gateAlreadyActive,
            float fallSpeedFactor,
            bool puzzleControllerLive)
        {
            if (!puzzleControllerLive) return false;
            if (gateAlreadyActive) return false;
            return EditedRunGate.ShouldMarkForSpeed(fallSpeedFactor);
        }
    }

    /// <summary>
    /// Test/driver helper: walks the real-game event order against an <see cref="EditedRunGate"/>.
    /// </summary>
    public sealed class EditedRunLifecycleSimulator
    {
        public EditedRunGate Gate { get; private set; }
        public bool SpeedPatchesActive { get; set; }
        public bool PuzzleControllerLive { get; set; }
        public float Factor { get; set; }

        public EditedRunLifecycleSimulator(float factor, bool speedPatchesActive)
        {
            Gate = new EditedRunGate();
            Factor = factor;
            SpeedPatchesActive = speedPatchesActive;
            PuzzleControllerLive = false;
        }

        public void ModeInit()
        {
            PuzzleControllerLive = true;
            if (EditedRunMarkPolicy.ShouldRemakeOnSpeedUpdate(Gate.Active, Factor, PuzzleControllerLive))
                Gate.Mark();
        }

        public void PlayCtor()
        {
            Gate.Clear();
            PuzzleControllerLive = true;
            if (EditedRunGate.ShouldMarkForSpeed(Factor))
                Gate.Mark();
        }

        public void GameTypeCtor(bool isEndlessPuzzle)
        {
            Gate.Clear();
            if (EditedRunMarkPolicy.ShouldRemakeAfterGameTypeClear(isEndlessPuzzle, Factor, SpeedPatchesActive))
                Gate.Mark();
        }

        public void SpeedUpdate()
        {
            if (EditedRunMarkPolicy.ShouldRemakeOnSpeedUpdate(Gate.Active, Factor, PuzzleControllerLive))
                Gate.Mark();
        }

        public bool RegisterScoreWouldSkip()
        {
            return Gate.ShouldSkipRegisterScore();
        }

        public void Cleanup()
        {
            // Mirror plugin Finalizer/Postfix: release controller BEFORE clearing the gate.
            ApplyCleanupSideEffects();
        }

        /// <summary>
        /// Models Harmony Finalizer when vanilla Cleanup throws before Postfix (round-9 m3).
        /// Same side effects as a successful Cleanup path.
        /// </summary>
        public void CleanupVanillaThrew_FinalizerRuns()
        {
            ApplyCleanupSideEffects();
        }

        void ApplyCleanupSideEffects()
        {
            PuzzleControllerLive = false;
            Gate.Clear();
        }
    }
}
