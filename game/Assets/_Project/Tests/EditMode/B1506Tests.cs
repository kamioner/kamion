using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1506Tests
    {
        // WORKING_VALUE, metres.
        [TestCase(13, 3, 0, 0.5, false)]
        [TestCase(13, 3.5, 0, 0, true)]
        [TestCase(12, 4, 1, 0, false)]
        [TestCase(11, 3, 2, 0.5, false)]
        [TestCase(3.5, 13, 9.5, 0, false)]
        [TestCase(14, 4, 0, 0, true)]
        public void ReportsEachAxisWithoutRotation(double length, double width,
            double missingLength, double missingWidth, bool fits)
        {
            var result = BayShortfall.Calculate(length, width, 12, 2.5, 1);
            Assert.AreEqual(13d, result.MinimumLength);
            Assert.AreEqual(3.5, result.MinimumWidth);
            Assert.AreEqual(missingLength, result.LengthShortfall);
            Assert.AreEqual(missingWidth, result.WidthShortfall);
            Assert.AreEqual(fits, result.Fits);
            Assert.AreEqual(TruckBayFit.Fits(length, width, 12, 2.5, 1), result.Fits);
        }

        [Test]
        public void ZeroMarginAllowsExactFit()
        {
            Assert.IsTrue(BayShortfall.Calculate(12, 2.5, 12, 2.5, 0).Fits);
        }

        [Test]
        public void RejectsMissingAndInvalidMeasurements()
        {
            Assert.Throws<ArgumentNullException>(() => BayShortfall.Calculate(null, 3, 12, 2, 1));
            Assert.Throws<ArgumentNullException>(() => BayShortfall.Calculate(13, 3, 12, 2, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(13, 0, 12, 2, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(13, 3, -1, 2, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(13, 3, 12, double.NaN, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(double.PositiveInfinity, 3, 12, 2, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(13, 3, 12, 2, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BayShortfall.Calculate(13, 3, double.MaxValue, 2, double.MaxValue));
        }
    }
}
