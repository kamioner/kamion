using System;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using static Game.Gameplay.ReceiptClaimEstimate;

namespace Game.Tests.EditMode
{
    public class B2013Tests
    {
        // WORKING_VALUE, PLN grosz.
        private static Line[] Delivery() => new[]
        {
            new Line("a", 3, 200, 600),
            new Line("A", 4, 250, 500)
        };

        [Test]
        public void ChecksDeclarationBeforeReadingLines()
        {
            foreach (var lines in new[] { Delivery(), new[] { new Line("A", 2, long.MaxValue, 500) }, null })
            {
                var unknown = Calculate(null, lines, 900);
                Assert.AreEqual(V.Unknown, unknown.Status);
                Assert.IsNull(unknown.Amounts);
                var incompatible = Calculate(F.None, lines, 900);
                Assert.AreEqual(V.Incompatible, incompatible.Status);
                Assert.IsNull(incompatible.Amounts);
            }
        }

        [Test]
        public void CapsLinesBeforeDeliveryAndPreservesInputOrder()
        {
            var input = Delivery();
            var (status, amounts) = Calculate(F.Pallets, input, 900);
            Assert.AreEqual(V.Compatible, status);
            Assert.AreEqual(1600L, amounts.BeforeGr);
            Assert.AreEqual(1100L, amounts.AfterLineLimitsGr);
            Assert.AreEqual(900L, amounts.AfterGr);
            Assert.AreEqual(2, amounts.Lines.Count);
            Assert.AreEqual(("A", 1000L, 500L), amounts.Lines[0]);
            Assert.AreEqual(("a", 600L, 600L), amounts.Lines[1]);
            CollectionAssert.AreEqual(Delivery(), input);
            Assert.AreEqual(1100L, Calculate(F.Pallets, input, 2000).Amounts.AfterGr);
        }

        [Test]
        public void ZeroDamageHasAnEstimate()
        {
            foreach (var lines in new[] { Array.Empty<Line>(), new[] { new Line("A", 0, 250, 500) } })
            {
                var (status, amounts) = Calculate(F.Pallets, lines, 900);
                Assert.AreEqual(V.Compatible, status);
                Assert.AreEqual(0L, amounts.BeforeGr);
                Assert.AreEqual(0L, amounts.AfterLineLimitsGr);
                Assert.AreEqual(0L, amounts.AfterGr);
            }
        }

        [Test]
        public void LimitsCannotHideProductOrTotalOverflow()
        {
            var product = new[] { new Line("A", 2, long.MaxValue, 500) };
            var sum = new[] { new Line("A", 1, long.MaxValue, 500), new Line("a", 1, 1, 1) };
            Assert.Throws<OverflowException>(() => Calculate(F.Pallets, product, 900));
            Assert.Throws<OverflowException>(() => Calculate(F.Pallets, sum, 900));
        }

        [Test]
        public void RejectsInvalidLinesAndLimits()
        {
            var line = Delivery()[0];
            Assert.Throws<ArgumentNullException>(() => Calculate(F.Pallets, null, 0));
            Assert.Throws<ArgumentException>(() => Calculate(F.Pallets, new[] { line, line }, 0));
            Assert.Throws<ArgumentException>(() => Calculate(F.Pallets, new[] { new Line(" ", 1, 1, 1) }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(F.Pallets, Delivery(), -1));
            foreach (var bad in new[] { new Line("A", -1, 1, 1), new Line("A", 1, -1, 1), new Line("A", 1, 1, -1) })
                Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(F.Pallets, new[] { bad }, 0));
        }
    }
}
