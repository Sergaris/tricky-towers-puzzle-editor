using TrickyTowersPuzzleEditor.Logic;
using Xunit;

namespace TrickyTowersPuzzleEditor.Logic.Tests
{
    public class ConfirmBackTests
    {
        [Fact]
        public void EscFromConfirm_ReturnsToPlacing_EvenWhenFull()
        {
            var s = new PlacementSessionState();
            s.Open(1, 5, 8, 4);
            CellRejectReason r;
            s.SetCursor(0.5f, 5); Assert.True(s.TryPlace(CellRejectReason.None, out r));
            s.SetCursor(1.5f, 5); Assert.True(s.TryPlace(CellRejectReason.None, out r));
            s.SetCursor(2.5f, 5); Assert.True(s.TryPlace(CellRejectReason.None, out r));
            s.SetCursor(3.5f, 5); Assert.True(s.TryPlace(CellRejectReason.None, out r));
            Assert.Equal(EditorPhase.Confirm, s.Phase);

            s.BackFromConfirm();
            Assert.Equal(EditorPhase.Placing, s.Phase);
            Assert.Equal(4, s.PlacedCount);

            // ContinuePlacing would bounce back to Confirm when full — BackFromConfirm must not.
            s.EnterConfirmIfFull();
            Assert.Equal(EditorPhase.Confirm, s.Phase);
        }

        [Fact]
        public void EndPassInputToPause_RestoresPlacingOrConfirm()
        {
            var s = new PlacementSessionState();
            s.Open(1, 5, 8, 2);
            s.BeginPassInputToPause();
            Assert.Equal(EditorPhase.PassingInputToPause, s.Phase);
            s.EndPassInputToPause();
            Assert.Equal(EditorPhase.Placing, s.Phase);
        }
    }
}
