using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.HoneySeal;

namespace Game.Tests
{
    // WORKING_VALUE identifiers and declarations.
    public sealed class B4104Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Entry A = new Entry("A", "01");

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotChecked, unknown.Status);
            Assert.AreEqual(0, unknown.Findings.Count);
            var blocked = Check(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.NotChecked, blocked.Status);
            Assert.AreEqual(0, blocked.Findings.Count);
            Assert.AreEqual(Outcome.NotChecked, Check((CargoFit.Feature)(-1), null, null).Status);
        }

        [Test]
        public void RepeatedMatchIsClear()
        {
            var result = Check(Pallets | CargoFit.Feature.Refrigeration, new[] { A }, new[] { A, A });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Clear, result.Status);
            Assert.AreEqual(0, result.Findings.Count);
        }

        [Test]
        public void MixedFindingsAreOrdinalAndInputsUnchanged()
        {
            var manifest = new[] { new Entry("Z", "02"), A };
            var scans = new[] { new Entry("a", "03"), new Entry("A", "1"), new Entry("a", "03") };
            var result = Check(Pallets, manifest, scans);
            Assert.AreEqual(Outcome.Discrepancies, result.Status);
            Assert.AreEqual(3, result.Findings.Count);
            Assert.AreEqual("A", result.Findings[0].BucketId);
            Assert.AreEqual(Issue.Replaced, result.Findings[0].Issues);
            Assert.AreEqual("Z", result.Findings[1].BucketId);
            Assert.AreEqual(Issue.Missing, result.Findings[1].Issues);
            Assert.AreEqual("a", result.Findings[2].BucketId);
            Assert.AreEqual(Issue.Foreign, result.Findings[2].Issues);
            Assert.AreEqual("Z", manifest[0].BucketId);
            Assert.AreEqual("a", scans[0].BucketId);
        }

        [Test]
        public void ConflictSurvivesReplayInEitherOrder()
        {
            var other = new Entry("A", "02");
            var first = Check(Pallets, new[] { A }, new[] { A, other, A });
            var last = Check(Pallets, new[] { A }, new[] { other, other, A });
            Assert.AreEqual(Outcome.Discrepancies, first.Status);
            Assert.AreEqual(1, first.Findings.Count);
            Assert.AreEqual(Issue.Conflict, first.Findings[0].Issues);
            Assert.AreEqual(Issue.Conflict, last.Findings[0].Issues);
        }

        [Test]
        public void ConflictPreservesIndependentDiscrepancies()
        {
            var result = Check(Pallets, new[] { A }, new[] {
                new Entry("B", "x"), new Entry("A", "y"), new Entry("B", "y"), new Entry("A", "x")
            });
            Assert.AreEqual(2, result.Findings.Count);
            Assert.AreEqual(Issue.Conflict | Issue.Replaced, result.Findings[0].Issues);
            Assert.AreEqual(Issue.Conflict | Issue.Foreign, result.Findings[1].Issues);
        }

        [Test]
        public void EmptyScansAreDifferentFromMissingData()
        {
            var empty = new Entry[0];
            Assert.AreEqual(Issue.Missing, Check(Pallets, new[] { A }, empty).Findings[0].Issues);
            Assert.AreEqual(Issue.Foreign, Check(Pallets, empty, new[] { A }).Findings[0].Issues);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, null, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, empty, null).Status);
        }

        [Test]
        public void InvalidRowsAndDuplicateDefinitionsRejectWholeInput()
        {
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { A, A }, new[] { A }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { A, new Entry("A", "2") }, new[] { A }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { default(Entry) }, new[] { A }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { new Entry("A", " ") }, new[] { A }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Pallets, new[] { A }, new[] { new Entry("", "1") }).Status);
            var bad = Check(Pallets, new[] { A }, new[] { new Entry("B", "2"), new Entry("A", null) });
            Assert.AreEqual(Outcome.InvalidData, bad.Status);
            Assert.AreEqual(0, bad.Findings.Count);
        }
    }
}
