using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class B1209Tests
    {
        // WORKING_VALUE: synthetic odometer readings and expected percentages.
        [TestCase(2, 6, 2, 20, 40)]
        [TestCase(2, 6, 0, 25, 25)]
        [TestCase(0, 0, 2, 0, 100)]
        [TestCase(0, 6, 0, 0, 0)]
        [TestCase(2, 0, 0, 100, 100)]
        public void BoundsIncludeAllMeasuredDistance(double empty, double loaded,
            double unknown, double lower, double upper)
        {
            var m = new EmptyMileage();
            m.Record(0, false);
            m.Record(empty, true);
            m.Record(empty + loaded, true);
            m.Record(empty + loaded + unknown, false, true);

            var result = EmptyShareBounds.Calculate(m);
            Assert.That(result.HasValue, Is.True);
            Assert.That(result.Value.LowerPercent, Is.EqualTo(lower));
            Assert.That(result.Value.UpperPercent, Is.EqualTo(upper));
            Assert.That(m.EmptyKm, Is.EqualTo(empty));
            Assert.That(m.LoadedKm, Is.EqualTo(loaded));
            Assert.That(m.UnresolvedKm, Is.EqualTo(unknown));
        }

        [Test]
        public void ZeroDistanceHasNoBoundsEvenAfterRollback()
        {
            var m = new EmptyMileage();
            m.Record(2, false);
            m.Record(2, true);
            Assert.That(EmptyShareBounds.Calculate(m), Is.Null);
            m.Record(0, false);
            Assert.That(EmptyShareBounds.Calculate(m), Is.Null);
        }
    }
}
