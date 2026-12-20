using System;
using Game.Gameplay;
using NUnit.Framework;
using Roll = Game.Gameplay.BirdingNetCut.Roll;

namespace Game.Tests.EditMode
{
    // Fictional scenario dimensions and orders (WORKING_VALUE).
    public class B10703Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsEachRollSeparatelyAndReportsShortfall()
        {
            var rolls = new[] { new Roll("B", 3000, 100, 100), new Roll("A", 2000, 50, 50) };
            var cut = BirdingNetCut.Calculate(Pallets, rolls, 1000, 10, 5);
            Assert.AreEqual(CargoFit.Verdict.Compatible, cut.Status);
            Assert.AreEqual(3L, cut.Result.Value.Sheets);
            Assert.AreEqual(2L, cut.Result.Value.Shortfall);
        }

        [Test]
        public void LastSheetEndsAtUsableEdge()
        {
            var rolls = new[] { new Roll("X", 3050, 10, 20) };
            var exact = BirdingNetCut.Calculate(Pallets, rolls, 1000, 10, 2);
            Assert.AreEqual(3L, exact.Result.Value.Sheets);
            Assert.AreEqual(0L, exact.Result.Value.Shortfall);
            var shorter = new[] { new Roll("X", 3050, 10, 21) };
            Assert.AreEqual(2L, BirdingNetCut.Calculate(Pallets, shorter, 1000, 10, 2).Result.Value.Sheets);
        }

        [Test]
        public void NoUsableStockIsAValidShortfall()
        {
            var rolls = new[] { new Roll("A", 100, 40, 60), new Roll("a", 99, 0, 0) };
            var cut = BirdingNetCut.Calculate(Pallets, rolls, 100, 0, 4);
            Assert.AreEqual(0L, cut.Result.Value.Sheets);
            Assert.AreEqual(4L, cut.Result.Value.Shortfall);
            Assert.AreEqual(4L, BirdingNetCut.Calculate(Pallets, Array.Empty<Roll>(), 100, 0, 4).Result.Value.Shortfall);
        }

        [Test]
        public void ChecksPalletsBeforeReadingInputs()
        {
            var unknown = BirdingNetCut.Calculate(null, null, 0, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Result.HasValue);
            var blocked = BirdingNetCut.Calculate(CargoFit.Feature.None, null, 0, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsFalse(blocked.Result.HasValue);
        }

        [Test]
        public void RejectsInvalidParametersAndIds()
        {
            var roll = new Roll("A", 1, 0, 0);
            var rolls = new[] { roll };
            Assert.Throws<ArgumentNullException>(() => BirdingNetCut.Calculate(Pallets, null, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BirdingNetCut.Calculate(Pallets, rolls, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BirdingNetCut.Calculate(Pallets, rolls, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BirdingNetCut.Calculate(Pallets, rolls, 1, 0, -1));
            Assert.Throws<ArgumentException>(() => BirdingNetCut.Calculate(Pallets, new[] { roll, roll }, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => BirdingNetCut.Calculate(Pallets, new[] { new Roll(" ", 1, 0, 0) }, 1, 0, 1));
        }

        [Test]
        public void RejectsInvalidDimensionsWithoutWrapping()
        {
            foreach (var roll in new[] { new Roll("A", 0, 0, 0), new Roll("A", 1, -1, 0),
                new Roll("A", 1, 0, -1), new Roll("A", 1, int.MaxValue, int.MaxValue) })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    BirdingNetCut.Calculate(Pallets, new[] { roll }, 1, 0, 1));
        }

        [Test]
        public void WidensPitchAndTotal()
        {
            const int max = int.MaxValue;
            var rolls = new[] { new Roll("B", max, 0, 0), new Roll("A", max, 0, 0) };
            Assert.AreEqual(2L * max, BirdingNetCut.Calculate(Pallets, rolls, 1, 0, 0).Result.Value.Sheets);
            var wide = BirdingNetCut.Calculate(Pallets, rolls, 1, max, long.MaxValue);
            Assert.AreEqual(2L, wide.Result.Value.Sheets);
            Assert.AreEqual(long.MaxValue - 2, wide.Result.Value.Shortfall);
        }

        [Test]
        public void RepeatsWithoutChangingInput()
        {
            var rolls = new[] { new Roll("B", 20, 1, 2), new Roll("A", 10, 0, 0) };
            var before = (Roll[])rolls.Clone();
            var first = BirdingNetCut.Calculate(Pallets, rolls, 10, 5, 2);
            Assert.AreEqual(first, BirdingNetCut.Calculate(Pallets, rolls, 10, 5, 2));
            Assert.AreEqual(before[0], rolls[0]);
            Assert.AreEqual(before[1], rolls[1]);
        }
    }
}
