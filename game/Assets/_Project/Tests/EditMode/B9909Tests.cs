using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FloorballDockWindow;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament schedule, absolute simulation minutes.
    public class B9909Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Reservation[] Empty = new Reservation[0];

        [Test]
        public void EarliestGapIsRepeatableAndLeavesInputsIntact()
        {
            var docks = new[] { new Dock("Z", 1400, 1500), new Dock("A", 1450, 1500) };
            var bookings = new[] {
                new Reservation("late", "Z", 1430, 1445),
                new Reservation("early", "Z", 1390, 1435),
                new Reservation("nested", "Z", 1410, 1420)
            };
            var original = (Reservation[])bookings.Clone();
            var first = Find(Pallets, 1410, 20, docks, bookings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Cargo);
            Assert.AreEqual(Status.Scheduled, first.State);
            var slot = first.Result.Value;
            Assert.AreEqual("Z", slot.DockId);
            Assert.AreEqual(1445, slot.Start);
            Assert.AreEqual(1465, slot.End);
            Assert.AreEqual(35, slot.WaitMinutes);
            Assert.AreEqual(first, Find(Pallets, 1410, 20, docks, bookings));
            CollectionAssert.AreEqual(original, bookings);
            CollectionAssert.AreEqual(new[] { new Dock("Z", 1400, 1500), new Dock("A", 1450, 1500) }, docks);
        }

        [Test]
        public void ServiceTouchesBothReservations()
        {
            var result = Find(Pallets, 10, 10, new[] { new Dock("A", 0, 40) },
                new[] { new Reservation("x", "A", 0, 10), new Reservation("y", "A", 20, 40) });
            Assert.AreEqual(10, result.Result.Value.Start);
            Assert.AreEqual(20, result.Result.Value.End);
            Assert.AreEqual(0, result.Result.Value.WaitMinutes);
        }

        [Test]
        public void OrdinalTieAtClosingTime()
        {
            var result = Find(Pallets, 1, 5, new[] { new Dock("a", 5, 10), new Dock("Z", 5, 10) }, Empty);
            Assert.AreEqual("Z", result.Result.Value.DockId);
            Assert.AreEqual(4, result.Result.Value.WaitMinutes);
        }

        [Test]
        public void LateOpeningCannotWrapAround()
        {
            var result = Find(Pallets, 0, 2, new[] { new Dock("A", long.MaxValue - 1, long.MaxValue) }, Empty);
            Assert.AreEqual(Status.NoWindow, result.State);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void InvalidInputIsDistinctFromNoWindow()
        {
            var dock = new Dock("A", 0, 40);
            var docks = new[] { dock };
            var booking = new Reservation("x", "A", 10, 20);
            void Invalid(long arrival, long duration, Dock[] ramps, Reservation[] bookings)
            {
                var result = Find(Pallets, arrival, duration, ramps, bookings);
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.IsNull(result.Result);
            }
            Invalid(-1, 1, docks, Empty);
            Invalid(0, 0, docks, Empty);
            Invalid(long.MaxValue, 1, docks, Empty);
            Invalid(0, 1, null, Empty);
            Invalid(0, 1, docks, null);
            Invalid(0, 1, new[] { dock, dock }, Empty);
            Invalid(0, 1, new[] { new Dock(" ", 0, 40) }, Empty);
            Invalid(0, 1, new[] { new Dock("A", 40, 40) }, Empty);
            Invalid(0, 1, docks, new[] { booking, booking });
            Invalid(0, 1, docks, new[] { new Reservation("x", "a", 10, 20) });
            Invalid(0, 1, docks, new[] { new Reservation("x", "A", 20, 10) });
            Invalid(0, 1, docks, new[] { new Reservation(null, "A", 10, 20) });
        }

        [Test]
        public void CargoIsCheckedBeforeSchedule()
        {
            var unknown = Find(null, 0, 1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Cargo);
            Assert.AreEqual(Status.CargoRejected, unknown.State);
            Assert.IsNull(unknown.Result);
            var rejected = Find(CargoFit.Feature.None, 0, 1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Cargo);
            Assert.AreEqual(Status.CargoRejected, rejected.State);
            Assert.IsNull(rejected.Result);
        }
    }
}
