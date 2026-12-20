using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PotatoBinTare;

namespace Game.Tests
{
    // WORKING_VALUE: sample IDs, masses in kg and counts.
    public sealed class B3906Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;
        private static readonly Definition[] Types = { new Definition("A", 12), new Definition("B", 8) };
        private static readonly Batch[] Pair = { new Batch("A", 2) };

        [Test]
        public void FitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Calculate(null, -1, null, null).State);
            Assert.AreEqual(Status.Unknown, Calculate((CargoFit.Feature)8, -1, null, null).State);
            Assert.AreEqual(Status.Incompatible, Calculate(CargoFit.Feature.None, -1, null, null).State);
            Assert.AreEqual(Status.Incompatible, Calculate(CargoFit.Feature.LooseBulk, 100, Types, Pair).State);
        }

        [Test]
        public void MixedRepeatedBatchesKeepInputOrder()
        {
            var rows = new[] { new Batch("B", 3), new Batch("A", 2), new Batch("B", 1) };
            var result = Calculate(P | CargoFit.Feature.Refrigeration, 500, Types, rows);
            Assert.AreEqual(Status.Calculated, result.State);
            Assert.AreEqual(56L, result.TareKg);
            Assert.AreEqual(444L, result.NetKg);
            Assert.AreEqual("B", rows[0].Id);
            Assert.AreEqual(3L, rows[0].Count);
            Assert.AreEqual("A", Types[0].Id);
        }

        [Test]
        public void EmptyBinsAndUnderweight()
        {
            Assert.AreEqual(0L, Calculate(P, 24, Types, Pair).NetKg);
            var low = Calculate(P, 23, Types, Pair);
            Assert.AreEqual(Status.GrossBelowTare, low.State);
            Assert.AreEqual(24L, low.TareKg);
            Assert.IsNull(low.NetKg);
            Assert.AreEqual(0L, Calculate(P, 0, Types, Array.Empty<Batch>()).NetKg);
            Assert.AreEqual(9L, Calculate(P, 9, Types, new[] { new Batch("X", 0) }).NetKg);
        }

        [Test]
        public void MissingTareBlocksNetInOrdinalOrder()
        {
            var types = new[] { new Definition("Z", null), new Definition("A", 1) };
            var rows = new[] { new Batch("a", 1), new Batch("Z", 1), new Batch("A", 1) };
            var result = Calculate(P, 50, types, rows);
            Assert.AreEqual(Status.UnknownTare, result.State);
            Assert.AreEqual("Z", result.MissingId);
            Assert.IsNull(result.NetKg);
            Assert.IsNull(result.TareKg);
            Assert.AreEqual("A", Calculate(P, 50, Array.Empty<Definition>(), Pair).MissingId);
        }

        [Test]
        public void InvalidInputs()
        {
            Assert.AreEqual(Status.InvalidData, Calculate(P, -1, Types, Pair).State);
            Assert.AreEqual(Status.InvalidData, Calculate(P, 1, null, Pair).State);
            Assert.AreEqual(Status.InvalidData, Calculate(P, 1, Types, null).State);
            Assert.AreEqual(Status.InvalidData, Calculate(P, 1, new[] { Types[0], Types[0] }, Pair).State);
            Assert.AreEqual(Status.InvalidData, Calculate(P, 1, new[] { new Definition("A", -1) }, Pair).State);
            Assert.AreEqual(Status.InvalidData, Calculate(P, 1, new[] { default(Definition) }, Pair).State);
            Assert.AreEqual(Status.InvalidData, Calculate(P, 1, Types, new[] { new Batch(" ", 0) }).State);
            Assert.AreEqual(Status.InvalidData, Calculate(P, 1, Types, new[] { new Batch("X", -1) }).State);
        }

        [Test]
        public void ProductAndSumLimits()
        {
            var huge = new[] { new Definition("A", long.MaxValue) };
            var one = new Batch("A", 1);
            Assert.AreEqual(0L, Calculate(P, long.MaxValue, huge, new[] { one }).NetKg);
            Assert.AreEqual(Status.InvalidData, Calculate(P, long.MaxValue, huge, Pair).State);
            Assert.AreEqual(Status.InvalidData, Calculate(P, long.MaxValue, huge, new[] { one, one }).State);
        }
    }
}
