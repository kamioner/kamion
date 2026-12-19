using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailExpoBoxes;

namespace Game.Tests.EditMode
{
    public sealed class B8514Tests
    {
        // WORKING_VALUE — fictional classes, stops and counts.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SeparateMaximaShareCapacityAtExactLimit()
        {
            var ids = new[] { "b", "A" };
            var route = new[]
            {
                new Stop("Z", ("A", 0L, 4L)),
                new Stop("A", ("b", 0L, 4L), ("A", 4L, 0L))
            };
            for (int run = 0; run < 2; run++)
            {
                var result = Evaluate(Pallets, ids, route, 4);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                Assert.AreEqual(new[] { "A", "b" }, result.Plan.Initial.Keys);
                Assert.AreEqual(new long[] { 0, 0 }, result.Plan.Initial.Values);
                Assert.AreEqual(4, result.Plan.Peak);
                Assert.IsTrue(result.Plan.Feasible);
                Assert.IsNull(result.Plan.FirstExcess);
            }
            Assert.AreEqual("b", ids[0]);
            Assert.AreEqual("Z", route[0].Id);
            Assert.AreEqual(("b", 0L, 4L), route[1].Lines[0]);
        }

        [Test]
        public void PrefixMinimumIncludesDeliveryBeforePickup()
        {
            var route = new[]
            {
                new Stop("Z", ("A", 3L, 2L), ("B", 0L, 1L)),
                new Stop("A", ("A", 4L, 8L), ("B", 3L, 0L)),
                new Stop("C", ("B", 0L, 5L))
            };
            var ids = new[] { "A", "B" };
            var plan = Evaluate(Pallets, ids, route, 7).Plan;
            Assert.AreEqual(5, plan.Initial["A"]);
            Assert.AreEqual(2, plan.Initial["B"]);
            Assert.AreEqual(13, plan.Peak);
            Assert.IsFalse(plan.Feasible);
            Assert.AreEqual(("A", 1L), plan.FirstExcess.Value);
            var departure = Evaluate(Pallets, ids, route, 5).Plan;
            Assert.IsNull(departure.FirstExcess.Value.StopId);
            Assert.AreEqual(2, departure.FirstExcess.Value.Units);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Evaluate(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var incompatible = Evaluate(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
            var invalid = Evaluate((CargoFit.Feature)8, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Plan);
        }

        [Test]
        public void InvalidDefinitionsAndCountsAreRejected()
        {
            var ids = new[] { "A" };
            var empty = Array.Empty<Stop>();
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null, empty, 0));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, ids, null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, ids, empty, -1));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { "A", "A" }, empty, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { " " }, empty, 0));
            void Check(params Stop[] route) => Evaluate(Pallets, ids, route, 0);
            Assert.Throws<ArgumentException>(() => Check(default(Stop)));
            Assert.Throws<ArgumentException>(() => Check(new Stop("X"), new Stop("X")));
            Assert.Throws<ArgumentException>(() => Check(new Stop("X", ("a", 1L, 0L))));
            Assert.Throws<ArgumentException>(() => Check(new Stop("X", ("A", 1L, 0L), ("A", 0L, 1L))));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Stop("X", ("A", -1L, 0L))));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Stop("X", ("A", 0L, -1L))));
        }

        [Test]
        public void CountBoundariesAndOverflow()
        {
            var ids = new[] { "A", "B" };
            const long max = long.MaxValue;
            Assert.AreEqual(0, Evaluate(Pallets, ids, Array.Empty<Stop>(), 0).Plan.Peak);
            var swap = new Stop("X", ("A", max, max));
            Assert.IsTrue(Evaluate(Pallets, ids, new[] { swap }, max).Plan.Feasible);
            var full = new Stop("Z", ("A", max, 0L));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, ids,
                new[] { full, new Stop("Y", ("A", 1L, 0L)) }, max));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, ids,
                new[] { full, new Stop("Y", ("B", 1L, 0L)) }, max));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, ids,
                new[] { swap, new Stop("Y", ("B", 0L, 1L)) }, max));
        }
    }
}
