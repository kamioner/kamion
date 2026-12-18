using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetDamage;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B4912Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DefectsAreUniqueWithinEachPackOnly()
        {
            var numbers = new long[] { 4, 1, 4 };
            var packs = new[] { new Pack("p", "a", 4, numbers),
                new Pack("P", "a", 3, new long[] { 1 }), new Pack("q", "Z", 8, new long[0]) };
            var needs = new[] { new Need("a", 5), new Need("Z", 2) };
            var first = Check(Pallets, packs, needs);
            Assert.AreEqual(Status.Shortage, first.Status);
            Assert.AreEqual(2, first.Plan.Count);
            Assert.AreEqual("Z", first.Plan[0].Id);
            Assert.AreEqual(8L, first.Plan[0].Usable);
            Assert.AreEqual(0L, first.Plan[0].Missing);
            Assert.AreEqual("a", first.Plan[1].Id);
            Assert.AreEqual(4L, first.Plan[1].Usable);
            Assert.AreEqual(1L, first.Plan[1].Missing);
            var again = Check(Pallets, packs, needs);
            Assert.AreEqual(first.Status, again.Status);
            CollectionAssert.AreEqual(first.Plan, again.Plan);
            CollectionAssert.AreEqual(new long[] { 4, 1, 4 }, numbers);
            Assert.AreEqual("p", packs[0].Id);
            Assert.AreEqual("a", needs[0].BatchId);
        }

        [Test]
        public void ExactFitAndUnrequestedStock()
        {
            var result = Check(Pallets | CargoFit.Feature.Refrigeration,
                new[] { new Pack("p", "A", long.MaxValue, new long[] { long.MaxValue }),
                    new Pack("q", "A", 1, new long[0]), new Pack("r", "B", 2, new long[0]) },
                new[] { new Need("A", long.MaxValue) });
            Assert.AreEqual(Status.Complete, result.Status);
            Assert.AreEqual(long.MaxValue, result.Plan[0].Usable);
            Assert.AreEqual(0L, result.Plan[0].Missing);
            Assert.AreEqual(2L, result.Plan[1].Usable);
            Assert.AreEqual(0L, result.Plan[1].Missing);
        }

        [Test]
        public void EmptyAndFullyDamagedBatches()
        {
            var result = Check(Pallets, new[] { new Pack("p", "A", 1, new long[] { 1, 1 }) },
                new[] { new Need("A", 0), new Need("B", 3) });
            Assert.AreEqual(Status.Shortage, result.Status);
            Assert.AreEqual(0L, result.Plan[0].Usable);
            Assert.AreEqual(0L, result.Plan[1].Usable);
            Assert.AreEqual(3L, result.Plan[1].Missing);
        }

        [TestCase(null, Status.Unknown)]
        [TestCase(9, Status.Unknown)]
        [TestCase(0, Status.Incompatible)]
        [TestCase(2, Status.Incompatible)]
        public void FitBeforeValidation(int? flags, Status expected)
        {
            var result = Check((CargoFit.Feature?)flags, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Plan);
        }

        static void Invalid(Pack[] packs, params Need[] needs)
        {
            var result = Check(Pallets, packs, needs);
            Assert.AreEqual(Status.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }

        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(4)]
        public void OutsidePack(long number)
        {
            Invalid(new[] { new Pack("p", "A", 3, new[] { number }) });
        }

        [Test]
        public void InvalidDefinitions()
        {
            var empty = new long[0];
            var pack = new Pack("p", "A", 1, empty);
            Invalid(null);
            Invalid(new Pack[0], null);
            Invalid(new Pack[] { null });
            Invalid(new[] { new Pack(null, "A", 1, empty) });
            Invalid(new[] { new Pack("p", " ", 1, empty) });
            Invalid(new[] { new Pack("p", "A", 0, empty) });
            Invalid(new[] { new Pack("p", "A", 1, null) });
            Invalid(new[] { pack, new Pack("p", "B", 1, empty) });
            Invalid(new[] { pack }, new Need("", 1));
            Invalid(new[] { pack }, new Need("A", -1));
            Invalid(new[] { pack }, new Need("A", 1), new Need("A", 2));
            Invalid(new[] { pack, new Pack("q", "A", long.MaxValue, empty) });
        }
    }
}
