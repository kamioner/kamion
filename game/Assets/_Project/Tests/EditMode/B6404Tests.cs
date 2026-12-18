using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions in mm and orders in reams.
    public class B6404Tests
    {
        private static (Verdict Verdict, ReamLayers.Layout? Plan) Run(
            Feature? declared = Feature.Pallets, bool rotate = true, long order = 43,
            int length = 1200, int width = 800, int bottom = 100, int height = 250,
            int limit = 3, int x = 400, int y = 300, int z = 50) =>
            ReamLayers.Calculate(declared, length, width, bottom, height, limit,
                x, y, z, rotate, order);

        [Test]
        public void RotationImprovesCapacity()
        {
            var result = Run(Feature.Pallets | Feature.Refrigeration);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            var plan = result.Plan.Value;
            Assert.IsTrue(plan.Rotated);
            Assert.AreEqual(8L, plan.PerLayer);
            Assert.AreEqual(3, plan.Layers);
            Assert.AreEqual(24L, plan.Capacity);
            Assert.AreEqual(2L, plan.Pallets);
            Assert.AreEqual(19L, plan.LastPalletReams);
        }

        [Test]
        public void ForbiddenRotationKeepsSmallerGrid()
        {
            var plan = Run(rotate: false).Plan.Value;
            Assert.IsFalse(plan.Rotated);
            Assert.AreEqual(6L, plan.PerLayer);
            Assert.AreEqual(18L, plan.Capacity);
            Assert.AreEqual(3L, plan.Pallets);
            Assert.AreEqual(7L, plan.LastPalletReams);
        }

        [Test]
        public void BaseAndStackLimitBothApply()
        {
            Assert.IsFalse(Run(height: 149).Plan.HasValue);
            Assert.AreEqual(Verdict.Compatible, Run(height: 149).Verdict);
            Assert.IsFalse(Run(height: 99).Plan.HasValue);
            Assert.AreEqual(1, Run(height: 150).Plan.Value.Layers);
            Assert.AreEqual(2, Run(height: 249).Plan.Value.Layers);
            Assert.AreEqual(2, Run(limit: 2).Plan.Value.Layers);
        }

        [Test]
        public void NoOverhangEvenByOneMillimetre()
        {
            Assert.IsFalse(Run(length: 299).Plan.HasValue);
            Assert.IsFalse(Run(length: 399, rotate: false).Plan.HasValue);
            Assert.AreEqual(2L, Run(length: 300).Plan.Value.PerLayer);
        }

        [Test]
        public void ExactMultipleAndEmptyOrder()
        {
            var full = Run(order: 48).Plan.Value;
            Assert.AreEqual(2L, full.Pallets);
            Assert.AreEqual(24L, full.LastPalletReams);
            var empty = Run(order: 0).Plan.Value;
            Assert.AreEqual(0L, empty.Pallets);
            Assert.AreEqual(0L, empty.LastPalletReams);
        }

        [Test]
        public void CargoGatePrecedesCalculation()
        {
            Assert.AreEqual(Verdict.Unknown, Run(null).Verdict);
            Assert.IsFalse(Run(null).Plan.HasValue);
            Assert.AreEqual(Verdict.Unknown, Run((Feature)9).Verdict);
            Assert.IsFalse(Run((Feature)9).Plan.HasValue);
            Assert.AreEqual(Verdict.Incompatible, Run(Feature.None).Verdict);
            Assert.IsFalse(Run(Feature.None).Plan.HasValue);
            Assert.IsFalse(Run(Feature.LooseBulk, z: 0).Plan.HasValue);
        }

        [Test]
        public void InvalidDataThrows()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(length: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(width: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(bottom: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(height: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(limit: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(x: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(y: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(z: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(order: -1));
        }

        [Test]
        public void LargeCountsDoNotWrap()
        {
            var plan = Run(order: long.MaxValue).Plan.Value;
            Assert.AreEqual(long.MaxValue / 24 + 1, plan.Pallets);
            Assert.AreEqual(long.MaxValue % 24, plan.LastPalletReams);
            const int side = int.MaxValue;
            Assert.AreEqual((long)side * side,
                Run(length: side, width: side, x: 1, y: 1, limit: 1).Plan.Value.Capacity);
            Assert.Throws<OverflowException>(() => Run(length: side, width: side, x: 1, y: 1));
        }

        [Test]
        public void TieIsStable()
        {
            var first = Run(width: 1200);
            Assert.IsFalse(first.Plan.Value.Rotated);
            Assert.AreEqual(first, Run(width: 1200));
        }
    }
}
