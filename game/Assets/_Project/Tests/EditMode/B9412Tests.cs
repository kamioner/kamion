using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressPrintBundles;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample stock and orders.
    public class B9412Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void IssuesInArrivalOrderAndKeepsPatternsSeparate()
        {
            var result = Allocate(Pallets, new[] { ("a", 3L), ("Z", 5L) },
                new[] { ("z", "Z", 4L), ("b", "Z", 2L), ("a", "a", 2L), ("c", "Z", 3L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("z", "Z", 4L), ("a", "a", 2L) }, result.Plan.Issued);
            CollectionAssert.AreEqual(new[] { ("b", "Z", 2L), ("c", "Z", 3L) }, result.Plan.Refused);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.Plan.Remaining.Keys);
            CollectionAssert.AreEqual(new[] { 1L, 1L }, result.Plan.Remaining.Values);
        }

        [Test]
        public void SmallerOrderUsesAllStockAfterRefusal()
        {
            var plan = Allocate(Pallets, new[] { ("A", 4L) },
                new[] { ("first", "A", 5L), ("next", "A", 4L), ("last", "A", 1L) }).Plan;
            Assert.AreEqual(("next", "A", 4L), plan.Issued.Single());
            CollectionAssert.AreEqual(new[] { "first", "last" }, plan.Refused.Select(x => x.Id));
            Assert.AreEqual(0L, plan.Remaining["A"]);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var incompatible = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitionsReferencesAndCounts()
        {
            var stock = new[] { ("A", 0L) };
            var orders = new[] { ("x", "A", 1L) };
            Assert.Catch<ArgumentException>(() => Allocate(Pallets, null, orders));
            Assert.Catch<ArgumentException>(() => Allocate(Pallets, stock, null));
            Assert.Catch<ArgumentException>(() => Allocate(Pallets, new[] { (" ", 1L) }, orders));
            Assert.Catch<ArgumentException>(() => Allocate(Pallets, new[] { ("A", -1L) }, orders));
            Assert.Catch<ArgumentException>(() => Allocate(Pallets, new[] { stock[0], stock[0] }, orders));
            Assert.Catch<ArgumentException>(() => Allocate(Pallets, stock, new[] { orders[0], orders[0] }));
            Assert.Catch<ArgumentException>(() => Allocate(Pallets, stock, new[] { ("", "A", 1L) }));
            Assert.Catch<ArgumentException>(() => Allocate(Pallets, stock, new[] { ("x", "a", 1L) }));
            Assert.Catch<ArgumentException>(() => Allocate(Pallets, stock, new[] { ("x", "A", 0L) }));
            Assert.Catch<ArgumentException>(() => Allocate(Pallets, stock, new[] { ("x", "A", -1L) }));
            Assert.AreEqual(orders[0], Allocate(Pallets, stock, orders).Plan.Refused.Single());
        }

        [Test]
        public void RepeatsWithoutMutatingInputsOrSummingDemand()
        {
            var stock = new[] { ("A", long.MaxValue) };
            var orders = new[] { ("z", "A", long.MaxValue), ("a", "A", 1L) };
            var first = Allocate(Pallets, stock, orders).Plan;
            var second = Allocate(Pallets, stock, orders).Plan;
            Assert.AreEqual(("A", long.MaxValue), stock.Single());
            CollectionAssert.AreEqual(new[] { ("z", "A", long.MaxValue), ("a", "A", 1L) }, orders);
            Assert.AreEqual(orders[0], first.Issued.Single());
            Assert.AreEqual(orders[1], first.Refused.Single());
            Assert.AreEqual(0L, first.Remaining["A"]);
            CollectionAssert.AreEqual(first.Issued, second.Issued);
            CollectionAssert.AreEqual(first.Refused, second.Refused);
            CollectionAssert.AreEqual(first.Remaining, second.Remaining);
        }
    }
}
