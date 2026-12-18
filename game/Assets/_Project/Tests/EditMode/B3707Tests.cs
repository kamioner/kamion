using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LinenBaySwap;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample pallet quantities and site IDs.
    public class B3707Tests
    {
        private static readonly string[] Sites = { "Z", "a", "A" };

        [Test]
        public void RepeatedVisitsReachBothLimitsWithoutChangingInputs()
        {
            var visit = new Visit("Z", 1, 1);
            var route = new[] { visit, new Visit("A", 2, 0), visit };
            var result = Simulate(Feature.Pallets | Feature.Refrigeration, 4, 3, 4, 1, Sites, route);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(null, result.FailedIndex);
            Assert.AreEqual(3, result.States.Count);
            Assert.AreEqual(("Z", 3, 2), Snapshot(result, 0));
            Assert.AreEqual(("A", 1, 2), Snapshot(result, 1));
            Assert.AreEqual(("Z", 0, 3), Snapshot(result, 2));
            Assert.AreEqual(visit, route[0]);
            Assert.AreEqual(new Visit("A", 2, 0), route[1]);
            Assert.AreEqual(visit, route[2]);
            Assert.AreEqual("Z,a,A", string.Join(",", Sites));
        }

        private static (string, int, int) Snapshot(Result result, int index)
        {
            var state = result.States[index];
            return (state.SiteId, state.Clean, state.Returns);
        }

        [Test]
        public void FreedCleanSpaceCannotAcceptReturns()
        {
            var result = Simulate(Feature.Pallets, 4, 1, 4, 0, Sites,
                new[] { new Visit("Z", 1, 1), new Visit("Z", 3, 1), new Visit("A", 5, 0) });
            Assert.AreEqual(Outcome.ReturnsFull, result.Status);
            Assert.AreEqual(1, result.FailedIndex);
            Assert.AreEqual("Z", result.FailedSiteId);
            Assert.AreEqual(1, result.States.Count);
            Assert.AreEqual(("Z", 3, 1), Snapshot(result, 0));
        }

        [Test]
        public void DeliveryFailsBeforePickup()
        {
            var result = Simulate(Feature.Pallets, 3, 1, 1, 1, Sites, new[] { new Visit("a", 2, 1) });
            Assert.AreEqual(Outcome.InsufficientClean, result.Status);
            Assert.AreEqual(0, result.FailedIndex);
            Assert.AreEqual("a", result.FailedSiteId);
            Assert.AreEqual(0, result.States.Count);
        }

        [Test]
        public void PickupCannotWrapAtIntMax()
        {
            var result = Simulate(Feature.Pallets, 0, int.MaxValue, 0, 0, Sites,
                new[] { new Visit("A", 0, int.MaxValue), new Visit("A", 0, 1) });
            Assert.AreEqual(Outcome.ReturnsFull, result.Status);
            Assert.AreEqual(1, result.FailedIndex);
            Assert.AreEqual(int.MaxValue, result.States[0].Returns);
        }

        [Test]
        public void EmptyRouteNeedsNoSpace()
        {
            var result = Simulate(Feature.Pallets, 0, 0, 0, 0, Sites, new Visit[0]);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(0, result.States.Count);
        }

        [Test]
        public void FitGatePrecedesManifestValidation()
        {
            CheckGate(null, Verdict.Unknown);
            CheckGate((Feature)8, Verdict.Unknown);
            CheckGate(Feature.None, Verdict.Incompatible);
            CheckGate(Feature.Refrigeration, Verdict.Incompatible);
        }

        private static void CheckGate(Feature? declared, Verdict expected)
        {
            var result = Simulate(declared, -1, -1, -1, -1, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.AreEqual(0, result.States.Count);
            Assert.AreEqual(null, result.FailedIndex);
        }

        [Test]
        public void InvalidOpeningLoadsAndCapacities()
        {
            var route = new Visit[0];
            Invalid(Simulate(Feature.Pallets, -1, 1, 0, 0, Sites, route));
            Invalid(Simulate(Feature.Pallets, 1, -1, 0, 0, Sites, route));
            Invalid(Simulate(Feature.Pallets, 1, 1, -1, 0, Sites, route));
            Invalid(Simulate(Feature.Pallets, 1, 1, 0, -1, Sites, route));
            Invalid(Simulate(Feature.Pallets, 1, 1, 2, 0, Sites, route));
            Invalid(Simulate(Feature.Pallets, 1, 1, 0, 2, Sites, route));
        }

        [Test]
        public void InvalidManifestTakesPriorityOverShortage()
        {
            var route = new[] { new Visit("Z", 2, 0) };
            Invalid(Simulate(Feature.Pallets, 1, 1, 1, 0, null, route));
            Invalid(Simulate(Feature.Pallets, 1, 1, 1, 0, Sites, null));
            Invalid(Simulate(Feature.Pallets, 1, 1, 1, 0, new[] { "Z", "Z" }, route));
            Invalid(Simulate(Feature.Pallets, 1, 1, 1, 0, new[] { "Z", " " }, route));
            foreach (var bad in new[] { default(Visit), new Visit("", 0, 1), new Visit("z", 1, 0),
                         new Visit("Z", -1, 0), new Visit("Z", 0, -1) })
                Invalid(Simulate(Feature.Pallets, 1, 1, 1, 0, Sites, new[] { route[0], bad }));
        }

        private static void Invalid(Result result)
        {
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.FailedIndex);
            Assert.AreEqual(0, result.States.Count);
        }
    }
}
