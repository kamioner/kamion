using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PuppetVenueDock;

namespace Game.Tests.EditMode
{
    // Fictional scenario, WORKING_VALUE.
    public class B11009Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Dock[] Docks = { new Dock("B", 480, 600), new Dock("A", 500, 600) };
        private static readonly Reservation[] Empty = new Reservation[0];

        [Test]
        public void EarliestGapAcrossOverlappingBookingsIsRepeatable()
        {
            var bookings = new[]
            {
                new Reservation("late", "B", 530, 560),
                new Reservation("second", "B", 490, 510),
                new Reservation("first", "B", 470, 495),
                new Reservation("other", "A", 500, 520)
            };
            var result = Choose(Pallets, 485, 20, Docks, bookings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual("B", result.Selection.Value.DockId);
            Assert.AreEqual(510L, result.Selection.Value.Start);
            Assert.AreEqual(530L, result.Selection.Value.End);
            Assert.AreEqual(25L, result.Selection.Value.WaitMinutes);
            Assert.AreEqual(result, Choose(Pallets, 485, 20, Docks, bookings));
            Assert.AreEqual("late", bookings[0].Id);
            Assert.AreEqual("B", Docks[0].Id);
        }

        [Test]
        public void EndsExactlyAtReservationStart()
        {
            var bookings = new[] { new Reservation("r", "B", 500, 600) };
            var slot = Choose(Pallets, 470, 20, Docks, bookings).Selection.Value;
            Assert.AreEqual("B", slot.DockId);
            Assert.AreEqual(480L, slot.Start);
            Assert.AreEqual(500L, slot.End);
            Assert.AreEqual(10L, slot.WaitMinutes);
            Assert.AreEqual("A", Choose(Pallets, 470, 21, Docks, bookings).Selection.Value.DockId);
        }

        [Test]
        public void OrdinalTieAtClosingTime()
        {
            var docks = new[] { new Dock("a", 0, 600), new Dock("Z", 0, 600) };
            var slot = Choose(Pallets, 580, 20, docks, Empty).Selection.Value;
            Assert.AreEqual("Z", slot.DockId);
            Assert.AreEqual(0L, slot.WaitMinutes);
            Assert.AreEqual(600L, slot.End);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Choose(null, 0, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.CargoRejected, unknown.Status);
            Assert.IsFalse(unknown.Selection.HasValue);
            var rejected = Choose(CargoFit.Feature.Refrigeration, 480, 20, Docks, Empty);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            Assert.AreEqual(Outcome.CargoRejected, rejected.Status);
            Assert.IsFalse(rejected.Selection.HasValue);
        }

        [Test]
        public void RejectsMalformedCalendarsAndTimes()
        {
            var r = new Reservation("r", "B", 490, 500);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 1, null, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 1, Docks, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, -1, 1, Docks, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 0, Docks, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 1, new[] { Docks[0], Docks[0] }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 1, new[] { new Dock(" ", 0, 1) }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 1, new[] { new Dock("B", 1, 1) }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 1, Docks, new[] { r, r }).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 1, Docks, new[] { new Reservation("r", "b", 1, 2) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 1, Docks, new[] { new Reservation("r", "B", 2, 1) }).Status);
        }

        [Test]
        public void NoRoomAndOverflowAreDistinct()
        {
            const long end = long.MaxValue;
            var docks = new[] { new Dock("B", end - 5, end) };
            var full = Choose(Pallets, 0, 6, docks, Empty);
            Assert.AreEqual(Outcome.NoSlot, full.Status);
            Assert.IsFalse(full.Selection.HasValue);
            Assert.AreEqual(end, Choose(Pallets, 0, 5, docks, Empty).Selection.Value.End);
            var invalid = Choose(Pallets, end - 1, 2, docks, Empty);
            Assert.AreEqual(Outcome.InvalidData, invalid.Status);
            Assert.IsFalse(invalid.Selection.HasValue);
        }
    }
}
