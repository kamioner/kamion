using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoHallDock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional hall schedules.
    public class B10509Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, long, long)[] Docks = { ("A", 0, 100) };
        static readonly (string, string, long, long)[] Empty = Array.Empty<(string, string, long, long)>();

        [Test]
        public void EarliestGapAcrossMidnightIsRepeatable()
        {
            var docks = new[] { ("A", 1460L, 1500L), ("B", 1400L, 1480L) };
            var bookings = new[] { ("r2", "B", 1440L, 1450L), ("r1", "B", 1420L, 1445L),
                ("r3", "B", 1470L, 1480L) };
            var original = bookings.Clone();
            var result = Select(Pallets, 1430, 20, docks, bookings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Selected, result.State);
            Assert.AreEqual(("B", 1450L, 20L), result.Slot.Value);
            Assert.AreEqual(result, Select(Pallets, 1430, 20, docks, bookings));
            CollectionAssert.AreEqual((Array)original, bookings);
        }

        [Test]
        public void EndsExactlyAtBookingStart()
        {
            var result = Select(Pallets, 30, 20, Docks, new[] { ("r", "A", 50L, 90L) });
            Assert.AreEqual(("A", 30L, 0L), result.Slot.Value);
        }

        [Test]
        public void OrdinalTieAtOpeningAndExactClose()
        {
            var docks = new[] { ("a", 30L, 50L), ("Z", 30L, 50L) };
            Assert.AreEqual(("Z", 30L, 10L), Select(Pallets, 20, 20, docks, Empty).Slot.Value);
        }

        [Test]
        public void NoRoomAfterBooking()
        {
            var result = Select(Pallets, 31, 20, Docks, new[] { ("r", "A", 50L, 90L) });
            Assert.AreEqual(Status.Unavailable, result.State);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Select(null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Slot);
            var rejected = Select(CargoFit.Feature.None, 0, 1, Docks, Empty);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.AreEqual(Status.CargoRejected, rejected.State);
            Assert.IsNull(rejected.Slot);
        }

        [Test]
        public void InvalidInputCannotProduceSelection()
        {
            Assert.AreEqual(Status.InvalidData, Select(Pallets, -1, 1, Docks, Empty).State);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, 0, 0, Docks, Empty).State);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, 0, 1, null, Empty).State);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, 0, 1, new[] { Docks[0], Docks[0] }, Empty).State);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, 0, 1, new[] { (" ", 0L, 1L) }, Empty).State);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, 0, 1, new[] { ("A", 1L, 1L) }, Empty).State);
            var booking = ("r", "A", 1L, 2L);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, 0, 1, Docks, new[] { booking, booking }).State);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, 0, 1, Docks, new[] { ("r", "A", 2L, 1L) }).State);
            var orphan = Select(Pallets, 0, 1, Docks, new[] { ("r", "a", 1L, 2L) });
            Assert.AreEqual(Status.InvalidData, orphan.State);
            Assert.IsNull(orphan.Slot);
        }

        [Test]
        public void NoWrapAtLastMinute()
        {
            const long end = long.MaxValue;
            var docks = new[] { ("A", end - 1, end) };
            Assert.AreEqual(Status.InvalidData, Select(Pallets, end, 1, docks, Empty).State);
            Assert.AreEqual(Status.Unavailable, Select(Pallets, 0, 2, docks, Empty).State);
            Assert.AreEqual(("A", end - 1, end - 1), Select(Pallets, 0, 1, docks, Empty).Slot.Value);
        }
    }
}
