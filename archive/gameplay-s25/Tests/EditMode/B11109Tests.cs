using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.DartsVenueDockSlot;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional schedules in simulation minutes.
    public class B11109Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string, long, long)[] Empty = Array.Empty<(string, long, long)>();

        [Test]
        public void EarliestGapIsRepeatableAndLeavesSchedulesIntact()
        {
            var docks = new[] { ("A", 125L, 160L), ("B", 80L, 150L) };
            var busy = new[] { ("B", 110L, 118L), ("B", 90L, 112L), ("B", 95L, 101L) };
            var original = busy.Clone();
            var result = Find(Pallets, 100, 15, docks, busy);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Assigned, result.Status);
            var slot = result.Booking.Value;
            Assert.AreEqual(("B", 118L, 133L, 18L), (slot.DockId, slot.Start, slot.End, slot.WaitMinutes));
            Assert.AreEqual(result, Find(Pallets, 100, 15, docks, busy));
            Assert.AreEqual(original, busy);
            Assert.AreEqual(("A", 125L, 160L), docks[0]);
        }

        [Test]
        public void FitsExactlyBetweenReservations()
        {
            var result = Find(Pallets, 85, 10, new[] { ("R", 70L, 130L) },
                new[] { ("R", 80L, 90L), ("R", 100L, 130L) });
            var slot = result.Booking.Value;
            Assert.AreEqual(("R", 90L, 100L, 5L), (slot.DockId, slot.Start, slot.End, slot.WaitMinutes));
        }

        [Test]
        public void OrdinalTieAtClosingTime()
        {
            var docks = new[] { ("a", 1450L, 1460L), ("Z", 1450L, 1460L) };
            var slot = Find(Pallets, 1440, 10, docks, Empty).Booking.Value;
            Assert.AreEqual(("Z", 10L), (slot.DockId, slot.WaitMinutes));
        }

        [Test]
        public void ShortGapsCannotBeCombined()
        {
            var result = Find(Pallets, 0, 6, new[] { ("A", 0L, 15L) }, new[] { ("A", 5L, 10L) });
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.IsNull(result.Booking);
        }

        [Test]
        public void InvalidInputCannotProduceBooking()
        {
            var docks = new[] { ("R", 0L, 10L) };
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, -1, 1, docks, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 0, docks, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, null, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, docks, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, new[] { docks[0], docks[0] }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, new[] { (" ", 0L, 2L) }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, new[] { ("R", 2L, 2L) }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, docks, new[] { ("R", 3L, 2L) }).Status);
            var unknownDock = Find(Pallets, 0, 1, docks, new[] { ("r", 1L, 3L) });
            Assert.AreEqual(Outcome.InvalidData, unknownDock.Status);
            Assert.IsNull(unknownDock.Booking);
        }

        [Test]
        public void HandlesMinuteLimit()
        {
            const long max = long.MaxValue;
            var docks = new[] { ("R", max - 1, max) };
            Assert.AreEqual(max, Find(Pallets, max - 1, 1, docks, Empty).Booking.Value.End);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 2, docks, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, max, 1, docks, Empty).Status);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Find(null, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.CargoRejected, unknown.Status);
            Assert.IsNull(unknown.Booking);
            var incompatible = Find(CargoFit.Feature.None, 0, 1, new[] { ("R", 0L, 10L) }, Empty);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.CargoRejected, incompatible.Status);
            Assert.IsNull(incompatible.Booking);
        }
    }
}
