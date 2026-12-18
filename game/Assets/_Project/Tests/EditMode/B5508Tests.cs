using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlassArtCrew;

namespace Game.Tests
{
    // WORKING_VALUE: all sample schedules and durations, in simulation minutes.
    public sealed class B5508Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Worker[] Pair =
        {
            new Worker("W", Role.Warehouse), new Worker("I", Role.Installer)
        };

        [Test]
        public void TouchingShiftsAcrossMidnightEndExactlyAtClosing()
        {
            var shifts = new[]
            {
                new Shift("W", 1440, 1460), new Shift("I", 1430, 1455),
                new Shift("W", 1420, 1440), new Shift("I", 1455, 1460)
            };
            var result = Reserve(Pallets, 1435, 25, Pair, shifts);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Reserved, result.Status);
            Assert.AreEqual(1435L, result.Slot.Value.Start);
            Assert.AreEqual(1460L, result.Slot.Value.End);
        }

        [Test]
        public void GapCannotBeBridged()
        {
            var result = Reserve(Pallets, 0, 10, Pair, new[]
            {
                new Shift("W", 0, 6), new Shift("W", 7, 12), new Shift("I", 0, 12)
            });
            Assert.AreEqual(Outcome.Unavailable, result.Status);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void NoHandoverBetweenWorkers()
        {
            var workers = new[] { Pair[0], Pair[1], new Worker("Z", Role.Warehouse) };
            var shifts = new[] { new Shift("W", 0, 5), new Shift("Z", 5, 10), new Shift("I", 0, 10) };
            Assert.AreEqual(Outcome.Unavailable, Reserve(Pallets, 0, 6, workers, shifts).Status);
        }

        [Test]
        public void TouchingAcrossRolesGivesNoOverlap()
        {
            var shifts = new[] { new Shift("W", 0, 5), new Shift("I", 5, 10) };
            Assert.AreEqual(Outcome.Unavailable, Reserve(Pallets, 0, 1, Pair, shifts).Status);
        }

        [Test]
        public void SkipsShortOverlapAndKeepsEarliestContinuousRun()
        {
            var shifts = new[]
            {
                new Shift("W", 0, 40), new Shift("I", 0, 10), new Shift("I", 30, 40),
                new Shift("I", 12, 19), new Shift("I", 13, 14), new Shift("I", 18, 24)
            };
            var result = Reserve(Pallets, 5, 10, Pair, shifts);
            Assert.AreEqual(12L, result.Slot.Value.Start);
            Assert.AreEqual(22L, result.Slot.Value.End);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndLeavesInputUntouched()
        {
            var workers = new[] { Pair[0], Pair[1], new Worker("a", Role.Warehouse), new Worker("B", Role.Installer) };
            var shifts = new[]
            {
                new Shift("a", 0, 20), new Shift("I", 0, 20), new Shift("W", 7, 15),
                new Shift("B", 5, 15), new Shift("W", 5, 7)
            };
            var original = (Shift[])shifts.Clone();
            var first = Reserve(Pallets, 5, 10, workers, shifts);
            Assert.AreEqual("W", first.Slot.Value.WarehouseId);
            Assert.AreEqual("B", first.Slot.Value.InstallerId);
            Assert.AreEqual(first, Reserve(Pallets, 5, 10, workers, shifts));
            CollectionAssert.AreEqual(original, shifts);
            Array.Reverse(shifts);
            Assert.AreEqual(first, Reserve(Pallets, 5, 10, workers, shifts));
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Reserve(null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Slot);
            var blocked = Reserve(CargoFit.Feature.None, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.IsNull(blocked.Status);
            Assert.IsNull(blocked.Slot);
        }

        [Test]
        public void EmptyRosterIsValidButUnavailable()
        {
            var result = Reserve(Pallets, 0, 1, Array.Empty<Worker>(), Array.Empty<Shift>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Unavailable, result.Status);
            Assert.IsNull(result.Slot);
        }

        [Test]
        public void RejectsBadDefinitionsAndReferencesEvenAfterValidSlot()
        {
            var w = new Shift("W", 0, 10);
            var i = new Shift("I", 0, 10);
            Invalid(0, 1, null, new[] { w });
            Invalid(0, 1, Pair, null);
            Invalid(0, 1, new[] { Pair[0], Pair[0] }, new[] { w });
            Invalid(0, 1, new[] { new Worker(" ", Role.Installer) }, new[] { w });
            Invalid(0, 1, new[] { new Worker("W", (Role)99) }, new[] { w });
            Invalid(0, 1, Pair, new[] { w, i, w });
            Invalid(0, 1, Pair, new[] { w, i, new Shift("X", 20, 30) });
            Invalid(0, 1, Pair, new[] { new Shift(null, 0, 10) });
        }

        [Test]
        public void RejectsInvalidTimesAndOverflow()
        {
            var shifts = new[] { new Shift("W", 0, 10), new Shift("I", 0, 10) };
            Invalid(-1, 1, Pair, shifts);
            Invalid(0, 0, Pair, shifts);
            Invalid(long.MaxValue, 1, Pair, shifts);
            Invalid(0, 1, Pair, new[] { new Shift("W", -1, 1) });
            Invalid(0, 1, Pair, new[] { new Shift("W", 1, 1) });
            Invalid(0, 1, Pair, new[] { new Shift("W", 2, 1) });
        }

        [Test]
        public void LastRepresentableMinuteFits()
        {
            long end = long.MaxValue;
            var shifts = new[] { new Shift("W", end - 1, end), new Shift("I", end - 1, end) };
            Assert.AreEqual(end, Reserve(Pallets, end - 1, 1, Pair, shifts).Slot.Value.End);
            Assert.AreEqual(Outcome.Unavailable, Reserve(Pallets, 0, 2, Pair, shifts).Status);
        }

        private static void Invalid(long arrival, long duration, Worker[] workers, Shift[] shifts)
        {
            var result = Reserve(Pallets, arrival, duration, workers, shifts);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Slot);
        }
    }
}
