using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DockTransferBuffer;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all batches, times and limits are synthetic.
    public class B2104Tests
    {
        [Test]
        public void DeclarationGatesCalculation()
        {
            foreach (var pair in new (F? declared, V expected)[]
                     { (null, V.Unknown), (F.None, V.Incompatible), ((F)8, V.Unknown) })
            {
                var r = Check(pair.declared, 0, new[] { new Batch("A", 0, 1, 1) });
                Assert.AreEqual(pair.expected, r.Status);
                Assert.IsNull(r.PeakPallets);
                Assert.IsNull(r.FirstOverload);
            }
        }

        [Test]
        public void ExchangeAtLimitDoesNotDoubleCount()
        {
            var r = Check(F.Pallets, 5, new[] { new Batch("A", 0, 3, 5), new Batch("a", 3, 7, 5) });
            Assert.AreEqual(V.Compatible, r.Status);
            Assert.AreEqual(5L, r.PeakPallets);
            Assert.IsNull(r.FirstOverload);
            Assert.AreEqual(0L, Check(F.Pallets, 0, Array.Empty<Batch>()).PeakPallets);
        }

        [Test]
        public void MergesAdjacentOverloadsAndFindsLaterPeak()
        {
            var batches = new[] { new Batch("D", 8, 9, 6), new Batch("B", 2, 4, 1),
                new Batch("C", 4, 6, 2), new Batch("A", 0, 10, 5) };
            var r = Check(F.Pallets, 5, batches);
            Assert.AreEqual((2L, 6L), r.FirstOverload);
            Assert.AreEqual(11L, r.PeakPallets);
            Assert.AreEqual("D", batches[0].Id);
            Array.Reverse(batches);
            Assert.AreEqual(r, Check(F.Pallets, 5, batches));
        }

        [Test]
        public void SupportsWideTotalsAndLastMinute()
        {
            var r = Check(F.Pallets, 0, new[] { new Batch("A", 0, long.MaxValue, int.MaxValue),
                new Batch("B", 0, 1, int.MaxValue) });
            Assert.AreEqual(2L * int.MaxValue, r.PeakPallets);
            Assert.AreEqual((0L, long.MaxValue), r.FirstOverload);
        }

        [Test]
        public void RejectsInvalidInput()
        {
            Assert.Throws<ArgumentNullException>(() => Check(F.Pallets, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(F.Pallets, -1, Array.Empty<Batch>()));
            foreach (var bad in new[] { new Batch(" ", 0, 1, 1), new Batch("A", -1, 1, 1),
                new Batch("A", 1, 1, 1), new Batch("A", 2, 1, 1), new Batch("A", 0, 1, 0),
                new Batch("B", 2, 3, 1) })
                Assert.Throws<ArgumentException>(() => Check(F.Pallets, 1, new[] { new Batch("B", 0, 1, 1), bad }));
        }
    }
}
