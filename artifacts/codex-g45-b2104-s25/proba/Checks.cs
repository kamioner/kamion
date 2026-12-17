using System;
using Game.Gameplay;

using static Game.Gameplay.DockTransferBuffer;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all batches, times and limits are synthetic.
    public class Checks
    {

        public void DeclarationGatesCalculation()
        {
            foreach (var pair in new (F? declared, V expected)[]
                     { (null, V.Unknown), (F.None, V.Incompatible), ((F)8, V.Unknown) })
            {
                var r = Check(pair.declared, 0, new[] { new Batch("A", 0, 1, 1) });
                Verify.AreEqual(pair.expected, r.Status);
                Verify.IsNull(r.PeakPallets);
                Verify.IsNull(r.FirstOverload);
            }
        }


        public void ExchangeAtLimitDoesNotDoubleCount()
        {
            var r = Check(F.Pallets, 5, new[] { new Batch("A", 0, 3, 5), new Batch("a", 3, 7, 5) });
            Verify.AreEqual(V.Compatible, r.Status);
            Verify.AreEqual(5L, r.PeakPallets);
            Verify.IsNull(r.FirstOverload);
            Verify.AreEqual(0L, Check(F.Pallets, 0, Array.Empty<Batch>()).PeakPallets);
        }


        public void MergesAdjacentOverloadsAndFindsLaterPeak()
        {
            var batches = new[] { new Batch("D", 8, 9, 6), new Batch("B", 2, 4, 1),
                new Batch("C", 4, 6, 2), new Batch("A", 0, 10, 5) };
            var r = Check(F.Pallets, 5, batches);
            Verify.AreEqual((2L, 6L), r.FirstOverload);
            Verify.AreEqual(11L, r.PeakPallets);
            Verify.AreEqual("D", batches[0].Id);
            Array.Reverse(batches);
            Verify.AreEqual(r, Check(F.Pallets, 5, batches));
        }


        public void SupportsWideTotalsAndLastMinute()
        {
            var r = Check(F.Pallets, 0, new[] { new Batch("A", 0, long.MaxValue, int.MaxValue),
                new Batch("B", 0, 1, int.MaxValue) });
            Verify.AreEqual(2L * int.MaxValue, r.PeakPallets);
            Verify.AreEqual((0L, long.MaxValue), r.FirstOverload);
        }


        public void RejectsInvalidInput()
        {
            Verify.Throws<ArgumentNullException>(() => Check(F.Pallets, 1, null));
            Verify.Throws<ArgumentOutOfRangeException>(() => Check(F.Pallets, -1, Array.Empty<Batch>()));
            foreach (var bad in new[] { new Batch(" ", 0, 1, 1), new Batch("A", -1, 1, 1),
                new Batch("A", 1, 1, 1), new Batch("A", 2, 1, 1), new Batch("A", 0, 1, 0),
                new Batch("B", 2, 3, 1) })
                Verify.Throws<ArgumentException>(() => Check(F.Pallets, 1, new[] { new Batch("B", 0, 1, 1), bad }));
        }
    }
}

