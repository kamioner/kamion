using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BerryStacks;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional shipment dimensions and quantities.
    public class B6806Tests
    {
        const F Both = F.Pallets | F.Refrigeration;

        static void Reject(Result result, Outcome expected, params F[] missing)
        {
            Assert.AreEqual(expected, result.Status);
            CollectionAssert.AreEqual(missing, result.Missing);
            Assert.IsNull(result.TotalPallets);
            Assert.IsEmpty(result.Stacks);
        }

        [TestCase(12, 1, 4)]
        [TestCase(13, 2, 1)]
        [TestCase(16, 2, 4)]
        [TestCase(23, 2, 3)]
        public void Fill(int crates, int pallets, int last)
        {
            var r = Calculate(Both, 750, 150, new[] { new Batch("A", crates, 200, 4, 5) });
            Assert.AreEqual(Outcome.Ready, r.Status);
            Assert.AreEqual(pallets, r.TotalPallets);
            Assert.AreEqual(3, r.Stacks[0].LayersPerPallet);
            Assert.AreEqual(last, r.Stacks[0].LastLayerCrates);
        }

        [Test]
        public void IndependentAndRepeatable()
        {
            var input = new[] { new Batch("a", 9, 200, 4, 2), new Batch("Z", 1, 200, 4, 5) };
            for (int i = 0; i < 2; i++)
            {
                var r = Calculate(Both | F.LooseBulk, 749, 150, input);
                Assert.AreEqual(3, r.TotalPallets);
                Assert.AreEqual("Z", r.Stacks[0].BatchId);
                Assert.AreEqual(2, r.Stacks[0].LayersPerPallet);
                Assert.AreEqual("a", r.Stacks[1].BatchId);
                Assert.AreEqual(2, r.Stacks[1].Pallets);
                Assert.AreEqual(1, r.Stacks[1].LastLayerCrates);
                Assert.AreEqual("a", input[0].Id);
            }
            Assert.AreEqual(2, Calculate(Both, 950, 150, input).Stacks[1].LayersPerPallet);
        }

        [TestCase(349)]
        [TestCase(150)]
        [TestCase(149)]
        public void TooLow(int height)
        {
            Reject(Calculate(Both, height, 150, new[] {
                new Batch("A", 1, 100, 1, 1), new Batch("B", 1, 200, 1, 1)
            }), Outcome.Infeasible);
        }

        [Test]
        public void FitBeforeValidation()
        {
            Reject(Calculate(null, 0, 0, null), Outcome.Unknown);
            Reject(Calculate((F)8, 0, 0, null), Outcome.Unknown);
            Reject(Calculate(F.None, 0, 0, null), Outcome.Incompatible, F.Pallets, F.Refrigeration);
            Reject(Calculate(F.Pallets, 0, 0, null), Outcome.Incompatible, F.Refrigeration);
            Reject(Calculate(F.Refrigeration, 0, 0, null), Outcome.Incompatible, F.Pallets);
        }

        [Test]
        public void InvalidInputs()
        {
            var b = new Batch("A", 1, 1, 1, 1);
            Reject(Calculate(Both, 2, 1, null), Outcome.InvalidData);
            Reject(Calculate(Both, 2, 1, new Batch[0]), Outcome.InvalidData);
            Reject(Calculate(Both, -1, 1, new[] { b }), Outcome.InvalidData);
            Reject(Calculate(Both, 2, 0, new[] { b }), Outcome.InvalidData);
            foreach (var bad in new[] { b, default(Batch), new Batch(" ", 1, 1, 1, 1),
                new Batch(" A", 1, 1, 1, 1), new Batch("B", -1, 1, 1, 1),
                new Batch("B", 1, 0, 1, 1), new Batch("B", 1, 1, 0, 1),
                new Batch("B", 1, 1, 1, 0) })
                Reject(Calculate(Both, 1, 1, new[] { b, bad }), Outcome.InvalidData);
        }

        [Test]
        public void CountBoundary()
        {
            var max = new Batch("A", long.MaxValue, 1, 1, 1);
            Assert.AreEqual(long.MaxValue, Calculate(Both, 2, 1, new[] { max }).TotalPallets);
            Reject(Calculate(Both, 2, 1, new[] { max, new Batch("B", 1, 1, 1, 1) }),
                Outcome.InvalidData);
        }
    }
}
