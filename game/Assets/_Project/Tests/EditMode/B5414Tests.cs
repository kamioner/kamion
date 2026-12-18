using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PipeEmptyStack;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: return trip to the organ workshop.
    public class B5414Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Crate Box = new Crate("organ", 800, 200, 5, 2);

        [TestCase(1400, 10, 4, 3, 2)]
        [TestCase(1399, 10, 3, 4, 1)]
        [TestCase(800, 2, 1, 2, 1)]
        [TestCase(2400, 10, 5, 2, 5)]
        [TestCase(1600, 1, 5, 1, 1)]
        public void ReturnTrip(int height, int count, int capacity, int stacks, int last)
        {
            var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, Box, count, height);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Loaded, result.Status);
            var plan = result.Plan.Value;
            Assert.AreEqual(capacity, plan.MaxPerStack);
            Assert.AreEqual(stacks, plan.Stacks);
            Assert.AreEqual(last, plan.LastStackCount);
            Assert.AreEqual(stacks * 2, plan.OccupiedPlaces);
        }

        [Test]
        public void TooLowIsInfeasible()
        {
            var result = Calculate(Pallets, Box, 1, 799);
            Assert.AreEqual(Outcome.TooLow, result.Status);
            Assert.IsNull(result.Plan);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void FitComesFirst(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Calculate(declared, default, 0, 0);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.IsNull(result.Plan);
        }

        [TestCase(null, 1, 1, 1, 1, 1, 1)]
        [TestCase(" ", 1, 1, 1, 1, 1, 1)]
        [TestCase(" x", 1, 1, 1, 1, 1, 1)]
        [TestCase("x", 0, 1, 1, 1, 1, 1)]
        [TestCase("x", 1, 0, 1, 1, 1, 1)]
        [TestCase("x", 1, 1, -1, 1, 1, 1)]
        [TestCase("x", 1, 1, 1, 0, 1, 1)]
        [TestCase("x", 1, 1, 1, 1, 0, 1)]
        [TestCase("x", 1, 1, 1, 1, 1, -1)]
        [TestCase("x", 1, 1, 1, 2, int.MaxValue, 1)]
        public void Invalid(string id, int first, int step, int limit, int places, int count, int height)
        {
            var result = Calculate(Pallets, new Crate(id, first, step, limit, places), count, height);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void MaximumAndRepeatability()
        {
            const int max = int.MaxValue;
            var crate = new Crate("x", 1, 1, max, max);
            var result = Calculate(Pallets, crate, max, max);
            Assert.AreEqual(max, result.Plan.Value.MaxPerStack);
            Assert.AreEqual(1, result.Plan.Value.Stacks);
            Assert.AreEqual(max, result.Plan.Value.LastStackCount);
            Assert.AreEqual(max, result.Plan.Value.OccupiedPlaces);
            Assert.AreEqual(result, Calculate(Pallets, crate, max, max));
        }
    }
}
