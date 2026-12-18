using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PipeLiftTrips;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic lift limits and crate masses in grams.
    public class B5406Tests
    {
        [Test]
        public void FillsInOrderAndChargesCrewAgain()
        {
            var queue = new[] { new Crate("Z", 50), new Crate("a", 40),
                new Crate("A", 30), new Crate("B", 50), new Crate("C", 1) };
            var result = Plan(Feature.Pallets | Feature.Refrigeration, 100, 20, 4, queue);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Planned, result.Operation.Status);
            var trips = result.Operation.Trips;
            Assert.AreEqual(new long[] { 70, 90, 71 }, trips.Select(x => x.GrossMassG).ToArray());
            Assert.AreEqual(new[] { "Z", "a", "A", "B", "C" },
                trips.SelectMany(x => x.Crates).Select(x => x.Id).ToArray());
        }

        [Test]
        public void SlotsAndExactMassAreInclusive()
        {
            var queue = new[] { new Crate("a", 1), new Crate("b", 1),
                new Crate("c", 2), new Crate("d", 6) };
            var trips = Plan(Feature.Pallets, 10, 2, 2, queue).Operation.Trips;
            Assert.AreEqual(new long[] { 4, 10 }, trips.Select(x => x.GrossMassG).ToArray());
            Assert.AreEqual(new[] { 2, 2 }, trips.Select(x => x.Crates.Count).ToArray());
        }

        [Test]
        public void EmptyQueueNeedsNoTrip()
        {
            var op = Plan(Feature.Pallets, 10, 10, 1, new Crate[0]).Operation;
            Assert.AreEqual(Outcome.Planned, op.Status);
            Assert.AreEqual(0, op.Trips.Count);
        }

        [Test]
        public void OverweightCrateBlocksEntireQueue()
        {
            var queue = new[] { new Crate("a", 8), new Crate("b", 9) };
            var op = Plan(Feature.Pallets, 10, 2, 1, queue).Operation;
            Assert.AreEqual(Outcome.Infeasible, op.Status);
            Assert.AreEqual(0, op.Trips.Count);
            Assert.AreEqual(Outcome.Infeasible, Plan(Feature.Pallets, 10, 11, 1, queue).Operation.Status);
        }

        [Test]
        public void SplitsBeforeAdditionCouldOverflow()
        {
            var queue = new[] { new Crate("a", long.MaxValue - 1), new Crate("b", 1) };
            var trips = Plan(Feature.Pallets, long.MaxValue, 1, 2, queue).Operation.Trips;
            Assert.AreEqual(new[] { long.MaxValue, 2L }, trips.Select(x => x.GrossMassG).ToArray());
        }

        [Test]
        public void InvalidDefinitionsTakePriorityOverCapacity()
        {
            var bad = Outcome.InvalidData;
            var p = Feature.Pallets;
            var empty = new Crate[0];
            Assert.AreEqual(bad, Plan(p, 0, 0, 1, empty).Operation.Status);
            Assert.AreEqual(bad, Plan(p, 1, -1, 1, empty).Operation.Status);
            Assert.AreEqual(bad, Plan(p, 1, 0, 0, empty).Operation.Status);
            Assert.AreEqual(bad, Plan(p, 1, 0, 1, null).Operation.Status);
            foreach (var crate in new[] { new Crate(null, 1), new Crate(" ", 1),
                new Crate("x", 0), new Crate("x", -1), new Crate("a", 1) })
            {
                var op = Plan(p, 1, 0, 1, new[] { new Crate("a", 2), crate }).Operation;
                Assert.AreEqual(bad, op.Status);
                Assert.AreEqual(0, op.Trips.Count);
            }
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (var declaration in new Feature?[] { null, (Feature)8, Feature.None, Feature.LooseBulk })
            {
                var result = Plan(declaration, 0, -1, 0, null);
                var expected = declaration == null || declaration == (Feature)8
                    ? Verdict.Unknown : Verdict.Incompatible;
                Assert.AreEqual(expected, result.Verdict);
                Assert.AreEqual(null, result.Operation);
            }
        }

        [Test]
        public void RepeatableAndIndependentOfInputStorage()
        {
            var queue = new[] { new Crate("z", 3), new Crate("a", 2) };
            var original = queue.ToArray();
            var first = Plan(Feature.Pallets, 5, 0, 2, queue).Operation;
            var second = Plan(Feature.Pallets, 5, 0, 2, queue).Operation;
            Assert.AreEqual(original, queue);
            queue[0] = default;
            Assert.AreEqual(1, first.Trips.Count);
            Assert.AreEqual(1, second.Trips.Count);
            Assert.AreEqual(original, first.Trips[0].Crates);
            Assert.AreEqual(original, second.Trips[0].Crates);
        }
    }
}
