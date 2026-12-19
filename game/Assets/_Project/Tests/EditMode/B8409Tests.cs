using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.MicrofilmDryWait;

namespace Game.Tests.EditMode
{
    public sealed class B8409Tests
    {
        // WORKING_VALUE: fictional archive temperatures and simulation minutes.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FirstInclusiveThresholdIsRepeatableAcrossMidnight()
        {
            var rules = new[] { new Rule(10, 5), new Rule(20, 15) };
            var result = Evaluate(Pallets, -4, 6, 1438, 1443, rules);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.OnTime, result.Status);
            Assert.AreEqual(5L, result.WaitMinutes);
            Assert.AreEqual(1443L, result.ReadyMinute);
            Assert.AreEqual(result, Evaluate(Pallets, -4, 6, 1438, 1443, rules));
            Assert.AreEqual(result, Evaluate(Pallets, 6, -4, 1438, 1443, rules));
            Assert.AreEqual(new Rule(10, 5), rules[0]);
            Assert.AreEqual(new Rule(20, 15), rules[1]);
        }

        [Test]
        public void LastThresholdAndOneTenthBeyond()
        {
            var rules = new[] { new Rule(10, 5), new Rule(20, 15) };
            var late = Evaluate(Pallets, 0, 20, 100, 114, rules);
            Assert.AreEqual(Outcome.Late, late.Status);
            Assert.AreEqual(115L, late.ReadyMinute);
            Assert.AreEqual(15L, late.WaitMinutes);
            var missing = Evaluate(Pallets, 0, 21, 100, 200, rules);
            Assert.AreEqual(Outcome.NoRule, missing.Status);
            Assert.IsNull(missing.WaitMinutes);
            Assert.IsNull(missing.ReadyMinute);
            Assert.AreEqual(Outcome.NoRule, Evaluate(Pallets, int.MinValue, int.MaxValue,
                0, 0, new[] { new Rule(int.MaxValue, 0) }).Status);
        }

        [Test]
        public void ZeroWaitAndLargestRepresentableMinute()
        {
            var result = Evaluate(Pallets, 0, 0, long.MaxValue, long.MaxValue, new[] { new Rule(0, 0) });
            Assert.AreEqual(Outcome.OnTime, result.Status);
            Assert.AreEqual(long.MaxValue, result.ReadyMinute);
            Assert.AreEqual(0L, result.WaitMinutes);
        }

        [Test]
        public void InvalidTableOrTimeHasNoSchedule()
        {
            void Invalid(Rule[] rules, long arrival = 0, long deadline = 0)
            {
                var result = Evaluate(Pallets, 0, 0, arrival, deadline, rules);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.WaitMinutes);
                Assert.IsNull(result.ReadyMinute);
            }

            var first = new Rule(1, 1);
            Invalid(null);
            Invalid(new Rule[0]);
            Invalid(new[] { new Rule(-1, 1) });
            Invalid(new[] { first, new Rule(1, 2) });
            Invalid(new[] { first, new Rule(0, 2) });
            Invalid(new[] { first, new Rule(2, -1) });
            Invalid(new[] { first }, -1);
            Invalid(new[] { first }, 0, -1);
            Invalid(new[] { first }, long.MaxValue);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Evaluate(declared, 0, 0, -1, -1, null);
                Assert.AreEqual(expected, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.WaitMinutes);
                Assert.IsNull(result.ReadyMinute);
            }

            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }
    }
}
