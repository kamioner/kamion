using System;
using Game.Gameplay;
using NUnit.Framework;
using Crates = Game.Gameplay.DairyHaulCrates;
using Kind = Game.Gameplay.DairyHaulCrates.MovementKind;
using Move = Game.Gameplay.DairyHaulCrates.Movement;
using Opening = Game.Gameplay.DairyHaulCrates.OpeningBalance;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie dairy delivery scenario data (WORKING_VALUE).
    public sealed class B8714Tests
    {
        private const CargoFit.Feature Required = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void TypicalLedgerTracksBalancesByRecipientAndCrateType()
        {
            var recipients = new[] { "SKL-BIALYSTOK", "SKL-CHOROSZCZ" };
            var crateTypes = new[] { "E2", "E3" };
            var opening = new[]
            {
                new Opening("SKL-CHOROSZCZ", "E2", 4),
                new Opening("SKL-BIALYSTOK", "E3", 2),
                new Opening("SKL-BIALYSTOK", "E2", 6)
            };
            var movements = new[]
            {
                new Move("M-01", Kind.Issue, "SKL-BIALYSTOK", "E2", 5),
                new Move("M-02", Kind.Return, "SKL-CHOROSZCZ", "E2", 4),
                new Move("M-03", Kind.Issue, "SKL-CHOROSZCZ", "E3", 3),
                new Move("M-04", Kind.Return, "SKL-BIALYSTOK", "E2", 7),
                new Move("M-05", Kind.Return, "SKL-BIALYSTOK", "E3", 2)
            };

            var res = Crates.Evaluate(Required, recipients, crateTypes, opening, movements);

            Assert.AreEqual(CargoFit.Verdict.Compatible, res.Verdict);
            Assert.AreEqual(Crates.Outcome.Balanced, res.Status);
            Assert.IsNotNull(res.Output);
            Assert.IsNull(res.Output.FirstViolation);

            Assert.AreEqual(12L, res.Output.TotalOpening);
            Assert.AreEqual(8L, res.Output.TotalIssued);
            Assert.AreEqual(13L, res.Output.TotalReturned);
            Assert.AreEqual(7L, res.Output.TotalRemaining);

            // Balances sorted strictly by (RecipientId, CrateTypeId) Ordinal.
            Assert.AreEqual(4, res.Output.Balances.Count);
            AssertBalance(res.Output.Balances[0], "SKL-BIALYSTOK", "E2", 4L);
            AssertBalance(res.Output.Balances[1], "SKL-BIALYSTOK", "E3", 0L);
            AssertBalance(res.Output.Balances[2], "SKL-CHOROSZCZ", "E2", 0L);
            AssertBalance(res.Output.Balances[3], "SKL-CHOROSZCZ", "E3", 3L);

            // Applied movements preserve input event order.
            Assert.AreEqual(5, res.Output.Applied.Count);
            AssertApplied(res.Output.Applied[0], "M-01", Kind.Issue, "SKL-BIALYSTOK", "E2", 5L, 11L);
            AssertApplied(res.Output.Applied[1], "M-02", Kind.Return, "SKL-CHOROSZCZ", "E2", 4L, 0L);
            AssertApplied(res.Output.Applied[2], "M-03", Kind.Issue, "SKL-CHOROSZCZ", "E3", 3L, 3L);
            AssertApplied(res.Output.Applied[3], "M-04", Kind.Return, "SKL-BIALYSTOK", "E2", 7L, 4L);
            AssertApplied(res.Output.Applied[4], "M-05", Kind.Return, "SKL-BIALYSTOK", "E3", 2L, 0L);
        }

        [Test]
        public void SurplusAtOtherRecipientOrCrateTypeDoesNotCoverReturn()
        {
            var recipients = new[] { "SKL-A", "SKL-B" };
            var crateTypes = new[] { "E2", "E3" };

            // Boundary: SKL-B holds 10 E2 crates, SKL-A holds 0 E2 crates (and 5 E3 crates).
            var opening = new[]
            {
                new Opening("SKL-B", "E2", 10),
                new Opening("SKL-A", "E3", 5)
            };
            var movements = new[]
            {
                new Move("R-01", Kind.Return, "SKL-A", "E2", 1)
            };

            var res = Crates.Evaluate(Required, recipients, crateTypes, opening, movements);

            Assert.AreEqual(CargoFit.Verdict.Compatible, res.Verdict);
            Assert.AreEqual(Crates.Outcome.OverReturn, res.Status);
            Assert.IsNotNull(res.Output);
            Assert.IsNotNull(res.Output.FirstViolation);
            Assert.AreEqual(0, res.Output.FirstViolation.EventIndex);
            Assert.AreEqual("R-01", res.Output.FirstViolation.EventId);
            Assert.AreEqual("SKL-A", res.Output.FirstViolation.RecipientId);
            Assert.AreEqual("E2", res.Output.FirstViolation.CrateTypeId);
            Assert.AreEqual(0L, res.Output.FirstViolation.Available);
            Assert.AreEqual(1L, res.Output.FirstViolation.Requested);
            Assert.AreEqual(1L, res.Output.FirstViolation.Shortage);

            // Surplus at SKL-B and other crate type at SKL-A remain untouched.
            Assert.AreEqual(0, res.Output.Applied.Count);
            Assert.AreEqual(2, res.Output.Balances.Count);
            AssertBalance(res.Output.Balances[0], "SKL-A", "E3", 5L);
            AssertBalance(res.Output.Balances[1], "SKL-B", "E2", 10L);
            Assert.AreEqual(15L, res.Output.TotalOpening);
            Assert.AreEqual(0L, res.Output.TotalIssued);
            Assert.AreEqual(0L, res.Output.TotalReturned);
            Assert.AreEqual(15L, res.Output.TotalRemaining);

            // Also verify another crate type at the same recipient does not cover a return.
            var sameRecipientWrongType = Crates.Evaluate(
                Required, recipients, crateTypes,
                new[] { new Opening("SKL-A", "E3", 5) },
                new[] { new Move("R-02", Kind.Return, "SKL-A", "E2", 1) });
            Assert.AreEqual(Crates.Outcome.OverReturn, sameRecipientWrongType.Status);
            Assert.AreEqual("R-02", sameRecipientWrongType.Output.FirstViolation.EventId);
            Assert.AreEqual(0L, sameRecipientWrongType.Output.FirstViolation.Available);
            Assert.AreEqual(1L, sameRecipientWrongType.Output.FirstViolation.Shortage);
        }

        [Test]
        public void ReportsFirstOverReturnAndRespectsExactBoundary()
        {
            var recipients = new[] { "SKL-A", "SKL-B" };
            var crateTypes = new[] { "E2" };
            var opening = new[]
            {
                new Opening("SKL-A", "E2", 3),
                new Opening("SKL-B", "E2", 6)
            };

            // Returning exact available balance succeeds down to 0.
            var exact = Crates.Evaluate(
                Required, recipients, crateTypes, opening,
                new[] { new Move("M-EXACT", Kind.Return, "SKL-A", "E2", 3) });
            Assert.AreEqual(Crates.Outcome.Balanced, exact.Status);
            AssertBalance(exact.Output.Balances[0], "SKL-A", "E2", 0L);
            AssertBalance(exact.Output.Balances[1], "SKL-B", "E2", 6L);

            // Returning available + 1 stops at the first violation; second violation is not reached.
            var over = Crates.Evaluate(
                Required, recipients, crateTypes, opening,
                new[]
                {
                    new Move("M-01", Kind.Issue, "SKL-A", "E2", 2),
                    new Move("M-02", Kind.Return, "SKL-A", "E2", 6),
                    new Move("M-03", Kind.Return, "SKL-B", "E2", 99)
                });
            Assert.AreEqual(Crates.Outcome.OverReturn, over.Status);
            Assert.AreEqual(1, over.Output.Applied.Count);
            AssertApplied(over.Output.Applied[0], "M-01", Kind.Issue, "SKL-A", "E2", 2L, 5L);
            Assert.AreEqual(1, over.Output.FirstViolation.EventIndex);
            Assert.AreEqual("M-02", over.Output.FirstViolation.EventId);
            Assert.AreEqual(5L, over.Output.FirstViolation.Available);
            Assert.AreEqual(6L, over.Output.FirstViolation.Requested);
            Assert.AreEqual(1L, over.Output.FirstViolation.Shortage);
            Assert.AreEqual(9L, over.Output.TotalOpening);
            Assert.AreEqual(2L, over.Output.TotalIssued);
            Assert.AreEqual(0L, over.Output.TotalReturned);
            Assert.AreEqual(11L, over.Output.TotalRemaining);
            AssertBalance(over.Output.Balances[0], "SKL-A", "E2", 5L);
            AssertBalance(over.Output.Balances[1], "SKL-B", "E2", 6L);
        }

        [Test]
        public void GateVerdictsReturnNoResult()
        {
            var r = new[] { "SKL-A" };
            var c = new[] { "E2" };
            var o = Array.Empty<Opening>();
            var m = Array.Empty<Move>();

            var unknownNull = Crates.Evaluate(null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Crates.Outcome.NotEvaluated, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownBit = Crates.Evaluate((CargoFit.Feature)8, r, c, o, m);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Verdict);
            Assert.AreEqual(Crates.Outcome.NotEvaluated, unknownBit.Status);
            Assert.IsNull(unknownBit.Output);

            var none = Crates.Evaluate(CargoFit.Feature.None, r, c, o, m);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Verdict);
            Assert.AreEqual(Crates.Outcome.NotEvaluated, none.Status);
            Assert.IsNull(none.Output);

            var palletsOnly = Crates.Evaluate(CargoFit.Feature.Pallets, r, c, o, m);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, palletsOnly.Verdict);
            Assert.AreEqual(Crates.Outcome.NotEvaluated, palletsOnly.Status);
            Assert.IsNull(palletsOnly.Output);

            var reeferOnly = Crates.Evaluate(CargoFit.Feature.Refrigeration, r, c, o, m);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, reeferOnly.Verdict);
            Assert.AreEqual(Crates.Outcome.NotEvaluated, reeferOnly.Status);
            Assert.IsNull(reeferOnly.Output);

            var exact = Crates.Evaluate(Required, r, c, o, m);
            Assert.AreEqual(CargoFit.Verdict.Compatible, exact.Verdict);
            Assert.AreEqual(Crates.Outcome.Balanced, exact.Status);
            Assert.IsNotNull(exact.Output);

            var superset = Crates.Evaluate(Required | CargoFit.Feature.LooseBulk, r, c, o, m);
            Assert.AreEqual(CargoFit.Verdict.Compatible, superset.Verdict);
            Assert.AreEqual(Crates.Outcome.Balanced, superset.Status);
            Assert.IsNotNull(superset.Output);
        }

        [Test]
        public void RejectsInvalidDataEvenAfterOverReturn()
        {
            var r = new[] { "SKL-A" };
            var c = new[] { "E2" };
            var o = Array.Empty<Opening>();
            var m = Array.Empty<Move>();

            AssertInvalid(Crates.Evaluate(Required, null, c, o, m));
            AssertInvalid(Crates.Evaluate(Required, r, null, o, m));
            AssertInvalid(Crates.Evaluate(Required, r, c, null, m));
            AssertInvalid(Crates.Evaluate(Required, r, c, o, null));

            AssertInvalid(Crates.Evaluate(Required, new[] { " " }, c, o, m));
            AssertInvalid(Crates.Evaluate(Required, new[] { " SKL-A" }, c, o, m));
            AssertInvalid(Crates.Evaluate(Required, new[] { "SKL-A", "SKL-A" }, c, o, m));
            AssertInvalid(Crates.Evaluate(Required, r, new[] { "" }, o, m));
            AssertInvalid(Crates.Evaluate(Required, r, new[] { "E2", "E2" }, o, m));

            // Unknown references and Ordinal case sensitivity.
            AssertInvalid(Crates.Evaluate(Required, r, c, new[] { new Opening("SKL-X", "E2", 1) }, m));
            AssertInvalid(Crates.Evaluate(Required, r, c, new[] { new Opening("skl-a", "E2", 1) }, m));
            AssertInvalid(Crates.Evaluate(Required, r, c, new[] { new Opening("SKL-A", "E9", 1) }, m));
            AssertInvalid(Crates.Evaluate(Required, r, c, new[] { new Opening("SKL-A", "E2", -1) }, m));
            AssertInvalid(Crates.Evaluate(Required, r, c,
                new[] { new Opening("SKL-A", "E2", 1), new Opening("SKL-A", "E2", 2) }, m));

            AssertInvalid(Crates.Evaluate(Required, r, c, o, new[] { new Move(" ", Kind.Issue, "SKL-A", "E2", 1) }));
            AssertInvalid(Crates.Evaluate(Required, r, c, o, new[] { new Move("M-1 ", Kind.Issue, "SKL-A", "E2", 1) }));
            AssertInvalid(Crates.Evaluate(Required, r, c, o, new[]
            {
                new Move("M-1", Kind.Issue, "SKL-A", "E2", 1),
                new Move("M-1", Kind.Return, "SKL-A", "E2", 1)
            }));
            AssertInvalid(Crates.Evaluate(Required, r, c, o, new[] { new Move("M-1", (Kind)99, "SKL-A", "E2", 1) }));
            AssertInvalid(Crates.Evaluate(Required, r, c, o, new[] { new Move("M-1", Kind.Issue, "SKL-X", "E2", 1) }));
            AssertInvalid(Crates.Evaluate(Required, r, c, o, new[] { new Move("M-1", Kind.Issue, "SKL-A", "E9", 1) }));
            AssertInvalid(Crates.Evaluate(Required, r, c, o, new[] { new Move("M-1", Kind.Issue, "SKL-A", "E2", 0) }));
            AssertInvalid(Crates.Evaluate(Required, r, c, o, new[] { new Move("M-1", Kind.Return, "SKL-A", "E2", -5) }));

            // Malformed event placed after an over-return must still report InvalidData.
            AssertInvalid(Crates.Evaluate(Required, r, c, o, new[]
            {
                new Move("M-OVER", Kind.Return, "SKL-A", "E2", 1),
                new Move("M-BAD", Kind.Issue, "SKL-A", "E2", 0)
            }));
        }

        [Test]
        public void DetectsOverflowAndPrioritizesInvalidData()
        {
            var r = new[] { "SKL-A", "SKL-B" };
            var c = new[] { "E2" };

            var openingOverflow = Crates.Evaluate(Required, r, c,
                new[] { new Opening("SKL-A", "E2", long.MaxValue), new Opening("SKL-B", "E2", 1) },
                Array.Empty<Move>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, openingOverflow.Verdict);
            Assert.AreEqual(Crates.Outcome.Overflow, openingOverflow.Status);
            Assert.IsNull(openingOverflow.Output);

            var issueOverflow = Crates.Evaluate(Required, r, c,
                new[] { new Opening("SKL-A", "E2", long.MaxValue) },
                new[] { new Move("M-1", Kind.Issue, "SKL-A", "E2", 1) });
            Assert.AreEqual(Crates.Outcome.Overflow, issueOverflow.Status);
            Assert.IsNull(issueOverflow.Output);

            var totalIssuedOverflow = Crates.Evaluate(Required, r, c,
                Array.Empty<Opening>(),
                new[]
                {
                    new Move("M-1", Kind.Issue, "SKL-A", "E2", long.MaxValue),
                    new Move("M-2", Kind.Return, "SKL-A", "E2", long.MaxValue),
                    new Move("M-3", Kind.Issue, "SKL-A", "E2", 1)
                });
            Assert.AreEqual(Crates.Outcome.Overflow, totalIssuedOverflow.Status);
            Assert.IsNull(totalIssuedOverflow.Output);

            var totalReturnedOverflow = Crates.Evaluate(Required, r, c,
                Array.Empty<Opening>(),
                new[]
                {
                    new Move("M-1", Kind.Issue, "SKL-A", "E2", long.MaxValue),
                    new Move("M-2", Kind.Return, "SKL-A", "E2", long.MaxValue),
                    new Move("M-3", Kind.Issue, "SKL-B", "E2", 1),
                    new Move("M-4", Kind.Return, "SKL-B", "E2", 1)
                });
            Assert.AreEqual(Crates.Outcome.Overflow, totalReturnedOverflow.Status);
            Assert.IsNull(totalReturnedOverflow.Output);

            // InvalidData after an overflowing opening sum still yields InvalidData.
            var invalidTakesPrecedence = Crates.Evaluate(Required, r, c,
                new[] { new Opening("SKL-A", "E2", long.MaxValue), new Opening("SKL-B", "E2", 1) },
                new[] { new Move("M-BAD", Kind.Issue, "UNKNOWN", "E2", 1) });
            Assert.AreEqual(Crates.Outcome.InvalidData, invalidTakesPrecedence.Status);
            Assert.IsNull(invalidTakesPrecedence.Output);
        }

        [Test]
        public void HandlesEmptyInputsAndZeroOpeningBalances()
        {
            var empty = Crates.Evaluate(
                Required, Array.Empty<string>(), Array.Empty<string>(),
                Array.Empty<Opening>(), Array.Empty<Move>());
            Assert.AreEqual(Crates.Outcome.Balanced, empty.Status);
            Assert.AreEqual(0, empty.Output.Balances.Count);
            Assert.AreEqual(0, empty.Output.Applied.Count);
            Assert.AreEqual(0L, empty.Output.TotalOpening);
            Assert.AreEqual(0L, empty.Output.TotalIssued);
            Assert.AreEqual(0L, empty.Output.TotalReturned);
            Assert.AreEqual(0L, empty.Output.TotalRemaining);

            var zeroOpening = Crates.Evaluate(
                Required, new[] { "SKL-A" }, new[] { "E2" },
                new[] { new Opening("SKL-A", "E2", 0) }, Array.Empty<Move>());
            Assert.AreEqual(Crates.Outcome.Balanced, zeroOpening.Status);
            Assert.AreEqual(1, zeroOpening.Output.Balances.Count);
            AssertBalance(zeroOpening.Output.Balances[0], "SKL-A", "E2", 0L);
        }

        [Test]
        public void RepeatCallIsDeterministicAndDoesNotMutateInputs()
        {
            var recipients = new[] { "skl-b", "SKL-a", "SKL-b" };
            var crateTypes = new[] { "e3", "E2" };
            var opening = new[]
            {
                new Opening("skl-b", "E2", 2),
                new Opening("SKL-a", "e3", 1)
            };
            var movements = new[]
            {
                new Move("M-2", Kind.Issue, "SKL-b", "e3", 4),
                new Move("M-1", Kind.Return, "skl-b", "E2", 1)
            };

            var rCopy = (string[])recipients.Clone();
            var cCopy = (string[])crateTypes.Clone();
            var oCopy = (Opening[])opening.Clone();
            var mCopy = (Move[])movements.Clone();

            var first = Crates.Evaluate(Required, recipients, crateTypes, opening, movements);
            var second = Crates.Evaluate(Required, recipients, crateTypes, opening, movements);

            Assert.AreEqual(first.Verdict, second.Verdict);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.TotalOpening, second.Output.TotalOpening);
            Assert.AreEqual(first.Output.TotalIssued, second.Output.TotalIssued);
            Assert.AreEqual(first.Output.TotalReturned, second.Output.TotalReturned);
            Assert.AreEqual(first.Output.TotalRemaining, second.Output.TotalRemaining);

            // Ordinal sort places uppercase ASCII before lowercase ASCII: SKL-a, SKL-b, skl-b.
            Assert.AreEqual(3, first.Output.Balances.Count);
            AssertBalance(first.Output.Balances[0], "SKL-a", "e3", 1L);
            AssertBalance(first.Output.Balances[1], "SKL-b", "e3", 4L);
            AssertBalance(first.Output.Balances[2], "skl-b", "E2", 1L);

            Assert.AreEqual(first.Output.Balances.Count, second.Output.Balances.Count);
            for (int i = 0; i < first.Output.Balances.Count; i++)
            {
                AssertBalance(second.Output.Balances[i],
                    first.Output.Balances[i].RecipientId,
                    first.Output.Balances[i].CrateTypeId,
                    first.Output.Balances[i].Count);
            }

            Assert.AreEqual(first.Output.Applied.Count, second.Output.Applied.Count);
            for (int i = 0; i < first.Output.Applied.Count; i++)
            {
                var a = first.Output.Applied[i];
                AssertApplied(second.Output.Applied[i], a.Id, a.Kind, a.RecipientId, a.CrateTypeId, a.Count, a.BalanceAfter);
            }

            CollectionAssert.AreEqual(rCopy, recipients);
            CollectionAssert.AreEqual(cCopy, crateTypes);
            CollectionAssert.AreEqual(oCopy, opening);
            CollectionAssert.AreEqual(mCopy, movements);
        }

        private static void AssertInvalid((CargoFit.Verdict Verdict, Crates.Outcome Status, Crates.Result Output) res)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, res.Verdict);
            Assert.AreEqual(Crates.Outcome.InvalidData, res.Status);
            Assert.IsNull(res.Output);
        }

        private static void AssertBalance(Crates.Balance actual, string recipient, string crateType, long count)
        {
            Assert.AreEqual(recipient, actual.RecipientId);
            Assert.AreEqual(crateType, actual.CrateTypeId);
            Assert.AreEqual(count, actual.Count);
        }

        private static void AssertApplied(
            Crates.AppliedMovement actual, string id, Kind kind,
            string recipient, string crateType, long count, long balanceAfter)
        {
            Assert.AreEqual(id, actual.Id);
            Assert.AreEqual(kind, actual.Kind);
            Assert.AreEqual(recipient, actual.RecipientId);
            Assert.AreEqual(crateType, actual.CrateTypeId);
            Assert.AreEqual(count, actual.Count);
            Assert.AreEqual(balanceAfter, actual.BalanceAfter);
        }
    }
}
