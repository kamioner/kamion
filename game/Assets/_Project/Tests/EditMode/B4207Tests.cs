using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ApiaryDock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic schedules in simulation minutes.
    public class B4207Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly string[] One = { "A" };
        static readonly Reservation[] Empty = new Reservation[0];

        [Test]
        public void CargoGatePrecedesScheduleValidation()
        {
            Assert.AreEqual(Status.Unknown, Find(null, -1, 0, 0, null, null).Status);
            Assert.AreEqual(Status.Unknown, Find((CargoFit.Feature)8, 0, 5, 1, One, Empty).Status);
            Assert.AreEqual(Status.Incompatible, Find(CargoFit.Feature.None, -1, 0, 0, null, null).Status);
        }

        [Test]
        public void MergesUnsortedOverlapsAndRepeatsWithoutChangingInputs()
        {
            var blocks = new[] {
                new Reservation("A", 18, 30), new Reservation("A", 5, 20),
                new Reservation("A", 19, 21), new Reservation("A", 18, 30)
            };
            var copy = (Reservation[])blocks.Clone();
            var result = Find(Pallets, 10, 40, 10, One, blocks);
            Assert.AreEqual(Status.Found, result.Status);
            Assert.AreEqual(new Reservation("A", 30, 40), result.Slot);
            CollectionAssert.AreEqual(copy, blocks);
        }

        [Test]
        public void ExactGapTouchesBothReservations()
        {
            var blocks = new[] { new Reservation("A", 0, 10), new Reservation("A", 15, 25) };
            Assert.AreEqual(new Reservation("A", 10, 15), Find(Pallets, 10, 20, 5, One, blocks).Slot);
        }

        [Test]
        public void EarlierDockWinsBeforeOrdinalTieBreak()
        {
            var docks = new[] { "a", "Z", "A" };
            var blocks = new[] { new Reservation("A", 0, 12), new Reservation("Z", 0, 8) };
            Assert.AreEqual(new Reservation("Z", 8, 13), Find(Pallets, 8, 20, 5, docks, blocks).Slot);
            CollectionAssert.AreEqual(new[] { "a", "Z", "A" }, docks);
        }

        [Test]
        public void DoesNotSumShortGaps()
        {
            var blocks = new[] { new Reservation("A", 4, 6), new Reservation("A", 10, 12) };
            var result = Find(Pallets, 0, 16, 5, One, blocks);
            Assert.AreEqual(Status.NoSlot, result.Status);
            Assert.IsNull(result.Slot);
            Assert.AreEqual(Status.NoSlot, Find(Pallets, 5, 5, 1, One, Empty).Status);
            Assert.AreEqual(Status.NoSlot, Find(Pallets, 0, 5, 1, new string[0], Empty).Status);
        }

        [Test]
        public void EndNeverWraps()
        {
            const long end = long.MaxValue;
            Assert.AreEqual(Status.NoSlot, Find(Pallets, end - 1, end, 2, One, Empty).Status);
            Assert.AreEqual(new Reservation("A", end - 1, end), Find(Pallets, end - 1, end, 1, One, Empty).Slot);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndWindow()
        {
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, 5, 1, null, Empty).Status);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, 5, 1, One, null).Status);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, 5, 1, new[] { "A", "A" }, Empty).Status);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, 5, 1, new[] { " " }, Empty).Status);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, -1, 5, 1, One, Empty).Status);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 6, 5, 1, One, Empty).Status);
            Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, 5, 0, One, Empty).Status);
        }

        [Test]
        public void RejectsInvalidBlocksEvenOutsideWindow()
        {
            foreach (var bad in new[] {
                new Reservation("B", 8, 9), new Reservation("", 1, 2),
                new Reservation("A", -1, 1), new Reservation("A", 8, 8),
                new Reservation("A", 9, 8)
            })
                Assert.AreEqual(Status.InvalidData, Find(Pallets, 0, 5, 1, One, new[] { bad }).Status);
        }
    }
}
