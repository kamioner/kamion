using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LinenReturnScale;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B3712Tests
    {
        const CargoFit.Feature Fit = CargoFit.Feature.Pallets;
        static readonly Item[] Items = { new Item("x", 100), new Item("y", 50) };
        static readonly Return[] Lines = { new Return("x", 2), new Return("y", 1), new Return("x", 2) };

        static Pallet Load(string id, long gross) => new Pallet(id, gross, 50, 10, Lines);

        [Test]
        public void MixedReturnsAndOrdinalOrder()
        {
            var input = new[] { Load("a", 489), Load("Z", 511), Load("B", 500) };
            var result = Weigh(Fit | CargoFit.Feature.Refrigeration, Items, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(3, result.Readings.Count);
            Assert.AreEqual("B", result.Readings[0].PalletId);
            Assert.AreEqual(0L, result.Readings[0].DeviationGrams);
            Assert.AreEqual(2, result.Exceedances.Count);
            var first = result.Exceedances[0];
            Assert.AreEqual("Z", first.PalletId);
            Assert.AreEqual(461L, first.NetGrams);
            Assert.AreEqual(450L, first.NominalGrams);
            Assert.AreEqual(11L, first.DeviationGrams);
            Assert.AreEqual(1L, first.ExcessGrams);
            Assert.AreEqual("a", result.Exceedances[1].PalletId);
            Assert.AreEqual(-11L, result.Exceedances[1].DeviationGrams);
            Assert.AreEqual(1L, result.Exceedances[1].ExcessGrams);
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual("y", Lines[1].ItemId);
        }

        [Test]
        public void InclusiveLimits()
        {
            var result = Weigh(Fit, Items, new[] { Load("A", 490), Load("B", 510), Load("C", 501) });
            Assert.AreEqual(0, result.Exceedances.Count);
            Assert.AreEqual(-10L, result.Readings[0].DeviationGrams);
            Assert.AreEqual(10L, result.Readings[1].DeviationGrams);
            Assert.AreEqual(1L, result.Readings[2].DeviationGrams);
        }

        [Test]
        public void ZeroNetAndExtremeMasses()
        {
            var result = Weigh(Fit, new[] { new Item("x", long.MaxValue) }, new[] {
                new Pallet("A", 5, 5, 0, new[] { new Return("x", 1) }),
                new Pallet("B", long.MaxValue, 0, long.MaxValue, Array.Empty<Return>()) });
            Assert.AreEqual(1, result.Exceedances.Count);
            Assert.AreEqual(-long.MaxValue, result.Exceedances[0].DeviationGrams);
            Assert.AreEqual(long.MaxValue, result.Exceedances[0].ExcessGrams);
            Assert.AreEqual(long.MaxValue, result.Readings[1].DeviationGrams);
        }

        [Test]
        public void BlockedBeforeValidation()
        {
            var unknown = Weigh(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(0, unknown.Readings.Count);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Weigh((CargoFit.Feature)8, null, null).Verdict);
            var blocked = Weigh(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.AreEqual(0, blocked.Readings.Count);
            Assert.AreEqual(0, blocked.Exceedances.Count);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var loads = new[] { Load("A", 500) };
            Assert.Throws<ArgumentNullException>(() => Weigh(Fit, null, loads));
            Assert.Throws<ArgumentNullException>(() => Weigh(Fit, Items, null));
            Assert.Throws<ArgumentException>(() => Weigh(Fit, new[] { Items[0], Items[0], Items[1] }, loads));
            Assert.Throws<ArgumentException>(() => Weigh(Fit, new[] { new Item(" ", 1) }, Array.Empty<Pallet>()));
            Assert.Throws<ArgumentException>(() => Weigh(Fit, new[] { new Item("x", 0) }, Array.Empty<Pallet>()));
            Assert.Throws<ArgumentException>(() => Weigh(Fit, Items, new[] { loads[0], loads[0] }));
            Assert.Throws<ArgumentException>(() => Weigh(Fit, Items, new[] { Load("", 500) }));
        }

        [Test]
        public void InvalidWeighing()
        {
            Assert.Throws<ArgumentException>(() => Weigh(Fit, Items, new[] { Load("A", 49) }));
            Assert.Throws<ArgumentException>(() => Weigh(Fit, Items, new[] { new Pallet("A", 1, -1, 0, Lines) }));
            Assert.Throws<ArgumentException>(() => Weigh(Fit, Items, new[] { new Pallet("A", 1, 0, -1, Lines) }));
            Assert.Throws<ArgumentException>(() => Weigh(Fit, Items, new[] { new Pallet("A", 1, 0, 0, null) }));
        }

        [Test]
        public void InvalidLines()
        {
            Result Run(string id, int count) => Weigh(Fit, Items,
                new[] { new Pallet("A", 1, 0, 0, new[] { new Return(id, count) }) });
            Assert.Throws<ArgumentException>(() => Run("X", 1));
            Assert.Throws<ArgumentException>(() => Run(null, 1));
            Assert.Throws<ArgumentException>(() => Run("x", 0));
            Assert.Throws<ArgumentException>(() => Run("x", -1));
        }

        [Test]
        public void ProductAndSumOverflow()
        {
            Result Run(params Return[] lines) => Weigh(Fit, new[] { new Item("x", long.MaxValue) },
                new[] { new Pallet("A", 1, 0, 0, lines) });
            Assert.Throws<OverflowException>(() => Run(new Return("x", 2)));
            Assert.Throws<OverflowException>(() => Run(new Return("x", 1), new Return("x", 1)));
        }
    }
}
