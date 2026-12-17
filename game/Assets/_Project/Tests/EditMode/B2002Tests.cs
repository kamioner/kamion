using System;
using NUnit.Framework;
using Game.Gameplay;
using V = Game.Gameplay.ReceiptLotVariance;
using Line = Game.Gameplay.ReceiptLotVariance.Line;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic carton counts for a single delivery.
    public class B2002Tests
    {
        [Test]
        public void EqualTotalDoesNotHideLotSwap()
        {
            var spec = new[] { new Line("P","A",3), new Line("P","A",5), new Line("P","B",2) };
            var receipt = new[] { new Line("P","B",4), new Line("P","A",2), new Line("P","B",4) };
            var originalSpec = spec.Clone();
            var originalReceipt = receipt.Clone();
            var result = V.Compare(F.Pallets, spec, receipt);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { new Line("P","A",6) }, result.Shortages);
            Assert.AreEqual(new[] { new Line("P","B",6) }, result.Surpluses);
            Assert.AreEqual(originalSpec, spec);
            Assert.AreEqual(originalReceipt, receipt);

            var match = V.Compare(F.Pallets, spec, new[] { new Line("P","A",8), new Line("P","B",2) });
            Assert.IsEmpty(match.Shortages);
            Assert.IsEmpty(match.Surpluses);
        }

        [Test]
        public void FitIsCheckedBeforeReadingLines()
        {
            AssertBlocked(null, CargoFit.Verdict.Unknown);
            AssertBlocked(F.None, CargoFit.Verdict.Incompatible);
            AssertBlocked((F)8, CargoFit.Verdict.Unknown);
        }

        private static void AssertBlocked(F? declared, CargoFit.Verdict expected)
        {
            var result = V.Compare(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsEmpty(result.Shortages);
            Assert.IsEmpty(result.Surpluses);
        }

        [Test]
        public void OrdersBothListsByOrdinalProductThenLot()
        {
            var sorted = new[] { new Line("P","A",1), new Line("P","a",2), new Line("p","A",3) };
            var reversed = new[] { sorted[2], sorted[1], sorted[0] };
            var empty = Array.Empty<Line>();
            Assert.AreEqual(sorted, V.Compare(F.Pallets, reversed, empty).Shortages);
            Assert.AreEqual(sorted, V.Compare(F.Pallets, empty, reversed).Surpluses);
        }

        [Test]
        public void RejectsInvalidLinesAndOverflowBeforeSubtraction()
        {
            var one = new[] { new Line("P","A",1) };
            Assert.Throws<ArgumentNullException>(() => V.Compare(F.Pallets, null, one));
            Assert.Throws<ArgumentException>(() => V.Compare(F.Pallets, new[] { default(Line) }, one));
            Assert.Throws<ArgumentException>(() => V.Compare(F.Pallets, one, new[] { new Line("P"," ",1) }));
            foreach (int n in new[] { 0, -1 })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    V.Compare(F.Pallets, one, new[] { new Line("P","A",n) }));

            var overflow = new[] { new Line("P","A",long.MaxValue), one[0] };
            Assert.Throws<OverflowException>(() => V.Compare(F.Pallets, overflow, one));
            Assert.Throws<OverflowException>(() => V.Compare(F.Pallets, one, overflow));
        }
    }
}
