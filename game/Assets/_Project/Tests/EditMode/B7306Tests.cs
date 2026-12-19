using System;
using NUnit.Framework;
using Game.Gameplay;
using Gate = Game.Gameplay.BalloonMeetGate;
using R = Game.Gameplay.BalloonMeetGate.Reservation;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample simulation minutes and reservation IDs.
    public class B7306Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void CheckSlot(long open, long close, long arrival, long duration,
            R[] busy, long expected, long wait)
        {
            var result = Gate.Find(Pallets | CargoFit.Feature.Refrigeration,
                open, close, arrival, duration, busy);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Gate.Status.Scheduled, result.State);
            Assert.AreEqual(expected, result.Service?.Start);
            Assert.AreEqual(expected + duration, result.Service?.End);
            Assert.AreEqual(wait, result.Service?.WaitMinutes);
        }

        [Test]
        public void MergesTouchingNestedAndOverlappingWithoutReordering()
        {
            var busy = new[] { new R("b", 20, 33), new R("A", 5, 20),
                new R("a", 5, 9), new R("c", 30, 40) };
            var original = (R[])busy.Clone();
            CheckSlot(10, 50, 12, 10, busy, 40, 28);
            CheckSlot(10, 50, 12, 10, busy, 40, 28);
            CollectionAssert.AreEqual(original, busy);
        }

        [Test]
        public void SkipsShortGapAndUsesExactGap()
        {
            var busy = new[] { new R("x", 19, 25), new R("y", 35, 60) };
            CheckSlot(10, 50, 8, 10, busy, 25, 17);
            CheckSlot(10, 50, 8, 9, busy, 10, 2);
        }

        [Test]
        public void ArrivalAtEndAndAcrossMidnight()
        {
            CheckSlot(1420, 1450, 1435, 15, new[] { new R("x", 0, 1435),
                new R("y", 1450, 1460) }, 1435, 0);
            CheckSlot(0, long.MaxValue, 0, long.MaxValue, Array.Empty<R>(), 0, 0);
        }

        private static void CheckFailure(Gate.Status state, long open, long close,
            long arrival, long duration, params R[] busy)
        {
            var result = Gate.Find(Pallets, open, close, arrival, duration, busy);
            Assert.AreEqual(state, result.State);
            Assert.IsNull(result.Service);
        }

        [Test]
        public void NoRoomEvenAtTimeLimit()
        {
            const Gate.Status no = Gate.Status.NoSlot;
            CheckFailure(no, 0, 20, 0, 10, new R("a", 9, 11));
            CheckFailure(no, 0, 20, 20, 1);
            CheckFailure(no, 0, long.MaxValue, long.MaxValue - 1, 2);
            CheckFailure(no, 0, 20, 1, 1, new R("a", 0, long.MaxValue));
        }

        [Test]
        public void RejectsMalformedDefinitionsEvenAfterFreeGap()
        {
            const Gate.Status bad = Gate.Status.InvalidInput;
            CheckFailure(bad, -1, 20, 0, 1);
            CheckFailure(bad, 1, 1, 0, 1);
            CheckFailure(bad, 0, 20, -1, 1);
            CheckFailure(bad, 0, 20, 0, 0);
            CheckFailure(bad, 0, 20, 0, 1, null);
            CheckFailure(bad, 0, 20, 0, 1, new R(" ", 2, 4));
            CheckFailure(bad, 0, 20, 0, 1, new R(null, 2, 4));
            CheckFailure(bad, 0, 20, 0, 1, new R("a", -1, 4));
            CheckFailure(bad, 0, 20, 0, 1, new R("a", 5, 5));
            CheckFailure(bad, 0, 20, 0, 1, new R("a", 6, 5));
            CheckFailure(bad, 0, 20, 0, 1, new R("a", 2, 4), new R("a", 25, 30));
        }

        [Test]
        public void CargoVerdictPrecedesScheduling()
        {
            CheckCargo(null, CargoFit.Verdict.Unknown);
            CheckCargo((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            CheckCargo(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        private static void CheckCargo(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Gate.Find(declared, 0, 10, 0, 1, Array.Empty<R>());
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Gate.Status.CargoRejected, result.State);
            Assert.IsNull(result.Service);
        }
    }
}
