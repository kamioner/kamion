using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional batches and prices.
    public class B6814Tests
    {
        private const F Ready = F.Pallets | F.Refrigeration;

        [Test]
        public void MixedBatchIsRepeatableAndLeavesInputsIntact()
        {
            var items = new[] { ("a", 1L), ("A", 1001L), ("a", 1L) };
            var rates = new[] { ("a", 125L), ("A", 250L) };
            for (int i = 0; i < 2; i++)
            {
                var result = BerryFreight.Calculate(Ready | F.LooseBulk, "B", 300, 900, items, rates);
                Assert.AreEqual(V.Compatible, result.Status);
                Assert.AreEqual(0, result.Missing.Count);
                Assert.AreEqual(251L, result.Payment.Value.TotalGrosze);
                Assert.AreEqual(-49L, result.Payment.Value.DifferenceGrosze);
                CollectionAssert.AreEqual(new[] { ("a", 1L), ("A", 1001L), ("a", 1L) }, items);
                CollectionAssert.AreEqual(new[] { ("a", 125L), ("A", 250L) }, rates);
            }
        }

        [TestCase(499L, 0L)]
        [TestCase(500L, 1L)]
        [TestCase(501L, 1L)]
        [TestCase(2500L, 3L)]
        [TestCase(long.MaxValue, 9223372036854776L)]
        public void OneGram(long price, long expected)
        {
            var payment = BerryFreight.Calculate(Ready, "B", 0, 0,
                new[] { ("A", 1L) }, new[] { ("A", price) }).Payment.Value;
            Assert.AreEqual(expected, payment.TotalGrosze);
            Assert.AreEqual(expected, payment.DifferenceGrosze);
        }

        [Test]
        public void FullRejectionNeedsNoRate()
        {
            var payment = BerryFreight.Calculate(Ready, "B", long.MaxValue, 1,
                Array.Empty<(string, long)>(), Array.Empty<(string, long)>()).Payment.Value;
            Assert.AreEqual(0L, payment.TotalGrosze);
            Assert.AreEqual(-long.MaxValue, payment.DifferenceGrosze);
        }

        [Test]
        public void GatePrecedesPricing()
        {
            CheckGate(null, V.Unknown);
            CheckGate((F)128, V.Unknown);
            CheckGate(F.Pallets, V.Incompatible, F.Refrigeration);
            CheckGate(F.Refrigeration, V.Incompatible, F.Pallets);
            CheckGate(F.None, V.Incompatible, F.Pallets, F.Refrigeration);
        }

        private static void CheckGate(F? declared, V expected, params F[] missing)
        {
            var result = BerryFreight.Calculate(declared, "B", 1, 0, new[] { ("A", 1L) },
                Array.Empty<(string, long)>());
            Assert.AreEqual(expected, result.Status);
            CollectionAssert.AreEqual(missing, result.Missing);
            Assert.IsNull(result.Payment);
        }

        [Test]
        public void InvalidData()
        {
            var rows = new[] { ("A", 1L) };
            Assert.Throws<ArgumentNullException>(() => BerryFreight.Calculate(Ready, "B", 1, 0, null, rows));
            Assert.Throws<ArgumentNullException>(() => BerryFreight.Calculate(Ready, "B", 1, 0, rows, null));
            Assert.Throws<ArgumentException>(() => BerryFreight.Calculate(Ready, " ", 1, 0, rows, rows));
            Assert.Throws<ArgumentException>(() => BerryFreight.Calculate(Ready, "B", 1, 0, new[] { (" A", 1L) }, rows));
            Assert.Throws<ArgumentException>(() => BerryFreight.Calculate(Ready, "B", 1, 0, rows, new[] { ("A", 1L), ("A", 2L) }));
            Assert.Throws<ArgumentException>(() => BerryFreight.Calculate(Ready, "B", 1, 0, rows, new[] { ("a", 1L) }));
            Assert.Throws<ArgumentException>(() => BerryFreight.Calculate(Ready, "B", 1, 0, Array.Empty<(string, long)>(), rows));
            Assert.Throws<ArgumentOutOfRangeException>(() => BerryFreight.Calculate(Ready, "B", -1, 0, rows, rows));
            Assert.Throws<ArgumentOutOfRangeException>(() => BerryFreight.Calculate(Ready, "B", 1, -1, rows, rows));
            Assert.Throws<ArgumentOutOfRangeException>(() => BerryFreight.Calculate(Ready, "B", 1, 0, new[] { ("A", 0L) }, rows));
            Assert.Throws<ArgumentOutOfRangeException>(() => BerryFreight.Calculate(Ready, "B", 1, 0, rows, new[] { ("A", -1L) }));
        }

        [Test]
        public void MassAndPaymentLimits()
        {
            var items = new[] { ("A", long.MaxValue) };
            var rates = new[] { ("A", 1000L) };
            Assert.AreEqual(long.MaxValue, BerryFreight.Calculate(Ready, "B", 0, 0, items, rates).Payment.Value.TotalGrosze);
            Assert.Throws<OverflowException>(() => BerryFreight.Calculate(Ready, "B", 0, 1, items, rates));
            Assert.Throws<OverflowException>(() => BerryFreight.Calculate(Ready, "B", 0, 0, items, new[] { ("A", 1001L) }));
            Assert.Throws<OverflowException>(() => BerryFreight.Calculate(Ready, "B", 0, 0, items, items));
        }
    }
}
