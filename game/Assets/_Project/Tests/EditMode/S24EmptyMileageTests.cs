using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    // WORKING_VALUE: all odometer readings and expected distances are synthetic km.
    public class S24EmptyMileageTests
    {
        [Test]
        public void ApproachAndReturnAreEmpty_OnlyPickupToDeliveryIsLoaded()
        {
            var mileage = new EmptyMileage();
            mileage.Record(100, false);
            mileage.Record(103.5, true);
            Assert.AreEqual(3.5, mileage.EmptyKm);
            mileage.Record(103.5, true);
            mileage.Record(116, false);
            mileage.Record(118, false);

            Assert.AreEqual(5.5, mileage.EmptyKm);
            Assert.AreEqual(12.5, mileage.LoadedKm);
            Assert.AreEqual(118 - 100, mileage.EmptyKm + mileage.LoadedKm);
            Assert.AreEqual(0, mileage.GapCount);
        }

        [Test]
        public void StationaryUnloadChangesTheNextLeg()
        {
            var mileage = new EmptyMileage();
            mileage.Record(40, true);
            mileage.Record(47, true);
            mileage.Record(47, false);
            mileage.Record(49, false);

            Assert.AreEqual(7, mileage.LoadedKm);
            Assert.AreEqual(2, mileage.EmptyKm);
            Assert.AreEqual(0, mileage.GapCount);
        }

        [Test]
        public void RollbackPreservesTotalsAndResumesFromNewBaseline()
        {
            var mileage = new EmptyMileage();
            mileage.Record(80, false);
            mileage.Record(84, true);
            mileage.Record(90, true);
            mileage.Record(1, false);
            mileage.Record(1, false);
            mileage.Record(3, false);

            TestContext.WriteLine($"WORKING_VALUE km: 80 empty -> 84 loaded -> 90 loaded -> 1 empty -> 1 empty -> 3 empty. Empty={mileage.EmptyKm}, loaded={mileage.LoadedKm}, gaps={mileage.GapCount}");
            Assert.AreEqual(1, mileage.GapCount);
            Assert.AreEqual(6, mileage.EmptyKm);
            Assert.AreEqual(6, mileage.LoadedKm);
        }

        [TestCase(-1d)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void InvalidReadingDoesNotChangeBaselineOrCargo(double invalid)
        {
            var mileage = new EmptyMileage();
            mileage.Record(12, true);
            Assert.Throws<ArgumentOutOfRangeException>(() => mileage.Record(invalid, false));
            mileage.Record(13, false);
            Assert.AreEqual(1, mileage.LoadedKm);
            Assert.AreEqual(0, mileage.EmptyKm);
            Assert.AreEqual(0, mileage.GapCount);
        }
    }
}
