using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassFeltStripCut;

namespace Game.Tests.EditMode
{
    // Fictional scenario inputs: WORKING_VALUE.
    public class B10903Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsEachRollIndependentlyAndPreservesInput()
        {
            var rolls = new[] { new Roll("a", 220, 10, 10), new Roll("B", 340, 10, 20) };
            var first = Calculate(Pallets, rolls, 100, 5, 6);
            var second = Calculate(Pallets, rolls, 100, 5, 6);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            CollectionAssert.AreEqual(new[] { ("B", 3), ("a", 1) }, first.Output.ByRoll);
            Assert.AreEqual(4L, first.Output.Total);
            Assert.AreEqual(2L, first.Output.Shortage);
            CollectionAssert.AreEqual(first.Output.ByRoll, second.Output.ByRoll);
            Assert.AreEqual(first.Output.Total, second.Output.Total);
            Assert.AreEqual(first.Output.Shortage, second.Output.Shortage);
            Assert.AreEqual("a", rolls[0].Id);
        }

        [TestCase(205, 2)]
        [TestCase(204, 1)]
        [TestCase(100, 1)]
        [TestCase(99, 0)]
        public void OnlyInternalKerfs(int length, int expected)
        {
            var result = Calculate(Pallets, new[] { new Roll("R", length, 0, 0) }, 100, 5, 1).Output;
            Assert.AreEqual((long)expected, result.Total);
            Assert.AreEqual(expected == 0 ? 1L : 0L, result.Shortage);
        }

        [Test]
        public void NoUsableMaterialIsAValidShortage()
        {
            var result = Calculate(Pallets, new[] { new Roll("R", 10, 4, 6) }, 1, 0, 3).Output;
            Assert.AreEqual(0L, result.Total);
            Assert.AreEqual(3L, result.Shortage);
        }

        [Test]
        public void WidensBeforeArithmetic()
        {
            const int max = int.MaxValue;
            var rolls = new[] { new Roll("A", max, 0, 0), new Roll("B", max, 0, 0) };
            Assert.AreEqual(2L * max, Calculate(Pallets, rolls, 1, 0, 0).Output.Total);
            Assert.AreEqual(2L, Calculate(Pallets, rolls, max, max, 0).Output.Total);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Calculate(null, null, 0, 0, 0);
            var rejected = Calculate(CargoFit.Feature.None, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Output);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Output);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var r = new Roll("A", 10, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { r }, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { r }, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { r }, 1, 0, -1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { r, r }, 1, 0, 1));
            foreach (var invalid in new[] {
                new Roll(" ", 10, 0, 0), new Roll("A", 0, 0, 0), new Roll("A", 10, -1, 0),
                new Roll("A", 10, 0, -1), new Roll("A", 10, int.MaxValue, int.MaxValue) })
                Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { invalid }, 1, 0, 1));
        }
    }
}
