using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RegattaLaneKit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fictional regatta supplies, counted in pieces.
    public class B9301Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Parts Recipe = new Parts(4, 3, 2);

        [Test]
        public void PartialOrderUsesWholeLanesAndCreditsSpareParts()
        {
            var result = Calculate(Pallets, 5, Recipe, new Parts(15, 8, 12));
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(2, result.Plan.Value.CompleteLanes);
            Assert.AreEqual((5L, 7L, 0L), result.Plan.Value.Missing);
        }

        [Test]
        public void LastAnchorCompletesLastLane()
        {
            var stock = new Parts(24, 18, 10);
            Assert.AreEqual(4, Calculate(Pallets, 5, Recipe, new Parts(24, 18, 9)).Plan.Value.CompleteLanes);
            var plan = Calculate(Pallets, 5, Recipe, stock).Plan.Value;
            Assert.AreEqual(5, plan.CompleteLanes);
            Assert.AreEqual((0L, 0L, 0L), plan.Missing);
        }

        [Test]
        public void SurplusCannotExceedOrder()
        {
            var plan = Calculate(Pallets, 1, Recipe, new Parts(8, 6, 4)).Plan.Value;
            Assert.AreEqual(1, plan.CompleteLanes);
            Assert.AreEqual((0L, 0L, 0L), plan.Missing);
        }

        [Test]
        public void EmptyBuoyStockIsFeasibleInput()
        {
            var plan = Calculate(Pallets, 2, Recipe, new Parts(0, 6, 4)).Plan.Value;
            Assert.AreEqual(0, plan.CompleteLanes);
            Assert.AreEqual((8L, 0L, 0L), plan.Missing);
        }

        [Test]
        public void InvalidRangesAreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, Recipe, Recipe));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1, new Parts(1, 0, 1), Recipe));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1, Recipe, new Parts(1, 1, -1)));
        }

        [Test]
        public void FitBlocksCalculationBeforeValidation()
        {
            var unknown = Calculate(null, 0, default, default);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsFalse(unknown.Plan.HasValue);
            var blocked = Calculate(CargoFit.Feature.None, 0, default, default);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.IsFalse(blocked.Plan.HasValue);
        }

        [Test]
        public void DemandExceedsInt32WithoutWrapping()
        {
            var plan = Calculate(Pallets, int.MaxValue, new Parts(int.MaxValue, 1, 1), default).Plan.Value;
            Assert.AreEqual((4611686014132420609L, 2147483647L, 2147483647L), plan.Missing);
        }

        [Test]
        public void RepeatedRequestPreservesStock()
        {
            var stock = new Parts(7, 9, 6);
            var first = Calculate(Pallets, 3, Recipe, stock);
            Assert.AreEqual(1, first.Plan.Value.CompleteLanes);
            Assert.AreEqual(first, Calculate(Pallets, 3, Recipe, stock));
            Assert.AreEqual((7, 9, 6), (stock.Buoys, stock.Lines, stock.Anchors));
        }
    }
}
