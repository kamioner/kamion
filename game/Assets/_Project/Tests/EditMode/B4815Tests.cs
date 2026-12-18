using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CandleMargin;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B4815Tests
    {
        private static Result Single(long returned = 0, long lost = 0, long buy = 10,
            long sell = 20, long fees = 0, long ml = 0, int price = 500)
        {
            return Calculate(Pallets, new[] { new Variant("v", buy, sell, returned, lost) },
                new[] { ("p", "v", 2L) }, fees, ml, price).Margin;
        }

        [Test]
        public void AggregatesPalletsWithoutReorderingInputs()
        {
            var variants = new[] { new Variant("a", 30, 80, 2, 1), new Variant("Z", 50, 90, 1, 0) };
            var pallets = new[] { ("p3", "a", 4L), ("p1", "Z", 3L), ("p2", "a", 6L) };
            var (status, r) = Calculate(Pallets | Refrigeration, variants, pallets, 40, 1001, 500);
            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            Assert.AreEqual(2, r.Lines.Count);
            Assert.AreEqual(("Z", 2L, 180L, 100L), r.Lines[0]);
            Assert.AreEqual(("a", 7L, 560L, 240L), r.Lines[1]);
            Assert.AreEqual(740L, r.RevenueGr);
            Assert.AreEqual(340L, r.PurchaseGr);
            Assert.AreEqual(40L, r.FeesGr);
            Assert.AreEqual(501L, r.FuelGr);
            Assert.AreEqual(-141L, r.NetGr);
            Assert.AreEqual("a", variants[0].Id);
            Assert.AreEqual("p3", pallets[0].Item1);
        }

        [Test]
        public void ProfitAndBoundaries()
        {
            Assert.AreEqual(20L, Single().NetGr);
            Assert.AreEqual(0L, Single(returned: 2).NetGr);
            Assert.AreEqual(-10L, Single(returned: 1, lost: 1).NetGr);
            Assert.AreEqual(0L, Single(ml: 1, price: 499).FuelGr);
            Assert.AreEqual(1L, Single(ml: 1).FuelGr);
            Assert.AreEqual(long.MaxValue, Single(ml: long.MaxValue, price: 1000).FuelGr);
        }

        [Test]
        public void NoCalculationWithoutPalletSupport()
        {
            var unknown = Calculate(null, null, null, 0, 0, 0);
            var rejected = Calculate(LooseBulk, null, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Margin);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Margin);
        }

        [Test]
        public void RejectsInvalidQuantitiesAndPrices()
        {
            Assert.Throws<ArgumentException>(() => Single(returned: 3));
            Assert.Throws<ArgumentException>(() => Single(returned: 2, lost: 1));
            Assert.Throws<ArgumentException>(() => Single(returned: -1));
            Assert.Throws<ArgumentException>(() => Single(lost: -1));
            Assert.Throws<ArgumentException>(() => Single(buy: -1));
            Assert.Throws<ArgumentException>(() => Single(sell: -1));
            Assert.Throws<ArgumentException>(() => Single(fees: -1));
            Assert.Throws<ArgumentException>(() => Single(ml: -1));
            Assert.Throws<ArgumentException>(() => Single(price: -1));
        }

        [Test]
        public void RejectsBadDefinitionsAndReferences()
        {
            var v = new Variant("v", 1, 2, 0, 0);
            var p = ("p", "v", 1L);
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, null, null, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { default(Variant) }, new[] { p }, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { v, v }, new[] { p }, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { v }, new[] { p, p }, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { v }, new[] { (" ", "v", 1L) }, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { v }, new[] { ("p", "V", 1L) }, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { v }, new[] { ("p", "v", 0L) }, 0, 0, 0));
        }

        [Test]
        public void RejectsOverflow()
        {
            Assert.Throws<OverflowException>(() => Single(buy: long.MaxValue));
            Assert.Throws<OverflowException>(() => Single(sell: long.MaxValue));
            Assert.Throws<OverflowException>(() => Single(ml: long.MaxValue, price: 1001));
            Assert.Throws<OverflowException>(() => Single(lost: 2, fees: long.MaxValue));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { new Variant("v", 0, 0, 0, 0) },
                new[] { ("p", "v", long.MaxValue), ("q", "v", 1L) }, 0, 0, 0));
        }
    }
}
