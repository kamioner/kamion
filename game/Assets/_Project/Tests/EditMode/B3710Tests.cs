using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LinenScanMatch;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic package IDs and scan sequences.
    public sealed class B3710Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CompleteDelivery()
        {
            var result = Compare(Pallets | CargoFit.Feature.Refrigeration,
                new[] { "B", "A" }, new[] { "A", "B" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Details.MatchedCount);
            Assert.IsEmpty(result.Details.Missing);
            Assert.IsEmpty(result.Details.Foreign);
            Assert.IsEmpty(result.Details.Repeated);
        }

        [Test]
        public void RepeatedForeignIdBelongsToBothSets()
        {
            var manifest = new[] { "b", "Z", "B", "A" };
            var scans = new[] { "x", "B", "x", "B", "B", "X", "A" };
            var report = Compare(Pallets, manifest, scans).Details;
            Assert.AreEqual(2, report.MatchedCount);
            CollectionAssert.AreEqual(new[] { "Z", "b" }, report.Missing);
            CollectionAssert.AreEqual(new[] { "X", "x" }, report.Foreign);
            CollectionAssert.AreEqual(new[] { "B", "x" }, report.Repeated);
            CollectionAssert.AreEqual(new[] { "b", "Z", "B", "A" }, manifest);
            CollectionAssert.AreEqual(new[] { "x", "B", "x", "B", "B", "X", "A" }, scans);
        }

        [Test]
        public void NoScans()
        {
            var report = Compare(Pallets, new[] { "A" }, Array.Empty<string>()).Details;
            Assert.AreEqual(0, report.MatchedCount);
            CollectionAssert.AreEqual(new[] { "A" }, report.Missing);
        }

        [Test]
        public void EmptyManifest()
        {
            var report = Compare(Pallets, Array.Empty<string>(), new[] { "A" }).Details;
            Assert.AreEqual(0, report.MatchedCount);
            CollectionAssert.AreEqual(new[] { "A" }, report.Foreign);
        }

        [Test]
        public void BlockedCoursesSkipInput()
        {
            var unknown = Compare(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Details);
            var incompatible = Compare(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Details);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Compare((CargoFit.Feature)(-1), null, null).Status);
        }

        [Test]
        public void InvalidDefinitionsAndEvents()
        {
            var empty = Array.Empty<string>();
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { "A", "A" }, empty));
            foreach (string id in new[] { null, "", " " })
            {
                Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { id }, empty));
                Assert.Throws<ArgumentException>(() => Compare(Pallets, empty, new[] { "A", id }));
            }
        }
    }
}
