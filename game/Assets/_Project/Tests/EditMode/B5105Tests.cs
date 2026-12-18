using System;
using Game.Gameplay;
using NUnit.Framework;
using Demand = Game.Gameplay.FencingCrates.Demand;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // B-5105, WORKING_VALUE
    public class B5105Tests
    {
        [TestCase(2, 1)]
        [TestCase(3, 0)]
        [TestCase(4, 0)]
        public void SizesNeverShareACrate(int stock, int shortage)
        {
            var input = new[] { new Demand("M", 7), new Demand("L", 5) };
            var original = (Demand[])input.Clone();
            var packed = FencingCrates.Pack(input, 6, stock, Feature.Pallets);
            Assert.AreEqual(Verdict.Compatible, packed.Status);
            var plan = packed.Result.Value;
            Assert.AreEqual(3, plan.RequiredCrates);
            Assert.AreEqual(6, plan.EmptySlots);
            Assert.AreEqual(shortage, plan.Shortage);
            CollectionAssert.AreEqual(original, input);
        }

        [Test]
        public void FullAndZeroDemandNeedNoExtraCrates()
        {
            var input = new[] { new Demand("M", 6), new Demand("m", 0) };
            var plan = FencingCrates.Pack(input, 6, 0, Feature.Pallets | Feature.Refrigeration).Result.Value;
            Assert.AreEqual(1, plan.RequiredCrates);
            Assert.AreEqual(0, plan.EmptySlots);
            Assert.AreEqual(1, plan.Shortage);
        }

        [Test]
        public void TotalsCanExceedIntRange()
        {
            var input = new[] { new Demand("S", int.MaxValue), new Demand("M", int.MaxValue) };
            var plan = FencingCrates.Pack(input, 1, 0, Feature.Pallets).Result.Value;
            Assert.AreEqual(2L * int.MaxValue, plan.Shortage);
            plan = FencingCrates.Pack(input, int.MaxValue - 1, long.MaxValue, Feature.Pallets).Result.Value;
            Assert.AreEqual(4, plan.RequiredCrates);
            Assert.AreEqual(2L * (int.MaxValue - 2), plan.EmptySlots);
            Assert.AreEqual(0, plan.Shortage);
        }

        [TestCase(0, 0, 1)]
        [TestCase(-1, 0, 1)]
        [TestCase(1, -1, 1)]
        [TestCase(1, 0, -1)]
        public void RejectsInvalidCounts(int capacity, int stock, int pairs)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FencingCrates.Pack(new[] { new Demand("L", pairs) }, capacity, stock, Feature.Pallets));
        }

        [TestCase(null)]
        [TestCase(" ")]
        [TestCase("M")]
        public void RejectsMissingOrRepeatedSize(string id)
        {
            var input = new[] { new Demand("M", 1), new Demand(id, 2) };
            Assert.Throws<ArgumentException>(() => FencingCrates.Pack(input, 6, 1, Feature.Pallets));
        }

        [Test]
        public void MissingDemandIsInvalid()
        {
            Assert.Throws<ArgumentNullException>(() => FencingCrates.Pack(null, 6, 1, Feature.Pallets));
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase((Feature)9, Verdict.Unknown)]
        public void NoPlanWithoutPalletSupport(Feature? declared, Verdict expected)
        {
            var packed = FencingCrates.Pack(new[] { new Demand("M", 7) }, 6, 2, declared);
            Assert.AreEqual(expected, packed.Status);
            Assert.IsFalse(packed.Result.HasValue);
        }
    }
}
