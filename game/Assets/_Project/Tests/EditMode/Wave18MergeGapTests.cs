using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class Wave18MergeGapTests
    {
        // WORKING_VALUE: synthetic Dojlidy exit, seconds. No measured road data.
        static readonly (double, double)[] MainRoad = { (0, 2), (5, 7) };

        [TestCase(1, false)]
        [TestCase(3, false)] // Cab clears at 4, trailer still occupies the lane at 5.
        [TestCase(7, true)]  // Entire [7,11) observed clear.
        public void DojlidyExit(double start, bool expected)
        {
            Assert.That(MergeGap.IsClear(start, start + 1, start + 4, MainRoad, 11),
                Is.EqualTo(expected));
        }

        [TestCase(2, 5, true)]
        [TestCase(1.999, 5, false)]
        [TestCase(2, 5.001, false)]
        public void ExactFitBetweenCars(double entry, double rearExit, bool expected)
        {
            Assert.That(MergeGap.IsClear(entry, 3, rearExit, MainRoad, 11), Is.EqualTo(expected));
        }

        [Test]
        public void RequiresKnownOccupancyThroughRearExit()
        {
            Assert.That(MergeGap.IsClear(7, 8, 11, null, 11), Is.False);
            Assert.That(MergeGap.IsClear(7, 8, 11, MainRoad, 10), Is.False);
            Assert.That(MergeGap.IsClear(7, 8, 11, System.Array.Empty<(double, double)>(), 11), Is.True);
        }

        [TestCase(double.NaN, 2)]
        [TestCase(0, double.PositiveInfinity)]
        [TestCase(2, 2)]
        [TestCase(2, 1)]
        public void InvalidCarCannotConfirmGap(double enter, double exit)
        {
            Assert.That(MergeGap.IsClear(7, 8, 11, new[] { (enter, exit) }, 11), Is.False);
        }

        [Test]
        public void RejectsUnknownOrReversedPlayerTimes()
        {
            Assert.That(MergeGap.IsClear(7, 8, double.NaN, MainRoad, 11), Is.False);
            Assert.That(MergeGap.IsClear(7, 9, 8, MainRoad, 11), Is.False);
        }
    }
}
