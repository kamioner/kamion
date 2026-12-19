using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RegattaCrateBond;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional crate IDs and rates in grosz.
    public class B9314Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string, bool)[] None = Array.Empty<(string, bool)>();

        [Test]
        public void PartitionsIssuedAmountsInEventThenOrdinalOrder()
        {
            var manifest = new[] { ("a", 30L), ("B", 50L), ("Z", 20L), ("A", 10L) };
            var events = new[] { ("B", true), ("A", false) };
            var result = Settle(Pallets, manifest, events, 99);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Settled, result.Status);
            var s = result.Result;
            Assert.AreEqual(10L, s.RefundedGrosz);
            Assert.AreEqual(50L, s.DisputedGrosz);
            Assert.AreEqual(50L, s.OpenGrosz);
            Assert.AreEqual(4, s.Entries.Count);
            CheckEntry(s.Entries[0], "B", 50, State.Disputed);
            CheckEntry(s.Entries[1], "A", 10, State.Refunded);
            CheckEntry(s.Entries[2], "Z", 20, State.Open);
            CheckEntry(s.Entries[3], "a", 30, State.Open);
        }

        private static void CheckEntry(Entry entry, string id, long amount, State state)
        {
            Assert.AreEqual((id, amount, state), (entry.Id, entry.Grosz, entry.Status));
        }

        [Test]
        public void RateChangeDoesNotRepriceIssuedCrate()
        {
            var manifest = new[] { ("A", 125L) };
            var events = new[] { ("A", false) };
            Assert.AreEqual(125L, Settle(Pallets, manifest, events, 125).Result.RefundedGrosz);
            Assert.AreEqual(125L, Settle(Pallets, manifest, events, 900).Result.RefundedGrosz);
        }

        [Test]
        public void DuplicateRejectsEvenChangedDamageReport()
        {
            var r = Settle(Pallets, new[] { ("X", 7L) }, new[] { ("X", true), ("X", false) }, 7);
            Assert.AreEqual(Outcome.DuplicateReturn, r.Status);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void InvalidInputsNeverProducePartialResults()
        {
            var valid = new[] { ("A", 5L) };
            Invalid(Settle(Pallets, null, None, 1));
            Invalid(Settle(Pallets, valid, null, 1));
            Invalid(Settle(Pallets, valid, None, -1));
            Invalid(Settle(Pallets, new[] { (" ", 1L) }, None, 1));
            Invalid(Settle(Pallets, new[] { ("A", -1L) }, None, 1));
            Invalid(Settle(Pallets, new[] { ("A", 1L), ("A", 2L) }, None, 1));
            Invalid(Settle(Pallets, valid, new[] { ("A", false), ("a", true) }, 1));
            Invalid(Settle(Pallets, valid, new[] { ((string)null, false) }, 1));
        }

        private static void Invalid((CargoFit.Verdict Fit, Outcome Status, Settlement Result) r)
        {
            Assert.AreEqual(Outcome.InvalidData, r.Status);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void ChecksTotalBeforeSplitting()
        {
            var events = new[] { ("A", false) };
            Invalid(Settle(Pallets, new[] { ("A", long.MaxValue), ("B", 1L) }, events, 1));
            var r = Settle(Pallets, new[] { ("A", long.MaxValue) }, events, 1);
            Assert.AreEqual(long.MaxValue, r.Result.RefundedGrosz);
            Assert.AreEqual(0L, r.Result.OpenGrosz);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Settle(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknown.Status);
            Assert.IsNull(unknown.Result);
            var blocked = Settle(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.FitBlocked, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void ReplaysWithoutMutatingInputs()
        {
            var crates = new[] { ("b", 9L), ("a", 3L) };
            var events = new[] { ("b", false), ("a", true) };
            var first = Settle(Pallets, crates, events, 8).Result;
            var second = Settle(Pallets, crates, events, 8).Result;
            Assert.AreEqual((first.RefundedGrosz, first.DisputedGrosz, first.OpenGrosz),
                (second.RefundedGrosz, second.DisputedGrosz, second.OpenGrosz));
            CollectionAssert.AreEqual(first.Entries, second.Entries);
            CollectionAssert.AreEqual(new[] { ("b", 9L), ("a", 3L) }, crates);
            CollectionAssert.AreEqual(new[] { ("b", false), ("a", true) }, events);
        }
    }
}
