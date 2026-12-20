using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishShelterCut;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional roll dimensions and orders.
    public class B10803Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsEachRollIndependentlyAndPreservesInput()
        {
            var rolls = new[] { new Roll("b", 3600, 100, 100), new Roll("B", 1900, 50, 50) };
            var snapshot = (Roll[])rolls.Clone();
            var first = Calculate(Pallets, rolls, 1000, 10, 6);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(4L, first.Output.Value.FullCovers);
            Assert.AreEqual(2L, first.Output.Value.Shortfall);
            Assert.AreEqual(first, Calculate(Pallets, rolls, 1000, 10, 6));
            CollectionAssert.AreEqual(snapshot, rolls);
        }

        [TestCase(3020, 3)]
        [TestCase(3019, 2)]
        [TestCase(1000, 1)]
        [TestCase(999, 0)]
        [TestCase(0, 0)]
        public void ChargesOnlyInternalGaps(int usable, int expected)
        {
            var result = Calculate(Pallets, new[] { new Roll("A", usable + 30, 10, 20) },
                1000, 10, 1).Output.Value;
            Assert.AreEqual(expected, result.FullCovers);
            Assert.AreEqual(Math.Max(0, 1 - expected), result.Shortfall);
        }

        [Test]
        public void ChecksCargoBeforeInput()
        {
            var unknown = Calculate(null, null, 0, 0, 0);
            var incompatible = Calculate(CargoFit.Feature.None, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Output);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Output);
        }

        [Test]
        public void RejectsInvalidInput()
        {
            var rolls = new[] { new Roll("A", 10, 0, 0) };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 1, 0, -1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { rolls[0], rolls[0] }, 1, 0, 1));
        }

        [TestCase(" ", 10, 0, 0)]
        [TestCase("A", 0, 0, 0)]
        [TestCase("A", 10, -1, 0)]
        [TestCase("A", 10, 0, -1)]
        [TestCase("A", int.MaxValue, int.MaxValue, 1)]
        public void RejectsInvalidRoll(string id, int length, int start, int end)
        {
            var rolls = new[] { new Roll(id, length, start, end) };
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, rolls, 1, 0, 1));
        }

        [Test]
        public void WidensBeforeAddition()
        {
            var rolls = new[] { new Roll("A", int.MaxValue, 0, 0), new Roll("B", int.MaxValue, 0, 0) };
            Assert.AreEqual(4294967294L, Calculate(Pallets, rolls, 1, 0, 0).Output.Value.FullCovers);
            Assert.AreEqual(2L, Calculate(Pallets, rolls, 1, int.MaxValue, 0).Output.Value.FullCovers);
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, Array.Empty<Roll>(), 1, 0, long.MaxValue).Output.Value.Shortfall);
        }
    }
}
