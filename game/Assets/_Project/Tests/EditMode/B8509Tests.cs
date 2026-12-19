using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.RailExpoPower;

namespace Game.Tests.EditMode
{
    // Fictional scenario data, WORKING_VALUE.
    public class B8509Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void BalancesAndPreservesInput()
        {
            var input = new[] { ("a", 5), ("Z", 5), ("B", 3), ("C", 2) };
            var snapshot = input.Clone();
            var split = Split(Pallets | CargoFit.Feature.Refrigeration, input, 10, 11);
            Assert.AreEqual(CargoFit.Verdict.Compatible, split.Verdict);
            Assert.AreEqual(Status.Success, split.State);
            Assert.AreEqual(new[] { "B", "Z" }, split.Result.First);
            Assert.AreEqual(new[] { "C", "a" }, split.Result.Second);
            Assert.AreEqual(2, split.Result.FirstReserveW);
            Assert.AreEqual(4, split.Result.SecondReserveW);
            Assert.AreEqual(1, split.Result.DifferenceW);
            Assert.AreEqual(snapshot, input);
            Assert.AreEqual(split.Result.First, Split(Pallets, input, 10, 11).Result.First);
            System.Array.Reverse(input);
            Assert.AreEqual(split.Result.First, Split(Pallets, input, 10, 11).Result.First);
        }

        [Test]
        public void ExactAsymmetricLimits()
        {
            var plan = Split(Pallets, new[] { ("A", 8), ("B", 3), ("C", 3) }, 6, 8).Result;
            Assert.AreEqual(new[] { "B", "C" }, plan.First);
            Assert.AreEqual(new[] { "A" }, plan.Second);
            Assert.AreEqual(0, plan.FirstReserveW);
            Assert.AreEqual(0, plan.SecondReserveW);
            Assert.AreEqual(2, plan.DifferenceW);
        }

        [Test]
        public void EnoughTotalButNoPartition()
        {
            var split = Split(Pallets, new[] { ("A", 4), ("B", 4), ("C", 4) }, 6, 6);
            Assert.AreEqual(Status.Impossible, split.State);
            Assert.IsNull(split.Result);
        }

        [Test]
        public void ShorterPrefixWins()
        {
            var plan = Split(Pallets, new[] { ("A", 4), ("B", 1), ("C", 4) }, 5, 5).Result;
            Assert.AreEqual(new[] { "A" }, plan.First);
            Assert.AreEqual(new[] { "B", "C" }, plan.Second);
        }

        [Test]
        public void RejectsInvalidData()
        {
            Assert.AreEqual(Status.Invalid, Split(Pallets, null, 1, 1).State);
            var one = new[] { ("A", 1) };
            Assert.AreEqual(Status.Invalid, Split(Pallets, one, -1, 1).State);
            Assert.AreEqual(Status.Invalid, Split(Pallets, one, 1, -1).State);
            Assert.AreEqual(Status.Invalid, Split(Pallets, new[] { (" ", 1) }, 1, 1).State);
            Assert.AreEqual(Status.Invalid, Split(Pallets, new[] { ("A", 0) }, 1, 1).State);
            Assert.AreEqual(Status.Invalid, Split(Pallets, new[] { ("A", -1) }, 1, 1).State);
            var duplicate = Split(Pallets, new[] { ("A", 5), ("A", 1) }, 1, 1);
            Assert.AreEqual(Status.Invalid, duplicate.State);
            Assert.IsNull(duplicate.Result);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Split(null, null, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Blocked, unknown.State);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Split((CargoFit.Feature)9, null, 0, 0).Verdict);
            var incompatible = Split(CargoFit.Feature.None, new[] { ("A", 1) }, 1, 1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Status.Blocked, incompatible.State);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void WideTotals()
        {
            const int max = int.MaxValue;
            var input = new[] { ("A", max), ("B", max) };
            Assert.AreEqual(0, Split(Pallets, input, max, max).Result.DifferenceW);
            Assert.AreEqual(Status.Impossible, Split(Pallets, input, max, max - 1).State);
            Assert.AreEqual(max, Split(Pallets, new[] { ("A", max) }, 0, max).Result.DifferenceW);
        }
    }
}
