using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveDockSlot;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times in simulation minutes.
    public class B8306Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Window[] Empty = Array.Empty<Window>();

        static Dock Open(string id, long from, long to) =>
            new Dock(id, new[] { new Window(from, to) }, Empty, Empty);

        [Test]
        public void OverlapAndNestedBlockLeaveExactlyEnoughTimeBeforeClosing()
        {
            var bookings = new[] { new Window(18, 19), new Window(10, 20) };
            var dock = new Dock("B", new[] { new Window(0, 40) }, bookings,
                new[] { new Window(15, 30) });
            var result = Find(Pallets, 8, 10, new[] { dock });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Found, result.Status);
            Assert.AreEqual("B", result.DockId);
            Assert.AreEqual(30, result.Slot.Value.Start);
            Assert.AreEqual(40, result.Slot.Value.End);
            Assert.AreEqual(18, bookings[0].Start);
        }

        [Test]
        public void EarlierStartWinsThenOrdinalIdRegardlessOfOrder()
        {
            var docks = new[] { Open("A", 18, 30), Open("a", 0, 30), Open("Z", 5, 30) };
            var first = Find(Pallets, 10, 5, docks);
            Assert.AreEqual("Z", first.DockId);
            Assert.AreEqual(10, first.Slot.Value.Start);
            Assert.AreEqual("A", docks[0].Id);
            Array.Reverse(docks);
            Assert.AreEqual(first, Find(Pallets, 10, 5, docks));
            Assert.AreEqual(first, Find(Pallets, 10, 5, docks));
        }

        [Test]
        public void BlockSpansShiftsAndSlotEndsAtNextBooking()
        {
            var hours = new[] { new Window(25, 30), new Window(0, 10), new Window(20, 25) };
            var dock = new Dock("R", hours, new[] { new Window(28, 30) },
                new[] { new Window(2, 22) });
            var result = Find(Pallets, 0, 6, new[] { dock });
            Assert.AreEqual(22, result.Slot.Value.Start);
            Assert.AreEqual(28, result.Slot.Value.End);
            Assert.AreEqual(25, hours[0].Start);
        }

        [Test]
        public void SeparateGapsCannotBeAdded()
        {
            var dock = new Dock("R", new[] { new Window(0, 12) }, Empty,
                new[] { new Window(5, 7) });
            var result = Find(Pallets, 0, 6, new[] { dock });
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.IsNull(result.Slot);
            Assert.IsNull(result.DockId);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 1, Array.Empty<Dock>()).Status);
        }

        [Test]
        public void CargoVerdictPrecedesScheduleValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var result = Find(feature, -1, 0, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ?
                    CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.DockId);
                Assert.IsNull(result.Slot);
            }
        }

        [Test]
        public void InvalidDefinitionsInvalidateEvenAnEarlierMatch()
        {
            var valid = Open("R", 0, 10);
            foreach (var bad in new[] { null, valid, Open(" ", 0, 3), Open("X", -1, 2),
                Open("X", 4, 4), new Dock("X", Empty, null, Empty),
                new Dock("X", Empty, Empty, new[] { new Window(5, 2) }) })
            {
                var result = Find(Pallets, 0, 1, new[] { valid, bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.DockId);
                Assert.IsNull(result.Slot);
            }
        }

        [Test]
        public void MinuteLimitsDoNotWrap()
        {
            var docks = new[] { Open("R", long.MaxValue - 1, long.MaxValue) };
            Assert.AreEqual(long.MaxValue, Find(Pallets, 0, 1, docks).Slot.Value.End);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 2, docks).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, long.MaxValue, 1, docks).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, -1, 1, docks).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 0, docks).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, null).Status);
        }
    }
}
