using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.VeloPartsLoan;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample identifiers and times.
    public class B7213Tests
    {
        private static readonly string[] Kits = { "a", "Z" };
        private static readonly string[] Branches = { "A", "B" };
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static LoanEvent Issue(long at, long due, string branch = "A") =>
            new LoanEvent(ActionKind.Issue, "a", branch, at, due);

        private static LoanEvent Return(long at, string branch = "A") =>
            new LoanEvent(ActionKind.Return, "a", branch, at);

        [Test]
        public void ReissueAtReturnMinuteReplacesBranchAndDeadline()
        {
            var history = new[] { Issue(1, 2), Return(3), Issue(3, 5, "B"), Return(9, "B") };
            var result = Inspect(Pallets, Kits, Branches, history, 8);
            Assert.That(result.Cargo, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.State, Is.EqualTo(Status.Success));
            Assert.That(result.Loans.Count, Is.EqualTo(1));
            Assert.That(result.Loans[0].BranchId, Is.EqualTo("B"));
            Assert.That(result.Loans[0].OverdueMinutes, Is.EqualTo(3L));
            Assert.That(Inspect(Pallets, Kits, Branches, history, 9).Loans, Is.Empty);
        }

        [Test]
        public void OrdinalSnapshotIsRepeatableAndLeavesInputsIntact()
        {
            var history = new[] { Issue(0, 1441), new LoanEvent(ActionKind.Issue, "Z", "B", 1439, 1440) };
            var copy = (LoanEvent[])history.Clone();
            var first = Inspect(Pallets, Kits, Branches, history, 1441);
            var second = Inspect(Pallets, Kits, Branches, history, 1441);
            Assert.That(first.Loans[0].KitId, Is.EqualTo("Z"));
            Assert.That(first.Loans[0].OverdueMinutes, Is.EqualTo(1L));
            Assert.That(first.Loans[1].KitId, Is.EqualTo("a"));
            Assert.That(first.Loans[1].OverdueMinutes, Is.Zero);
            Assert.That(second.Loans, Is.EqualTo(first.Loans));
            Assert.That(history, Is.EqualTo(copy));
            Assert.That(Kits, Is.EqualTo(new[] { "a", "Z" }));
            Assert.That(Branches, Is.EqualTo(new[] { "A", "B" }));
        }

        [Test]
        public void InclusiveIssueAndExtremeTimes()
        {
            var history = new[] { Issue(0, long.MaxValue), Return(1, "B") };
            Assert.That(Inspect(Pallets, Kits, Branches, history, 0).Loans[0].OverdueMinutes, Is.Zero);
            Assert.That(Inspect(Pallets, Kits, Branches, new[] { Issue(0, 0) }, long.MaxValue)
                .Loans[0].OverdueMinutes, Is.EqualTo(long.MaxValue));
            Assert.That(Inspect(Pallets, Kits, Branches, new LoanEvent[0], 0).Loans, Is.Empty);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)9, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible)]
        public void CargoPrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Inspect(declared, null, null, null, -1);
            Assert.That(result.Cargo, Is.EqualTo(expected));
            Assert.That(result.State, Is.EqualTo(Status.BlockedByCargo));
            Assert.That(result.Loans, Is.Null);
        }

        private static void Reject(Status expected, params LoanEvent[] history)
        {
            var result = Inspect(Pallets, Kits, Branches, history, 10);
            Assert.That(result.State, Is.EqualTo(expected));
            Assert.That(result.Loans, Is.Null);
        }

        [Test]
        public void ImpossibleTransitionsDiscardPartialResults()
        {
            Reject(Status.Infeasible, Issue(0, 1), Return(1, "B"));
            Reject(Status.Infeasible, Issue(0, 1), Issue(1, 2, "B"));
            Reject(Status.Infeasible, Return(0), Issue(0, 1));
            Reject(Status.Infeasible, Issue(0, 1), Return(1), Return(1));
        }

        [Test]
        public void InvalidEventFieldsAndOrder()
        {
            Reject(Status.InvalidData, Issue(-1, 0));
            Reject(Status.InvalidData, Issue(2, 1));
            Reject(Status.InvalidData, Issue(2, 3), Return(1));
            Reject(Status.InvalidData, Issue(1, 2, "C"));
            Reject(Status.InvalidData, new LoanEvent(ActionKind.Issue, "A", "A", 0, 1));
            Reject(Status.InvalidData, new LoanEvent(ActionKind.Issue, "a", "A", 0));
            Reject(Status.InvalidData, new LoanEvent(ActionKind.Return, "a", "A", 0, 1));
            Reject(Status.InvalidData, new LoanEvent((ActionKind)99, "a", "A", 0));
        }

        [Test]
        public void InvalidDefinitionsAndArguments()
        {
            var empty = new LoanEvent[0];
            var duplicate = new[] { "A", "A" };
            Assert.That(Inspect(Pallets, duplicate, Branches, empty, 0).State, Is.EqualTo(Status.InvalidData));
            Assert.That(Inspect(Pallets, Kits, duplicate, empty, 0).State, Is.EqualTo(Status.InvalidData));
            Assert.That(Inspect(Pallets, new[] { " " }, Branches, empty, 0).State, Is.EqualTo(Status.InvalidData));
            Assert.That(Inspect(Pallets, Kits, new string[] { null }, empty, 0).State, Is.EqualTo(Status.InvalidData));
            Assert.That(Inspect(Pallets, null, Branches, empty, 0).State, Is.EqualTo(Status.InvalidData));
            Assert.That(Inspect(Pallets, Kits, null, empty, 0).State, Is.EqualTo(Status.InvalidData));
            Assert.That(Inspect(Pallets, Kits, Branches, null, 0).State, Is.EqualTo(Status.InvalidData));
            Assert.That(Inspect(Pallets, Kits, Branches, empty, -1).State, Is.EqualTo(Status.InvalidData));
        }
    }
}
