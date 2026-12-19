using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryCrateLoan;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — dane próbne w sztukach.
    public class B8202Tests
    {
        const Feature Ready = Feature.Pallets | Feature.Refrigeration;

        static void Plan(int limit, Outcome status, int start, int peak, params Stop[] route)
        {
            var result = Evaluate(Ready, route, limit);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(status, result.Operation.Value.Status);
            Assert.AreEqual(start, result.Operation.Value.MinimumStart);
            Assert.AreEqual(peak, result.Operation.Value.PeakAfterReturns);
        }

        [Test]
        public void LaterDemandRaisesEarlierPeakWithoutReordering()
        {
            var route = new[] { new Stop("z", 2, 5), new Stop("A", 7, 1) };
            var snapshot = (Stop[])route.Clone();
            Plan(7, Outcome.Feasible, 4, 7, route);
            Plan(7, Outcome.Feasible, 4, 7, route);
            Plan(6, Outcome.Infeasible, 4, 7, route);
            CollectionAssert.AreEqual(snapshot, route);
        }

        [Test]
        public void SameStopReturnsCannotFundDelivery()
        {
            Plan(3, Outcome.Feasible, 3, 3, new Stop("a", 3, 3));
            Plan(2, Outcome.Infeasible, 3, 0, new Stop("a", 3, 0));
        }

        [Test]
        public void LastReturnExceedsLimit()
        {
            Plan(4, Outcome.Infeasible, 1, 5, new Stop("A", 1, 2), new Stop("a", 2, 5));
        }

        [Test]
        public void ZeroStart()
        {
            Plan(2, Outcome.Feasible, 0, 2, new Stop("z", 0, 2), new Stop("a", 2, 0));
            Plan(0, Outcome.Feasible, 0, 0, new Stop("a", 0, 0));
            Plan(0, Outcome.Feasible, 0, 0);
        }

        static void Invalid(int limit, params Stop[] route)
        {
            var result = Evaluate(Ready, route, limit);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Operation.Value.Status);
            Assert.IsNull(result.Operation.Value.MinimumStart);
            Assert.IsNull(result.Operation.Value.PeakAfterReturns);
        }

        [Test]
        public void InvalidInputTakesPriorityOverCapacity()
        {
            Invalid(0, null);
            Invalid(-1);
            Invalid(0, default(Stop));
            Invalid(0, new Stop(" ", 0, 0));
            Invalid(0, new Stop("a", 1, 0), new Stop("a", 0, 0));
            Invalid(0, new Stop("a", -1, 0));
            Invalid(0, new Stop("a", 0, -1));
        }

        [Test]
        public void CountBounds()
        {
            const int max = int.MaxValue;
            Plan(max, Outcome.Feasible, max, max, new Stop("a", max, max), new Stop("b", max, max));
            Invalid(max, new Stop("a", max, 0), new Stop("b", 1, 0));
            Invalid(max, new Stop("a", 0, max), new Stop("b", 0, 1));
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8, Feature.None,
                         Feature.Pallets, Feature.Refrigeration })
            {
                var result = Evaluate(declaration, null, -1);
                var expected = declaration == null || declaration == (Feature)8
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible;
                Assert.AreEqual(expected, result.Fit);
                Assert.IsNull(result.Operation);
            }
        }
    }
}
