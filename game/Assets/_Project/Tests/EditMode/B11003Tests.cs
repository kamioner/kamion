using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuppetCurtainCuts;

namespace Game.Tests.EditMode
{
    // Fictional scenario dimensions and orders are WORKING_VALUE.
    public class B11003Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsEachRollSeparatelyAndReportsShortage()
        {
            var rolls = new[] { new Roll("b", 3350, 100, 50), new Roll("A", 2990, 20, 10) };
            var result = Calculate(Pallets, rolls, 1000, 50, 7);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(("A", 2), result.Cuts.ByRoll[0]);
            Assert.AreEqual(("b", 3), result.Cuts.ByRoll[1]);
            Assert.AreEqual(5L, result.Cuts.Total);
            Assert.AreEqual(2L, result.Cuts.Missing);
        }

        [Test]
        public void LastStripFitsExactlyWithoutTrailingSeam()
        {
            var rolls = new[] { new Roll("A", 3100, 0, 0), new Roll("B", 3099, 0, 0) };
            var cuts = Calculate(Pallets, rolls, 1000, 50, 4).Cuts;
            Assert.AreEqual(3, cuts.ByRoll[0].Strips);
            Assert.AreEqual(2, cuts.ByRoll[1].Strips);
            Assert.AreEqual(0L, cuts.Missing);
        }

        [Test]
        public void NoUsableFabricIsAValidShortage()
        {
            var rolls = new[] { new Roll("A", 100, 40, 60), new Roll("B", 99, 0, 0) };
            var cuts = Calculate(Pallets, rolls, 100, 0, 2).Cuts;
            Assert.AreEqual(0L, cuts.Total);
            Assert.AreEqual(2L, cuts.Missing);
        }

        [Test]
        public void ChecksPalletsBeforeReadingInput()
        {
            var unknown = Calculate(null, null, 0, 0, 0);
            var incompatible = Calculate(CargoFit.Feature.None, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Cuts);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Cuts);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var a = new Roll("A", 1, 0, 0);
            var rolls = new[] { a };
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { a, a }, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Roll(" ", 1, 0, 0) }, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, rolls, 1, 0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Roll("A", 1, int.MaxValue, 2) }, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { new Roll("A", 1, 0, -1) }, 1, 0, 1));
        }

        [Test]
        public void WidensPitchAndTotal()
        {
            var rolls = new[] { new Roll("A", int.MaxValue, 0, 0), new Roll("B", int.MaxValue, 0, 0) };
            Assert.AreEqual(4294967294L, Calculate(Pallets, rolls, 1, 0, 1).Cuts.Total);
            Assert.AreEqual(2L, Calculate(Pallets, rolls, 1, int.MaxValue, 1).Cuts.Total);
        }

        [Test]
        public void RepeatsInOrdinalOrderWithoutMutatingInput()
        {
            var rolls = new[] { new Roll("a", 9, 0, 0), new Roll("Z", 5, 0, 0) };
            var first = Calculate(Pallets, rolls, 3, 0, 5).Cuts;
            var second = Calculate(Pallets, rolls, 3, 0, 5).Cuts;
            Assert.AreEqual("a", rolls[0].Id);
            Assert.AreEqual(("Z", 1), first.ByRoll[0]);
            Assert.AreEqual(first.ByRoll[0], second.ByRoll[0]);
            Assert.AreEqual(first.ByRoll[1], second.ByRoll[1]);
            Assert.AreEqual(first.Total, second.Total);
            Assert.AreEqual(first.Missing, second.Missing);
        }
    }
}
