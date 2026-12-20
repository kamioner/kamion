using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FlaxOilInvoice;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: wszystkie dane przykładowe i stawki w groszach PLN.
    public class B6914Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Farm[] Farms => new[] { new Farm("A", 0) };

        [Test]
        public void TwoSmallBatchesAndIndependentBalances()
        {
            var farms = new[] { new Farm("a", 100), new Farm("Z", 200) };
            var batches = new[] { new Batch("3", "Z", 250, 1),
                new Batch("2", "a", 1001, 2), new Batch("1", "Z", 350, 2) };
            var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, farms, batches, 100, 5);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Lines.Count);
            var first = result.Lines[0];
            Assert.AreEqual("Z", first.Farm.Id);
            Assert.AreEqual(600L, first.AcceptedGrams);
            Assert.AreEqual(1L, first.StartedKg);
            Assert.AreEqual(3L, first.FilledBottles);
            Assert.AreEqual(100L, first.MassFeeGr);
            Assert.AreEqual(15L, first.BottleFeeGr);
            Assert.AreEqual(115L, first.TotalGr);
            Assert.AreEqual(0L, first.DueGr);
            Assert.AreEqual(85L, first.RefundGr);
            Assert.AreEqual("a", result.Lines[1].Farm.Id);
            Assert.AreEqual(110L, result.Lines[1].DueGr);
            Assert.AreEqual(0L, result.Lines[1].RefundGr);
            var repeat = Calculate(Pallets, farms, batches, 100, 5);
            Assert.AreEqual(first, repeat.Lines[0]);
            Assert.AreEqual(result.Lines[1], repeat.Lines[1]);
            Assert.AreEqual("3", batches[0].Id);
            Assert.AreEqual("a", farms[0].Id);
        }

        [Test]
        public void ExactKilogramAndExactPayment()
        {
            var line = Calculate(Pallets, new[] { new Farm("A", 10) },
                new[] { new Batch("x", "A", 999, 0), new Batch("y", "A", 1, 0) }, 10, 0).Lines[0];
            Assert.AreEqual(1L, line.StartedKg);
            Assert.AreEqual(0L, line.RefundGr);
            Assert.AreEqual(0L, line.DueGr);
        }

        [Test]
        public void NoBatchesRefundWholeAdvance()
        {
            var line = Calculate(Pallets, new[] { new Farm("A", 80) }, Array.Empty<Batch>(), 10, 5).Lines[0];
            Assert.AreEqual(0L, line.StartedKg);
            Assert.AreEqual(80L, line.RefundGr);
        }

        [Test]
        public void MissingOrUnsuitableDeclarationBlocksInvoice()
        {
            var unknown = Calculate(null, Farms, Array.Empty<Batch>(), 1, 1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Lines);
            var blocked = Calculate(CargoFit.Feature.None, Farms, Array.Empty<Batch>(), 1, 1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Lines);
        }

        [Test]
        public void InvalidDefinitionsAndRanges()
        {
            var empty = Array.Empty<Batch>();
            var x = new Batch("x", "A", 1, 0);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, empty, 1, 1));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, Farms, null, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { Farms[0], Farms[0] }, empty, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { default(Farm) }, empty, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Farms, new[] { x, x }, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Farms, new[] { new Batch(" ", "A", 1, 0) }, 1, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Farms, new[] { new Batch("x", "a", 1, 0) }, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Farms, empty, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Farms, empty, 0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Farm("A", -1) }, empty, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Farms, new[] { new Batch("x", "A", -1, 0) }, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Farms, new[] { new Batch("x", "A", 1, -1) }, 1, 1));
        }

        [Test]
        public void MaximumAndOverflow()
        {
            var max = new Batch("x", "A", long.MaxValue, long.MaxValue);
            var one = new Batch("y", "A", 1, 1);
            var line = Calculate(Pallets, Farms, new[] { max }, 1, 0).Lines[0];
            Assert.AreEqual(long.MaxValue / 1000 + 1, line.StartedKg);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Farms, new[] { max, one }, 0, 0));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Farms, new[] { max, new Batch("z", "A", 0, 1) }, 0, 0));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Farms, new[] { max }, long.MaxValue, 0));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Farms, new[] { max }, 0, 2));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, Farms, new[] { one }, long.MaxValue, 1));
        }
    }
}
