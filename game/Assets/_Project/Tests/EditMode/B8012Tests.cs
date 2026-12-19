using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrienteerCustody;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All example IDs and times are WORKING_VALUE.
    public sealed class B8012Tests
    {
        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Replay(null, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Operation);
            var unsupported = Replay((Feature)8, null, null);
            Assert.AreEqual(Verdict.Unknown, unsupported.Fit);
            Assert.IsNull(unsupported.Operation);
            var missing = Replay(Feature.None, null, null);
            Assert.AreEqual(Verdict.Incompatible, missing.Fit);
            Assert.IsNull(missing.Operation);
        }

        [Test]
        public void SameMinuteReturnThenReissueIsRepeatable()
        {
            var initial = new[] { ("a", "Base"), ("Z", "Base") };
            var moves = new[] {
                new Transfer(1439, "Z", "Base", "Zed"),
                new Transfer(1440, "Z", "Zed", "Base"),
                new Transfer(1440, "Z", "Base", "Ann")
            };
            var copy = (Transfer[])moves.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Replay(Feature.Pallets | Feature.LooseBulk, initial, moves);
                Assert.AreEqual(Verdict.Compatible, result.Fit);
                Assert.AreEqual(Outcome.Complete, result.Operation.Status);
                Assert.IsNull(result.Operation.FailedIndex);
                var holders = result.Operation.Holders;
                Assert.AreEqual("Z,a", string.Join(",", holders.Keys));
                Assert.AreEqual("Ann", holders["Z"]);
                Assert.AreEqual("Base", holders["a"]);
            }
            Assert.AreEqual(("a", "Base"), initial[0]);
            Assert.AreEqual(("Z", "Base"), initial[1]);
            for (int i = 0; i < moves.Length; i++) Assert.AreEqual(copy[i], moves[i]);
        }

        [Test]
        public void FirstMismatchPreservesEntirePrefixAndIgnoresTail()
        {
            var result = Replay(Feature.Pallets, new[] { ("r", "Base"), ("R", "B") },
                new[] {
                    new Transfer(0, "r", "Base", "A"),
                    new Transfer(0, "r", "a", "C"),
                    new Transfer(1, "R", "B", "D"),
                    default(Transfer)
                }).Operation;
            Assert.AreEqual(Outcome.SenderMismatch, result.Status);
            Assert.AreEqual(1, result.FailedIndex);
            Assert.AreEqual("A", result.Holders["r"]);
            Assert.AreEqual("B", result.Holders["R"]);
        }

        [Test]
        public void EmptyHistoryAndMinuteLimits()
        {
            var initial = new[] { ("r", "A") };
            var unchanged = Replay(Feature.Pallets, initial, Array.Empty<Transfer>()).Operation;
            Assert.AreEqual(Outcome.Complete, unchanged.Status);
            Assert.AreEqual("A", unchanged.Holders["r"]);
            var last = Replay(Feature.Pallets, initial,
                new[] { new Transfer(long.MaxValue, "r", "A", "B") }).Operation;
            Assert.AreEqual("B", last.Holders["r"]);
            var first = Replay(Feature.Pallets, initial,
                new[] { new Transfer(0, "r", "B", "A") }).Operation;
            Assert.AreEqual(Outcome.SenderMismatch, first.Status);
            Assert.AreEqual(0, first.FailedIndex);
            Assert.AreEqual("A", first.Holders["r"]);
        }

        static void Invalid((string, string)[] initial, Transfer[] moves, int? index = null)
        {
            var result = Replay(Feature.Pallets, initial, moves).Operation;
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(index, result.FailedIndex);
            Assert.IsNull(result.Holders);
        }

        [Test]
        public void RejectsMalformedInventoryAndMissingLog()
        {
            var empty = Array.Empty<Transfer>();
            Invalid(null, empty);
            Invalid(Array.Empty<(string, string)>(), empty);
            Invalid(new[] { ("r", "A"), ("r", "B") }, empty);
            Invalid(new[] { (" ", "A") }, empty);
            Invalid(new[] { ("r", (string)null) }, empty);
            Invalid(new[] { ("r", "A") }, null);
        }

        [Test]
        public void RejectsMalformedTransfersAndTimeReversal()
        {
            var initial = new[] { ("r", "A") };
            Invalid(initial, new[] { default(Transfer) }, 0);
            Invalid(initial, new[] { new Transfer(-1, "r", "A", "B") }, 0);
            Invalid(initial, new[] { new Transfer(0, "x", "A", "B") }, 0);
            Invalid(initial, new[] { new Transfer(0, "r", " A", "B") }, 0);
            Invalid(initial, new[] { new Transfer(0, "r", "A", "") }, 0);
            Invalid(initial, new[] { new Transfer(0, "r", "A", "A") }, 0);
            Invalid(initial, new[] {
                new Transfer(2, "r", "A", "B"),
                new Transfer(1, "r", "B", "C")
            }, 1);
        }
    }
}
