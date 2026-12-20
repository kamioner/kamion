using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.OrchardPressPulp;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample quantities and amounts in grosz.
    public class B3813Tests
    {
        const Feature Pallets = Feature.Pallets;

        [Test]
        public void ComparesNetAndLeavesOffersInPlace()
        {
            var offers = new[] {
                new Offer("Z", 1, 6, 100, 300),
                new Offer("B", 2, 4, 110, 40),
                new Offer("A", 7, 8, 900, 0)
            };
            var before = (Offer[])offers.Clone();
            var result = Choose(Pallets | Feature.Refrigeration, 8, 6, offers);
            Assert.AreEqual(Status.Selected, result.State);
            Assert.AreEqual("B", result.OfferId);
            Assert.AreEqual(4, result.Containers);
            Assert.AreEqual(400L, result.NetGrosz);
            CollectionAssert.AreEqual(before, offers);
        }

        [Test]
        public void OrdinalTieIsIndependentOfOrder()
        {
            var a = new Offer("a", 1, 1, 10, 0);
            var z = new Offer("Z", 1, 2, 6, 2);
            Assert.AreEqual("Z", Choose(Pallets, 2, 2, new[] { a, z }).OfferId);
            Assert.AreEqual("Z", Choose(Pallets, 2, 2, new[] { z, a }).OfferId);
        }

        [TestCase(2, 5, 2)]
        [TestCase(5, 3, 3)]
        [TestCase(5, 5, 4)]
        [TestCase(1, 5, 0)]
        [TestCase(5, 1, 0)]
        [TestCase(0, 0, 0)]
        public void Limits(int stock, int slots, int expected)
        {
            var result = Choose(Pallets, stock, slots, new[] { new Offer("A", 2, 4, 1, 1) });
            Assert.AreEqual(expected == 0 ? Status.NoSolution : Status.Selected, result.State);
            Assert.AreEqual(expected, result.Containers);
            Assert.AreEqual(expected == 0 ? 0L : expected - 1L, result.NetGrosz);
        }

        [TestCase(0, 0)]
        [TestCase(3, 6)]
        [TestCase(3, 7)]
        public void NoPositiveReturn(int price, int detour)
        {
            var result = Choose(Pallets, 2, 2, new[] { new Offer("A", 1, 2, price, detour) });
            Assert.AreEqual(Status.NoSolution, result.State);
            Assert.IsNull(result.OfferId);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Choose(null, -1, -1, null).State);
            Assert.AreEqual(Status.Unknown, Choose((Feature)9, -1, -1, null).State);
            Assert.AreEqual(Status.Incompatible, Choose(Feature.LooseBulk, -1, -1, null).State);
            Assert.AreEqual(Status.InvalidData, Choose(Pallets, 1, 1, null).State);
        }

        [Test]
        public void EmptyMarketAndNegativeCapacity()
        {
            var empty = System.Array.Empty<Offer>();
            Assert.AreEqual(Status.NoSolution, Choose(Pallets, 1, 1, empty).State);
            Assert.AreEqual(Status.InvalidData, Choose(Pallets, -1, 1, empty).State);
            Assert.AreEqual(Status.InvalidData, Choose(Pallets, 1, -1, empty).State);
        }

        [TestCase(null, 1, 2, 1, 0)]
        [TestCase("", 1, 2, 1, 0)]
        [TestCase(" ", 1, 2, 1, 0)]
        [TestCase("A", 3, 4, 1, 0)]
        [TestCase("B", 0, 1, 1, 0)]
        [TestCase("B", 2, 1, 1, 0)]
        [TestCase("B", 1, 1, -1, 0)]
        [TestCase("B", 1, 1, 1, -1)]
        public void InvalidDefinitionAfterWinner(string id, int min, int max, int price, int cost)
        {
            var offers = new[] { new Offer("A", 1, 1, 1, 0), new Offer(id, min, max, price, cost) };
            Assert.AreEqual(Status.InvalidData, Choose(Pallets, 2, 2, offers).State);
        }

        [Test]
        public void ChecksOverflowOnAcceptedCount()
        {
            var offers = new[] { new Offer("A", 1, 2, long.MaxValue, 0) };
            Assert.AreEqual(long.MaxValue, Choose(Pallets, 1, 2, offers).NetGrosz);
            Assert.AreEqual(Status.InvalidData, Choose(Pallets, 2, 2, offers).State);
        }
    }
}
