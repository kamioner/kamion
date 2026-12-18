using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LoomCrates;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: identifiers and simulation minutes are synthetic.
    public class B5306Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Result Run(params Move[] moves) =>
            Replay(Pallets, new[] { "b", "A" }, new[] { "W", "w" }, moves).Ledger;

        [Test]
        public void ReissueAcrossMidnightPreservesInputOrder()
        {
            var moves = new[] {
                new Move("b", "w", Action.Issue, 1439),
                new Move("b", "w", Action.Return, 1440),
                new Move("b", "W", Action.Issue, 1440),
                new Move("A", "w", Action.Issue, long.MaxValue),
                new Move("A", "w", Action.Return, long.MaxValue)
            };
            var copy = moves.ToArray();
            var result = Run(moves);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.IsNull(result.FailedIndex);
            CollectionAssert.AreEqual(new[] { "A", "b" }, result.Holders.Keys);
            Assert.AreEqual("W", result.Holders["b"]);
            Assert.IsNull(result.Holders["A"]);
            CollectionAssert.AreEqual(result.Holders, Run(moves).Holders);
            CollectionAssert.AreEqual(copy, moves);
        }

        [TestCase(Action.Issue, "W", Error.AlreadyIssued)]
        [TestCase(Action.Issue, "w", Error.AlreadyIssued)]
        [TestCase(Action.Return, "W", Error.WrongWorkshop)]
        public void StopsBeforeConflict(Action kind, string workshop, Error reason)
        {
            var result = Run(new Move("b", "w", Action.Issue, 0),
                new Move("b", workshop, kind, 0), new Move("b", "w", Action.Return, 1),
                default);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(reason, result.Reason);
            Assert.AreEqual(1, result.FailedIndex);
            Assert.AreEqual("w", result.Holders["b"]);
            Assert.IsNull(result.Holders["A"]);
        }

        [Test]
        public void CannotReturnFromDepot()
        {
            var result = Run(new Move("A", "W", Action.Return, 0));
            Assert.AreEqual(Error.InDepot, result.Reason);
            Assert.AreEqual(0, result.FailedIndex);
            Assert.IsNull(result.Holders["A"]);
        }

        [Test]
        public void InvalidMovesKeepPrefix()
        {
            foreach (var bad in new[] {
                default(Move), new Move("A", "W", Action.Issue, -1),
                new Move("A", "W", Action.Issue, 1), new Move("a", "W", Action.Issue, 2),
                new Move("A", null, Action.Issue, 2), new Move("A", "X", Action.Issue, 2),
                new Move("A", "W", (Action)99, 2) })
            {
                var result = Run(new Move("b", "w", Action.Issue, 2), bad);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(1, result.FailedIndex);
                Assert.AreEqual("w", result.Holders["b"]);
                Assert.IsNull(result.Holders["A"]);
            }
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var valid = new[] { "X" };
            foreach (var invalid in new[] { null, new[] { "X", "X" }, new[] { " " },
                new[] { " X" }, new string[] { null } })
            {
                Assert.AreEqual(Error.InvalidDefinitions,
                    Replay(Pallets, invalid, valid, new Move[0]).Ledger.Reason);
                Assert.AreEqual(Outcome.InvalidData,
                    Replay(Pallets, valid, invalid, new Move[0]).Ledger.Status);
            }
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, valid, valid, null).Ledger.Status);
        }

        [Test]
        public void ChecksFitFirst()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var blocked = Replay(feature, null, null, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, blocked.Fit);
                Assert.IsNull(blocked.Ledger);
            }
            var empty = Replay(Pallets | CargoFit.Feature.LooseBulk, new[] { "A" },
                new string[0], new Move[0]);
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Fit);
            Assert.IsNull(empty.Ledger.Holders["A"]);
        }
    }
}
