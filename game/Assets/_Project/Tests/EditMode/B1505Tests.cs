using System;
using NUnit.Framework;
using F = Game.Gameplay.DockEnvelope.Footprint;
using Match = Game.Gameplay.DockFootprintMatch;
using Kind = Game.Gameplay.DockFootprintMatch.MatchKind;
using Assignment = Game.Gameplay.DockFootprintMatch.Assignment;

namespace Game.Tests.EditMode
{
    public class B1505Tests
    {
        // WORKING_VALUE: synthetic metres and radians.
        static readonly F Dock = new F(0, 0, 0, 4, 10);
        static readonly F Far = new F(20, 0, 0, 4, 10);
        static F Trailer(double x) => new F(x, 0, 0, 2, 8);

        static void Check(Match result, Kind kind, Assignment assignment, params string[] ids)
        {
            Assert.AreEqual(kind, result.Kind);
            Assert.AreEqual(assignment, result.AssignedDock);
            CollectionAssert.AreEqual(ids, result.MatchingIds);
        }

        [Test]
        public void EdgeOverlapPreservesOrderAndDoesNotConfirm()
        {
            var docks = new[] { ("Z", Dock), ("B", Far), ("A", Dock) };
            var original = ((string, F)[])docks.Clone();
            var edge = Match.Evaluate(docks, Trailer(1.25), .25, "Z");
            Check(Match.Evaluate(docks, Trailer(1.26), .25, "Z"), Kind.None, Assignment.Unmatched);
            Check(Match.Evaluate(docks, Trailer(20), .25, "Z"), Kind.Unique, Assignment.Unmatched, "B");
            Check(Match.Evaluate(docks, Trailer(20), .25, "B"), Kind.Unique, Assignment.Confirmed, "B");
            CollectionAssert.AreEqual(original, docks);
            docks[0] = ("C", Far);
            Check(edge, Kind.Overlap, Assignment.Ambiguous, "Z", "A");
        }

        [Test]
        public void AssignmentAndGeometryAreIndependent()
        {
            var docks = new[] { ("Z", Dock) };
            Check(Match.Evaluate(docks, Trailer(0), 0, null), Kind.Unique, Assignment.Missing, "Z");
            Check(Match.Evaluate(docks, Trailer(0), 0, "z"), Kind.Unique, Assignment.UnknownId, "Z");
            Check(Match.Evaluate(Array.Empty<(string, F)>(), Trailer(0), 0, null), Kind.None, Assignment.Missing);
            Check(Match.Evaluate(docks, new F(0, 0, Math.PI, 2, 8), 0, "Z"), Kind.None, Assignment.Unmatched);
            var rotated = new[] { ("R", new F(0, 0, Math.PI / 2, 4, 10)) };
            Check(Match.Evaluate(rotated, new F(0, 0, Math.PI / 2, 4.5, 10.5), .25, "R"), Kind.Unique, Assignment.Confirmed, "R");
        }

        [Test]
        public void RejectsInvalidDataEvenOutsideMatchingDocks()
        {
            var docks = new[] { ("Z", Dock) };
            Assert.Throws<ArgumentNullException>(() => Match.Evaluate(null, Trailer(0), 0, null));
            Assert.Throws<ArgumentException>(() => Match.Evaluate(new[] { ("Z", Dock), ("Z", Far) }, Trailer(0), 0, "Z"));
            Assert.Throws<ArgumentException>(() => Match.Evaluate(new[] { (" ", Dock) }, Trailer(0), 0, null));
            Assert.Throws<ArgumentException>(() => Match.Evaluate(new[] { ("Z", Dock), ("B", default(F)) }, Trailer(0), 0, "Z"));
            Assert.Throws<ArgumentException>(() => Match.Evaluate(docks, Trailer(double.NaN), 0, null));
            Assert.Throws<ArgumentException>(() => Match.Evaluate(docks, Trailer(0), 0, " "));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match.Evaluate(docks, Trailer(0), -1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Match.Evaluate(docks, Trailer(0), double.PositiveInfinity, null));
        }
    }
}
