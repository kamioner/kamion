using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReceiptHandoverGate;
using static Game.Gameplay.ReceiptHandoverGate.Issue;
using static Game.Gameplay.ReceiptHandoverGate.Outcome;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic IDs and delivery outcomes.
    public class B2015Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DeclarationGatesAllReceiptChecks()
        {
            var rows = new[] { new Entry("X", Missing) };
            var unknown = Check(null, Array.Empty<string>(), rows);
            var incompatible = Check(CargoFit.Feature.None, Array.Empty<string>(), rows);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsFalse(unknown.CanSign);
            Assert.IsFalse(incompatible.CanSign);
            Assert.IsEmpty(unknown.Blockers);
            Assert.IsEmpty(incompatible.Blockers);
        }

        [Test]
        public void ConflictDoesNotHideUnreportedItem()
        {
            var rows = new[] { new Entry("A", Accepted), new Entry("A", Refused, "damage") };
            Expect(new[] { "A", "B" }, rows, ("A", MultipleResults), ("B", NoResult));
        }

        [Test]
        public void BothExceptionsRequireReasonsRegardlessOfOrder()
        {
            var rows = new[] { new Entry("B", Missing, " "), new Entry("A", Refused) };
            var plan = new[] { "A", "B" };
            Expect(plan, rows, ("A", MissingReason), ("B", MissingReason));
            Assert.AreEqual("B", rows[0].Id);
            Array.Reverse(rows);
            Expect(plan, rows, ("A", MissingReason), ("B", MissingReason));
        }

        [Test]
        public void DocumentedRefusalAndShortageAllowSigning()
        {
            Expect(new[] { "A", "B", "C" }, new[] {
                new Entry("C", Missing, "lost"), new Entry("B", Refused, "damage"),
                new Entry("A", Accepted)
            });
        }

        [Test]
        public void EmptyPlanStillReportsForeignEntryWithoutReason()
        {
            Expect(Array.Empty<string>(), new[] { new Entry("X", Missing) },
                (null, EmptyPlan), ("X", UnexpectedId), ("X", MissingReason));
        }

        [Test]
        public void IdsAreOrdinalAndRepeatedAcceptancesAreInvalid()
        {
            var plan = new[] { "a", "A", "A" };
            Expect(plan, new[] {
                new Entry("A", Accepted), new Entry("A", Accepted),
                new Entry("a", (Outcome)99), new Entry("x", Accepted)
            }, ("A", DuplicatePlanId), ("A", MultipleResults), ("a", InvalidOutcome),
                ("a", NoResult), ("x", UnexpectedId));
            Assert.AreEqual("a", plan[0]);
        }

        [Test]
        public void InvalidInputsCannotProduceASignature()
        {
            Expect(null, null, (null, EmptyPlan), (null, MissingResults));
            Expect(new[] { " ", "A" }, new[] { default(Entry) },
                (null, InvalidResultId), (null, InvalidOutcome), (" ", InvalidPlanId), ("A", NoResult));
        }

        static void Expect(string[] plan, Entry[] rows, params (string, Issue)[] expected)
        {
            var result = Check(Pallets, plan, rows);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(expected.Length == 0, result.CanSign);
            CollectionAssert.AreEqual(expected, result.Blockers);
        }
    }
}
