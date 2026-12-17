using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using E = Game.Gameplay.CrateScanAudit.Error;

namespace Game.Tests.EditMode
{
    public class B1902Tests
    {
        // WORKING_VALUE
        [Test]
        public void CountsEachCrateOnceAndReportsRepeatedForeignIdInBothLists()
        {
            var ids = new[] { "C", "A", "B" };
            var scans = new[] { "Z", "B", "a", "Z", "B", "Z" };
            var result = CrateScanAudit.Compare(F.Pallets, ids, scans);

            Assert.AreEqual(V.Compatible, result.Fit);
            Assert.AreEqual(E.None, result.Problem);
            Assert.AreEqual(1, result.Matched);
            CollectionAssert.AreEqual(new[] { "A", "C" }, result.Missing);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.Foreign);
            CollectionAssert.AreEqual(new[] { "B", "Z" }, result.Repeated);
            CollectionAssert.AreEqual(new[] { "C", "A", "B" }, ids);
            CollectionAssert.AreEqual(new[] { "Z", "B", "a", "Z", "B", "Z" }, scans);
        }

        [Test]
        public void EmptyScansLeaveEverythingMissing()
        {
            var result = CrateScanAudit.Compare(F.Pallets, new[] { "C", "A", "B" }, Array.Empty<string>());
            Assert.AreEqual(0, result.Matched);
            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, result.Missing);
            CollectionAssert.IsEmpty(result.Foreign);
            CollectionAssert.IsEmpty(result.Repeated);
        }

        [Test]
        public void ExtraFeatureAllowsCompleteReturn()
        {
            var ids = new[] { "C", "A", "B" };
            var result = CrateScanAudit.Compare(F.Pallets | F.Refrigeration, ids, ids);
            Assert.AreEqual(3, result.Matched);
            CollectionAssert.IsEmpty(result.Missing);
            CollectionAssert.IsEmpty(result.Foreign);
            CollectionAssert.IsEmpty(result.Repeated);
        }

        [TestCase(null, V.Unknown)]
        [TestCase(F.None, V.Incompatible)]
        public void ChecksDeclarationBeforeInput(F? declared, V expected)
        {
            AssertBlocked(declared, new[] { "B" }, new[] { "B" }, expected, E.None);
            AssertBlocked(declared, null, null, expected, E.None);
        }

        [Test]
        public void RejectsInvalidInputWithoutPartialResults()
        {
            var ids = new[] { "A" };
            foreach (var bad in new[] { null, Array.Empty<string>(), new[] { " " }, new[] { "B", "B" } })
                AssertBlocked(F.Pallets, bad, ids, V.Compatible, E.InvalidManifest);
            foreach (var bad in new[] { null, new[] { "A", null }, new[] { "A", " " } })
                AssertBlocked(F.Pallets, ids, bad, V.Compatible, E.InvalidScans);
        }

        private static void AssertBlocked(F? declared, string[] ids, string[] scans, V fit, E error)
        {
            var result = CrateScanAudit.Compare(declared, ids, scans);
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(error, result.Problem);
            Assert.IsNull(result.Matched);
            CollectionAssert.IsEmpty(result.Missing);
            CollectionAssert.IsEmpty(result.Foreign);
            CollectionAssert.IsEmpty(result.Repeated);
        }
    }
}
