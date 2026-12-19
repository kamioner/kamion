using System;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.CycleStageSignSweep;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic signs, points and simulation minutes.
    public class B8911Tests
    {
        private static readonly (string, string)[] Map = { ("A", "P") };

        [Test]
        public void WrongPointThenCollectionAtSameMinute()
        {
            var scans = new[] { (0L, "A", "Q"), (0L, "A", "P"), (1L, "A", "Q") };
            var result = Evaluate(Feature.Pallets, Map, scans);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { Outcome.WrongPoint, Outcome.Collected, Outcome.Repeat },
                result.Plan.Outcomes);
            Assert.IsTrue(result.Plan.Complete);
        }

        [Test]
        public void MissingAndForeignAreRepeatableWithoutReorderingInputs()
        {
            var map = new[] { ("a", "P"), ("Z", "P"), ("B", "Q") };
            var scans = new[] { (1L, "A", "P"), (2L, "a", "p"), (long.MaxValue, "B", "Q") };
            var first = Evaluate(Feature.Pallets, map, scans).Plan;
            var second = Evaluate(Feature.Pallets, map, scans).Plan;
            CollectionAssert.AreEqual(new[] { Outcome.ForeignId, Outcome.WrongPoint, Outcome.Collected },
                first.Outcomes);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, first.MissingIds);
            CollectionAssert.AreEqual(first.Outcomes, second.Outcomes);
            CollectionAssert.AreEqual(first.MissingIds, second.MissingIds);
            CollectionAssert.AreEqual(new[] { ("a", "P"), ("Z", "P"), ("B", "Q") }, map);
            CollectionAssert.AreEqual(new[] { (1L, "A", "P"), (2L, "a", "p"), (long.MaxValue, "B", "Q") }, scans);
        }

        [Test]
        public void NoScansLeavesSignMissing()
        {
            var plan = Evaluate(Feature.Pallets, Map, Array.Empty<(long, string, string)>()).Plan;
            Assert.IsFalse(plan.Complete);
            CollectionAssert.AreEqual(new[] { "A" }, plan.MissingIds);
        }

        [Test]
        public void CargoGatePrecedesScenarioProcessing()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var blocked = Evaluate(Feature.None, null, null);
            Assert.AreEqual(Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void RejectsMalformedScenario()
        {
            var scans = new[] { (1L, "A", "P") };
            Assert.Throws<ArgumentNullException>(() => Evaluate(Feature.Pallets, null, scans));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Feature.Pallets, Map, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Feature.Pallets,
                new[] { ("A", "P"), ("A", "Q") }, scans));
            Assert.Throws<ArgumentException>(() => Evaluate(Feature.Pallets, new[] { (" ", "Q") }, scans));
            Assert.Throws<ArgumentException>(() => Evaluate(Feature.Pallets, Map, new[] { (0L, "A", "") }));
            Assert.Throws<ArgumentException>(() => Evaluate(Feature.Pallets, Map, new[] { (-1L, "A", "P") }));
            Assert.Throws<ArgumentException>(() => Evaluate(Feature.Pallets, Map,
                new[] { (1L, "A", "P"), (0L, "A", "P") }));
        }
    }
}
