using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.WindowRackFloors;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic masses, limits and full-cycle times.
    public sealed class B4609Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly FloorTime[] Times = { new FloorTime(0, 3), new FloorTime(1, 7) };

        [Test]
        public void ReturnToFloorStartsNewCycleAndPreservesOrder()
        {
            var queue = new[] { new Window("z", 1, 4), new Window("a", 1, 6),
                new Window("A", 0, 1), new Window("b", 1, 2) };
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, queue, Times, 3, 10);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual((3, 17L), result.Plan.Value);
            Assert.AreEqual("z", queue[0].Id);
            Assert.AreEqual(0, Times[0].Floor);
        }

        [TestCase(2, 20, 2)]
        [TestCase(4, 10, 3)]
        [TestCase(4, 20, 1)]
        public void CannotSkipHeavyMiddleWindow(int pieces, int grams, int expected)
        {
            var queue = new[] { new Window("a", 0, 4), new Window("b", 0, 7),
                new Window("c", 0, 5), new Window("d", 0, 4) };
            Assert.AreEqual((expected, expected * 3L), Evaluate(Pallets, queue, Times, pieces, grams).Plan.Value);
        }

        [Test]
        public void EmptyQueueNeedsNoCycles()
        {
            Assert.AreEqual((0, 0L), Evaluate(Pallets, new Window[0], new FloorTime[0], 1, 1).Plan.Value);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)128, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void FitPrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Evaluate(declared, null, null, 0, 0);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
        }

        private static void Reject(Result result, Outcome expected = Outcome.InvalidData)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
        }

        [Test]
        public void MissingTimePrecedesInfeasibility()
        {
            var heavy = new Window("a", 0, 11);
            Reject(Evaluate(Pallets, new[] { heavy }, Times, 1, 10), Outcome.Infeasible);
            Reject(Evaluate(Pallets, new[] { heavy, new Window("b", 2, 1) }, Times, 1, 10));
            Reject(Evaluate(Pallets, new[] { new Window("b", 2, 1) }, Times, 1, 10));
        }

        [Test]
        public void InvalidDefinitionsAndLimits()
        {
            var w = new Window("a", 0, 1);
            var queue = new[] { w };
            Reject(Evaluate(Pallets, null, Times, 1, 1));
            Reject(Evaluate(Pallets, queue, null, 1, 1));
            Reject(Evaluate(Pallets, queue, Times, 0, 1));
            Reject(Evaluate(Pallets, queue, Times, 1, -1));
            Reject(Evaluate(Pallets, new[] { w, w }, Times, 2, 2));
            Reject(Evaluate(Pallets, queue, new[] { Times[0], Times[0] }, 1, 1));
            Reject(Evaluate(Pallets, queue, new[] { new FloorTime(0, 0) }, 1, 1));
            Reject(Evaluate(Pallets, queue, new[] { Times[0], new FloorTime(-1, 1) }, 1, 1));
        }

        [TestCase(null, 0, 1)]
        [TestCase("", 0, 1)]
        [TestCase(" ", 0, 1)]
        [TestCase("a", -1, 1)]
        [TestCase("a", 0, 0)]
        [TestCase("a", 0, -1)]
        public void InvalidWindow(string id, int floor, int grams)
        {
            Reject(Evaluate(Pallets, new[] { new Window(id, floor, grams) }, Times, 1, 1));
        }

        [Test]
        public void MassSplitsSafelyAndMinutesCannotWrap()
        {
            var queue = new[] { new Window("a", 0, long.MaxValue), new Window("b", 0, 1) };
            var slow = new[] { new FloorTime(0, long.MaxValue) };
            Assert.AreEqual((2, 6L), Evaluate(Pallets, queue, Times, 2, long.MaxValue).Plan.Value);
            Assert.AreEqual((1, long.MaxValue), Evaluate(Pallets, new[] { queue[0] }, slow, 2, long.MaxValue).Plan.Value);
            Reject(Evaluate(Pallets, queue, slow, 2, long.MaxValue));
        }
    }
}
