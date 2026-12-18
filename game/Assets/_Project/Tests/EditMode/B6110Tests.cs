using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FossilTourRest;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional simulation minutes.
    public class B6110Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Crate Box(string id = "A", long unloaded = 100, long rest = 30,
            long attempt = 130, params long[] moves)
            => new Crate(id, unloaded, rest, attempt, moves);

        [Test]
        public void TwoMovesResetEvenAfterInitialRestElapsed()
        {
            var result = Evaluate(Pallets, new[] { Box("A", 100, 30, 169, 120, 140) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(170L, result.Openings[0].EarliestAt);
            Assert.AreEqual(1L, result.Openings[0].MissingMinutes);
            Assert.IsFalse(result.Openings[0].CanOpen);
        }

        [Test]
        public void ExactBoundaryExcludesMovesAtAndAfterAttempt()
        {
            var row = Evaluate(Pallets, new[] { Box("A", 100, 30, 170, 120, 140, 170, 171) }).Openings[0];
            Assert.AreEqual(170L, row.EarliestAt);
            Assert.AreEqual(0L, row.MissingMinutes);
            Assert.IsTrue(row.CanOpen);
        }

        [Test]
        public void IndependentCratesKeepInputOrderAcrossMidnight()
        {
            var rows = Evaluate(Pallets | CargoFit.Feature.Refrigeration,
                new[] { Box("a", 1430, 30, 1470), Box("A", 1430, 40, 1450) }).Openings;
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("a", rows[0].Id);
            Assert.AreEqual(1460L, rows[0].EarliestAt);
            Assert.AreEqual(0L, rows[0].MissingMinutes);
            Assert.AreEqual("A", rows[1].Id);
            Assert.AreEqual(20L, rows[1].MissingMinutes);
        }

        [Test]
        public void ZeroRestAndMaximumRepresentableMinute()
        {
            var rows = Evaluate(Pallets, new[] { Box("A", 0, 0, 0),
                Box("B", 0, 1, long.MaxValue, long.MaxValue - 1) }).Openings;
            Assert.IsTrue(rows[0].CanOpen);
            Assert.AreEqual(long.MaxValue, rows[1].EarliestAt);
            Assert.IsTrue(rows[1].CanOpen);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            var unknown = Evaluate(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Openings);
            var unsupported = Evaluate((CargoFit.Feature)8, new[] { Box() });
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Verdict);
            Assert.IsNull(unsupported.Openings);
            var incompatible = Evaluate(CargoFit.Feature.None, new[] { Box() });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Openings);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Array.Empty<Crate>()));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Box(null) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Box(" ") }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Box(), Box() }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Box(moves: null) }));
        }

        [Test]
        public void RejectsInvalidTimesAndOverflowAfterReset()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, new[] { Box(unloaded: -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, new[] { Box(rest: -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, new[] { Box(attempt: 99) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, new[] { Box(moves: new long[] { 99 }) }));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets,
                new[] { Box("A", 0, 2, long.MaxValue, long.MaxValue - 1) }));
        }

        [Test]
        public void RepeatedEvaluationLeavesUnsortedHistoryIntact()
        {
            var moves = new long[] { 125, 110 };
            var crates = new[] { Box(moves: moves), Box("B") };
            var first = Evaluate(Pallets, crates).Openings;
            var second = Evaluate(Pallets, crates).Openings;
            Assert.AreEqual(155L, first[0].EarliestAt);
            Assert.AreEqual(25L, first[0].MissingMinutes);
            Assert.AreEqual(first[0], second[0]);
            Assert.AreEqual(first[1], second[1]);
            Assert.AreEqual(125L, moves[0]);
            Assert.AreEqual(110L, moves[1]);
            Assert.AreEqual("A", crates[0].Id);
        }
    }
}
