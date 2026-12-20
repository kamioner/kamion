using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PetanqueClubDockSlot;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament schedule, in simulation minutes.
    public class B10409Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Reservation[] Empty = Array.Empty<Reservation>();

        [Test]
        public void EarliestGapAcrossDocksIsRepeatable()
        {
            var docks = new[] { new Dock("A", 125, 200), new Dock("B", 80, 160) };
            var busy = new[] { new Reservation("B", 135, 150), new Reservation("B", 95, 110),
                new Reservation("B", 85, 100), new Reservation("B", 117, 120) };
            var result = Find(Pallets, 90, 10, docks, busy);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Assigned, result.Status);
            var slot = result.Selection.Value;
            Assert.AreEqual("B", slot.DockId);
            Assert.AreEqual(120L, slot.Start);
            Assert.AreEqual(130L, slot.End);
            Assert.AreEqual(30L, slot.WaitMinutes);
            Assert.AreEqual(result, Find(Pallets, 90, 10, docks, busy));
            Assert.AreEqual(135L, busy[0].Start);
            Assert.AreEqual("A", docks[0].Id);
        }

        [Test]
        public void ServiceTouchesBothReservations()
        {
            var result = Find(Pallets, 1440, 15, new[] { new Dock("R", 1430, 1500) },
                new[] { new Reservation("R", 1420, 1440), new Reservation("R", 1455, 1510) });
            Assert.AreEqual(Outcome.Assigned, result.Status);
            Assert.AreEqual(0L, result.Selection.Value.WaitMinutes);
            Assert.AreEqual(1455L, result.Selection.Value.End);
        }

        [Test]
        public void OrdinalTieAndExactClosing()
        {
            var docks = new[] { new Dock("a", 10, 20), new Dock("Z", 10, 20) };
            var slot = Find(Pallets, 5, 10, docks, Empty).Selection.Value;
            Assert.AreEqual("Z", slot.DockId);
            Assert.AreEqual(5L, slot.WaitMinutes);
            Assert.AreEqual(20L, slot.End);
        }

        [Test]
        public void FragmentedTimeCannotBeCombined()
        {
            var result = Find(Pallets, 0, 6, new[] { new Dock("A", 0, 15) },
                new[] { new Reservation("A", 5, 10) });
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.IsNull(result.Selection);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 1, Array.Empty<Dock>(), Empty).Status);
        }

        [Test]
        public void CargoVerdictPrecedesScheduleValidation()
        {
            var unknown = Find(null, 0, 1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.CargoRejected, unknown.Status);
            Assert.IsNull(unknown.Selection);
            var incompatible = Find(CargoFit.Feature.None, 0, 1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.CargoRejected, incompatible.Status);
            Assert.IsNull(incompatible.Selection);
        }

        [Test]
        public void RejectsInvalidScheduleAndReferences()
        {
            var dock = new Dock("A", 0, 20);
            var docks = new[] { dock };
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, null, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, docks, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, -1, 1, docks, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 0, docks, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, new[] { dock, dock }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, new[] { new Dock(" ", 0, 1) }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, new[] { new Dock("B", 2, 2) }, Empty).Status);
            var missing = Find(Pallets, 0, 1, docks, new[] { new Reservation("a", 1, 3) });
            Assert.AreEqual(Outcome.InvalidData, missing.Status);
            Assert.IsNull(missing.Selection);
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, 0, 1, docks,
                new[] { new Reservation("A", 3, 2) }).Status);
        }

        [Test]
        public void EndOfTimelineDoesNotWrap()
        {
            const long end = long.MaxValue;
            var docks = new[] { new Dock("A", end - 1, end) };
            Assert.AreEqual(Outcome.InvalidData, Find(Pallets, end - 1, 2, docks, Empty).Status);
            Assert.AreEqual(Outcome.NoSlot, Find(Pallets, 0, 2, docks, Empty).Status);
            Assert.AreEqual(end, Find(Pallets, 0, 1, docks, Empty).Selection.Value.End);
        }
    }
}
