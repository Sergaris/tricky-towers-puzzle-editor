using TrickyTowersPuzzleEditor.Logic;
using Xunit;

namespace TrickyTowersPuzzleEditor.Logic.Tests
{
    public class EditedRunLifecycleTests
    {
        [Fact]
        public void RealOrder_Factor07_SkipsSteam_ThenRaceDoesNot()
        {
            var sim = new EditedRunLifecycleSimulator(0.7f, speedPatchesActive: true);

            // Real SINGLE_PLAYER_LEADERBOARD path:
            sim.ModeInit();          // FallSpeedInit marks
            sim.PlayCtor();          // PlayController ctor remakes after Clear
            sim.GameTypeCtor(true);  // clears then remakes for Endless Puzzle + speed
            Assert.True(sim.Gate.Active);

            sim.SpeedUpdate();
            sim.SpeedUpdate();
            Assert.True(sim.RegisterScoreWouldSkip());

            sim.Cleanup();
            Assert.False(sim.Gate.Active);
            Assert.False(sim.PuzzleControllerLive);

            // Following Race: GameType clear, not Endless Puzzle → no remake
            sim.GameTypeCtor(false);
            Assert.False(sim.RegisterScoreWouldSkip());
            sim.SpeedUpdate(); // controller not live → cannot remake
            Assert.False(sim.RegisterScoreWouldSkip());
        }

        [Fact]
        public void RealOrder_Factor1_NeverSkips()
        {
            var sim = new EditedRunLifecycleSimulator(1.0f, speedPatchesActive: true);
            sim.ModeInit();
            sim.PlayCtor();
            sim.GameTypeCtor(true);
            sim.SpeedUpdate();
            Assert.False(sim.RegisterScoreWouldSkip());
            sim.Cleanup();
            sim.GameTypeCtor(false);
            Assert.False(sim.RegisterScoreWouldSkip());
        }

        [Fact]
        public void GameTypeCtorClear_WithoutRemake_UpdateRecovers()
        {
            // Models the bug: ModeInit marks, GameType clears without remake, Update must remake.
            var gate = new EditedRunGate();
            float factor = 0.7f;
            bool live = true;

            gate.Mark();
            Assert.True(gate.Active);
            gate.Clear();
            Assert.False(gate.Active);

            Assert.True(EditedRunMarkPolicy.ShouldRemakeOnSpeedUpdate(gate.Active, factor, live));
            gate.Mark();
            Assert.True(gate.ShouldSkipRegisterScore());

            // After cleanup, Update must not remake
            live = false;
            gate.Clear();
            Assert.False(EditedRunMarkPolicy.ShouldRemakeOnSpeedUpdate(gate.Active, factor, live));
        }

        [Fact]
        public void GameTypeCtor_Race_DoesNotRemakeEvenIfSpeedActive()
        {
            Assert.False(EditedRunMarkPolicy.ShouldRemakeAfterGameTypeClear(
                isEndlessPuzzleMode: false, fallSpeedFactor: 0.7f, speedPatchesActive: true));
            Assert.True(EditedRunMarkPolicy.ShouldRemakeAfterGameTypeClear(
                isEndlessPuzzleMode: true, fallSpeedFactor: 0.7f, speedPatchesActive: true));
            Assert.False(EditedRunMarkPolicy.ShouldRemakeAfterGameTypeClear(
                isEndlessPuzzleMode: true, fallSpeedFactor: 0.7f, speedPatchesActive: false));
            Assert.False(EditedRunMarkPolicy.ShouldRemakeAfterGameTypeClear(
                isEndlessPuzzleMode: true, fallSpeedFactor: 1.0f, speedPatchesActive: true));
        }

        [Fact]
        public void CleanupThrows_FinalizerStillClearsGate_OnlineCannotSkip()
        {
            // Round-9 m3: vanilla Cleanup NRE before Postfix; Finalizer must still clear.
            var sim = new EditedRunLifecycleSimulator(0.7f, speedPatchesActive: true);
            sim.ModeInit();
            sim.PlayCtor();
            sim.GameTypeCtor(true);
            Assert.True(sim.Gate.Active);
            Assert.True(sim.PuzzleControllerLive);

            sim.CleanupVanillaThrew_FinalizerRuns();
            Assert.False(sim.Gate.Active);
            Assert.False(sim.PuzzleControllerLive);
            Assert.False(sim.RegisterScoreWouldSkip());

            // Following online / non-puzzle GameType clear stays clear.
            sim.GameTypeCtor(false);
            Assert.False(sim.RegisterScoreWouldSkip());
            sim.SpeedUpdate();
            Assert.False(sim.RegisterScoreWouldSkip());
        }
    }
}
