using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SquashBoundaryTapeCuts;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fictional tape dimensions and orders.
    public class B10603Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsEachRollSeparatelyAndPreservesInput()
        {
            var rolls = new[] { new Roll("b", 350, 10, 20), new Roll("A", 249, 30, 20) };
            var original = (Roll[])rolls.Clone();
            var first = Calculate(Pallets, rolls, 100, 5, 6);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(4L, first.Cuts.Value.TotalSegments);
            Assert.AreEqual(2L, first.Cuts.Value.MissingSegments);
            Assert.AreEqual(first, Calculate(Pallets, rolls, 100, 5, 6));
            CollectionAssert.AreEqual(original, rolls);
        }

        [Test]
        public void ExactEdgeNeedsNoTrailingKerf()
        {
            var exact = Calculate(Pallets, new[] { new Roll("r", 340, 10, 20) }, 100, 5, 2);
            Assert.AreEqual(3L, exact.Cuts.Value.TotalSegments);
            Assert.AreEqual(0L, exact.Cuts.Value.MissingSegments);
            var shorter = Calculate(Pallets, new[] { new Roll("r", 339, 10, 20) }, 100, 5, 2);
            Assert.AreEqual(2L, shorter.Cuts.Value.TotalSegments);
        }

        [Test]
        public void CannotJoinRemnants()
        {
            var rolls = new[] { new Roll("a", 60, 0, 0), new Roll("A", 60, 0, 0) };
            var result = Calculate(Pallets, rolls, 100, 0, 1);
            Assert.AreEqual(0L, result.Cuts.Value.TotalSegments);
            Assert.AreEqual(1L, result.Cuts.Value.MissingSegments);
        }

        [Test]
        public void ChecksPalletsBeforeReadingRolls()
        {
            var unknown = Calculate(null, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Cuts);
            var incompatible = Calculate(CargoFit.Feature.None, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Cuts);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var r = new Roll("r", 10, 0, 0);
            var rolls = new[] { r };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { r, r }, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Roll(" ", 1, 0, 0) }, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 1, 0, -1));
            var damaged = new Roll("d", int.MaxValue, int.MaxValue, 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { damaged }, 1, 0, 1));
        }

        [Test]
        public void WidensBeforeAdding()
        {
            const int max = int.MaxValue;
            var rolls = new[] { new Roll("a", max, 0, 0), new Roll("b", max, 0, 0) };
            Assert.AreEqual(2L * max, Calculate(Pallets, rolls, 1, 0, 0).Cuts.Value.TotalSegments);
            Assert.AreEqual(2L, Calculate(Pallets, rolls, max, max, 0).Cuts.Value.TotalSegments);
        }
    }
}
