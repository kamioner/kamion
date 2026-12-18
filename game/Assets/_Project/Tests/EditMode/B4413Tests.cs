using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CeramicReturns;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs, simulation minutes and declarations in these examples.
    public sealed class B4413Tests
    {
        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Check(null, -1, -1, null, null);
            Assert.AreEqual(V.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Skipped, unknown.Status);
            Assert.AreEqual(0, unknown.Decisions.Count);
            var missing = Check(F.Refrigeration, -1, -1, null, null);
            Assert.AreEqual(V.Incompatible, missing.Fit);
            Assert.AreEqual(Outcome.Skipped, missing.Status);
            Assert.AreEqual(0, missing.AcceptedIds.Count);
        }

        [Test]
        public void OpenThenUnknownThenUnconfirmedThenReturnedThenExpired()
        {
            var issues = new[] {
                new Issue("U", 0, false), new Issue("R", 0, true, true),
                new Issue("E", 9, true)
            };
            var result = Check(F.Pallets, 20, 10, issues, new[] {
                new Attempt("?", false), new Attempt("?", true), new Attempt("U", true),
                new Attempt("R", false), new Attempt("R", true), new Attempt("E", true)
            });
            Assert.AreEqual(V.Compatible, result.Fit);
            Assert.AreEqual(Outcome.NoneAccepted, result.Status);
            Assert.AreEqual(0, result.AcceptedIds.Count);
            CollectionAssert.AreEqual(new[] { Decision.Open, Decision.UnknownCarton,
                Decision.Unconfirmed, Decision.Open, Decision.AlreadyReturned, Decision.Expired },
                result.Decisions);
        }

        [Test]
        public void LastMinuteRetryAndOrdinalIds()
        {
            var issues = new[] { new Issue("a", 10, true), new Issue("A", 11, true) };
            var attempts = new[] { new Attempt("a", false), new Attempt("a", true),
                new Attempt("a", true), new Attempt("A", true) };
            var result = Check(F.Pallets | F.LooseBulk, 20, 10, issues, attempts);
            Assert.AreEqual(Outcome.Accepted, result.Status);
            CollectionAssert.AreEqual(new[] { "A", "a" }, result.AcceptedIds);
            CollectionAssert.AreEqual(new[] { Decision.Open, Decision.Accepted,
                Decision.AlreadyReturned, Decision.Accepted }, result.Decisions);
            Assert.AreEqual(false, issues[0].Returned);
            Assert.AreEqual(false, attempts[0].Closed);
            Assert.AreEqual("a", attempts[1].CartonId);
            var retry = Check(F.Pallets, 20, 10, new[] { new Issue("a", 10, true, true) },
                new[] { attempts[1] });
            Assert.AreEqual(Decision.AlreadyReturned, retry.Decisions[0]);
            Assert.AreEqual(Outcome.NoneAccepted, retry.Status);
            Assert.AreEqual(Decision.Expired, Check(F.Pallets, 21, 10, issues, attempts).Decisions[1]);
        }

        [Test]
        public void ExtremeMinutesAndEmptyList()
        {
            var issues = new[] { new Issue("X", long.MaxValue, true) };
            var attempts = new[] { new Attempt("X", true) };
            Assert.AreEqual(Outcome.Accepted, Check(F.Pallets, long.MaxValue, 0, issues, attempts).Status);
            Assert.AreEqual(Outcome.Accepted, Check(F.Pallets, long.MaxValue, long.MaxValue, issues, attempts).Status);
            Assert.AreEqual(Outcome.NoneAccepted, Check(F.Pallets, long.MaxValue, 0, issues, new Attempt[0]).Status);
        }

        [Test]
        public void InvalidBatchNeverReturnsPartialAcceptance()
        {
            var x = new Issue("X", 0, true);
            var issues = new[] { x };
            var attempts = new[] { new Attempt("X", true) };
            Assert.AreEqual(Outcome.InvalidData, Check(F.Pallets, -1, 0, issues, attempts).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(F.Pallets, 0, -1, issues, attempts).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(F.Pallets, 0, 0, null, attempts).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(F.Pallets, 0, 0, issues, null).Status);
            foreach (var bad in new[] { x, default(Issue), new Issue(" ", 0, true),
                new Issue("Y", -1, true), new Issue("Y", 1, true), new Issue("Y", 0, false, true) })
            {
                Assert.AreEqual(Outcome.InvalidData, Check(F.Pallets, 0, 0, new[] { x, bad }, attempts).Status);
            }
            var invalid = Check(F.Pallets, 0, 0, issues, new[] { attempts[0], new Attempt("", false) });
            Assert.AreEqual(Outcome.InvalidData, invalid.Status);
            Assert.AreEqual(0, invalid.AcceptedIds.Count);
            Assert.AreEqual(0, invalid.Decisions.Count);
        }
    }
}
