using NUnit.Framework;
using Game.Gameplay;
using Gate = Game.Gameplay.CycleStageGateSlot;
using Closure = Game.Gameplay.CycleStageGateSlot.Closure;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic simulation minutes.
    public class B8903Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SkipsShortGapAndMergesOverlapsWithoutChangingInput()
        {
            var input = new[] { new Closure("end", 40, 45), new Closure("b", 15, 23),
                new Closure("a", 10, 20), new Closure("A", 10, 12), new Closure("next", 25, 30) };
            var original = (Closure[])input.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Gate.Find(Pallets, 8, 3, input);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Gate.Outcome.Planned, result.Status);
                Assert.AreEqual(30L, result.Plan.Value.EntryMinute);
                Assert.AreEqual(33L, result.Plan.Value.ExitMinute);
                Assert.AreEqual(22L, result.Plan.Value.WaitMinutes);
                for (int j = 0; j < input.Length; j++)
                    Assert.AreEqual(original[j], input[j]);
            }
        }

        [Test]
        public void CanExitExactlyWhenGateCloses()
        {
            var plan = Gate.Find(Pallets, 12, 4,
                new[] { new Closure("a", 9, 12), new Closure("b", 16, 20) }).Plan.Value;
            Assert.AreEqual(0L, plan.WaitMinutes);
            Assert.AreEqual(16L, plan.ExitMinute);
        }

        [Test]
        public void TouchingClosuresAcrossMidnightLeaveFreeTail()
        {
            var plan = Gate.Find(Pallets, 1439, 5,
                new[] { new Closure("a", 1439, 1441), new Closure("b", 1441, 1444) }).Plan.Value;
            Assert.AreEqual(1444L, plan.EntryMinute);
            Assert.AreEqual(1449L, plan.ExitMinute);
            Assert.AreEqual(5L, plan.WaitMinutes);
        }

        [Test]
        public void RejectsInvalidDataEvenBeyondFirstGap()
        {
            void Invalid(long arrival, long duration, params Closure[] input)
            {
                var result = Gate.Find(Pallets, arrival, duration, input);
                Assert.AreEqual(Gate.Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Plan);
            }
            Invalid(-1, 1);
            Invalid(0, 0);
            Invalid(0, -1);
            Invalid(0, 1, null);
            Invalid(0, 1, new Closure(" ", 2, 3));
            Invalid(0, 1, new Closure("x", -1, 3));
            Invalid(0, 1, new Closure("x", 3, 3));
            Invalid(0, 1, new Closure("x", 4, 3));
            Invalid(0, 1, new Closure("x", 2, 3), new Closure("x", 6, 8));
        }

        [Test]
        public void CargoVerdictPrecedesPlanning()
        {
            var unknown = Gate.Find(null, 0, 1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Gate.Outcome.CargoBlocked, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var blocked = Gate.Find(CargoFit.Feature.None, 0, 1, new Closure[0]);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Gate.Outcome.CargoBlocked, blocked.Status);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void DistinguishesLastRepresentableExitFromOverflow()
        {
            var last = Gate.Find(Pallets, long.MaxValue - 1, 1, new Closure[0]);
            Assert.AreEqual(long.MaxValue, last.Plan.Value.ExitMinute);
            var beyond = Gate.Find(Pallets, 0, 1, new[] { new Closure("x", 0, long.MaxValue) });
            Assert.AreEqual(Gate.Outcome.Infeasible, beyond.Status);
            Assert.IsNull(beyond.Plan);
        }
    }
}
