using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsTires;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic workshop orders and tire lots.
    public class B7201Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Order Pair = new Order("pair", 0, 622, 32, 35, 2);
        private static readonly Lot One = new Lot("one", 622, 32, 1);

        [Test]
        public void ClosedIntervalAndSeatFilter()
        {
            var stock = new[] {
                new Lot("wide", 622, 35, 3), new Lot("other", 621, 32, 4),
                new Lot("below", 622, 31, 4), new Lot("above", 622, 36, 4), One
            };
            var result = Allocate(Pallets | CargoFit.Feature.Refrigeration, stock,
                new[] { Pair, new Order("second", 0, 622, 32, 35, 3) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var first = result.Plan.Decisions[0];
            Assert.AreEqual(0, first.Missing);
            Assert.AreEqual(2, first.Issued.Count);
            Assert.AreEqual(("one", 1), first.Issued[0]);
            Assert.AreEqual(("wide", 1), first.Issued[1]);
            Assert.AreEqual(1, result.Plan.Decisions[1].Missing);
            Assert.AreEqual(2, result.Plan.Remaining["wide"]);
        }

        [Test]
        public void RefusalLeavesBothLotsForLowerPriority()
        {
            var result = Allocate(Pallets, new[] { One, new Lot("two", 622, 35, 1) },
                new[] { Pair, new Order("urgent", 1, 622, 32, 35, 3) }).Plan;
            Assert.AreEqual("urgent", result.Decisions[0].OrderId);
            Assert.AreEqual(1, result.Decisions[0].Missing);
            Assert.AreEqual(0, result.Decisions[0].Issued.Count);
            Assert.AreEqual("pair", result.Decisions[1].OrderId);
            Assert.AreEqual(2, result.Decisions[1].Issued.Count);
            Assert.AreEqual(0, result.Remaining["one"]);
            Assert.AreEqual(0, result.Remaining["two"]);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutInputChanges()
        {
            var stock = new[] { new Lot("a", 622, 32, 1), new Lot("Z", 622, 32, 1) };
            var orders = new[] { new Order("a", 0, 622, 32, 32, 1), new Order("Z", 0, 622, 32, 32, 1) };
            for (int run = 0; run < 2; run++)
            {
                var plan = Allocate(Pallets, stock, orders).Plan;
                Assert.AreEqual("Z", plan.Decisions[0].OrderId);
                Assert.AreEqual(("Z", 1), plan.Decisions[0].Issued[0]);
                Assert.AreEqual(("a", 1), plan.Decisions[1].Issued[0]);
                Assert.AreEqual("a", stock[0].Id);
                Assert.AreEqual("a", orders[0].Id);
                Assert.AreEqual(1, stock[1].Count);
            }
        }

        [Test]
        public void LargeStockDoesNotWrap()
        {
            var plan = Allocate(Pallets, new[] { One, new Lot("max", 622, 35, int.MaxValue) },
                new[] { new Order("max", int.MaxValue, 622, 32, 35, int.MaxValue) }).Plan;
            Assert.AreEqual(("max", int.MaxValue - 1), plan.Decisions[0].Issued[1]);
            Assert.AreEqual(1, plan.Remaining["max"]);
        }

        [Test]
        public void EmptyAndZeroStock()
        {
            Assert.AreEqual(2, Allocate(Pallets, Array.Empty<Lot>(), new[] { Pair }).Plan.Decisions[0].Missing);
            Assert.AreEqual(0, Allocate(Pallets, new[] { One }, Array.Empty<Order>()).Plan.Decisions.Count);
            var empty = new Lot("zero", 622, 32, 0);
            Assert.AreEqual(2, Allocate(Pallets, new[] { empty }, new[] { Pair }).Plan.Decisions[0].Missing);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9 })
            {
                var result = Allocate(feature, null, null);
                Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
                Assert.IsNull(result.Plan);
            }
            var blocked = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, new[] { Pair }));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, new[] { One }, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { One, One }, new[] { Pair }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { One }, new[] { Pair, Pair }));
            foreach (var lot in new[] {
                default(Lot), new Lot(" ", 1, 1, 1), new Lot("x", 0, 1, 1),
                new Lot("x", 1, 0, 1), new Lot("x", 1, 1, -1) })
                Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { lot }, new[] { Pair }));
            foreach (var order in new[] {
                default(Order), new Order(" x", 0, 1, 1, 1, 1), new Order("x", -1, 1, 1, 1, 1),
                new Order("x", 0, 0, 1, 1, 1), new Order("x", 0, 1, 0, 1, 1),
                new Order("x", 0, 1, 2, 1, 1), new Order("x", 0, 1, 1, 1, 0) })
                Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { One }, new[] { order }));
        }
    }
}
