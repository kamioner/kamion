using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressSortReturn;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B9413Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MatchesInOrdinalOrderAndKeepsResiduals()
        {
            var rows = new[] {
                new Stock("a", "L", 5, 0), new Stock("Z", "L", 1, 4),
                new Stock("B", "L", 4, 1), new Stock("A", "L", 2, 6),
                new Stock("B", "Ł", 1, 6), new Stock("A", "Ł", 2, 0)
            };
            var snapshot = (Stock[])rows.Clone();
            var result = Reconcile(Pallets, rows);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Plan;
            CollectionAssert.AreEqual(new[] {
                ("L", "A", "B", 3L), ("L", "A", "a", 1L),
                ("L", "Z", "a", 3L), ("Ł", "B", "A", 2L)
            }, plan.Moves);
            CollectionAssert.AreEqual(new[] { ("a", "L", 1L) }, plan.Shortages);
            CollectionAssert.AreEqual(new[] { ("B", "Ł", 3L) }, plan.Surpluses);
            CollectionAssert.AreEqual(snapshot, rows);
            Array.Reverse(rows);
            var repeat = Reconcile(Pallets, rows).Plan;
            CollectionAssert.AreEqual(plan.Moves, repeat.Moves);
            CollectionAssert.AreEqual(plan.Shortages, repeat.Shortages);
            CollectionAssert.AreEqual(plan.Surpluses, repeat.Surpluses);
        }

        [Test]
        public void SwapsWithoutLoss()
        {
            var plan = Reconcile(Pallets, new[] {
                new Stock("B", "X", 0, 2), new Stock("A", "X", 2, 0),
                new Stock("B", "Y", 3, 0), new Stock("A", "Y", 0, 3)
            }).Plan;
            CollectionAssert.AreEqual(new[] {
                ("X", "B", "A", 2L), ("Y", "A", "B", 3L)
            }, plan.Moves);
            Assert.IsEmpty(plan.Shortages);
            Assert.IsEmpty(plan.Surpluses);
        }

        [Test]
        public void ChecksCargoBeforeStock()
        {
            var unknown = Reconcile(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var rejected = Reconcile(CargoFit.Feature.Refrigeration, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Plan);
        }

        [Test]
        public void RejectsInvalidRows()
        {
            var row = new Stock("A", "X", 0, 0);
            Assert.Throws<ArgumentNullException>(() => Reconcile(Pallets, null));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, new[] { row, row }));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, new[] { new Stock(null, "X", 0, 0) }));
            Assert.Throws<ArgumentException>(() => Reconcile(Pallets, new[] { new Stock("A", " ", 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Reconcile(Pallets, new[] { new Stock("A", "X", -1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Reconcile(Pallets, new[] { new Stock("A", "X", 0, -1) }));
        }

        [Test]
        public void HandlesTotalsBeyondLong()
        {
            const long max = long.MaxValue;
            var plan = Reconcile(Pallets, new[] {
                new Stock("A", "X", 0, max), new Stock("B", "X", 0, max),
                new Stock("C", "X", max, 0), new Stock("D", "X", max, max)
            }).Plan;
            CollectionAssert.AreEqual(new[] { ("X", "A", "C", max) }, plan.Moves);
            CollectionAssert.AreEqual(new[] { ("B", "X", max) }, plan.Surpluses);
            Assert.IsEmpty(plan.Shortages);
        }
    }
}
