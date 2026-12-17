using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BikeHandoverSlot;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE, in simulation minutes.
    public class B3009Tests
    {
        private static readonly Window[] Driver = { new Window(15, 30), new Window(0, 15) };
        private static readonly Window[] Staff = { new Window(18, 22), new Window(8, 18) };

        private static void Check(CargoFit.Feature? declared, long arrival, int count,
            long prep, long perBike, Window[] driver, Window[] staff, Status expected,
            long? start = null, long? end = null)
        {
            var result = Find(declared, arrival, count, prep, perBike, driver, staff);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(start, result.Slot?.Start);
            Assert.AreEqual(end, result.Slot?.End);
        }

        [Test]
        public void EndsExactlyAtShiftEndAfterMergingBothSides()
        {
            Check(Pallets, 10, 3, 3, 3, Driver, Staff, Status.Found, 10, 22);
        }

        [Test]
        public void SkipsShortOverlapAndStopsAtFirstFit()
        {
            var driver = new[] { new Window(40, 60), new Window(10, 30), new Window(0, 9) };
            var staff = new[] { new Window(0, 11), new Window(12, 50), new Window(13, 14) };
            Check(Pallets, 0, 2, 2, 4, driver, staff, Status.Found, 12, 22);
        }

        [Test]
        public void DoesNotBridgeGaps()
        {
            var split = new[] { new Window(8, 15), new Window(16, 22) };
            Check(Pallets, 10, 3, 3, 3, Driver, split, Status.NoSlot);
            Check(Pallets, 10, 3, 3, 3, new Window[0], Staff, Status.NoSlot);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Check(null, -1, 0, 0, 0, null, null, Status.Unknown);
            Check(None, -1, 0, 0, 0, null, null, Status.Incompatible);
        }

        [Test]
        public void RejectsInvalidData()
        {
            Check(Pallets, 0, 1, -1, 2, Driver, Staff, Status.InvalidInput);
            Check(Pallets, -1, 1, 1, 1, Driver, Staff, Status.InvalidInput);
            Check(Pallets, 0, 0, 1, 1, Driver, Staff, Status.InvalidInput);
            Check(Pallets, 0, 1, 0, 0, Driver, Staff, Status.InvalidInput);
            Check(Pallets, 0, 1, 1, 1, null, Staff, Status.InvalidInput);
            Check(Pallets, 0, 1, 1, 1, Driver, new[] { new Window(9, 8) }, Status.InvalidInput);
        }

        [Test]
        public void ChecksDurationAndEndOverflow()
        {
            const long max = long.MaxValue;
            Check(Pallets, 0, 2, 0, max, Driver, Staff, Status.InvalidInput);
            Check(Pallets, 0, 1, 1, max, Driver, Staff, Status.InvalidInput);
            Check(Pallets, max, 1, 0, 1, Driver, Staff, Status.InvalidInput);
            var last = new[] { new Window(max - 1, max) };
            Check(Pallets, max - 1, 1, 0, 1, last, last, Status.Found, max - 1, max);
        }
    }
}
