using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using I = Game.Gameplay.PalletPayloadMargin.Item;
using S = Game.Gameplay.PalletPayloadMargin.Status;
using static Game.Gameplay.PalletPayloadMargin;

namespace Game.Tests.EditMode
{
    public class B1606Tests
    {
        static readonly I[] Batch = { new I("Z", 800), new I("B", 10), new I("A", 20) };

        [TestCase(1000, -30, "B")]
        [TestCase(1030, 0, null)]
        [TestCase(100, -930, null)]
        [TestCase(1100, 70, null)]
        public void CountsEntireBatchInLoadOrder(int limit, int margin, string first)
        {
            var items = (I[])Batch.Clone();
            var result = Calculate(F.Pallets, limit, 200, items);
            Assert.AreEqual((S.Calculated, (long?)1030, (long?)margin, first), result);
            CollectionAssert.AreEqual(Batch, items);
        }

        [Test]
        public void ChecksDeclarationBeforeMass()
        {
            Assert.AreEqual(S.Unknown, Calculate(null, -1, -1, null).State);
            Assert.AreEqual(S.Incompatible, Calculate(F.None, -1, -1, null).State);
            Assert.AreEqual(S.Unknown, Calculate((F)9, 100, 0, Batch).State);
            Assert.AreEqual(70L, Calculate(F.Pallets | F.Refrigeration, 1100, 200, Batch).MarginKg);
            Assert.AreEqual(100L, Calculate(F.Pallets, 100, 0, System.Array.Empty<I>()).MarginKg);
        }

        [Test]
        public void InvalidDataDiscardsPartialResults()
        {
            Assert.AreEqual(S.InvalidInput, Calculate(F.Pallets, -1, 0, Batch).State);
            Assert.AreEqual(S.InvalidInput, Calculate(F.Pallets, 100, -1, Batch).State);
            Assert.AreEqual(S.InvalidInput, Calculate(F.Pallets, 100, 0, null).State);
            foreach (I bad in new[] { new I("X", null), new I("X", 0), new I("X", -1), new I(" ", 1), new I("Z", 1) })
            {
                var result = Calculate(F.Pallets, 100, 0, new[] { Batch[0], bad });
                Assert.AreEqual((S.InvalidInput, (long?)null, (long?)null, (string)null), result);
            }
        }

        [Test]
        public void RejectsOverflowButAcceptsLargestTotal()
        {
            Assert.AreEqual(S.Overflow, Calculate(F.Pallets, 0, long.MaxValue, Batch).State);
            var result = Calculate(F.Pallets, 0, 0, new[] { new I("X", long.MaxValue) });
            Assert.AreEqual((S.Calculated, (long?)long.MaxValue, (long?)(-long.MaxValue), "X"), result);
        }
    }
}
