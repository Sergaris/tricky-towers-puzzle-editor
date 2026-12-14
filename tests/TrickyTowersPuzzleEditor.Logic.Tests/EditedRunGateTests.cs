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

        [Fact]
        public void TryConsumeSkipLog_OncePerRun()
        {
            var gate = new EditedRunGate();
            Assert.False(gate.TryConsumeSkipLog());
            gate.Mark();
            Assert.True(gate.TryConsumeSkipLog());
            Assert.False(gate.TryConsumeSkipLog());
            Assert.False(gate.TryConsumeSkipLog());
            gate.Clear();
            gate.Mark();
            Assert.True(gate.TryConsumeSkipLog());
        }

        [Theory]
        [InlineData(1f, false)]
        [InlineData(0.7f, true)]
        [InlineData(0.99f, true)]
        public void ShouldMarkForSpeed(float factor, bool expected)
        {
            Assert.Equal(expected, EditedRunGate.ShouldMarkForSpeed(factor));
        }
    }
}
