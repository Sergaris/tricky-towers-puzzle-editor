using TrickyTowersPuzzleEditor.Logic;
using Xunit;

namespace TrickyTowersPuzzleEditor.Logic.Tests
{
    public class ObstacleGridTests
    {
        [Fact]
        public void Columns_AreFourteenHalfIntegers()
        {
            Assert.Equal(14, ObstacleGrid.Columns.Length);
            Assert.Equal(-6.5f, ObstacleGrid.Columns[0]);
            Assert.Equal(6.5f, ObstacleGrid.Columns[13]);
        }

        [Theory]
        [InlineData(6.2f, 8)]
        [InlineData(7.0f, 8)]
        [InlineData(7.1f, 9)]
        public void ComputeRowMin_MatchesVanilla(float towerHeight, int expected)
        {
            Assert.Equal(expected, ObstacleGrid.ComputeRowMin(towerHeight));
        }

        [Theory]
        [InlineData(14.2f, 4f, 10)]
        [InlineData(10.0f, 0f, 10)]
        public void ComputeRowMax_MatchesVanilla(float target, float cam, int expected)
        {
            Assert.Equal(expected, ObstacleGrid.ComputeRowMax(target, cam));
        }

        [Theory]
        [InlineData(0.4f, 0.5f)]
        [InlineData(0.6f, 0.5f)]
        [InlineData(6.4f, 6.5f)]
        [InlineData(-3.0f, -3.5f)]
        public void SnapX_NearestColumn(float input, float expected)
        {
            Assert.Equal(expected, ObstacleGrid.SnapX(input));
        }

        [Fact]
        public void SnapY_ClampsToDomain()
        {
            Assert.Equal(5, ObstacleGrid.SnapY(3.2f, 5, 9));
            Assert.Equal(9, ObstacleGrid.SnapY(20f, 5, 9));
            Assert.Equal(7, ObstacleGrid.SnapY(7.4f, 5, 9));
        }

        [Fact]
        public void EmptyDomain_WhenRowMaxBelowRowMin()
        {
            Assert.Equal(0, ObstacleGrid.CountDomainCells(10, 9));
            Assert.False(ObstacleGrid.IsInsideDomain(0.5f, 10, 10, 9));
        }

        [Fact]
        public void ExtendedArea_LowersRowMin()
        {
            Assert.Equal(8, ObstacleGrid.EffectiveRowMin(8, false));
            Assert.Equal(1, ObstacleGrid.EffectiveRowMin(8, true));
        }
    }
}
