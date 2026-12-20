using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BrassStageDockSlot;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fictional amphitheatre schedule in simulation minutes.
    public class B10909Tests
    {
        private const CargoFit.Feature Freight = CargoFit.Feature.Pallets;

        [Test]
        public void EarliestGapWinsAfterOverlappingBookingsWithoutChangingInput()
        {
            var bookings = new (long, long)[] { (1480, 1490), (1440, 1460), (1430, 1450), (1441, 1445) };
            var original = bookings.Clone();
            var docks = new[] { new Dock("A", 1465, 1510), new Dock("B", 1420, 1500, bookings) };
            var result = Find(Freight, 1435, 15, docks);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Found, result.State);
            var slot = result.Selection.Value;
            Assert.AreEqual("B", slot.DockId);
            Assert.AreEqual(1460L, slot.Start);
            Assert.AreEqual(1475L, slot.End);
            Assert.AreEqual(25L, slot.WaitMinutes);
            Assert.AreEqual(result, Find(Freight, 1435, 15, docks));
            Assert.AreEqual(original, bookings);
            Assert.AreEqual("A", docks[0].Id);
        }

        [Test]
        public void ExactGapTouchesBothReservations()
        {
            var result = Find(Freight, 20, 10, new[] { new Dock("X", 0, 50, (30, 50), (0, 20)) });
            Assert.AreEqual(Status.Found, result.State);
            Assert.AreEqual(20L, result.Selection.Value.Start);
            Assert.AreEqual(30L, result.Selection.Value.End);
            Assert.AreEqual(0L, result.Selection.Value.WaitMinutes);
        }

        [Test]
        public void SkipsShortGapAndFinishesAtClosing()
        {
            var result = Find(Freight, 0, 10, new[] { new Dock("X", 10, 40, (19, 30)) });
            Assert.AreEqual(30L, result.Selection.Value.WaitMinutes);
            Assert.AreEqual(40L, result.Selection.Value.End);
        }

        [Test]
        public void OrdinalTieIsIndependentOfDockOrder()
        {
            var a = new Dock("a", 12, 30);
            var z = new Dock("Z", 12, 30);
            var first = Find(Freight, 9, 5, new[] { a, z });
            Assert.AreEqual("Z", first.Selection.Value.DockId);
            Assert.AreEqual(3L, first.Selection.Value.WaitMinutes);
            Assert.AreEqual(first, Find(Freight, 9, 5, new[] { z, a }));
        }

        [Test]
        public void NoRoomIsDistinctFromBadInput()
        {
            var result = Find(Freight, 10, 8, new[] { new Dock("A", 0, 25, (17, 18)) });
            Assert.AreEqual(Status.NoSlot, result.State);
            Assert.IsNull(result.Selection);
            Assert.AreEqual(Status.NoSlot, Find(Freight, 0, 1, new Dock[0]).State);
        }

        [Test]
        public void RejectsMalformedScheduleEvenAfterFindingASlot()
        {
            var valid = new Dock("A", 0, 20);
            foreach (var bad in new[] {
                new Dock("A", 10, 30), new Dock(" ", 0, 20), new Dock(null, 0, 1),
                new Dock("B", -1, 1), new Dock("B", 3, 3), new Dock("B", 4, 3),
                new Dock("B", 0, 5, null), new Dock("B", 0, 5, (-1, 2)),
                new Dock("B", 0, 5, (3, 3)), new Dock("B", 0, 5, (4, 2)) })
            {
                var result = Find(Freight, 0, 1, new[] { valid, bad });
                Assert.AreEqual(Status.InvalidInput, result.State);
                Assert.IsNull(result.Selection);
            }
        }

        [Test]
        public void ValidatesTimesAndPreventsWraparound()
        {
            const long max = long.MaxValue;
            var docks = new[] { new Dock("A", max - 1, max) };
            Assert.AreEqual(Status.InvalidInput, Find(Freight, 0, 1, null).State);
            Assert.AreEqual(Status.InvalidInput, Find(Freight, -1, 1, docks).State);
            Assert.AreEqual(Status.InvalidInput, Find(Freight, 0, 0, docks).State);
            Assert.AreEqual(Status.InvalidInput, Find(Freight, max, 1, docks).State);
            Assert.AreEqual(Status.NoSlot, Find(Freight, 0, 2, docks).State);
            Assert.AreEqual(max, Find(Freight, 0, 1, docks).Selection.Value.End);
        }

        [Test]
        public void MissingDeclarationStopsBeforeValidation()
        {
            var result = Find(null, -1, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Status.CargoRejected, result.State);
            Assert.IsNull(result.Selection);
        }

        [Test]
        public void MissingPalletSupportBlocksFreeDock()
        {
            var result = Find(CargoFit.Feature.None, 0, 1, new[] { new Dock("X", 0, 10) });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Status.CargoRejected, result.State);
            Assert.IsNull(result.Selection);
        }
    }
}
