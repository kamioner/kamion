using System;
using NUnit.Framework;
using Game.Gameplay;
using Row = Game.Gameplay.SeedlingReplant.Shortage;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic shortages, capacities and truck limits.
    public class B5813Tests
    {
        [Test]
        public void SharesTruckSpaceAndPreservesInputAcrossCalls()
        {
            var rows = new[] { new Row("sosna", 21, 10), new Row("dab", 8, 4) };
            var original = (Row[])rows.Clone();
            var first = SeedlingReplant.Calculate(Feature.Pallets | Feature.LooseBulk, rows, 5);
            Assert.AreEqual(Verdict.Compatible, first.Verdict);
            var plan = first.Result;
            Assert.AreEqual(5, plan.TotalTrays);
            Assert.AreEqual(1, plan.MinimumTrips);
            Assert.AreEqual(2, plan.BySpecies.Count);
            var a = plan.BySpecies[0];
            var b = plan.BySpecies[1];
            Assert.AreEqual(("sosna", 2L, 1), (a.SpeciesId, a.Full, a.Partial));
            Assert.AreEqual(("dab", 2L, 0), (b.SpeciesId, b.Full, b.Partial));
            var again = SeedlingReplant.Calculate(Feature.Pallets | Feature.LooseBulk, rows, 5);
            CollectionAssert.AreEqual(plan.BySpecies, again.Result.BySpecies);
            Assert.AreEqual(plan.MinimumTrips, again.Result.MinimumTrips);
            CollectionAssert.AreEqual(original, rows);
        }

        [TestCase(1, 2)]
        [TestCase(2, 1)]
        public void NeverCombinesRemainders(int limit, int trips)
        {
            var rows = new[] { new Row("a", 1, 10), new Row("A", 1, 10) };
            var plan = SeedlingReplant.Calculate(Feature.Pallets, rows, limit).Result;
            Assert.AreEqual(2, plan.TotalTrays);
            Assert.AreEqual(trips, plan.MinimumTrips);
            foreach (var row in plan.BySpecies)
                Assert.AreEqual((0L, 1), (row.Full, row.Partial));
        }

        [Test]
        public void NoShortageNeedsNoTrip()
        {
            Assert.AreEqual(0, SeedlingReplant.Calculate(Feature.Pallets, Array.Empty<Row>(), 1).Result.MinimumTrips);
            var plan = SeedlingReplant.Calculate(Feature.Pallets, new[] { new Row("a", 0, 1) }, 1).Result;
            Assert.AreEqual(0, plan.MinimumTrips);
            Assert.AreEqual(0, plan.TotalTrays);
            Assert.AreEqual(0, plan.BySpecies[0].Partial);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        public void ChecksVehicleFirst(Feature? declared, Verdict expected)
        {
            var answer = SeedlingReplant.Calculate(declared, null, 0);
            Assert.AreEqual(expected, answer.Verdict);
            Assert.IsNull(answer.Result);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var valid = new Row("a", 1, 1);
            Assert.Throws<ArgumentNullException>(() => SeedlingReplant.Calculate(Feature.Pallets, null, 1));
            Assert.Throws<ArgumentException>(() => SeedlingReplant.Calculate(Feature.Pallets, new[] { valid, valid }, 1));
            foreach (var id in new[] { null, "", " " })
                Assert.Throws<ArgumentException>(() => SeedlingReplant.Calculate(Feature.Pallets, new[] { new Row(id, 1, 1) }, 1));
        }

        [TestCase(-1, 1, 1)]
        [TestCase(1, 0, 1)]
        [TestCase(1, -1, 1)]
        [TestCase(1, 1, 0)]
        [TestCase(1, 1, -1)]
        public void RejectsInvalidCounts(int missing, int capacity, int limit)
        {
            var rows = new[] { new Row("a", missing, capacity) };
            Assert.Throws<ArgumentOutOfRangeException>(() => SeedlingReplant.Calculate(Feature.Pallets, rows, limit));
        }

        [Test]
        public void RoundsWithoutOverflowAndRejectsUnrepresentableTotals()
        {
            var max = new Row("a", long.MaxValue, 1);
            var plan = SeedlingReplant.Calculate(Feature.Pallets, new[] { max }, 2).Result;
            Assert.AreEqual(long.MaxValue, plan.TotalTrays);
            Assert.AreEqual(long.MaxValue / 2 + 1, plan.MinimumTrips);
            var rows = new[] { max, new Row("b", 1, 2) };
            Assert.Throws<OverflowException>(() => SeedlingReplant.Calculate(Feature.Pallets, rows, 2));
        }
    }
}
