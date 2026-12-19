using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PaneRescueRepair;

namespace Game.Tests.EditMode
{
    // All examples are WORKING_VALUE.
    public class B7913Tests
    {
        const CargoFit.Feature Rack = CargoFit.Feature.Pallets;

        [Test]
        public void CompleteWindowsBeatOneExpensiveWindowAtExactLimit()
        {
            var panes = new[]
            {
                new Pane("A", "1", 5), new Pane("Z", "2", 1),
                new Pane("B", "1", 3), new Pane("Z", "1", 1),
                new Pane("B", "2", 0), new Pane("C", "1", 0)
            };
            var original = (Pane[])panes.Clone();
            for (int run = 0; run < 2; run++)
            {
                var choice = Select(Rack | CargoFit.Feature.Refrigeration, panes, 5);
                Assert.AreEqual(CargoFit.Verdict.Compatible, choice.Fit);
                Assert.AreEqual(Status.Restored, choice.Outcome);
                Assert.AreEqual(5L, choice.Result.Minutes);
                CollectionAssert.AreEqual(new[] { "B", "Z" }, choice.Result.WindowIds);
                CollectionAssert.AreEqual(new[] { original[1], original[2], original[3] }, choice.Result.Repairs);
                CollectionAssert.AreEqual(original, panes);
            }
        }

        [Test]
        public void TimeBeforeOrdinalIdRegardlessOfInputOrder()
        {
            var panes = new[]
            {
                new Pane("a", "1", 2), new Pane("A", "1", 3),
                new Pane("Z", "1", 2), new Pane("z", "1", 1)
            };
            for (int run = 0; run < 2; run++)
            {
                var plan = Select(Rack, panes, 4).Result;
                Assert.AreEqual(3L, plan.Minutes);
                CollectionAssert.AreEqual(new[] { "Z", "z" }, plan.WindowIds);
                Array.Reverse(panes);
            }
        }

        [Test]
        public void NoPartialCreditOrIntactWindows()
        {
            var panes = new[] { new Pane("A", "1", 1), new Pane("A", "2", 2), new Pane("B", "1", 0) };
            foreach (long limit in new long[] { 0, 2 })
            {
                var choice = Select(Rack, panes, limit);
                Assert.AreEqual(Status.NoSolution, choice.Outcome);
                Assert.IsNull(choice.Result);
            }
            Assert.AreEqual(Status.NoSolution, Select(Rack, Array.Empty<Pane>(), 10).Outcome);
            Assert.AreEqual(Status.NoSolution, Select(Rack, new[] { panes[2] }, 10).Outcome);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var choice = Select(declared, null, -1);
            Assert.AreEqual(expected, choice.Fit);
            Assert.IsNull(choice.Outcome);
            Assert.IsNull(choice.Result);
        }

        [Test]
        public void RejectsBadDefinitionsAndOverflow()
        {
            Invalid(null);
            Invalid(new[] { new Pane(null, "1", 1) });
            Invalid(new[] { new Pane("A", " ", 1) });
            Invalid(new[] { new Pane("A", "1", -1) });
            Invalid(new[] { new Pane("A", "1", 0), new Pane("A", "1", 1) });
            Invalid(new[] { new Pane("A", "1", long.MaxValue), new Pane("A", "2", 1) });
            Invalid(Array.Empty<Pane>(), -1);
        }

        static void Invalid(Pane[] panes, long limit = 1)
        {
            var choice = Select(Rack, panes, limit);
            Assert.AreEqual(Status.InvalidData, choice.Outcome);
            Assert.IsNull(choice.Result);
        }

        [Test]
        public void NeverWrapsWhenNextWindowExceedsRemainingMinutes()
        {
            var panes = new[] { new Pane("A", "1", long.MaxValue), new Pane("B", "1", 1) };
            var plan = Select(Rack, panes, long.MaxValue).Result;
            Assert.AreEqual(1L, plan.Minutes);
            CollectionAssert.AreEqual(new[] { "B" }, plan.WindowIds);
            Assert.AreEqual(long.MaxValue, Select(Rack, new[] { panes[0] }, long.MaxValue).Result.Minutes);
        }
    }
}
