using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SeedlingReturn;

namespace Game.Tests.EditMode
{
    // All example IDs and minutes are WORKING_VALUE.
    public class B5814Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Movement Issue = new Movement("R", Action.Issue, 1439, null, "A", 1441);
        private static readonly Movement Transfer = new Movement("R", Action.Transfer, 1440, "A", "B");

        private static Result At(long minute, params Movement[] events) =>
            Check(Pallets, new[] { "R" }, events, minute).Operation;

        [Test]
        public void AcrossMidnightAndReturnExactlyOnDeadline()
        {
            var events = new[] { Issue, Transfer, new Movement("R", Action.Return, 1441, "B", null) };
            Assert.That(At(1438, events).Holders["R"], Is.Null);
            Assert.That(At(1439, events).Holders["R"], Is.EqualTo("A"));
            Assert.That(At(1440, events).Holders["R"], Is.EqualTo("B"));
            var returned = At(1441, events);
            Assert.That(returned.Status, Is.EqualTo(Outcome.Success));
            Assert.That(returned.Holders["R"], Is.Null);
            Assert.That(At(1442, events).Overdue, Is.Empty);
        }

        [Test]
        public void TransferPreservesDeadlineAndLateReturnClearsDebt()
        {
            Assert.That(At(1441, Issue, Transfer).Overdue, Is.Empty);
            Assert.That(At(1442, Issue, Transfer).Overdue, Is.EqualTo(new[] { "R" }));
            var returned = At(1443, Issue, Transfer, new Movement("R", Action.Return, 1443, "B", null));
            Assert.That(returned.Status, Is.EqualTo(Outcome.Success));
            Assert.That(returned.Overdue, Is.Empty);
        }

        [Test]
        public void ForeignSenderStopsEntireStream()
        {
            var events = new[] { Issue, new Movement("R", Action.Transfer, 1440, "a", "C"), Transfer };
            Assert.That(At(1439, events).Status, Is.EqualTo(Outcome.Success));
            var result = At(1442, events);
            Assert.That(result.Status, Is.EqualTo(Outcome.Infeasible));
            Assert.That(result.FailedIndex, Is.EqualTo(1));
            Assert.That(result.Holders["R"], Is.EqualTo("A"));
            Assert.That(result.Overdue, Is.EqualTo(new[] { "R" }));
        }

        [Test]
        public void SameMinuteUsesInputOrderAndAllowsReuse()
        {
            var back = new Movement("R", Action.Return, 1440, "B", null);
            var next = new Movement("R", Action.Issue, 1440, null, "C", long.MaxValue);
            var result = At(long.MaxValue, Issue, Transfer, back, next);
            Assert.That(result.Status, Is.EqualTo(Outcome.Success));
            Assert.That(result.Holders["R"], Is.EqualTo("C"));
            Assert.That(result.Overdue, Is.Empty);
            Assert.That(At(1440, Issue, back, Transfer).FailedIndex, Is.EqualTo(1));
            Assert.That(At(1440, Issue, Issue).Status, Is.EqualTo(Outcome.Infeasible));
            Assert.That(At(1440, Transfer).Status, Is.EqualTo(Outcome.Infeasible));
        }

        [Test]
        public void RepeatableOrdinalResultsWithoutInputChanges()
        {
            var ids = new[] { "a", "Z" };
            var events = new[] { new Movement("a", Action.Issue, 0, null, "A", 0),
                new Movement("Z", Action.Issue, 0, null, "B", 0) };
            var copy = (Movement[])events.Clone();
            var first = Check(Pallets | CargoFit.Feature.LooseBulk, ids, events, long.MaxValue);
            var second = Check(Pallets, ids, events, long.MaxValue);
            Assert.That(first.Verdict, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(first.Operation.Overdue, Is.EqualTo(new[] { "Z", "a" }));
            Assert.That(second.Operation.Overdue, Is.EqualTo(first.Operation.Overdue));
            Assert.That(second.Operation.Holders, Is.EqualTo(first.Operation.Holders));
            Assert.That(ids, Is.EqualTo(new[] { "a", "Z" }));
            Assert.That(events, Is.EqualTo(copy));
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Check(null, null, null, -1);
            var incompatible = Check(CargoFit.Feature.None, null, null, -1);
            Assert.That(unknown.Verdict, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Operation, Is.Null);
            Assert.That(incompatible.Verdict, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(incompatible.Operation, Is.Null);
        }

        [Test]
        public void InvalidDefinitionsAndRanges()
        {
            Assert.That(Check(Pallets, null, new Movement[0], 0).Operation.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Check(Pallets, new[] { "R", "R" }, new Movement[0], 0).Operation.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Check(Pallets, new[] { " " }, new Movement[0], 0).Operation.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(At(0, null).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(At(-1).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(At(1440, Transfer, Issue).Status, Is.EqualTo(Outcome.Infeasible));
            Assert.That(At(1440, Issue, new Movement("R", Action.Return, 1, "A", null)).Status,
                Is.EqualTo(Outcome.InvalidData));
        }

        [TestCase(null, Action.Issue, 0, null, "A", 1)]
        [TestCase("X", Action.Issue, 0, null, "A", 1)]
        [TestCase("R", Action.Issue, -1, null, "A", 1)]
        [TestCase("R", Action.Issue, 2, null, "A", 1)]
        [TestCase("R", Action.Issue, 0, null, " ")]
        [TestCase("R", Action.Issue, 0, null, "A")]
        [TestCase("R", Action.Transfer, 0, "A", "A")]
        [TestCase("R", Action.Transfer, 0, null, "B")]
        [TestCase("R", Action.Return, 0, "A", "B")]
        [TestCase("R", (Action)99, 0, "A", null)]
        public void InvalidMovement(string id, Action kind, int minute, string from, string to, int due = -1)
        {
            var result = At(2, new Movement(id, kind, minute, from, to, due < 0 ? (long?)null : due));
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.FailedIndex, Is.EqualTo(0));
            Assert.That(result.Holders, Is.Null);
        }
    }
}
