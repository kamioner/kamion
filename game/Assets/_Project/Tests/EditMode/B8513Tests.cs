using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailExpoLoan;
using static Game.Gameplay.RailExpoLoan.ActionKind;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional model numbers, halls and event sequences.
    public sealed class B8513Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        private static readonly string[] Models = { "2", "10", "1" };
        private static readonly string[] Halls = { "a", "Z" };

        [Test]
        public void GroupsOutstandingModelsOrdinally()
        {
            var result = Replay(Load | CargoFit.Feature.LooseBulk, Models, Halls, new[]
            {
                new Move("2", "a", Issue), new Move("10", "a", Issue),
                new Move("1", "a", Issue), new Move("1", "a", Return),
                new Move("1", "Z", Issue)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(0, result.Result.Errors.Count);
            Assert.AreEqual(new[] { "Z", "a" }, result.Result.Pickups.Keys.ToArray());
            Assert.AreEqual(new[] { "10", "2" }, result.Result.Pickups["a"]);
            Assert.AreEqual(new[] { "1" }, result.Result.Pickups["Z"]);
        }

        [Test]
        public void RepeatedReturnLeavesModelAtBaseUntilNextIssue()
        {
            var moves = new[]
            {
                new Move("1", "Z", Issue), new Move("1", "Z", Return),
                new Move("1", "Z", Return), new Move("1", "a", Issue)
            };
            var report = Replay(Load, Models, Halls, moves).Result;
            Assert.AreEqual(1, report.Errors.Count);
            Assert.AreEqual((2, moves[2], (string)null), report.Errors[0]);
            Assert.AreEqual(1, report.Pickups.Count);
            Assert.AreEqual(new[] { "1" }, report.Pickups["a"]);
        }

        [Test]
        public void WrongHallAndDoubleIssuePreserveOriginalLoan()
        {
            var moves = new[]
            {
                new Move("2", "a", Issue), new Move("2", "Z", Return),
                new Move("2", "Z", Issue), new Move("2", "a", Return)
            };
            var report = Replay(Load, Models, Halls, moves).Result;
            Assert.AreEqual(2, report.Errors.Count);
            Assert.AreEqual((1, moves[1], "a"), report.Errors[0]);
            Assert.AreEqual((2, moves[2], "a"), report.Errors[1]);
            Assert.AreEqual(0, report.Pickups.Count);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Replay(null, null, null, null);
            var incompatible = Replay(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RejectsMalformedDefinitions()
        {
            var empty = Array.Empty<Move>();
            Assert.Throws<ArgumentNullException>(() => Replay(Load, null, Halls, empty));
            Assert.Throws<ArgumentNullException>(() => Replay(Load, Models, null, empty));
            Assert.Throws<ArgumentNullException>(() => Replay(Load, Models, Halls, null));
            Assert.Throws<ArgumentException>(() => Replay(Load, new[] { "1", "1" }, Halls, empty));
            Assert.Throws<ArgumentException>(() => Replay(Load, Models, new[] { "a", "a" }, empty));
            Assert.Throws<ArgumentException>(() => Replay(Load, Models, new[] { " " }, empty));
        }

        [Test]
        public void RejectsUndefinedReferencesAndActions()
        {
            Assert.Throws<ArgumentException>(() => Replay(Load, Models, Halls, new[] { default(Move) }));
            Assert.Throws<ArgumentException>(() => Replay(Load, Models, Halls, new[] { new Move("3", "a", Issue) }));
            Assert.Throws<ArgumentException>(() => Replay(Load, Models, Halls, new[] { new Move("1", "A", Return) }));
            Assert.Throws<ArgumentException>(() => Replay(Load, Models, Halls, new[] { new Move("1", "Z", (ActionKind)int.MaxValue) }));
        }

        [Test]
        public void ReplayIsRepeatableAndPreservesInputs()
        {
            var moves = new[] { new Move("2", "Z", Return), new Move("2", "a", Issue) };
            var original = moves.ToArray();
            var first = Replay(Load, Models, Halls, moves).Result;
            var second = Replay(Load, Models, Halls, moves).Result;
            Assert.AreEqual(first.Errors, second.Errors);
            Assert.AreEqual(first.Pickups["a"], second.Pickups["a"]);
            Assert.AreEqual(original, moves);
            Assert.AreEqual(new[] { "2", "10", "1" }, Models);
            Assert.AreEqual(new[] { "a", "Z" }, Halls);
        }
    }
}
