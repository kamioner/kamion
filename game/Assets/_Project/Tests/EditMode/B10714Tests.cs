using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingOpticsBond;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fikcyjne minuty symulacji i kwoty w groszach.
    public class B10714Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Issue[] Manifest() => new[]
        {
            new Issue("b", 1400, 10000), new Issue("A", 1410, 6000),
            new Issue("a", 1410, 3000), new Issue("C", 1420, 500)
        };

        [Test]
        public void IncludesCutoffAndRetainsLateAndMissingBonds()
        {
            var issues = Manifest();
            var events = new[] { new Return("b", 1440, 125), new Return("A", 1440, 0),
                new Return("a", 1441, 0) };
            var original = (Return[])events.Clone();
            var first = Settle(Pallets, issues, events, 1440);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            var result = first.Result.Value;
            Assert.AreEqual(19500L, result.TotalGr);
            Assert.AreEqual(15875L, result.ReleasedGr);
            Assert.AreEqual(3625L, result.RetainedGr);
            Assert.AreEqual(result.TotalGr, result.ReleasedGr + result.RetainedGr);
            Assert.AreEqual(first, Settle(Pallets, issues, events, 1440));
            Assert.AreEqual(Manifest(), issues);
            Assert.AreEqual(original, events);
        }

        [Test]
        public void ExpensiveRepairCannotConsumeAnotherBond()
        {
            var events = new[] { new Return("C", 1420, long.MaxValue), new Return("b", 1430, 0) };
            var result = Settle(Pallets, Manifest(), events, 1440).Result.Value;
            Assert.AreEqual(10000L, result.ReleasedGr);
            Assert.AreEqual(9500L, result.RetainedGr);
        }

        [Test]
        public void ChecksCargoBeforeInput()
        {
            var unknown = Settle(null, null, null, -1);
            var incompatible = Settle(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Result.HasValue);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsFalse(incompatible.Result.HasValue);
        }

        [Test]
        public void RejectsInvalidReturns()
        {
            var entry = new Return("A", 1440, 0);
            Assert.Throws<ArgumentException>(() => Settle(Pallets, Manifest(), new[] { entry, entry }, 1440));
            foreach (var bad in new[] { new Return("?", 1440, 0), new Return(" ", 1440, 0),
                new Return("A", 1409, 0), new Return("A", 1440, -1) })
                Assert.Throws<ArgumentException>(() => Settle(Pallets, Manifest(), new[] { bad }, 1440));
        }

        [Test]
        public void RejectsInvalidManifestAndOverflow()
        {
            var empty = Array.Empty<Return>();
            var item = new Issue("A", 0, 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, Manifest(), empty, -1));
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, null, empty, 0));
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, Manifest(), null, 1440));
            foreach (var bad in new[] { item, new Issue("", 0, 1), new Issue("B", -1, 1),
                new Issue("B", 1, 1), new Issue("B", 0, -1) })
                Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { item, bad }, empty, 0));
            var overflow = new[] { item, new Issue("B", 0, long.MaxValue) };
            Assert.Throws<OverflowException>(() => Settle(Pallets, overflow, empty, 0));
        }
    }
}
