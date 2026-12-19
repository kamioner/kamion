using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Team = Game.Gameplay.BalloonMeetTeams.Team;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic team and crate IDs.
    public sealed class B7301Tests
    {
        private static readonly string[] Empty = Array.Empty<string>();

        [Test]
        public void MatchesByIdRegardlessOfOrder()
        {
            var result = BalloonMeetTeams.Compare(Feature.Pallets | Feature.Refrigeration,
                new[] { new Team("A", new[] { "x", "y" }, new[] { "y", "x" }) });
            Assert.IsTrue(result.Status == Verdict.Compatible);
            Assert.IsTrue(result.Reports.Single().Complete);
        }

        [Test]
        public void SwappedEqualSetsAreBothIncomplete()
        {
            var a = new[] { "a2", "a1" };
            var b = new[] { "b2", "b1" };
            var teams = new[] { new Team("B", b, a), new Team("A", a, b) };
            var rows = BalloonMeetTeams.Compare(Feature.Pallets, teams).Reports;
            Assert.IsTrue(rows.Count == 2);
            Assert.IsTrue(rows[0].TeamId == "A" && rows[1].TeamId == "B");
            Assert.IsTrue(!rows[0].Complete && !rows[1].Complete);
            Assert.IsTrue(rows[0].Missing.SequenceEqual(new[] { "a1", "a2" }));
            Assert.IsTrue(rows[0].Foreign.SequenceEqual(new[] { "b1", "b2" }));
            Assert.IsTrue(rows[1].Missing.SequenceEqual(rows[0].Foreign));
            Assert.IsTrue(rows[1].Foreign.SequenceEqual(rows[0].Missing));
        }

        [Test]
        public void PartialOverlapIsOrdinalRepeatableAndIndependent()
        {
            var expected = new[] { "z", "x", "Z" };
            var actual = new[] { "x", "X" };
            var teams = new[] { new Team("t", expected, actual) };
            var first = BalloonMeetTeams.Compare(Feature.Pallets, teams).Reports.Single();
            var second = BalloonMeetTeams.Compare(Feature.Pallets, teams).Reports.Single();
            Assert.IsTrue(first.Missing.SequenceEqual(new[] { "Z", "z" }));
            Assert.IsTrue(first.Foreign.SequenceEqual(new[] { "X" }));
            Assert.IsTrue(first.Missing.SequenceEqual(second.Missing));
            Assert.IsTrue(first.Foreign.SequenceEqual(second.Foreign));
            Assert.IsTrue(expected.SequenceEqual(new[] { "z", "x", "Z" }));
            Assert.IsTrue(actual.SequenceEqual(new[] { "x", "X" }));
            expected[0] = actual[1] = "changed";
            Assert.IsTrue(first.Missing.Last() == "z" && first.Foreign.Single() == "X");
        }

        [Test]
        public void EmptyListsAndOneSidedDifferences()
        {
            Assert.IsTrue(BalloonMeetTeams.Compare(Feature.Pallets, Array.Empty<Team>()).Reports.Count == 0);
            var rows = BalloonMeetTeams.Compare(Feature.Pallets, new[] {
                new Team("a", Empty, Empty), new Team("Z", Empty, new[] { "f" }),
                new Team("A", new[] { "m" }, Empty) }).Reports;
            Assert.IsTrue(!rows[0].Complete && rows[0].Missing.Single() == "m");
            Assert.IsTrue(!rows[1].Complete && rows[1].Foreign.Single() == "f");
            Assert.IsTrue(rows[2].Complete);
        }

        [Test]
        public void CargoGatePrecedesComparison()
        {
            Gate(null, Verdict.Unknown);
            Gate((Feature)(-1), Verdict.Unknown);
            Gate(Feature.None, Verdict.Incompatible);
            Gate(Feature.LooseBulk, Verdict.Incompatible);
        }

        private static void Gate(Feature? declared, Verdict expected)
        {
            var result = BalloonMeetTeams.Compare(declared, null);
            Assert.IsTrue(result.Status == expected);
            Assert.IsTrue(result.Reports == null);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            Invalid(null);
            Invalid(new Team[] { null });
            Invalid(new Team("A", null, Empty));
            Invalid(new Team("A", Empty, null));
            foreach (string id in new[] { null, "", " ", " x", "x " })
            {
                Invalid(new Team(id, Empty, Empty));
                Invalid(new Team("A", new[] { id }, Empty));
                Invalid(new Team("A", Empty, new[] { id }));
            }
        }

        [Test]
        public void RejectsRepeatedTeamsAndPhysicalCrates()
        {
            var one = new[] { "x" };
            var twice = new[] { "x", "x" };
            Invalid(new Team("A", Empty, Empty), new Team("A", Empty, Empty));
            Invalid(new Team("A", twice, Empty));
            Invalid(new Team("A", Empty, twice));
            Invalid(new Team("A", one, Empty), new Team("B", one, Empty));
            Invalid(new Team("A", Empty, one), new Team("B", Empty, one));
        }

        private static void Invalid(params Team[] teams)
        {
            Assert.Catch<ArgumentException>(() => BalloonMeetTeams.Compare(Feature.Pallets, teams));
        }
    }
}
