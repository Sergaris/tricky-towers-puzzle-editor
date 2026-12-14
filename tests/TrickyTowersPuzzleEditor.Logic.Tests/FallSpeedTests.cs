using TrickyTowersPuzzleEditor.Logic;
using Xunit;

namespace TrickyTowersPuzzleEditor.Logic.Tests
{
    public class FallSpeedTests
    {
        [Theory]
        [InlineData(2f, 2f, 0.7f, 2f)]
        [InlineData(7f, 2f, 0.7f, 5.5f)]
        [InlineData(12f, 2f, 0.7f, 9f)]
        [InlineData(12f, 2f, 1f, 12f)]
        public void Scale_HeightIncreaseOnly(float vanilla, float start, float factor, float expected)
        {
            Assert.Equal(expected, FallSpeed.Scale(vanilla, start, factor), 3);
        }

        [Fact]
        public void ClampFactor_Bounds()
        {
            Assert.Equal(FallSpeed.MinFactor, FallSpeed.ClampFactor(0f));
            Assert.Equal(FallSpeed.MaxFactor, FallSpeed.ClampFactor(2f));
            Assert.Equal(FallSpeed.DefaultFactor, FallSpeed.ClampFactor(float.NaN));
        }
    }
}
