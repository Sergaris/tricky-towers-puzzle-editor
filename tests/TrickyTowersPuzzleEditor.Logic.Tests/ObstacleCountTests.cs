using TrickyTowersPuzzleEditor.Logic;
using Xunit;

namespace TrickyTowersPuzzleEditor.Logic.Tests
{
    public class ObstacleCountTests
    {
        [Theory]
        [InlineData(1, 3, 12, 4)]
        [InlineData(3, 3, 12, 4)]
        [InlineData(4, 3, 12, 5)]
        [InlineData(7, 3, 12, 6)]
        [InlineData(100, 3, 12, 12)]
        [InlineData(5, 0, 12, 4)]
        public void ForLevel_Formula(int level, int everyN, int cap, int expected)
        {
            Assert.Equal(expected, ObstacleCount.ForLevel(level, everyN, cap));
        }

        [Fact]
        public void Cap_NeverBelowVanilla()
        {
            Assert.Equal(4, ObstacleCount.ForLevel(1, 1, 2));
        }
    }
}
