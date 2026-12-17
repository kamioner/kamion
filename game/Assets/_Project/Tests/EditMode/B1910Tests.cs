using System;
using NUnit.Framework;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using S = Game.Gameplay.CrateSwapSlip.Status;

namespace Game.Tests.EditMode
{
    public class B1910Tests
    {
        // WORKING_VALUE
        static readonly (string, int)[] Issued = { ("A", 1), ("A", 1), ("A", 1) };
        static readonly (string, int, int)[] Rates = { ("A", 1, 2) };
        static readonly (string, int)[] Empty = Array.Empty<(string, int)>();

        [Test]
        public void ChecksPalletsBeforeReadingRows()
        {
            Assert.AreEqual(S.Unknown, CrateSwapSlip.Check(null, null, null, null).State);
            Assert.AreEqual(S.Unknown, CrateSwapSlip.Check((F)16, null, null, null).State);
            Assert.AreEqual(S.Incompatible, CrateSwapSlip.Check(F.None, null, null, null).State);
            Assert.AreEqual(S.InvalidInput, CrateSwapSlip.Check(F.Pallets, null, Empty, Rates).State);
        }

        [Test]
        public void RoundsOnceAndKeepsOrdinalDifferencesSeparate()
        {
            var back = new[] { ("a", 1), ("A", 1) };
            var result = CrateSwapSlip.Check(F.Pallets, Issued, back, Rates);
            Assert.AreEqual(S.Mismatch, result.State);
            Assert.AreEqual(2, result.Lines.Count);
            var first = result.Lines[0];
            var last = result.Lines[1];
            Assert.AreEqual(("A", 2, 1, 1, 0),
                (first.TypeId, first.Required, first.Returned, first.Shortage, first.Surplus));
            Assert.AreEqual(("a", 0, 1, 0, 1),
                (last.TypeId, last.Required, last.Returned, last.Shortage, last.Surplus));
            Assert.AreEqual(("a", 1), back[0]);
            Assert.AreEqual(S.Complete, CrateSwapSlip.Check(F.Pallets, Issued,
                new[] { ("A", 1), ("A", 1) }, Rates).State);
            var missing = CrateSwapSlip.Check(F.Pallets, Issued, back, Array.Empty<(string, int, int)>());
            Assert.AreEqual(S.MissingRatio, missing.State);
            Assert.IsEmpty(missing.Lines);
        }

        [Test]
        public void RejectsBadRowsAndAmbiguousOrNonPositiveRates()
        {
            Assert.AreEqual(S.InvalidInput, CrateSwapSlip.Check(F.Pallets, new[] { ("A", -1) }, Empty, Rates).State);
            Assert.AreEqual(S.InvalidInput, CrateSwapSlip.Check(F.Pallets, Issued, new[] { (" ", 1) }, Rates).State);
            Assert.AreEqual(S.InvalidInput, CrateSwapSlip.Check(F.Pallets, Issued, Empty,
                new[] { ("A", 1, 2), ("A", 1, 2) }).State);
            foreach (var rate in new[] { ("A", 0, 1), ("A", 1, 0), ("A", -1, 2) })
                Assert.AreEqual(S.InvalidInput, CrateSwapSlip.Check(F.Pallets, Issued, Empty, new[] { rate }).State);
        }

        [Test]
        public void WidensProductAndRejectsOutOfRangeCounts()
        {
            const int m = int.MaxValue;
            var max = new[] { ("A", m) };
            var over = new[] { ("A", m), ("A", 1) };
            Assert.AreEqual(S.Complete, CrateSwapSlip.Check(F.Pallets, max, max, new[] { ("A", m, m) }).State);
            Assert.AreEqual(S.Overflow, CrateSwapSlip.Check(F.Pallets, over, Empty, Rates).State);
            Assert.AreEqual(S.Overflow, CrateSwapSlip.Check(F.Pallets, Issued, over, Rates).State);
            Assert.AreEqual(S.Overflow, CrateSwapSlip.Check(F.Pallets, max, Empty, new[] { ("A", 2, 1) }).State);
        }
    }
}
