using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LinenSortDeadline;

namespace Game.Tests.EditMode
{
    // B-3714: all example times and IDs are WORKING_VALUE.
    public sealed class B3714Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MidnightInclusiveSharedCutoffAndOrdinalTies()
        {
            var batches = new[] { new Batch("late", 1430, 10, 1), new Batch("a", 1430, 5, 5),
                new Batch("Z", 1430, 5, 5) };
            var sessions = new[] { new Session("later", 1500), new Session("a", 1440),
                new Session("early", 1439), new Session("Z", 1440) };
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, batches, sessions);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(3, result.Assignments.Count);
            var rows = result.Assignments;
            Assert.AreEqual("Z", rows[0].BatchId);
            Assert.AreEqual(1440L, rows[0].ReadyMinute);
            Assert.AreEqual("Z", rows[0].Selected.Value.Id);
            Assert.AreEqual("a", rows[1].BatchId);
            Assert.AreEqual("Z", rows[1].Selected.Value.Id);
            Assert.AreEqual(1441L, rows[2].ReadyMinute);
            Assert.AreEqual("later", rows[2].Selected.Value.Id);
            Assert.AreEqual("late", batches[0].Id);
            Assert.AreEqual("later", sessions[0].Id);
        }

        [Test]
        public void MissedBatchDoesNotEraseEarlierSelection()
        {
            var result = Plan(Pallets, new[] { new Batch("B", 2, 0, 0), new Batch("A", 0, 0, 0) },
                new[] { new Session("first", 1) });
            Assert.AreEqual(Outcome.NoSession, result.Status);
            Assert.AreEqual("first", result.Assignments[0].Selected.Value.Id);
            Assert.AreEqual("B", result.Assignments[1].BatchId);
            Assert.AreEqual(false, result.Assignments[1].Selected.HasValue);
        }

        [Test]
        public void EmptyScheduleCannotReceiveBatch()
        {
            var result = Plan(Pallets, new[] { new Batch("A", 0, 0, 0) }, new Session[0]);
            Assert.AreEqual(Outcome.NoSession, result.Status);
            Assert.AreEqual(false, result.Assignments[0].Selected.HasValue);
            Assert.AreEqual(Outcome.Complete, Plan(Pallets, new Batch[0], new Session[0]).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Status);
            Assert.AreEqual(0, unknown.Assignments.Count);
            var blocked = Plan(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, blocked.Status);
            Assert.AreEqual(0, blocked.Assignments.Count);
        }

        static void Invalid(Batch[] batches, Session[] sessions)
        {
            var result = Plan(Pallets, batches, sessions);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Assignments.Count);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var batches = new[] { new Batch("A", 0, 0, 0) };
            var sessions = new[] { new Session("S", 0) };
            Invalid(null, sessions);
            Invalid(batches, null);
            Invalid(new[] { new Batch(" ", 0, 0, 0) }, sessions);
            Invalid(batches, new[] { new Session("", 0) });
            Invalid(new[] { batches[0], new Batch("A", 1, 0, 0) }, sessions);
            Invalid(batches, new[] { sessions[0], new Session("S", 1) });
        }

        [Test]
        public void NegativeMinutes()
        {
            var sessions = new[] { new Session("S", 0) };
            Invalid(new[] { new Batch("A", -1, 0, 0) }, sessions);
            Invalid(new[] { new Batch("A", 0, -1, 0) }, sessions);
            Invalid(new[] { new Batch("A", 0, 0, -1) }, sessions);
            Invalid(new[] { new Batch("A", 0, 0, 0) }, new[] { new Session("S", -1) });
        }

        [Test]
        public void LastRepresentableMinuteAndOverflow()
        {
            const long max = long.MaxValue;
            var sessions = new[] { new Session("S", max) };
            var result = Plan(Pallets, new[] { new Batch("A", max - 2, 1, 1) }, sessions);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(max, result.Assignments[0].ReadyMinute);
            Invalid(new[] { new Batch("A", max, 1, 0) }, sessions);
            Invalid(new[] { new Batch("A", max - 1, 1, 1) }, sessions);
            Invalid(new[] { new Batch("A", 0, max, max) }, sessions);
        }
    }
}
