using System;
using Game.Gameplay;
using NUnit.Framework;
using Pair = Game.Gameplay.ParquetSeal.Pair;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet and seal IDs, in scan order.
    public class B4911Tests
    {
        private static readonly Pair A = new Pair("A", "1");
        private static readonly Pair B = new Pair("B", "2");
        private static readonly Pair X = new Pair("X", "9");
        private static readonly Pair[] Empty = Array.Empty<Pair>();

        private static void Verify(Pair[] manifest, Pair[] scans, string matched = "",
            string missing = "", string foreign = "", string review = "")
        {
            var result = ParquetSeal.Check(Feature.Pallets | Feature.Refrigeration, manifest, scans);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(matched, string.Join(",", result.Plan.Matched));
            Assert.AreEqual(missing, string.Join(",", result.Plan.Missing));
            Assert.AreEqual(foreign, string.Join(",", result.Plan.Foreign));
            Assert.AreEqual(review, string.Join(",", result.Plan.Review));
        }

        [Test]
        public void FirstScanOrderAndOrdinalMissingAreRepeatable()
        {
            var lower = new Pair("a", "3");
            var upper = new Pair("Z", "4");
            var bad = new Pair("D", "5");
            var manifest = new[] { lower, A, upper, B, bad };
            var scans = new[] { B, X, A, B, X, new Pair("D", "6") };
            var originalManifest = (Pair[])manifest.Clone();
            var originalScans = (Pair[])scans.Clone();
            for (int i = 0; i < 2; i++)
                Verify(manifest, scans, "B,A", "Z,a", "X", "D");
            CollectionAssert.AreEqual(originalManifest, manifest);
            CollectionAssert.AreEqual(originalScans, scans);
        }

        [Test]
        public void LaterConflictSurvivesAnotherCorrectScan()
        {
            Verify(new[] { A }, new[] { A, A }, matched: "A");
            Verify(new[] { A }, new[] { A, A, X, A, new Pair("A", "9"), A },
                review: "A,X");
        }

        [Test]
        public void SecondSealAlsoConflictsWithFutureOwners()
        {
            Verify(new[] { A }, new[] { A, new Pair("A", "x"), new Pair("Y", "x"),
                new Pair("B", "x") }, review: "A,Y,B");
        }

        [Test]
        public void UnscannedOwnerAndClaimantBothNeedReview()
        {
            Verify(new[] { A, B }, new[] { new Pair("X", "1") }, missing: "B", review: "X,A");
            Verify(new[] { B, new Pair("A", "2") }, Empty, review: "A,B");
        }

        [Test]
        public void EmptyInputsAndConflictingForeignScans()
        {
            Verify(Empty, Empty);
            Verify(new[] { A }, Empty, missing: "A");
            Verify(Empty, new[] { X, B, A, new Pair("X", "8") }, foreign: "B,A", review: "X");
        }

        [Test]
        public void InvalidData()
        {
            void Invalid(Pair[] manifest, Pair[] scans)
            {
                Assert.Catch<ArgumentException>(() => ParquetSeal.Check(Feature.Pallets, manifest, scans));
            }
            Invalid(null, Empty);
            Invalid(Empty, null);
            Invalid(new[] { A, A }, Empty);
            Invalid(new[] { A, new Pair("A", "2") }, Empty);
            Invalid(new[] { default(Pair) }, Empty);
            Invalid(new[] { new Pair("A", " ") }, Empty);
            Invalid(Empty, new[] { new Pair("", "1") });
            Invalid(Empty, new[] { A, new Pair("A", null) });
        }

        [Test]
        public void GatePrecedesDataValidation()
        {
            void Blocked(Feature? declared, Verdict expected)
            {
                var result = ParquetSeal.Check(declared, null, null);
                Assert.AreEqual(expected, result.Status);
                Assert.IsNull(result.Plan);
            }
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)8 | Feature.Pallets, Verdict.Unknown);
            Blocked(Feature.None, Verdict.Incompatible);
            Blocked(Feature.LooseBulk, Verdict.Incompatible);
        }
    }
}
