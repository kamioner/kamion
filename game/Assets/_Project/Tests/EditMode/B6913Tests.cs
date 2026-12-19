using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FlaxOilReturns;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic farm IDs and crate counts.
    public class B6913Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Result Run(Farm[] farms, params Operation[] operations) =>
            Replay(Pallets, farms, operations).Outcome;

        [Test]
        public void IndependentDebtsRepeatWithoutChangingInputs()
        {
            var farms = new[] { new Farm("a", 2), new Farm("Z", 4) };
            var ops = new[] { new Operation("z", "a", Kind.Issue, 3),
                new Operation("a", "a", Kind.Return, 4) };
            var result = Replay(Pallets | CargoFit.Feature.LooseBulk, farms, ops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Completed, result.Outcome.State);
            var debts = result.Outcome.DebtByFarm;
            Assert.AreEqual("Z,a", string.Join(",", debts.Keys));
            Assert.AreEqual(1L, debts["a"]);
            Assert.AreEqual(4L, debts["Z"]);
            Assert.AreEqual(false, result.Outcome.FullyReturned);
            Assert.AreEqual(true, debts.SequenceEqual(Run(farms, ops).DebtByFarm));
            Assert.AreEqual("a", farms[0].Id);
            Assert.AreEqual(2L, farms[0].OpeningDebt);
            Assert.AreEqual("z", ops[0].Id);
        }

        [Test]
        public void ExactReturnAtMaximumDebt()
        {
            var result = Run(new[] { new Farm("A", long.MaxValue - 1), new Farm("B", 2) },
                new Operation("1", "A", Kind.Issue, 1),
                new Operation("2", "B", Kind.Return, 2),
                new Operation("3", "A", Kind.Return, long.MaxValue));
            Assert.AreEqual(true, result.FullyReturned);
            Assert.AreEqual(0L, result.DebtByFarm["A"]);
            Assert.AreEqual(0L, result.DebtByFarm["B"]);
        }

        [Test]
        public void EmptyHistoryPreservesOpeningDebt()
        {
            Assert.AreEqual(true, Run(new[] { new Farm("A", 0) }).FullyReturned);
            Assert.AreEqual(false, Run(new[] { new Farm("A", 1) }).FullyReturned);
        }

        [Test]
        public void FirstExcessSurvivesLaterIssue()
        {
            var result = Run(new[] { new Farm("A", 1), new Farm("B", 0) },
                new Operation("x", "B", Kind.Issue, 5),
                new Operation("z", "A", Kind.Return, 2),
                new Operation("y", "A", Kind.Return, 1),
                new Operation("a", "A", Kind.Issue, 4));
            Assert.AreEqual(Status.ExcessReturn, result.State);
            Assert.AreEqual(1, result.OperationIndex);
            Assert.AreEqual("z", result.OperationId);
            Assert.AreEqual(null, result.DebtByFarm);
            Assert.AreEqual(false, result.FullyReturned);
        }

        [Test]
        public void CargoGatePrecedesReplay()
        {
            var unknown = Replay(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(null, unknown.Outcome);
            var invalid = Replay((CargoFit.Feature)128, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Verdict);
            Assert.AreEqual(null, invalid.Outcome);
            var missing = Replay(CargoFit.Feature.None, new[] { new Farm("A", 0) }, new Operation[0]);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.AreEqual(null, missing.Outcome);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            Assert.AreEqual(Status.InvalidData, Run(null).State);
            Assert.AreEqual(Status.InvalidData, Run(new Farm[0]).State);
            Assert.AreEqual(Status.InvalidData, Run(new[] { new Farm("A", 0) }, null).State);
            Assert.AreEqual(Status.InvalidData, Run(new[] { new Farm("A", -1) }).State);
            Assert.AreEqual(Status.InvalidData, Run(new[] { new Farm(" ", 0) }).State);
            Assert.AreEqual(Status.InvalidData, Run(new[] { new Farm("A", 1), new Farm("A", 2) }).State);
        }

        [Test]
        public void RejectsInvalidOperations()
        {
            var farms = new[] { new Farm("A", 1) };
            var issue = new Operation("x", "A", Kind.Issue, 1);
            Assert.AreEqual(Status.InvalidData, Run(farms, issue, issue).State);
            Assert.AreEqual(Status.InvalidData, Run(farms, new Operation(null, "A", Kind.Issue, 1)).State);
            Assert.AreEqual(Status.InvalidData, Run(farms, new Operation("x", "a", Kind.Issue, 1)).State);
            Assert.AreEqual(Status.InvalidData, Run(farms, new Operation("x", "A", Kind.Return, 0)).State);
            Assert.AreEqual(Status.InvalidData, Run(farms, new Operation("x", "A", Kind.Issue, -1)).State);
            Assert.AreEqual(Status.InvalidData, Run(farms, new Operation("x", "A", (Kind)9, 1)).State);
        }

        [Test]
        public void OverflowIsInvalidData()
        {
            var result = Run(new[] { new Farm("A", long.MaxValue) }, new Operation("x", "A", Kind.Issue, 1));
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.AreEqual("x", result.OperationId);
            Assert.AreEqual(null, result.DebtByFarm);
        }
    }
}
