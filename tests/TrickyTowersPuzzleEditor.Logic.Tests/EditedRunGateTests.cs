using TrickyTowersPuzzleEditor.Logic;
using Xunit;

namespace TrickyTowersPuzzleEditor.Logic.Tests
{
    public class EditedRunGateTests
    {
        [Fact]
        public void Lifecycle_Mark_Skip_Clear()
        {
            var gate = new EditedRunGate();
            Assert.False(gate.Active);
            Assert.False(gate.ShouldSkipRegisterScore());

            gate.Mark();
            Assert.True(gate.Active);
            Assert.True(gate.ShouldSkipRegisterScore());

            // Simulates Puzzle FinishGame → RegisterScore still sees Active.
            Assert.True(gate.ShouldSkipRegisterScore());

            // Cleanup clears — subsequent Race/online must not skip (B1).
            gate.Clear();
            Assert.False(gate.Active);
            Assert.False(gate.ShouldSkipRegisterScore());
        }

        [Fact]
        public void DoubleMark_StillClears()
        {
            var gate = new EditedRunGate();
            gate.Mark();
            gate.Mark();
            gate.Clear();
            Assert.False(gate.ShouldSkipRegisterScore());
        }
    }
}
