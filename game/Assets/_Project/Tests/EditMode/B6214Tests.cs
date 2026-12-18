using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GelatoCharge;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: example receipts and rates in grosze.
    public class B6214Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;
        static readonly Receipt[] One = { new Receipt("A", "mint", 1) };

        [Test]
        public void ChargesOncePerOrdinalPointAcrossFlavors()
        {
            var rows = new[] {
                new Receipt("A", "mint", 2), new Receipt("B", "mint", 0),
                new Receipt("a", "mint", 1), new Receipt("A", "pear", 3)
            };
            var original = (Receipt[])rows.Clone();
            var quote = Preview(Both, rows, 100, 7);
            Assert.AreEqual(Verdict.Compatible, quote.Fit);
            Assert.AreEqual(242L, quote.TotalGrosze);
            Assert.AreEqual(quote, Preview(Both, rows, 100, 7));
            CollectionAssert.AreEqual(original, rows);
            Array.Reverse(rows);
            Assert.AreEqual(quote, Preview(Both, rows, 100, 7));
        }

        [Test]
        public void ZeroIsAValidQuote()
        {
            Assert.AreEqual(0L, Preview(Both, Array.Empty<Receipt>(), 1, 1).TotalGrosze);
            Assert.AreEqual(0L, Preview(Both, new[] { new Receipt("A", "mint", 0) },
                long.MaxValue, long.MaxValue).TotalGrosze);
            Assert.AreEqual(0L, Preview(Both, One, 0, 0).TotalGrosze);
        }

        [Test]
        public void ChecksVehicleBeforeReadingReceipts()
        {
            Assert.AreEqual((Verdict.Unknown, (long?)null), Preview(null, null, -1, -1));
            Assert.AreEqual((Verdict.Unknown, (long?)null), Preview((Feature)8, One, 1, 1));
            Assert.AreEqual((Verdict.Incompatible, (long?)null), Preview(Feature.Pallets, One, 1, 1));
            Assert.AreEqual((Verdict.Incompatible, (long?)null), Preview(Feature.Refrigeration, One, 1, 1));
        }

        [Test]
        public void RejectsInvalidInputEvenOnZeroRows()
        {
            Assert.Throws<ArgumentNullException>(() => Preview(Both, null, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Preview(Both, One, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Preview(Both, One, 0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Preview(Both, new[] { new Receipt("A", "x", -1) }, 0, 0));
            Assert.Throws<ArgumentException>(() => Preview(Both, new[] { new Receipt(null, "x", 0) }, 0, 0));
            Assert.Throws<ArgumentException>(() => Preview(Both, new[] { new Receipt("A", " ", 0) }, 0, 0));
        }

        [Test]
        public void ChecksBothProductsAndFinalSum()
        {
            var two = new[] { One[0], new Receipt("B", "mint", 1) };
            Assert.AreEqual(long.MaxValue, Preview(Both, One, long.MaxValue - 1, 1).TotalGrosze);
            Assert.Throws<OverflowException>(() => Preview(Both, One, long.MaxValue, 1));
            Assert.Throws<OverflowException>(() => Preview(Both, two, 0, long.MaxValue));
            Assert.Throws<OverflowException>(() => Preview(Both, two, long.MaxValue, 0));
            var many = new Receipt("A", "mint", int.MaxValue);
            Assert.AreEqual(4294967294L, Preview(Both, new[] { many, many }, 0, 1).TotalGrosze);
        }
    }
}
