using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.DairyRecorder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic trip minutes and temperatures in tenths of a degree Celsius.
    public class B2608Tests
    {
        const CargoFit.Feature Full = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void EqualTolerance()
        {
            var result = Check(Full, 10, 25, 5, new (long, int)[] { (20,41), (15,40), (15,40) });
            Assert.That(result.Status, Is.EqualTo(Outcome.Continuous));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void FirstOfTwo()
        {
            var result = Check(Full, 10, 25, 5, new (long, int)[] { (24,40), (17,40), (11,40) });
            Assert.That(result.Status, Is.EqualTo(Outcome.Gap));
            Assert.That(result.FirstGap, Is.EqualTo((11L, 17L)));
        }

        [Test]
        public void Departure()
        {
            var result = Check(Full, 10, 25, 5, new (long, int)[] { (16,40) });
            Assert.That(result.Status, Is.EqualTo(Outcome.Gap));
            Assert.That(result.FirstGap, Is.EqualTo((10L, 16L)));
        }

        [Test]
        public void Arrival()
        {
            var result = Check(Full, 10, 25, 5, new (long, int)[] { (10,40), (14,-2) });
            Assert.That(result.Status, Is.EqualTo(Outcome.Gap));
            Assert.That(result.FirstGap, Is.EqualTo((14L, 25L)));
        }

        [Test]
        public void LateConflict()
        {
            var result = Check(Full, 10, 25, 5, new (long, int)[] { (20,40), (10,40), (20,41) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void BeforeTrip()
        {
            var result = Check(Full, 10, 25, 5, new (long, int)[] { (9,40) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void AtArrival()
        {
            var result = Check(Full, 10, 25, 5, new (long, int)[] { (25,40) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void Empty()
        {
            var result = Check(Full, 10, 25, 5, new (long, int)[] {  });
            Assert.That(result.Status, Is.EqualTo(Outcome.Gap));
            Assert.That(result.FirstGap, Is.EqualTo((10L, 25L)));
        }

        [Test]
        public void NoEvidence()
        {
            var result = Check(Full, 10, 25, 15, new (long, int)[] {  });
            Assert.That(result.Status, Is.EqualTo(Outcome.NoSamples));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void NegativeTolerance()
        {
            var result = Check(Full, 10, 25, -1, new (long, int)[] {  });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void NegativeStart()
        {
            var result = Check(Full, -1, 25, 5, new (long, int)[] {  });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void EmptyWindow()
        {
            var result = Check(Full, 10, 10, 5, new (long, int)[] {  });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void MissingSamples()
        {
            var result = Check(Full, 10, 25, 5, null);
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void Unknown()
        {
            var result = Check(null, 10, 25, 5, null);
            Assert.That(result.Status, Is.EqualTo(Outcome.Unknown));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void PalletsOnly()
        {
            var result = Check(CargoFit.Feature.Pallets, 10, 25, 5, null);
            Assert.That(result.Status, Is.EqualTo(Outcome.Incompatible));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void MaxMinute()
        {
            var result = Check(Full, long.MaxValue - 2, long.MaxValue, 1, new (long, int)[] { (long.MaxValue - 1, 40) });
            Assert.That(result.Status, Is.EqualTo(Outcome.Continuous));
            Assert.That(result.FirstGap, Is.Null);
        }

        [Test]
        public void ZeroTolerance()
        {
            var result = Check(Full, 10, 25, 0, new (long, int)[] { (10,40) });
            Assert.That(result.Status, Is.EqualTo(Outcome.Gap));
            Assert.That(result.FirstGap, Is.EqualTo((10L, 25L)));
        }
    }
}
