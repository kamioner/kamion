using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PalletStackHeight;

namespace Game.Tests.EditMode
{
    public class B1610Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DeclarationGatesMeasurementsBeforeValidation()
        {
            var unknown = Check(null, 0, -1, -1, null);
            var missing = Check(CargoFit.Feature.None, 0, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsEmpty(unknown.Stacks);
            Assert.IsEmpty(missing.Stacks);
        }

        [Test]
        public void OnlyTheSpacerBetweenLayersExceedsTheLimit()
        {
            var plan = new[] { ("B", 1000), ("A", 2000), ("B", 990) };
            var original = plan.Clone();
            var result = Check(Pallets, 2100, 100, 20, plan);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Stacks.Count);
            var single = result.Stacks["A"];
            Assert.AreEqual(2000, single.HeightMm);
            Assert.AreEqual(0, single.FreeHeightMm);
            Assert.IsFalse(single.TooHigh);
            var pair = result.Stacks["B"];
            Assert.AreEqual(2010, pair.HeightMm);
            Assert.AreEqual(-10, pair.FreeHeightMm);
            Assert.IsTrue(pair.TooHigh);
            Assert.AreEqual(10, Check(Pallets, 2100, 100, 0, plan).Stacks["B"].FreeHeightMm);
            Assert.AreEqual(original, plan);
        }

        [Test]
        public void ThreeLayersUseTwoSpacersAndPreserveIdCase()
        {
            const int max = int.MaxValue;
            var stacks = Check(Pallets, max, 0, max,
                new[] { ("a", max), ("a", max), ("a", max), ("A", 1) }).Stacks;
            Assert.AreEqual(2, stacks.Count);
            Assert.AreEqual(-4L * max, stacks["a"].FreeHeightMm);
        }

        [Test]
        public void RejectsInvalidDimensionsAndPieces()
        {
            var plan = new[] { ("A", 1) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 0, 0, 0, plan));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, -1, 0, plan));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, 0, -1, plan));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, 1, 0, 0, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 1, 0, 0, new[] { (" ", 1) }));
            Assert.Throws<ArgumentException>(() => Check(Pallets, 1, 0, 0, new[] { ("A", 0) }));
        }
    }
}
