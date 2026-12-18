using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazeRoomDemand;

namespace Game.Tests.EditMode
{
    public class B5901Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        // WORKING_VALUE
        [TestCase(10000000L, 1000, 1100000L, 10L, 1000000L)]
        [TestCase(10000001L, 1000, 1100000L, 11L, 2099999L)]
        [TestCase(100L, 1, 100L, 2L, 100L)]
        [TestCase(100L, 0, 100L, 1L, 0L)]
        [TestCase(long.MaxValue, 10000, long.MaxValue, 2L, long.MaxValue)]
        [TestCase(long.MaxValue, 0, long.MaxValue - 1, 2L, long.MaxValue - 2)]
        public void MinimumCartons(long net, int reserve, long coverage, long count, long surplus)
        {
            var answer = Calculate(Pallets | CargoFit.Feature.Refrigeration, net, reserve, coverage);
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Status);
            Assert.AreEqual(count, answer.Result.Value.Cartons);
            Assert.AreEqual(surplus, answer.Result.Value.SurplusMm2);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Assert.AreEqual((CargoFit.Verdict.Unknown, (Demand?)null), Calculate(null, 0, -1, 0));
            Assert.AreEqual((CargoFit.Verdict.Unknown, (Demand?)null), Calculate((CargoFit.Feature)9, 1, 0, 1));
            Assert.AreEqual((CargoFit.Verdict.Incompatible, (Demand?)null), Calculate(CargoFit.Feature.None, 0, -1, 0));
        }

        [TestCase(0, 0, 1)]
        [TestCase(-1, 0, 1)]
        [TestCase(1, -1, 1)]
        [TestCase(1, 10001, 1)]
        [TestCase(1, 0, 0)]
        [TestCase(1, 0, -1)]
        public void RejectsInvalidData(int net, int reserve, int coverage)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, net, reserve, coverage));
        }

        [Test]
        public void RejectsOverflowOfEitherOutput()
        {
            Assert.Throws<OverflowException>(() => Calculate(Pallets, long.MaxValue, 1, 1));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, long.MaxValue, 10000, long.MaxValue - 1));
        }

        [Test]
        public void Repeatable()
        {
            var first = Calculate(Pallets, 17, 200, 6);
            Assert.AreEqual(first, Calculate(Pallets, 17, 200, 6));
        }
    }
}
