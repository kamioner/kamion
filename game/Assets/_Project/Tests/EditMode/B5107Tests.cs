using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FencingForks;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B5107Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Pocket Left = new Pocket(0, 4);
        static readonly Pocket Right = new Pocket(10, 14);

        [Test]
        public void ExactLeftLimitFits()
        {
            var result = Select(Pallets, Left, Right, 3, new[] { new Offer("A", 1, 10) });
            Assert.AreEqual(Status.Found, result.Status);
            Assert.AreEqual(9, result.SpacingMm);
            Assert.AreEqual("A", result.Selected.Value.Id);
        }

        [TestCase(2, 10)]
        [TestCase(1, 12)]
        [TestCase(1, 9)]
        [TestCase(1, int.MaxValue)]
        public void PartialInsertionFails(int x, int y)
        {
            var result = Select(Pallets, Left, Right, 3, new[] { new Offer("A", x, y) });
            Assert.AreEqual(Status.NoFit, result.Status);
            Assert.IsNull(result.Selected);
            Assert.IsNull(result.SpacingMm);
        }

        [Test]
        public void SpacingThenOrdinalIdWithoutReordering()
        {
            var offers = new[] { new Offer("A", 0, 11), new Offer("a", 1, 10), new Offer("Z", 1, 10) };
            var original = (Offer[])offers.Clone();
            var result = Select(Pallets, Left, Right, 3, offers);
            Assert.AreEqual("Z", result.Selected.Value.Id);
            CollectionAssert.AreEqual(original, offers);
        }

        [TestCase("A", 2, 10)]
        [TestCase(" ", 1, 10)]
        [TestCase("B", -1, 10)]
        [TestCase("B", 10, 1)]
        public void InvalidLaterOfferRejectsBatch(string id, int x, int y)
        {
            var result = Select(Pallets, Left, Right, 3,
                new[] { new Offer("A", 1, 10), new Offer(id, x, y) });
            Assert.AreEqual(Status.InvalidData, result.Status);
            Assert.IsNull(result.Selected);
            Assert.IsNull(result.SpacingMm);
        }

        [TestCase(0, 4, 0)]
        [TestCase(2, 2, 3)]
        [TestCase(0, 11, 3)]
        public void InvalidGeometry(int start, int end, int width)
        {
            Assert.AreEqual(Status.InvalidData,
                Select(Pallets, new Pocket(start, end), Right, width, new Offer[0]).Status);
        }

        [Test]
        public void EmptyAndMissingOffersDiffer()
        {
            Assert.AreEqual(Status.NoFit, Select(Pallets, Left, Right, 3, new Offer[0]).Status);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, Left, Right, 3, null).Status);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase(CargoFit.Feature.None, Status.Incompatible)]
        public void CargoGateFirst(CargoFit.Feature? declared, Status expected)
        {
            var result = Select(declared, Left, Right, 3, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Selected);
            Assert.IsNull(result.SpacingMm);
        }
    }
}
