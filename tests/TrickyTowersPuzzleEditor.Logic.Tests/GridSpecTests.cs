using TrickyTowersPuzzleEditor.Logic;
using Xunit;

namespace TrickyTowersPuzzleEditor.Logic.Tests
{
    public class GridSpecTests
    {
        [Theory]
        [InlineData(18.5f, 18.5f, 38)]
        [InlineData(6.5f, 6.5f, 14)]
        [InlineData(18.2f, 18.5f, 38)]
        [InlineData(7.0f, 7.5f, 16)]
        [InlineData(5f, 6.5f, 14)]
        [InlineData(30f, 20.5f, 42)]
        public void NormalizeAndColumns(float raw, float expectedM, int expectedCount)
        {
            float m = ObstacleGrid.NormalizeMaxAbsX(raw);
            Assert.Equal(expectedM, m);
            float[] cols = ObstacleGrid.BuildColumns(raw);
            Assert.Equal(expectedCount, cols.Length);
            Assert.Equal(-m, cols[0]);
            Assert.Equal(m, cols[cols.Length - 1]);
        }

        [Fact]
        public void EffectiveRowMin_CameraClamp()
        {
            // Lower placement off → vanilla
            Assert.Equal(8, ObstacleGrid.EffectiveRowMin(8, false, 0f));
            // Camera bottom 3.2 → ceil+1 = 5; min(8,5)=5
            Assert.Equal(5, ObstacleGrid.EffectiveRowMin(8, true, 3.2f));
            // Very low camera → floor at 1
            Assert.Equal(1, ObstacleGrid.EffectiveRowMin(8, true, -100f));
            // Never above vanilla
            Assert.Equal(8, ObstacleGrid.EffectiveRowMin(8, true, 20f));
        }

        [Fact]
        public void LegacyExtendedArea_StillLowersToFloor()
        {
            Assert.Equal(8, ObstacleGrid.EffectiveRowMin(8, false));
            Assert.Equal(1, ObstacleGrid.EffectiveRowMin(8, true));
        }

        [Fact]
        public void SnapX_UsesGridSpec()
        {
            var wide = GridSpec.FromMaxAbsX(18.5f);
            Assert.Equal(18.5f, ObstacleGrid.SnapX(18.4f, wide));
            Assert.False(ObstacleGrid.IsValidColumn(18.5f, GridSpec.Vanilla));
            Assert.True(ObstacleGrid.IsValidColumn(18.5f, wide));
        }
    }
}
