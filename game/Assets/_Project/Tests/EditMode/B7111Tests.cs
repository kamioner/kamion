using System.Linq;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.KilnTileSeal;
using static Game.Gameplay.KilnTileSeal.Operation;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all identifiers and simulation minutes are synthetic.
    public class B7111Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Result Run(params Entry[] events) =>
            Replay(Pallets, new[] { "a", "Z" }, events).Report;

        [Test]
        public void ReplayPreservesOrderAndInputs()
        {
            var ids = new[] { "a", "Z" };
            var events = new[]
            {
                new Entry(0, "a", Apply, "z"),
                new Entry(0, "a", Replace, "A", "z"),
                new Entry(1440, "Z", Apply, "a"),
                new Entry(long.MaxValue, "a", Receive, "A")
            };
            var copy = events.ToArray();
            for (int attempt = 0; attempt < 2; attempt++)
            {
                var replay = Replay(Pallets | CargoFit.Feature.Refrigeration, ids, events);
                Assert.AreEqual(CargoFit.Verdict.Compatible, replay.Fit);
                var r = replay.Report;
                Assert.AreEqual(Outcome.Valid, r.Status);
                Assert.IsNull(r.FailedEventIndex);
                CollectionAssert.AreEqual(new[] { "Z", "a" }, r.Crates.Keys);
                Assert.AreEqual("A", r.Crates["a"].SealId);
                Assert.IsTrue(r.Crates["a"].Received);
                Assert.AreEqual("a", r.Crates["Z"].SealId);
                Assert.IsFalse(r.Crates["Z"].Received);
            }
            CollectionAssert.AreEqual(copy, events);
            CollectionAssert.AreEqual(new[] { "a", "Z" }, ids);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(int? flags, CargoFit.Verdict expected)
        {
            var r = Replay((CargoFit.Feature?)flags, null, null);
            Assert.AreEqual(expected, r.Fit);
            Assert.IsNull(r.Report);
        }

        [TestCase("a", Replace, "p", "q", Issue.ReusedSeal)]
        [TestCase("Z", Apply, "p", null, Issue.ReusedSeal)]
        [TestCase("Z", Apply, "q", null, Issue.ReusedSeal)]
        [TestCase("a", Replace, "r", "p", Issue.WrongSeal)]
        [TestCase("a", Receive, "p", null, Issue.WrongSeal)]
        [TestCase("A", Receive, "q", null, Issue.ForeignCrate)]
        [TestCase("a", Apply, "r", null, Issue.AlreadySealed)]
        [TestCase("Z", Receive, "q", null, Issue.Unsealed)]
        [TestCase("Z", Replace, "r", "q", Issue.Unsealed)]
        public void FirstMismatchKeepsPrefix(string id, Operation op, string seal, string old, Issue issue)
        {
            var r = Run(new Entry(0, "a", Apply, "p"), new Entry(1, "a", Replace, "q", "p"),
                new Entry(2, id, op, seal, old), new Entry(-1, "a", Receive, "q"));
            Assert.AreEqual(Outcome.Infeasible, r.Status);
            Assert.AreEqual(issue, r.Problem);
            Assert.AreEqual(2, r.FailedEventIndex);
            Assert.AreEqual("q", r.Crates["a"].SealId);
            Assert.IsFalse(r.Crates["a"].Received);
            Assert.IsNull(r.Crates["Z"].SealId);
            Assert.IsFalse(r.Crates["Z"].Received);
        }

        [TestCase(Receive, "p", null)]
        [TestCase(Replace, "q", "p")]
        [TestCase(Apply, "q", null)]
        public void ReceiptIsFinal(Operation op, string seal, string old)
        {
            var r = Run(new Entry(0, "a", Apply, "p"), new Entry(1, "a", Receive, "p"),
                new Entry(2, "a", op, seal, old));
            Assert.AreEqual(Issue.AlreadyReceived, r.Problem);
            Assert.IsTrue(r.Crates["a"].Received);
            Assert.AreEqual("p", r.Crates["a"].SealId);
        }

        [TestCase(null)]
        [TestCase(" ")]
        [TestCase("a")]
        [TestCase(" a")]
        public void InvalidManifest(string id)
        {
            var r = Replay(Pallets, new[] { "a", id }, new Entry[0]).Report;
            Assert.AreEqual(Outcome.InvalidData, r.Status);
            Assert.AreEqual(Issue.InvalidManifest, r.Problem);
            Assert.AreEqual(0, r.Crates.Count);
        }

        [Test]
        public void EmptyHistoryDiffersFromMissingData()
        {
            Assert.AreEqual(Outcome.Valid, Run().Status);
            Assert.AreEqual(Outcome.InvalidData, Run(null).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, null, null).Report.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new string[0], new Entry[0]).Report.Status);
            Assert.AreEqual(Issue.InvalidMinute, Run(new Entry(long.MinValue, "a", Apply, "p")).Problem);
        }

        [TestCase(0, "a", Receive, "p", null, Issue.InvalidMinute)]
        [TestCase(1, null, Receive, "p", null, Issue.InvalidEvent)]
        [TestCase(1, "a", Replace, "q", null, Issue.InvalidEvent)]
        [TestCase(1, "a", Replace, " ", "p", Issue.InvalidEvent)]
        [TestCase(1, "a", Receive, "p", "q", Issue.InvalidEvent)]
        [TestCase(1, "a", (Operation)99, "p", null, Issue.InvalidEvent)]
        public void InvalidEntry(int minute, string id, Operation op, string seal, string old, Issue issue)
        {
            var r = Run(new Entry(1, "a", Apply, "p"), new Entry(minute, id, op, seal, old));
            Assert.AreEqual(Outcome.InvalidData, r.Status);
            Assert.AreEqual(issue, r.Problem);
            Assert.AreEqual(1, r.FailedEventIndex);
            Assert.AreEqual("p", r.Crates["a"].SealId);
            Assert.IsFalse(r.Crates["a"].Received);
        }
    }
}
