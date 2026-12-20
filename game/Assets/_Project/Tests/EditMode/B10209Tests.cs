using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryRangeDock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament schedule.
    public class B10209Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Dock[] One = { new Dock("A", 10, 60) };
        private static readonly Reservation[] Free = Array.Empty<Reservation>();

        [Test]
        public void EarliestGapIsRepeatableAndLeavesInputIntact()
        {
            var docks = new[] { new Dock("A", 40, 90), new Dock("B", 10, 80) };
            var busy = new[] {
                new Reservation("B", 25, 35), new Reservation("B", 12, 30),
                new Reservation("B", 13, 15), new Reservation("A", 45, 70)
            };
            for (int i = 0; i < 2; i++)
            {
                var result = Choose(Pallets, 11, 10, docks, busy);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Outcome.Assigned, result.Status);
                var slot = result.Choice.Value;
                Assert.AreEqual("B", slot.DockId);
                Assert.AreEqual(35L, slot.Start);
                Assert.AreEqual(45L, slot.End);
                Assert.AreEqual(24L, slot.WaitMinutes);
            }
            Assert.AreEqual(25L, busy[0].Start);
            Assert.AreEqual("A", docks[0].Id);
        }

        [Test]
        public void ServiceTouchesBothReservations()
        {
            var busy = new[] { new Reservation("A", 5, 15), new Reservation("A", 25, 60) };
            var slot = Choose(Pallets, 10, 10, One, busy).Choice.Value;
            Assert.AreEqual(15L, slot.Start);
            Assert.AreEqual(25L, slot.End);
            Assert.AreEqual(5L, slot.WaitMinutes);
            var refused = Choose(Pallets, 10, 11, One, busy);
            Assert.AreEqual(Outcome.Infeasible, refused.Status);
            Assert.IsNull(refused.Choice);
        }

        [Test]
        public void OrdinalTieAcrossMidnight()
        {
            var docks = new[] { new Dock("a", 1435, 1445), new Dock("Z", 1435, 1445) };
            var slot = Choose(Pallets, 1430, 10, docks, Free).Choice.Value;
            Assert.AreEqual("Z", slot.DockId);
            Assert.AreEqual(1445L, slot.End);
            Assert.AreEqual(5L, slot.WaitMinutes);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            var unknown = Choose(null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.CargoRejected, unknown.Status);
            Assert.IsNull(unknown.Choice);
            var missing = Choose(CargoFit.Feature.None, 10, 1, One, Free);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.AreEqual(Outcome.CargoRejected, missing.Status);
            Assert.IsNull(missing.Choice);
        }

        [Test]
        public void InvalidInputCannotProducePartialChoice()
        {
            void Invalid(long arrival, long duration, Dock[] docks, Reservation[] busy)
            {
                var result = Choose(Pallets, arrival, duration, docks, busy);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Choice);
            }
            Invalid(-1, 1, One, Free);
            Invalid(0, 0, One, Free);
            Invalid(long.MaxValue, 1, One, Free);
            Invalid(0, 1, null, Free);
            Invalid(0, 1, One, null);
            Invalid(0, 1, new[] { One[0], One[0] }, Free);
            Invalid(0, 1, new[] { new Dock(" ", 0, 1) }, Free);
            Invalid(0, 1, new[] { new Dock("A", 1, 1) }, Free);
            Invalid(0, 1, One, new[] { new Reservation("a", 1, 2) });
            Invalid(0, 1, One, new[] { new Reservation("A", 20, 19) });
        }

        [Test]
        public void LateOpeningCannotWrapEndTime()
        {
            var docks = new[] { new Dock("A", long.MaxValue - 1, long.MaxValue) };
            Assert.AreEqual(Outcome.Infeasible, Choose(Pallets, 0, 2, docks, Free).Status);
            var slot = Choose(Pallets, long.MaxValue - 1, 1, docks, Free).Choice.Value;
            Assert.AreEqual(long.MaxValue, slot.End);
            Assert.AreEqual(0L, slot.WaitMinutes);
        }
    }
}
