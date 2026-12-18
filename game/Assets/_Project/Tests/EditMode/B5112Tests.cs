using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FencingLighting;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // Dane przykładowe WORKING_VALUE.
    public class B5112Tests
    {
        [Test]
        public void SharesInRequestOrderWithoutChangingInput()
        {
            var zones = new[] { new Zone("Z", 1), new Zone("A", 2) };
            var result = Allocate(Pallets, new Stock(4, 3, 5), zones);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Plan;
            Assert.AreEqual(2, plan.Zones.Count);
            Assert.AreEqual(("Z", 1, 0), (plan.Zones[0].Id, plan.Zones[0].Assigned, plan.Zones[0].Missing));
            Assert.AreEqual(("A", 1, 1), (plan.Zones[1].Id, plan.Zones[1].Assigned, plan.Zones[1].Missing));
            Assert.AreEqual(1L, plan.Missing);
            Assert.AreEqual(new Stock(2, 1, 1), plan.Remaining);
            CollectionAssert.AreEqual(new[] { new Zone("Z", 1), new Zone("A", 2) }, zones);
        }

        [TestCase(1, 2, 4, 1)]
        [TestCase(2, 1, 4, 1)]
        [TestCase(2, 2, 1, 0)]
        [TestCase(2, 2, 4, 2)]
        [TestCase(3, 3, 6, 2)]
        public void OnlyConsumesCompleteRequestedSets(int p, int f, int b, int expected)
        {
            var plan = Allocate(Pallets, new Stock(p, f, b), new[] { new Zone("A", 2) }).Plan;
            Assert.AreEqual(expected, plan.Zones[0].Assigned);
            Assert.AreEqual(2 - expected, plan.Missing);
            Assert.AreEqual(new Stock(p - expected, f - expected, b - 2 * expected), plan.Remaining);
        }

        [Test]
        public void HandlesMaximumCountsAndOrdinalIds()
        {
            const int max = int.MaxValue;
            var plan = Allocate(Pallets, new Stock(max, max, max),
                new[] { new Zone("a", max), new Zone("A", max) }).Plan;
            Assert.AreEqual(max / 2, plan.Zones[0].Assigned);
            Assert.AreEqual(0, plan.Zones[1].Assigned);
            Assert.AreEqual(2L * max - max / 2, plan.Missing);
            Assert.AreEqual(1, plan.Remaining.Brackets);
        }

        [TestCase(-1, 0, 0, 0)]
        [TestCase(0, -1, 0, 0)]
        [TestCase(0, 0, -1, 0)]
        [TestCase(0, 0, 0, -1)]
        public void RejectsNegativeCounts(int p, int f, int b, int need)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Allocate(Pallets, new Stock(p, f, b), new[] { new Zone("A", need) }));
        }

        [TestCase(null)]
        [TestCase(" ")]
        [TestCase("A")]
        public void ValidatesIdsEvenWhenOutOfStock(string id)
        {
            Assert.Throws<ArgumentException>(() =>
                Allocate(Pallets, default, new[] { new Zone("A", 1), new Zone(id, 1) }));
        }

        [Test]
        public void RejectsNullList()
        {
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, default, null));
        }

        [Test]
        public void UnknownHasNoPlan()
        {
            var result = Allocate(null, default, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void IncompatibleHasNoPlan()
        {
            var result = Allocate(Refrigeration, default, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Plan);
        }
    }
}
