using System;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using static Game.Gameplay.BulkDropShares;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B1813Tests
    {
        [TestCase(1, 1, 1, 1, 0, 0)]
        [TestCase(7, 0, 0, 0, 0, 7)]
        [TestCase(5, 4, 3, 2, 3, 0)]
        [TestCase(9, 4, 3, 3, 4, 2)]
        public void SharesAndSurplus(int kg, int b, int a, int shareA, int shareB, int surplus)
        {
            var orders = new[] { ("b", b), ("A", a) };
            foreach (F? declared in new F?[] { null, F.None })
            {
                var blocked = Calculate(declared, kg, orders);
                Assert.AreEqual(declared == null ? V.Unknown : V.Incompatible, blocked.Status);
                Assert.IsEmpty(blocked.Shares);
                Assert.IsNull(blocked.SurplusKg);
            }

            var result = Calculate(F.LooseBulk, kg, orders);
            Assert.AreEqual(V.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("A", shareA), ("b", shareB) }, result.Shares);
            Assert.AreEqual(surplus, result.SurplusKg);
            CollectionAssert.AreEqual(new[] { ("b", b), ("A", a) }, orders);
        }

        [Test]
        public void WideProductsAndOrdinalTie()
        {
            const int m = int.MaxValue;
            var result = Calculate(F.LooseBulk, m, new[] { ("a", m), ("Z", m) });
            CollectionAssert.AreEqual(new[] { ("Z", 1073741824), ("a", 1073741823) }, result.Shares);
            Assert.AreEqual(0, result.SurplusKg);
            Assert.AreEqual(3, Calculate(F.LooseBulk, 3, Array.Empty<(string, int)>()).SurplusKg);
        }

        [Test]
        public void RejectsInvalidOrdersAfterFitCheck()
        {
            const F bulk = F.LooseBulk;
            Assert.AreEqual(V.Unknown, Calculate(null, -1, null).Status);
            Assert.Throws<ArgumentNullException>(() => Calculate(bulk, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(bulk, -1, new[] { ("A", 1) }));
            Assert.Throws<ArgumentException>(() => Calculate(bulk, 1, new[] { ("A", -1) }));
            Assert.Throws<ArgumentException>(() => Calculate(bulk, 1, new[] { (" ", 1) }));
            Assert.Throws<ArgumentException>(() => Calculate(bulk, 1, new[] { ("A", 1), ("A", 2) }));
        }

        [Test]
        public void ConservesMassWithinOrders()
        {
            for (int a = 0; a <= 8; a++)
            for (int b = 0; b <= 8; b++)
            for (int c = 0; c <= 8; c++)
            for (int kg = 0; kg <= 25; kg++)
            {
                var result = Calculate(F.LooseBulk, kg, new[] { ("C", c), ("A", a), ("B", b) });
                int x = result.Shares[0].Kg, y = result.Shares[1].Kg, z = result.Shares[2].Kg;
                Assert.IsTrue(x >= 0 && x <= a && y >= 0 && y <= b && z >= 0 && z <= c &&
                    result.SurplusKg == Math.Max(0, kg - a - b - c) && x + y + z + result.SurplusKg == kg,
                    $"kg={kg}, A={a}, B={b}, C={c}");
            }
        }
    }
}
