using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PaneRescueSwap;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All example counts are WORKING_VALUE.
    public class B7904Tests
    {
        private static void Check(Stop[] queue, Outcome status, int? minimum = null,
            string peak = null, int? free = null, Feature? declared = Feature.Pallets,
            Verdict verdict = Verdict.Compatible)
        {
            var result = Evaluate(declared, queue, free);
            Assert.That(result.Fit, Is.EqualTo(verdict));
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.MinimumFree, Is.EqualTo(minimum));
            Assert.That(result.FirstPeakId, Is.EqualTo(peak));
        }

        [Test]
        public void MoreReturnsAccumulate()
        {
            Check(new[] { new Stop("A", 3, 1), new Stop("B", 4, 2) },
                Outcome.Feasible, 6, "B", declared: Feature.Pallets | Feature.Refrigeration);
        }

        [Test]
        public void DeliveryOnlyNeedsNoReserve()
        {
            Check(new[] { new Stop("A", 0, 3) }, Outcome.Feasible, 0, free: 0);
        }

        [Test]
        public void EmptyRouteNeedsNoReserve()
        {
            Check(Array.Empty<Stop>(), Outcome.Feasible, 0);
        }

        [TestCase(4, Outcome.Feasible)]
        [TestCase(3, Outcome.InsufficientSpace)]
        public void PeakPrecedesDelivery(int free, Outcome status)
        {
            Check(new[] { new Stop("A", 4, 4) }, status, 4, "A", free);
        }

        [Test]
        public void EarlierDeliveryProvidesSpaceAndFirstTieWinsOnReplay()
        {
            var queue = new[] { new Stop("B", 0, 2), new Stop("Z", 5, 5), new Stop("a", 5, 0) };
            var original = (Stop[])queue.Clone();
            Check(queue, Outcome.Feasible, 3, "Z");
            Check(queue, Outcome.Feasible, 3, "Z");
            Assert.That(queue, Is.EqualTo(original));
        }

        [Test]
        public void IdsAreOrdinalAndMaximumFits()
        {
            Check(new[] { new Stop("A", int.MaxValue, 0), new Stop("a", 0, 1) },
                Outcome.Feasible, int.MaxValue, "A");
        }

        [Test]
        public void OverflowBeforeDeliveryIsInvalid()
        {
            Check(new[] { new Stop("A", int.MaxValue, 0), new Stop("B", 1, 1) }, Outcome.InvalidData);
        }

        [TestCase(null, 1, 0)]
        [TestCase("", 1, 0)]
        [TestCase(" ", 1, 0)]
        [TestCase("B", -1, 0)]
        [TestCase("B", 0, -1)]
        [TestCase("A", 1, 0)]
        public void InvalidDataOverridesEarlierShortfall(string id, int removed, int delivered)
        {
            Check(new[] { new Stop("A", 2, 0), new Stop(id, removed, delivered) },
                Outcome.InvalidData, free: 1);
        }

        [Test]
        public void MissingQueueAndNegativeCapacityAreInvalid()
        {
            Check(null, Outcome.InvalidData);
            Check(Array.Empty<Stop>(), Outcome.InvalidData, free: -1);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void CargoFitPrecedesValidation(Feature? declared, Verdict verdict)
        {
            Check(null, Outcome.NotEvaluated, declared: declared, verdict: verdict);
        }
    }
}
