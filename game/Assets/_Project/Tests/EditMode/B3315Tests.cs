using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LibraryTransferProof;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic branch IDs and simulation minutes.
    public sealed class B3315Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, string, string)[] Route = { ("x", "A", "B") };

        [Test]
        public void WrongDestinationCannotBeRepairedByLaterReceipt()
        {
            var result = Check(Pallets, Route, new[]
            {
                ("x", Step.Receive, "B", 4L), ("x", Step.Issue, "A", 1L),
                ("x", Step.Load, "A", 2L), ("x", Step.Receive, "C", 3L)
            });
            Assert.AreEqual(Outcome.NoClosure, result.Status);
            Assert.AreEqual(2, result.Proofs[0].PrefixLength);
            Assert.AreEqual(3, result.Proofs[0].FirstErrorIndex);
            Assert.AreEqual(false, result.Proofs[0].Closed);
        }

        [Test]
        public void MixedHistoriesAreStableAndOrdinal()
        {
            var rows = new[] { ("a", "C", "D"), ("Z", "A", "B"), ("b", "A", "B"), ("c", "A", "B") };
            var events = new[]
            {
                ("Z", Step.Receive, "B", long.MaxValue), ("a", Step.Issue, "C", 0L),
                ("Z", Step.Issue, "A", 0L), ("b", Step.Load, "A", 1L),
                ("Z", Step.Load, "A", 0L), ("b", Step.Issue, "A", 1L)
            };
            var result = Check(Pallets, rows, events);
            var proofs = result.Proofs;
            Assert.AreEqual(Outcome.HasClosures, result.Status);
            Assert.AreEqual(4, proofs.Count);
            Assert.AreEqual("Z", proofs[0].Id);
            Assert.AreEqual(true, proofs[0].Closed);
            Assert.AreEqual(1, proofs[1].PrefixLength);
            Assert.AreEqual(null, proofs[1].FirstErrorIndex);
            Assert.AreEqual(3, proofs[2].FirstErrorIndex);
            Assert.AreEqual(0, proofs[3].PrefixLength);
            Assert.AreEqual(null, proofs[3].FirstErrorIndex);
            Assert.AreEqual("a", rows[0].Item1);
            Assert.AreEqual(long.MaxValue, events[0].Item4);
        }

        [Test]
        public void ExtraStepInvalidatesClosure()
        {
            var result = Check(Pallets, Route, new[]
            {
                ("x", Step.Issue, "A", 0L), ("x", Step.Load, "A", 0L),
                ("x", Step.Receive, "B", 0L), ("x", Step.Receive, "B", 0L)
            });
            Assert.AreEqual(false, result.Proofs[0].Closed);
            Assert.AreEqual(3, result.Proofs[0].FirstErrorIndex);
        }

        [Test]
        public void SourceIsRequiredForIssueAndLoad()
        {
            var result = Check(Pallets, Route, new[] { ("x", Step.Issue, "B", 0L) });
            Assert.AreEqual(0, result.Proofs[0].FirstErrorIndex);
            result = Check(Pallets, Route, new[] { ("x", Step.Issue, "A", 0L), ("x", Step.Load, "B", 1L) });
            Assert.AreEqual(1, result.Proofs[0].FirstErrorIndex);
        }

        [Test]
        public void InvalidInputIsDistinctFromIncomplete()
        {
            var empty = new (string, Step, string, long)[0];
            Assert.AreEqual(Outcome.NoClosure, Check(Pallets, Route, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, null, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { Route[0], Route[0] }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { (" ", "A", "B") }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, Route, new[] { ("x", Step.Load, "A", -1L) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, Route, new[] { ("y", Step.Load, "A", 0L) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, Route, new[] { ("x", (Step)(-1), "A", 0L) }).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Check(null, null, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Check(CargoFit.Feature.None, null, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, null, null).Status);
        }
    }
}
