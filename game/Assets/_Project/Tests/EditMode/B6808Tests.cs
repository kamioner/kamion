using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryExposure;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All fictional trip data: WORKING_VALUE. Temperatures in tenths of °C.
    public class B6808Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;
        private static readonly Batch Lot = new Batch("A", 10, 14, 40, 10);

        [Test]
        public void LateLoadAndStrictBudgetAcrossMidnight()
        {
            var batches = new[] { new Batch("B", 1440, 1443, 40, 10),
                new Batch("A", 1438, 1443, 40, 10) };
            var log = new[] { new Reading(1441, 1445, 45), new Reading(1440, 1441, 30),
                new Reading(1430, 1440, 45) };
            var trip = Evaluate(Both, batches, log);
            Assert.AreEqual(Verdict.Compatible, trip.Status);
            Assert.AreEqual(0, trip.Missing.Count);
            Assert.AreEqual(2, trip.Results.Count);
            Assert.AreEqual("A", trip.Results[0].Id);
            Assert.AreEqual(20L, trip.Results[0].TotalTenthsCMinutes);
            Assert.AreEqual(1442L, trip.Results[0].FirstExceededMinute);
            Assert.AreEqual(10L, trip.Results[1].TotalTenthsCMinutes);
            Assert.AreEqual(null, trip.Results[1].FirstExceededMinute);
            Assert.AreEqual("B", batches[0].Id);
            Assert.AreEqual(1441L, log[0].FromMinute);
            var repeat = Evaluate(Both, batches, log);
            Assert.AreEqual(trip.Results[0], repeat.Results[0]);
            Assert.AreEqual(trip.Results[1], repeat.Results[1]);
        }

        [Test]
        public void OrdinalTieAtUnloadAfterEarlierCrossing()
        {
            var rows = Evaluate(Both, new[] { new Batch("a", 10, 14, 40, 11),
                Lot, new Batch("Z", 10, 14, 41, 0) }, new[] { new Reading(10, 14, 43) }).Results;
            Assert.AreEqual("Z", rows[0].Id);
            Assert.AreEqual(11L, rows[0].FirstExceededMinute);
            Assert.AreEqual("A", rows[1].Id);
            Assert.AreEqual(14L, rows[1].FirstExceededMinute);
            Assert.AreEqual("a", rows[2].Id);
            Assert.AreEqual(14L, rows[2].FirstExceededMinute);
        }

        [Test]
        public void GapOnlyAffectsPresentBatches()
        {
            var rows = Evaluate(Both, new[] { Lot, new Batch("B", 13, 14, 50, 0),
                new Batch("C", 10, 14, 40, 0) },
                new[] { new Reading(10, 11, 45), new Reading(13, 14, 50) }).Results;
            Assert.AreEqual("C", rows[0].Id);
            Assert.AreEqual(true, rows[0].Incomplete);
            Assert.AreEqual(11L, rows[0].FirstExceededMinute);
            Assert.AreEqual(null, rows[1].TotalTenthsCMinutes);
            Assert.AreEqual(null, rows[1].FirstExceededMinute);
            Assert.AreEqual(0L, rows[2].TotalTenthsCMinutes);
            Assert.AreEqual(true, Evaluate(Both, new[] { Lot }, Array.Empty<Reading>()).Results[0].Incomplete);
        }

        [Test]
        public void EquipmentBeforeCalculation()
        {
            foreach (Feature? declaration in new Feature?[] { null, (Feature)8 })
            {
                var unknown = Evaluate(declaration, null, null);
                Assert.AreEqual(Verdict.Unknown, unknown.Status);
                Assert.AreEqual(0, unknown.Missing.Count);
                Assert.AreEqual(0, unknown.Results.Count);
            }
            foreach (var missing in new[] { Feature.Pallets, Feature.Refrigeration })
            {
                var blocked = Evaluate(Both & ~missing, null, null);
                Assert.AreEqual(Verdict.Incompatible, blocked.Status);
                Assert.AreEqual(1, blocked.Missing.Count);
                Assert.AreEqual(missing, blocked.Missing[0]);
                Assert.AreEqual(0, blocked.Results.Count);
            }
            Assert.AreEqual(2, Evaluate(Feature.None, null, null).Missing.Count);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var empty = Array.Empty<Reading>();
            Assert.Throws<ArgumentNullException>(() => Evaluate(Both, null, empty));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Both, new[] { Lot }, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Both, Array.Empty<Batch>(), empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Both, new[] { Lot, Lot }, empty));
            foreach (var bad in new[] { new Batch(" ", 0, 1, 0, 0), new Batch("A", -1, 1, 0, 0),
                new Batch("A", 1, 1, 0, 0), new Batch("A", 0, 1, -2732, 0), new Batch("A", 0, 1, 0, -1) })
                Assert.Throws<ArgumentException>(() => Evaluate(Both, new[] { bad }, empty));
            foreach (var bad in new[] { new Reading(-1, 1, 0), new Reading(1, 1, 0),
                new Reading(0, 1, -2732), new Reading(2, 4, 0) })
                Assert.Throws<ArgumentException>(() => Evaluate(Both, new[] { Lot },
                    new[] { bad, new Reading(3, 5, 0) }));
        }

        [Test]
        public void CheckedProductAndSum()
        {
            var lots = new[] { new Batch("A", 0, long.MaxValue, 0, long.MaxValue - 1) };
            var exact = Evaluate(Both, lots, new[] { new Reading(0, long.MaxValue, 1) }).Results[0];
            Assert.AreEqual(long.MaxValue, exact.FirstExceededMinute);
            Assert.Throws<OverflowException>(() => Evaluate(Both, lots, new[] { new Reading(0, long.MaxValue, 2) }));
            Assert.Throws<OverflowException>(() => Evaluate(Both, lots, new[] {
                new Reading(0, long.MaxValue - 1, 1), new Reading(long.MaxValue - 1, long.MaxValue, 2) }));
        }
    }
}
