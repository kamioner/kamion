using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.WindowRackPairs;

namespace Game.Tests
{
    // WORKING_VALUE: sample inventory and compatibility lists.
    public class B4602Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void GreedyFirstChoiceWouldLoseOneSet()
        {
            var frames = new[] { "C", "B", "A" };
            var glass = new[] { "z", "y", "x" };
            var edges = new[] { new Pair("A", "x"), new Pair("A", "y"), new Pair("B", "x") };
            var original = (Pair[])edges.Clone();
            var result = Solve(Pallets | CargoFit.Feature.Refrigeration, frames, glass, edges);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(new[] { new Pair("A", "y"), new Pair("B", "x") }, result.Plan.Pairs);
            Assert.AreEqual(new[] { "C" }, result.Plan.FreeFrames);
            Assert.AreEqual(new[] { "z" }, result.Plan.FreeGlass);
            Assert.AreEqual(new[] { "C", "B", "A" }, frames);
            Assert.AreEqual(new[] { "z", "y", "x" }, glass);
            Assert.AreEqual(original, edges);
        }

        [Test]
        public void OrdinalTieIsIndependentOfInputOrder()
        {
            var frames = new[] { "a", "Z" };
            var glass = new[] { "b", "Y" };
            var edges = new[] { new Pair("a", "b"), new Pair("a", "Y"),
                new Pair("Z", "b"), new Pair("Z", "Y") };
            var expected = new[] { new Pair("Z", "Y"), new Pair("a", "b") };
            Assert.AreEqual(expected, Solve(Pallets, frames, glass, edges).Plan.Pairs);
            Array.Reverse(frames);
            Array.Reverse(glass);
            Array.Reverse(edges);
            Assert.AreEqual(expected, Solve(Pallets, frames, glass, edges).Plan.Pairs);
        }

        [Test]
        public void NoAllowedPairsKeepsAllStockFree()
        {
            var plan = Solve(Pallets, new[] { "B", "A" }, new[] { "y", "x" }, Array.Empty<Pair>()).Plan;
            Assert.AreEqual(0, plan.Pairs.Count);
            Assert.AreEqual(new[] { "A", "B" }, plan.FreeFrames);
            Assert.AreEqual(new[] { "x", "y" }, plan.FreeGlass);
            Assert.AreEqual(0, Solve(Pallets, Array.Empty<string>(), Array.Empty<string>(),
                Array.Empty<Pair>()).Plan.Pairs.Count);
        }

        [Test]
        public void UnknownSkipsInput()
        {
            var missing = Solve(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, missing.Verdict);
            Assert.IsNull(missing.Plan);
            var unknown = Solve((CargoFit.Feature)int.MaxValue, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Plan);
        }

        [Test]
        public void IncompatibleSkipsInput()
        {
            var result = Solve(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Verdict);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void MissingListsAreInvalid()
        {
            var ids = Array.Empty<string>();
            Assert.Throws<ArgumentNullException>(() => Solve(Pallets, null, ids, Array.Empty<Pair>()));
            Assert.Throws<ArgumentNullException>(() => Solve(Pallets, ids, null, Array.Empty<Pair>()));
            Assert.Throws<ArgumentNullException>(() => Solve(Pallets, ids, ids, null));
        }

        [Test]
        public void RejectsBlankAndRepeatedDefinitions()
        {
            var frames = new[] { "A" };
            var glass = new[] { "x" };
            var edges = Array.Empty<Pair>();
            Assert.Throws<ArgumentException>(() => Solve(Pallets, new[] { "" }, glass, edges));
            Assert.Throws<ArgumentException>(() => Solve(Pallets, frames, new[] { " " }, edges));
            Assert.Throws<ArgumentException>(() => Solve(Pallets, new string[] { null }, glass, edges));
            Assert.Throws<ArgumentException>(() => Solve(Pallets, new[] { "A", "A" }, glass, edges));
            Assert.Throws<ArgumentException>(() => Solve(Pallets, frames, new[] { "x", "x" }, edges));
            var pair = new Pair("A", "x");
            Assert.Throws<ArgumentException>(() => Solve(Pallets, frames, glass, new[] { pair, pair }));
        }

        [Test]
        public void RejectsUndeclaredEndpoints()
        {
            var frames = new[] { "A" };
            var glass = new[] { "x" };
            Assert.Throws<ArgumentException>(() => Solve(Pallets, frames, glass, new Pair[1]));
            Assert.Throws<ArgumentException>(() => Solve(Pallets, frames, glass, new[] { new Pair("a", "x") }));
            Assert.Throws<ArgumentException>(() => Solve(Pallets, frames, glass, new[] { new Pair("A", "X") }));
        }
    }
}
