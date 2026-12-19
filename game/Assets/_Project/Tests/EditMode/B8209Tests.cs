using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryShelfSlack;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: simulation minutes, not real shelf life recommendations.
    public class B8209Tests
    {
        const Feature Ready = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void MidnightAndLastBatchLimitDelay()
        {
            var order = new[] { new Batch("Z", 1400, 60, 8), new Batch("A", 1410, 45, 7) };
            var result = Evaluate(Ready | Feature.LooseBulk, 1435, order);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            var plan = result.Schedule;
            Assert.AreEqual(true, plan.Feasible);
            Assert.AreEqual(2, plan.Completions.Count);
            var first = plan.Completions[0];
            var last = plan.Completions[1];
            Assert.AreEqual(("Z", 1443L, 1460L, 17L), (first.Id, first.EndMinute, first.DeadlineMinute, first.SlackMinutes));
            Assert.AreEqual(("A", 1450L, 1455L, 5L), (last.Id, last.EndMinute, last.DeadlineMinute, last.SlackMinutes));
            Assert.AreEqual("A", plan.Critical.Id);
            Assert.AreEqual(5L, plan.MaxAdditionalDelayMinutes);
            Assert.AreEqual(0L, plan.MaxLatenessMinutes);
            Assert.AreEqual(true, Evaluate(Ready, 1440, order).Schedule.Feasible);
            Assert.AreEqual(1L, Evaluate(Ready, 1441, order).Schedule.MaxLatenessMinutes);
        }

        [Test]
        public void ExactDeadlineAtLongLimit()
        {
            var plan = Evaluate(Ready, long.MaxValue - 1, new[] { new Batch("B", 0, long.MaxValue, 1) }).Schedule;
            Assert.AreEqual(true, plan.Feasible);
            Assert.AreEqual(0L, plan.Critical.SlackMinutes);
            Assert.AreEqual(0L, plan.MaxAdditionalDelayMinutes);
            Assert.AreEqual(0L, plan.MaxLatenessMinutes);
        }

        [Test]
        public void WorstLatenessIncludesAlreadyExpiredBatch()
        {
            var plan = Evaluate(Ready, 20, new[] {
                new Batch("B", 0, 10, 4), new Batch("A", 10, 15, 2), new Batch("C", 20, 20, 3)
            }).Schedule;
            Assert.AreEqual(false, plan.Feasible);
            Assert.AreEqual("B", plan.Critical.Id);
            Assert.AreEqual(-14L, plan.Critical.SlackMinutes);
            Assert.AreEqual(14L, plan.MaxLatenessMinutes);
            Assert.AreEqual(0L, plan.MaxAdditionalDelayMinutes);
            Assert.AreEqual(-1L, plan.Completions[1].SlackMinutes);
            Assert.AreEqual(11L, plan.Completions[2].SlackMinutes);
        }

        [Test]
        public void OrdinalTiePreservesOrderAndRepeats()
        {
            var order = new[] { new Batch("a", 0, 4, 2), new Batch("A", 0, 5, 1) };
            var copy = (Batch[])order.Clone();
            var first = Evaluate(Ready, 0, order).Schedule;
            var second = Evaluate(Ready, 0, order).Schedule;
            Assert.AreEqual("A", first.Critical.Id);
            Assert.AreEqual("a", first.Completions[0].Id);
            Assert.AreEqual(first.Critical, second.Critical);
            for (int i = 0; i < order.Length; i++)
            {
                Assert.AreEqual(copy[i], order[i]);
                Assert.AreEqual(first.Completions[i], second.Completions[i]);
            }
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8, Feature.None, Feature.Pallets, Feature.Refrigeration })
            {
                var expected = declaration == null || declaration == (Feature)8 ? Verdict.Unknown : Verdict.Incompatible;
                var result = Evaluate(declaration, 0, new[] { new Batch("A", 0, 2, 1) });
                Assert.AreEqual(expected, result.Fit);
                Assert.AreEqual(null, result.Schedule);
                Assert.AreEqual(expected, Evaluate(declaration, -1, null).Fit);
            }
        }

        [Test]
        public void InvalidInputNeverReturnsPartialPlan()
        {
            void Invalid(long arrival, params Batch[] order)
            {
                var result = Evaluate(Ready, arrival, order);
                Assert.AreEqual(Verdict.Compatible, result.Fit);
                Assert.AreEqual(null, result.Schedule);
            }

            var valid = new Batch("A", 0, 1, 1);
            Invalid(-1, valid);
            Invalid(0, null);
            Invalid(0);
            Invalid(0, valid, valid);
            foreach (string id in new[] { null, "", " ", " A", "A " })
                Invalid(0, new Batch(id, 0, 1, 1));
            Invalid(0, new Batch("A", -1, 1, 1));
            Invalid(0, new Batch("A", 1, 1, 1));
            foreach (long value in new[] { 0L, -1L, long.MinValue })
            {
                Invalid(0, new Batch("A", 0, value, 1));
                Invalid(0, new Batch("A", 0, 1, value));
            }
            Invalid(1, new Batch("A", 1, long.MaxValue, 1));
            Invalid(long.MaxValue - 1, valid, new Batch("B", 0, 1, 1));
        }
    }
}
