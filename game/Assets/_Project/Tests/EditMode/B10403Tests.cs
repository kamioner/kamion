using System;
using NUnit.Framework;
using Game.Gameplay;
using Cut = Game.Gameplay.PetanqueBorderTapeCut;
using Roll = Game.Gameplay.PetanqueBorderTapeCut.Roll;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament data.
    public class B10403Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsEachRollSeparatelyAndPreservesInput()
        {
            var rolls = new[] { new Roll("b", 290, 15, 5), new Roll("B", 190, 10, 10) };
            var original = (Roll[])rolls.Clone();
            var first = Cut.Calculate(Pallets, rolls, 100, 5, 5);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Verdict);
            Assert.AreEqual(3L, first.Result.Value.Total);
            Assert.AreEqual(2L, first.Result.Value.Shortage);
            Assert.AreEqual(first, Cut.Calculate(Pallets, rolls, 100, 5, 5));
            CollectionAssert.AreEqual(original, rolls);
        }

        [Test]
        public void ExactEdgeAndOneMillimetreLess()
        {
            var exact = new[] { new Roll("A", 320, 4, 6) };
            var shorter = new[] { new Roll("A", 319, 4, 6) };
            Assert.AreEqual((3L, 0L), Cut.Calculate(Pallets, exact, 100, 5, 2).Result.Value);
            Assert.AreEqual((2L, 1L), Cut.Calculate(Pallets, shorter, 100, 5, 3).Result.Value);
        }

        [Test]
        public void NoUsableTapeIsValid()
        {
            var damaged = new[] { new Roll("A", 10, 4, 6) };
            Assert.AreEqual((0L, 2L), Cut.Calculate(Pallets, damaged, 1, 0, 2).Result.Value);
            Assert.AreEqual((0L, 0L), Cut.Calculate(Pallets, Array.Empty<Roll>(), 1, 0, 0).Result.Value);
        }

        [Test]
        public void WideArithmetic()
        {
            const int max = int.MaxValue;
            var rolls = new[] { new Roll("A", max, 0, 0), new Roll("B", max, 0, 0) };
            Assert.AreEqual((2L * max, 0L), Cut.Calculate(Pallets, rolls, 1, 0, 0).Result.Value);
            Assert.AreEqual((2L, 1L), Cut.Calculate(Pallets, rolls, max, max, 3).Result.Value);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Cut.Calculate(null, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            var rejected = Cut.Calculate(CargoFit.Feature.LooseBulk, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            Assert.IsNull(rejected.Result);
        }

        [Test]
        public void RejectsInvalidParameters()
        {
            var empty = Array.Empty<Roll>();
            Assert.Throws<ArgumentNullException>(() => Cut.Calculate(Pallets, null, 1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Cut.Calculate(Pallets, empty, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Cut.Calculate(Pallets, empty, 1, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Cut.Calculate(Pallets, empty, 1, 0, -1));
        }

        [Test]
        public void RejectsInvalidRolls()
        {
            var a = new Roll("A", 1, 0, 0);
            Assert.Throws<ArgumentException>(() => Cut.Calculate(Pallets, new[] { a, a }, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Cut.Calculate(Pallets, new[] { new Roll(" ", 1, 0, 0) }, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Cut.Calculate(Pallets, new[] { new Roll("A", 0, 0, 0) }, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Cut.Calculate(Pallets, new[] { new Roll("A", 1, -1, 0) }, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Cut.Calculate(Pallets, new[] { new Roll("A", 1, 0, -1) }, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Cut.Calculate(Pallets, new[] { new Roll("A", 1, int.MaxValue, int.MaxValue) }, 1, 0, 1));
        }
    }
}
