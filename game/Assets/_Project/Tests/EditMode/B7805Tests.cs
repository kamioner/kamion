using System;
using Game.Gameplay;
using NUnit.Framework;
using Piece = Game.Gameplay.MiniGolfRolls.Piece;
using static Game.Gameplay.MiniGolfRolls;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions and losses are in mm.
    public class B7805Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesCurrentRemainderAndOrdinalTieBreakInOrder()
        {
            var rolls = new[] { new Piece("big", 20, 200), new Piece("a", 20, 100),
                new Piece("Z", 20, 100), new Piece("wide", 21, 60) };
            var strips = new[] { new Piece("z", 20, 55), new Piece("b", 20, 35),
                new Piece("a", 20, 95) };
            var result = Allocate(Pallets | CargoFit.Feature.LooseBulk, rolls, strips, 5);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("z", "Z", 40), ("b", "Z", 0), ("a", "a", 0) },
                result.Result.Cuts);
            Assert.IsEmpty(result.Result.Missing);
        }

        [Test]
        public void LossPreventsCutAndLeavesWholeRollForNextStrip()
        {
            var rolls = new[] { new Piece("r", 20, 100) };
            var strips = new[] { new Piece("first", 20, 100), new Piece("next", 20, 99) };
            var before = Allocate(Pallets, rolls, strips, 0).Result;
            var after = Allocate(Pallets, rolls, strips, 1).Result;
            CollectionAssert.AreEqual(new[] { ("first", "r", 0) }, before.Cuts);
            CollectionAssert.AreEqual(new[] { "next" }, before.Missing);
            CollectionAssert.AreEqual(new[] { ("next", "r", 0) }, after.Cuts);
            CollectionAssert.AreEqual(new[] { "first" }, after.Missing);
        }

        [Test]
        public void NeverSplicesOrSubstitutesWidthAndPreservesInputs()
        {
            var rolls = new[] { new Piece("r", 10, 50), new Piece("s", 10, 40) };
            var strips = new[] { new Piece("z", 10, 90), new Piece("a", 9, 20),
                new Piece("b", 10, 30) };
            var stock = rolls.Clone();
            var order = strips.Clone();
            var first = Allocate(Pallets, rolls, strips, 0).Result;
            var again = Allocate(Pallets, rolls, strips, 0).Result;
            CollectionAssert.AreEqual(new[] { "z", "a" }, first.Missing);
            CollectionAssert.AreEqual(new[] { ("b", "s", 10) }, first.Cuts);
            CollectionAssert.AreEqual(first.Cuts, again.Cuts);
            CollectionAssert.AreEqual(first.Missing, again.Missing);
            CollectionAssert.AreEqual((Piece[])stock, rolls);
            CollectionAssert.AreEqual((Piece[])order, strips);
        }

        [Test]
        public void OversizeSumDoesNotWrap()
        {
            var plan = Allocate(Pallets, new[] { new Piece("r", 1, int.MaxValue) },
                new[] { new Piece("x", 1, int.MaxValue), new Piece("y", 1, 1) },
                int.MaxValue - 1).Result;
            CollectionAssert.AreEqual(new[] { "x" }, plan.Missing);
            CollectionAssert.AreEqual(new[] { ("y", "r", 0) }, plan.Cuts);
        }

        [Test]
        public void ChecksDeclarationBeforeInputs()
        {
            var unknown = Allocate(null, null, null, -1);
            var unsupported = Allocate((CargoFit.Feature)8, null, null, -1);
            var incompatible = Allocate(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndLoss()
        {
            var one = new[] { new Piece("r", 1, 1) };
            var duplicate = new[] { one[0], new Piece("r", 2, 2) };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, one, 0));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, one, null, 0));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, duplicate, one, 0));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, one, duplicate, 0));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new Piece[1], one, 0));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, one, new[] { new Piece(" ", 1, 1) }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, one, one, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Allocate(Pallets, new[] { new Piece("x", 0, 1) }, one, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Allocate(Pallets, one, new[] { new Piece("x", 1, -1) }, 0));
        }
    }
}
