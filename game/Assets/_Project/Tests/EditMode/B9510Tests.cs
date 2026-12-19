using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PotteryRunPairs;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic diameters and tolerances in mm.
    public class B9510Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SmallestCompatibleMaximizesCount()
        {
            var run = Match(Pallets,
                new[] { new Item("b", "S", 12), new Item("a", "S", 10), new Item("x", "S", 4) },
                new[] { new Item("r", "S", 10), new Item("q", "S", 8), new Item("y", "S", 1) }, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            Assert.AreEqual(new[] { ("a", "q"), ("b", "r") },
                run.Value.Pairs.Select(p => (p.Vessel.Id, p.Lid.Id)).ToArray());
            Assert.AreEqual("x", run.Value.UnmatchedVessels.Single().Id);
            Assert.AreEqual("y", run.Value.UnmatchedLids.Single().Id);
        }

        [Test]
        public void InclusiveUpperBoundaryAndWideArithmetic()
        {
            var vessels = new[] { new Item("v", "S", 1) };
            var lids = new[] { new Item("l", "S", int.MaxValue) };
            Assert.AreEqual(1, Match(Pallets, vessels, lids, int.MaxValue - 1).Value.Pairs.Count);
            Assert.AreEqual(0, Match(Pallets, vessels, lids, int.MaxValue - 2).Value.Pairs.Count);
        }

        [Test]
        public void ForeignSeriesRemainSeparate()
        {
            var result = Match(Pallets, new[] { new Item("v", "s", 10) },
                new[] { new Item("l", "S", 10) }, 0).Value;
            Assert.AreEqual(0, result.Pairs.Count);
            Assert.AreEqual("v", result.UnmatchedVessels.Single().Id);
            Assert.AreEqual("l", result.UnmatchedLids.Single().Id);
        }

        [Test]
        public void GatePrecedesCalculation()
        {
            var unknown = Match(null, null, null, -1);
            var incompatible = Match(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Value);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Value);
        }

        [Test]
        public void InvalidDataThrows()
        {
            var v = new[] { new Item("v", "S", 10) };
            var empty = Array.Empty<Item>();
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null, empty, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match(Pallets, v, empty, -1));
            Assert.Throws<ArgumentException>(() => Match(Pallets, v, v, 0));
            Assert.Throws<ArgumentException>(() => Match(Pallets, v, new[] { new Item("l", " ", 1) }, 0));
            Assert.Throws<ArgumentException>(() => Match(Pallets, v, new[] { new Item("", "S", 1) }, 0));
            Assert.Throws<ArgumentException>(() => Match(Pallets, v, new[] { new Item("l", "S", 0) }, 0));
        }

        [Test]
        public void OrdinalTiesAndUnchangedInputs()
        {
            var v = new[] { new Item("a", "S", 10), new Item("Z", "S", 10) };
            var l = new[] { new Item("b", "S", 10), new Item("Y", "S", 10) };
            var beforeV = v.ToArray();
            var beforeL = l.ToArray();
            var first = Match(Pallets, v, l, 0).Value;
            var second = Match(Pallets, v.Reverse().ToArray(), l.Reverse().ToArray(), 0).Value;
            Assert.AreEqual(("Z", "Y"), (first.Pairs[0].Vessel.Id, first.Pairs[0].Lid.Id));
            Assert.AreEqual(first.Pairs.ToArray(), second.Pairs.ToArray());
            Assert.AreEqual(beforeV, v);
            Assert.AreEqual(beforeL, l);
        }
    }
}
