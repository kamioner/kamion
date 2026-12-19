using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReliefMapAccess;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional schools and pallet arrangements, top first.
    public class B8807Tests
    {
        const CargoFit.Feature Ready = CargoFit.Feature.Pallets;

        [Test]
        public void SameBlockerReturnsForSecondSchool()
        {
            var stack = new[] { new Pallet("x", "X"), new Pallet("a", "A"),
                new Pallet("b", "B"), new Pallet("a2", "A"), new Pallet("z", "Z") };
            var stacks = new[] { stack };
            var stops = new[] { "A", "B" };
            var result = Evaluate(Ready, stacks, stops, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(2, result.PeakBuffer);
            Assert.AreEqual(6L, result.BlockingMoves);
            Assert.AreEqual("xaba2z", string.Concat(System.Array.ConvertAll(stack, p => p.Id)));
            Assert.AreEqual("AB", string.Concat(stops));
            var repeat = Evaluate(Ready, stacks, stops, 2);
            Assert.AreEqual(result, repeat);
        }

        [Test]
        public void BufferIsReleasedBetweenStacks()
        {
            var stacks = new[] {
                new[] { new Pallet("A", "a"), new Pallet("a", "A") },
                new[] { new Pallet("b", "B"), new Pallet("c", "A") } };
            var result = Evaluate(Ready, stacks, new[] { "A" }, 1);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(1, result.PeakBuffer);
            Assert.AreEqual(4L, result.BlockingMoves);
        }

        [Test]
        public void ZeroCapacityAllowsExposedPallet()
        {
            var stacks = new[] { new[] { new Pallet("p", "A"), new Pallet("q", "B") } };
            var result = Evaluate(Ready, stacks, new[] { "A" }, 0);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(0L, result.BlockingMoves);
            Assert.AreEqual(0, result.PeakBuffer);
        }

        [Test]
        public void InsufficientSpaceAndMissingLoadAreInfeasible()
        {
            var stacks = new[] { new[] { new Pallet("p", "A"), new Pallet("q", "B") } };
            var result = Evaluate(Ready, stacks, new[] { "B" }, 0);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(0L, result.BlockingMoves);
            Assert.AreEqual(Outcome.Infeasible, Evaluate(Ready, stacks, new[] { "C" }).Status);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var row = new[] { new Pallet("p", "A") };
            var stops = new[] { "A" };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Ready, new[] { row, row }, stops).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Ready, new Pallet[][] { null }, stops).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Ready, new[] { row }, stops, -1).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Ready, new[] { row }, new[] { "A", "A" }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Ready, new[] { new[] { new Pallet("p", " ") } }, stops).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Ready, null, null).Status);
        }

        [Test]
        public void FitPrecedesInputValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Skipped, unknown.Status);
            var rejected = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.AreEqual(Outcome.Skipped, rejected.Status);
            Assert.AreEqual(0L, rejected.BlockingMoves);
        }
    }
}
