using NUnit.Framework;
using Game.Gameplay;
using Cases = Game.Gameplay.FossilTourCases;
using Move = Game.Gameplay.FossilTourCases.Movement;
using static Game.Gameplay.FossilTourCases.Action;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic counts and simulation minutes.
    public class B6112Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string, long)[] Types = { ("A", 0L) };

        [Test]
        public void PartialReturnThenDeeperShortageAndRepeatedPeak()
        {
            var moves = new[]
            {
                new Move("A", 1443, Return, 2), new Move("A", 1439, Issue, 5),
                new Move("A", 1440, Return, 1), new Move("A", 1441, Issue, 3),
                new Move("A", 1444, Issue, 2), new Move("a", 0, Issue, 2)
            };
            var types = new[] { ("a", 1L), ("Z", 0L), ("A", 2L) };
            for (int i = 0; i < 2; i++)
            {
                var result = Cases.Calculate(Pallets | CargoFit.Feature.Refrigeration, types, moves);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Cases.Outcome.NeedsStock, result.Status);
                var rows = result.Requirements;
                Assert.AreEqual(3, rows.Count);
                Assert.AreEqual("A", rows[0].TypeId);
                Assert.AreEqual(5L, rows[0].Additional);
                Assert.AreEqual(1441L, rows[0].FirstPeakMinute);
                Assert.AreEqual("Z", rows[1].TypeId);
                Assert.AreEqual(0L, rows[1].Additional);
                Assert.IsNull(rows[1].FirstPeakMinute);
                Assert.AreEqual("a", rows[2].TypeId);
                Assert.AreEqual(1L, rows[2].Additional);
                Assert.AreEqual(0L, rows[2].FirstPeakMinute);
            }
            Assert.AreEqual(1443L, moves[0].Minute);
            Assert.AreEqual("a", types[0].Item1);
        }

        [Test]
        public void InputOrderWithinMinuteChangesReserve()
        {
            var issue = new Move("A", 0, Issue, 3);
            var giveBack = new Move("A", 0, Return, 3);
            var first = Cases.Calculate(Pallets, Types, new[] { issue, giveBack });
            var second = Cases.Calculate(Pallets, Types, new[] { giveBack, issue });
            Assert.AreEqual(3L, first.Requirements[0].Additional);
            Assert.AreEqual(0L, first.Requirements[0].FirstPeakMinute);
            Assert.AreEqual(Cases.Outcome.Sufficient, second.Status);
            Assert.AreEqual(0L, second.Requirements[0].Additional);
            Assert.IsNull(second.Requirements[0].FirstPeakMinute);
        }

        [Test]
        public void EmptyHistoryAndLargestRepresentableShortage()
        {
            Assert.AreEqual(Cases.Outcome.Sufficient, Cases.Calculate(Pallets, Types, new Move[0]).Status);
            var row = Cases.Calculate(Pallets, Types,
                new[] { new Move("A", long.MaxValue, Issue, long.MaxValue) }).Requirements[0];
            Assert.AreEqual(long.MaxValue, row.Additional);
            Assert.AreEqual(long.MaxValue, row.FirstPeakMinute);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Cases.Calculate(declared, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Cases.Outcome.Blocked, result.Status);
            Assert.IsNull(result.Requirements);
        }

        private static void Invalid((string, long)[] types, params Move[] moves)
        {
            var result = Cases.Calculate(Pallets, types, moves);
            Assert.AreEqual(Cases.Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Requirements);
        }

        [Test]
        public void InvalidDefinitions()
        {
            Invalid(null);
            Invalid(new (string, long)[0]);
            Invalid(new[] { (" ", 0L) });
            Invalid(new[] { ("A", -1L) });
            Invalid(new[] { ("A", 0L), ("A", 1L) });
        }

        [Test]
        public void InvalidMovements()
        {
            Invalid(Types, null);
            Invalid(Types, new Move(null, 0, Issue, 1));
            Invalid(Types, new Move("B", 0, Issue, 1));
            Invalid(Types, new Move("A", -1, Issue, 1));
            Invalid(Types, new Move("A", 0, Issue, 0));
            Invalid(Types, new Move("A", 0, Return, -1));
            Invalid(Types, new Move("A", 0, (Cases.Action)2, 1));
        }

        [Test]
        public void OverflowDiscardsPartialResults()
        {
            Invalid(Types, new Move("A", 0, Return, long.MaxValue), new Move("A", 1, Return, 1));
            Invalid(Types, new Move("A", 0, Issue, long.MaxValue), new Move("A", 1, Issue, 1));
            Invalid(Types, new Move("A", 0, Issue, long.MaxValue), new Move("A", 1, Issue, 2));
        }
    }
}
