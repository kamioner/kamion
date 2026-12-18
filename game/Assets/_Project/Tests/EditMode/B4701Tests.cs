using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B4701Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        // WORKING_VALUE scenarios and integer limits.
        [TestCase(5, 5, 3, 1, 2)]
        [TestCase(5, 0, 3, 0, 3)]
        [TestCase(6, 6, 3, 0, 3)]
        [TestCase(7, 5, 1, 5, 1)]
        [TestCase(1, 1, 0, 1, 0)]
        [TestCase(int.MaxValue, int.MaxValue, int.MaxValue, 1, 1073741823)]
        [TestCase(int.MaxValue, 0, int.MaxValue, 0, 1073741824)]
        public void MinimizesHullsThenEmptySeats(int people, int singles, int doubles, int one, int two)
        {
            var result = KayakSeats.Choose(people, singles, doubles, Pallets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(0, result.MissingSeats);
            Assert.AreEqual(one, result.Selection?.Singles);
            Assert.AreEqual(two, result.Selection?.Doubles);
        }

        [TestCase(5, 0, 2, 1)]
        [TestCase(9, 2, 2, 3)]
        [TestCase(int.MaxValue, 0, 0, int.MaxValue)]
        public void ReportsShortageWithoutPartialPlan(int people, int singles, int doubles, int missing)
        {
            var result = KayakSeats.Choose(people, singles, doubles, Pallets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsNull(result.Selection);
            Assert.AreEqual(missing, result.MissingSeats);
        }

        [TestCase(0, 1, 1)]
        [TestCase(-1, 1, 1)]
        [TestCase(1, -1, 1)]
        [TestCase(1, 1, -1)]
        public void RejectsInvalidCounts(int people, int singles, int doubles)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => KayakSeats.Choose(people, singles, doubles, Pallets));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void ChecksPalletsBeforePlanning(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = KayakSeats.Choose(5, 1, 2, declared);
            Assert.AreEqual(expected, result.Verdict);
            Assert.IsNull(result.Selection);
            Assert.AreEqual(0, result.MissingSeats);
        }
    }
}
