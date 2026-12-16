using System;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B1412Tests
    {
        static BackhaulIndex Index() => new BackhaulIndex(new[]
        {
            ("locked", "P3", "B", false), ("far", "P9", "B", true),
            ("z", "P8", "B", true), ("Z", "P8", "B", true),
            ("other", "P3", "b", true), ("tie", "T", "B", true)
        });

        [Test]
        public void IncludesBoundaryAndPreservesInputs()
        {
            var index = Index();
            var points = new[] { ("P3", 3d), ("P9", 9d), ("P8", 8d) };
            var before = points.Clone();
            var result = BackhaulPickupRadius.Find(index, "B", points, 8).Value;
            Assert.That(result.CompanyId, Is.EqualTo("P8"));
            Assert.That(result.DistanceKm, Is.EqualTo(8d));
            Assert.That(result.OfferIds, Is.EqualTo(new[] { "z", "Z" }));
            Assert.That(points, Is.EqualTo(before));
            Assert.That(index.Find("P8", "B"), Is.EqualTo(new[] { "z", "Z" }));
            Assert.That(BackhaulPickupRadius.Find(index, "B", points, 7), Is.Null);
        }

        [Test]
        public void SkipsMissingRoutesAndMatchesIdsOrdinally()
        {
            var index = Index();
            var points = new[] { ("P3", 3d), ("p8", 1d), ("empty", 0d) };
            Assert.That(BackhaulPickupRadius.Find(index, "B", points, 8), Is.Null);
            Assert.That(BackhaulPickupRadius.Find(index, "B", Array.Empty<(string, double)>(), 8), Is.Null);
        }

        [Test]
        public void ReplacesOnlyWithStrictlyCloserPickup()
        {
            var points = new[] { ("P9", 9d), ("T", 8d), ("P8", 8d) };
            Assert.That(BackhaulPickupRadius.Find(Index(), "B", points, 9).Value.CompanyId, Is.EqualTo("T"));
        }

        [Test]
        public void AllowsZeroAndSkipsInvalidDistances()
        {
            var points = new[] { ("T", double.NaN), ("T", -1d), ("P8", 0d) };
            Assert.That(BackhaulPickupRadius.Find(Index(), "B", points, 0).Value.CompanyId, Is.EqualTo("P8"));
        }

        [TestCase(86399, false)]
        [TestCase(86401, true)]
        public void UsesSuppliedSnapshotAcrossMidnight(int seconds, bool expected)
        {
            var index = new BackhaulIndex(new[] { ("night", "P3", "B", seconds >= 86400) });
            var result = BackhaulPickupRadius.Find(index, "B", new[] { ("P3", 3d) }, 8);
            Assert.That(result.HasValue, Is.EqualTo(expected));
        }
    }
}
