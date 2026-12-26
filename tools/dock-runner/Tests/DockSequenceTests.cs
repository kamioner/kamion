using Game.Gameplay;
using Xunit;
using static Game.Gameplay.DockSequence.Shot;

namespace DockRunner.Tests
{
    public sealed class DockSequenceTests
    {
        [Fact]
        public void AutomaticCutsUseRealSeconds()
        {
            Assert.Equal(Ramp, DockSequence.At(0, false, true));
            Assert.Equal(Ramp, DockSequence.At(3.49, false, true));
            Assert.Equal(Trail, DockSequence.At(3.5, false, true));
            Assert.Equal(Trail, DockSequence.At(8.49, false, true));
            Assert.Equal(Payout, DockSequence.At(8.5, false, true));
            Assert.Equal(Payout, DockSequence.At(30, false, true));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(.02)]
        [InlineData(3.5)]
        [InlineData(7)]
        public void SkipEitherShotImmediately(double elapsed) =>
            Assert.Equal(Payout, DockSequence.At(elapsed, true, true));

        [Fact]
        public void NoInventedTrailAfterPlacementOrLoad()
        {
            Assert.Equal(Ramp, DockSequence.At(0, false, false));
            Assert.Equal(Payout, DockSequence.At(3.5, false, false));
        }
    }
}
