using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BookRelayCrateDebt;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic branch IDs and crate counts.
    public class B7413Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Reject(Result r, Outcome expected, int? index)
        {
            Assert.AreEqual(expected, r.Status);
            Assert.AreEqual(index, r.EventIndex);
            Assert.IsNull(r.Closing);
        }

        [Test]
        public void IndependentBranchesAreRepeatableAndOrdinal()
        {
            var opening = new[] { new Balance("a", 3), new Balance("Z", 1) };
            var events = new[] {
                new Movement("z", "Z", Kind.Issue, 4),
                new Movement("a", "Z", Kind.Return, 5),
                new Movement("b", "a", Kind.Return, 2)
            };
            for (int i = 0; i < 2; i++)
            {
                var r = Settle(Pallets | CargoFit.Feature.Refrigeration, opening, events);
                Assert.AreEqual(CargoFit.Verdict.Compatible, r.Verdict);
                Assert.AreEqual(Outcome.Settled, r.Status);
                Assert.AreEqual(2, r.Closing.Count);
                Assert.AreEqual(new Balance("Z", 0), r.Closing[0]);
                Assert.AreEqual(new Balance("a", 1), r.Closing[1]);
                Assert.IsNull(r.EventIndex);
            }
            Assert.AreEqual(new Balance("a", 3), opening[0]);
            Assert.AreEqual(new Balance("Z", 1), opening[1]);
            Assert.AreEqual(new Movement("z", "Z", Kind.Issue, 4), events[0]);
        }

        [Test]
        public void LaterIssueCannotRepairFirstExcess()
        {
            Reject(Settle(Pallets, new[] { new Balance("A", 2) }, new[] {
                new Movement("z", "A", Kind.Return, 1),
                new Movement("y", "A", Kind.Return, 2),
                new Movement("a", "A", Kind.Issue, 1)
            }), Outcome.ExcessReturn, 1);
        }

        [Test]
        public void AnotherBranchCannotCoverReturn()
        {
            Reject(Settle(Pallets, new[] { new Balance("A", 0), new Balance("B", 0) },
                new[] { new Movement("1", "A", Kind.Issue, 2),
                        new Movement("2", "B", Kind.Return, 2) }), Outcome.ExcessReturn, 1);
        }

        [Test]
        public void CargoGatePrecedesLedger()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] {
                null, (CargoFit.Feature)8, CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var r = Settle(declared, null, null);
                Assert.AreEqual(declared == null || declared == (CargoFit.Feature)8
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, r.Verdict);
                Reject(r, Outcome.CargoBlocked, null);
            }
        }

        [Test]
        public void InvalidDefinitions()
        {
            var empty = new Movement[0];
            var a = new Balance("A", 0);
            foreach (var opening in new Balance[][] { null, new Balance[0], new[] { a, a },
                new[] { new Balance(" ", 0) }, new[] { new Balance("A", -1) } })
                Reject(Settle(Pallets, opening, empty), Outcome.InvalidData, null);
            Reject(Settle(Pallets, new[] { a }, null), Outcome.InvalidData, null);
            Assert.AreEqual(a, Settle(Pallets, new[] { a }, empty).Closing[0]);
        }

        [Test]
        public void InvalidMovements()
        {
            var opening = new[] { new Balance("A", 1) };
            var issue = new Movement("x", "A", Kind.Issue, 1);
            foreach (var e in new[] {
                new Movement(null, "A", Kind.Issue, 1),
                new Movement("x", "a", Kind.Return, 1),
                new Movement("x", "A", (Kind)99, 1),
                new Movement("x", "A", Kind.Issue, 0),
                new Movement("x", "A", Kind.Return, -1) })
                Reject(Settle(Pallets, opening, new[] { e }), Outcome.InvalidData, 0);
            Reject(Settle(Pallets, opening, new[] { issue, issue }), Outcome.InvalidData, 1);
        }

        [Test]
        public void MaximumIsValidButOverflowIsInvalid()
        {
            var opening = new[] { new Balance("A", long.MaxValue - 1) };
            var issue = new Movement("x", "A", Kind.Issue, 1);
            Assert.AreEqual(long.MaxValue, Settle(Pallets, opening, new[] { issue }).Closing[0].Crates);
            Reject(Settle(Pallets, opening, new[] { issue,
                new Movement("y", "A", Kind.Issue, 1) }), Outcome.InvalidData, 1);
        }
    }
}
