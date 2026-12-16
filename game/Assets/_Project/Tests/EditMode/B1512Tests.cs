using System;
using Game.Gameplay;
using NUnit.Framework;
using Change = Game.Gameplay.GatePlanDivergence.Change;

namespace Game.Tests.EditMode
{
    public sealed class B1512Tests
    {
        // WORKING_VALUE: synthetic keys and coordinates.
        readonly CompanyDirectory directory = new CompanyDirectory(CompanyDirectory.Schema, new[]
        {
            new CompanyDirectory.Gate("r", "c", "a", null, 0, 0, 0),
            new CompanyDirectory.Gate("R", "c", "a", null, 0, 0, 0),
            new CompanyDirectory.Gate("r", "C", "a", null, 0, 0, 0),
            new CompanyDirectory.Gate("r", "c", "A", null, 0, 0, 0)
        });

        GateWaypoint Point(string region = "r", string company = "c", string gate = "a")
        {
            Assert.That(GateWaypoint.TryCreate(directory, region, company, gate, out var point), Is.True);
            return point;
        }

        static void Check(GateWaypoint[] before, GateWaypoint[] after, Change kind, int prefix)
        {
            var left = (GateWaypoint[])before.Clone();
            var right = (GateWaypoint[])after.Clone();
            var result = GatePlanDivergence.Compare(before, after);
            Assert.That(result.Kind, Is.EqualTo(kind));
            Assert.That(result.CommonPrefixLength, Is.EqualTo(prefix));
            Assert.That(result.FirstBefore, Is.SameAs(prefix < left.Length ? left[prefix] : null));
            Assert.That(result.FirstAfter, Is.SameAs(prefix < right.Length ? right[prefix] : null));
            Assert.That(before, Is.EqualTo(left));
            Assert.That(after, Is.EqualTo(right));
        }

        [Test]
        public void CountsEachVisitEvenWhenKeysRepeat()
        {
            var twice = new[] { Point(), Point() };
            var once = new[] { Point() };
            Check(twice, once, Change.Shortened, 1);
            Check(once, twice, Change.Extended, 1);
            Check(twice, new[] { Point(), Point() }, Change.Identical, 2);
            Check(Array.Empty<GateWaypoint>(), Array.Empty<GateWaypoint>(), Change.Identical, 0);
        }

        [Test]
        public void EveryKeyPartIsCaseSensitive()
        {
            Check(new[] { Point(), Point() }, new[] { Point(), Point("R") }, Change.Diverged, 1);
            Check(new[] { Point() }, new[] { Point(company: "C") }, Change.Diverged, 0);
            Check(new[] { Point() }, new[] { Point(gate: "A") }, Change.Diverged, 0);
        }

        [Test]
        public void RejectsMissingPlansAndUnresolvedStopsEvenAfterDivergence()
        {
            var empty = Array.Empty<GateWaypoint>();
            Assert.Throws<ArgumentNullException>(() => GatePlanDivergence.Compare(null, empty));
            Assert.Throws<ArgumentNullException>(() => GatePlanDivergence.Compare(empty, null));
            Assert.That(GateWaypoint.TryCreate(directory, "r", "c", "missing", out var missing), Is.False);
            Assert.Throws<ArgumentException>(() =>
                GatePlanDivergence.Compare(new[] { Point("R"), missing }, new[] { Point() }));
            Assert.Throws<ArgumentException>(() => GatePlanDivergence.Compare(empty, new[] { missing }));
        }
    }
}
