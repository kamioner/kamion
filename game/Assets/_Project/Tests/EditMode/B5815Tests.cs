using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SeedlingFreight;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — wszystkie dane przykładowe.
    public class B5815Tests
    {
        private const Feature Pallets = Feature.Pallets;
        private static readonly Tariff Rates = new Tariff(12000, 10, 15, 350);

        [Test]
        public void SeparateAllowancesAndRepeatableOrder()
        {
            var stops = new[] { new Stop("z", 11), new Stop("A", 2), new Stop("a", 26) };
            var first = Quote(Pallets | Feature.Refrigeration, Rates, stops);
            var second = Quote(Pallets, Rates, stops).Result;
            Assert.AreEqual(Verdict.Compatible, first.Status);
            Assert.AreEqual(12000L, first.Result.BaseGrosze);
            Assert.AreEqual(1050L, first.Result.WaitingGrosze);
            Assert.AreEqual(13050L, first.Result.TotalGrosze);
            Assert.AreEqual(3, first.Result.Charges.Count);
            Assert.AreEqual(("z", 1L, 350L), first.Result.Charges[0]);
            Assert.AreEqual(("A", 0L, 0L), first.Result.Charges[1]);
            Assert.AreEqual(("a", 2L, 700L), first.Result.Charges[2]);
            Assert.AreEqual(first.Result.TotalGrosze, second.TotalGrosze);
            for (int i = 0; i < stops.Length; i++)
            {
                Assert.AreEqual(first.Result.Charges[i], second.Charges[i]);
                Assert.AreEqual(first.Result.Charges[i].Id, stops[i].Id);
            }
            stops[0] = default;
            Assert.AreEqual("z", first.Result.Charges[0].Id);
        }

        [TestCase(0, 0)]
        [TestCase(10, 0)]
        [TestCase(11, 1)]
        [TestCase(25, 1)]
        [TestCase(26, 2)]
        public void Boundaries(int minutes, int units)
        {
            var offer = Quote(Pallets, Rates, new[] { new Stop("s", minutes) }).Result;
            Assert.AreEqual((long)units, offer.Charges[0].Units);
            Assert.AreEqual(12000L + units * 350L, offer.TotalGrosze);
        }

        [Test]
        public void BaseOnly()
        {
            var offer = Quote(Pallets, Rates, Array.Empty<Stop>()).Result;
            Assert.AreEqual(0, offer.Charges.Count);
            Assert.AreEqual(12000L, offer.TotalGrosze);
        }

        [Test]
        public void FitBeforeValidation()
        {
            var unknown = Quote(null, default, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var invalidFlags = Quote((Feature)128, default, null);
            Assert.AreEqual(Verdict.Unknown, invalidFlags.Status);
            Assert.IsNull(invalidFlags.Result);
            var incompatible = Quote(Feature.LooseBulk, default, null);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void InvalidStops()
        {
            Assert.Throws<ArgumentNullException>(() => Quote(Pallets, Rates, null));
            Assert.Throws<ArgumentException>(() => Quote(Pallets, Rates, new Stop[] { default }));
            Assert.Throws<ArgumentException>(() => Quote(Pallets, Rates, new[] { new Stop(" ", 1) }));
            Assert.Throws<ArgumentException>(() => Quote(Pallets, Rates, new[] { new Stop("s", 1), new Stop("s", 2) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, Rates, new[] { new Stop("s", -1) }));
        }

        [Test]
        public void InvalidRates()
        {
            var stops = Array.Empty<Stop>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, new Tariff(-1, 0, 1, 0), stops));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, new Tariff(0, -1, 1, 0), stops));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, new Tariff(0, 0, 0, 0), stops));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, new Tariff(0, 0, 1, -1), stops));
        }

        [Test]
        public void CheckedAmountsAndSafeRounding()
        {
            var stops = new[] { new Stop("x", long.MaxValue) };
            var two = new[] { stops[0], new Stop("y", 1) };
            Assert.AreEqual(2L, Quote(Pallets, new Tariff(0, 0, long.MaxValue - 1, 1), stops).Result.TotalGrosze);
            Assert.AreEqual(long.MaxValue, Quote(Pallets, new Tariff(0, 0, 1, 1), stops).Result.TotalGrosze);
            Assert.Throws<OverflowException>(() => Quote(Pallets, new Tariff(0, 0, 1, 2), stops));
            Assert.Throws<OverflowException>(() => Quote(Pallets, new Tariff(0, 0, 1, 1), two));
            Assert.Throws<OverflowException>(() => Quote(Pallets, new Tariff(1, 0, 1, 1), stops));
        }
    }
}
