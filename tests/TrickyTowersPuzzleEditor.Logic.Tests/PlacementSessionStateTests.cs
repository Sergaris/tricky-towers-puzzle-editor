using TrickyTowersPuzzleEditor.Logic;
using Xunit;

namespace TrickyTowersPuzzleEditor.Logic.Tests
{
    public class PlacementSessionStateTests
    {
        [Fact]
        public void PlaceUndoConfirm_Flow()
        {
            var s = new PlacementSessionState();
            s.Open(1, 5, 8, 4);
            Assert.Equal(EditorPhase.Placing, s.Phase);

            s.SetCursor(0.5f, 5);
            CellRejectReason reason;
            Assert.True(s.TryPlace(CellRejectReason.None, out reason));
            Assert.Equal(1, s.PlacedCount);

            s.SetCursor(1.5f, 5);
            Assert.True(s.TryPlace(CellRejectReason.None, out reason));
            s.SetCursor(2.5f, 5);
            Assert.True(s.TryPlace(CellRejectReason.None, out reason));
            s.SetCursor(3.5f, 5);
            Assert.True(s.TryPlace(CellRejectReason.None, out reason));
            Assert.Equal(EditorPhase.Confirm, s.Phase);
            Assert.Equal(4, s.PlacedCount);

            Assert.True(s.TryUndo());
            Assert.Equal(3, s.PlacedCount);
            Assert.Equal(EditorPhase.Placing, s.Phase);
        }

        [Fact]
        public void Rejects_Duplicate_Outside_Occupied()
        {
            var s = new PlacementSessionState();
            s.Open(1, 5, 6, 4);
            s.SetCursor(0.5f, 5);
            CellRejectReason reason;
            Assert.True(s.TryPlace(CellRejectReason.None, out reason));

            s.SetCursor(0.5f, 5);
            Assert.False(s.TryPlace(CellRejectReason.None, out reason));
            Assert.Equal(CellRejectReason.Duplicate, reason);

            s.SetCursor(0.5f, 99);
            Assert.False(s.TryPlace(CellRejectReason.None, out reason));
            Assert.Equal(CellRejectReason.OutsideDomain, reason);

            s.SetCursor(1.5f, 5);
            Assert.False(s.TryPlace(CellRejectReason.OccupiedByTower, out reason));
            Assert.Equal(CellRejectReason.OccupiedByTower, reason);
        }

        [Fact]
        public void ZeroFreeCells_OpensConfirm()
        {
            var s = new PlacementSessionState();
            s.Open(2, 10, 9, 0);
            Assert.Equal(0, s.MaxPlaceable);
            Assert.Equal(EditorPhase.Confirm, s.Phase);
        }

        [Fact]
        public void ClearAll_Resets()
        {
            var s = new PlacementSessionState();
            s.Open(1, 5, 8, 4);
            s.SetCursor(-0.5f, 5);
            CellRejectReason r;
            s.TryPlace(CellRejectReason.None, out r);
            s.ClearAll();
            Assert.Equal(0, s.PlacedCount);
            Assert.Equal(EditorPhase.Placing, s.Phase);
        }

        [Fact]
        public void CycleVariant_Wraps1To11()
        {
            var s = new PlacementSessionState();
            s.Open(1, 5, 5, 1);
            Assert.Equal(1, s.Variant);
            s.CycleVariant(-1);
            Assert.Equal(11, s.Variant);
            s.CycleVariant(1);
            Assert.Equal(1, s.Variant);
        }
    }
}
