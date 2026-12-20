using System;
using Game.Gameplay;
using NUnit.Framework;
using Sku = Game.Gameplay.HoneyCases.Sku;

namespace Game.Tests
{
    // WORKING_VALUE: sample jar counts, case sizes and stock.
    public class B4109Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SharedStockUsesOrdinalIdsWithoutReorderingInput()
        {
            var input = new[] { new Sku("a", 17, 5), new Sku("Z", 13, 6) };
            var result = HoneyCases.Pack(Pallets | CargoFit.Feature.Refrigeration, input, 3);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Packing;
            Assert.AreEqual(2, plan.Rows.Count);
            var first = plan.Rows[0];
            var second = plan.Rows[1];
            Assert.AreEqual("Z", first.Id);
            Assert.AreEqual(2L, first.PackedCases);
            Assert.AreEqual(0L, first.WaitingCases);
            Assert.AreEqual(1L, first.LooseJars);
            Assert.AreEqual("a", second.Id);
            Assert.AreEqual(1L, second.PackedCases);
            Assert.AreEqual(2L, second.WaitingCases);
            Assert.AreEqual(2L, second.LooseJars);
            Assert.AreEqual(2L, plan.WaitingCases);
            Assert.AreEqual(3L, plan.LooseJars);
            Assert.AreEqual(0L, plan.UnusedCases);
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual("Z", input[1].Id);
        }

        [TestCase(0L, 0L, 2L, 0L)]
        [TestCase(2L, 2L, 0L, 0L)]
        [TestCase(5L, 2L, 0L, 3L)]
        public void ExactGroups(long stock, long packed, long waiting, long unused)
        {
            var plan = HoneyCases.Pack(Pallets, new[] { new Sku("X", 12, 6) }, stock).Packing;
            Assert.AreEqual(packed, plan.Rows[0].PackedCases);
            Assert.AreEqual(waiting, plan.WaitingCases);
            Assert.AreEqual(0L, plan.LooseJars);
            Assert.AreEqual(unused, plan.UnusedCases);
        }

        [Test]
        public void SmallLotsStaySeparate()
        {
            var plan = HoneyCases.Pack(Pallets, new[] {
                new Sku("A", 3, 5), new Sku("B", 3, 5), new Sku("C", 0, 1)
            }, 1).Packing;
            Assert.AreEqual(6L, plan.LooseJars);
            Assert.AreEqual(1L, plan.UnusedCases);
            Assert.AreEqual(0L, plan.WaitingCases);
        }

        [Test]
        public void MissingDeclarationSkipsValidation()
        {
            var result = HoneyCases.Pack(null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Packing);
        }

        [Test]
        public void MissingPalletsSkipsValidation()
        {
            var result = HoneyCases.Pack(CargoFit.Feature.None, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Packing);
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => HoneyCases.Pack(Pallets, null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => HoneyCases.Pack(Pallets, Array.Empty<Sku>(), -1));
            Assert.Throws<ArgumentException>(() => HoneyCases.Pack(Pallets, new[] { default(Sku) }, 0));
            Assert.Throws<ArgumentException>(() => HoneyCases.Pack(Pallets, new[] { new Sku(" ", 1, 1) }, 0));
            Assert.Throws<ArgumentException>(() => HoneyCases.Pack(Pallets,
                new[] { new Sku("A", 1, 1), new Sku("A", 2, 2) }, 1));
        }

        [TestCase(-1L, 1L)]
        [TestCase(1L, 0L)]
        [TestCase(1L, -1L)]
        public void RejectsInvalidCounts(long jars, long size)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                HoneyCases.Pack(Pallets, new[] { new Sku("A", jars, size) }, 0));
        }

        [Test]
        public void BoundariesAndOverflow()
        {
            const long max = long.MaxValue;
            var full = new Sku("A", max, 1);
            Assert.AreEqual(max, HoneyCases.Pack(Pallets, new[] { full }, max).Packing.Rows[0].PackedCases);
            Assert.Throws<OverflowException>(() => HoneyCases.Pack(Pallets,
                new[] { full, new Sku("B", 1, 1) }, 0));
            Assert.Throws<OverflowException>(() => HoneyCases.Pack(Pallets,
                new[] { new Sku("A", max - 1, max), new Sku("B", 2, 3) }, 0));
        }
    }
}
