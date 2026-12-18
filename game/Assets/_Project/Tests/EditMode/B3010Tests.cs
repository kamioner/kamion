using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;
using Outcome = Game.Gameplay.BikeLockPairs.Outcome;
using Pair = System.ValueTuple<string, string>;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture IDs and manifests.
    public class B3010Tests
    {
        private static readonly Pair[] Manifest = { ("B", "2"), ("A", "1") };
        private static readonly Pair[] Empty = System.Array.Empty<Pair>();

        private static void Check(Feature? declared, Pair[] manifest, Pair[] scans,
            Verdict fit, Outcome status, Pair[] correct, Pair[] missing, Pair[] extra)
        {
            var result = BikeLockPairs.Compare(declared, manifest, scans);
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            CollectionAssert.AreEqual(correct, result.Correct);
            CollectionAssert.AreEqual(missing, result.Missing);
            CollectionAssert.AreEqual(extra, result.Extra);
        }

        [Test]
        public void ChecksDeclarationBeforeInputs()
        {
            Check(null, null, null, Verdict.Unknown, Outcome.Skipped, Empty, Empty, Empty);
            Check(Feature.None, null, null, Verdict.Incompatible, Outcome.Skipped, Empty, Empty, Empty);
        }

        [Test]
        public void SwappedLocksLeaveBothKitsMissing()
        {
            Check(Feature.Pallets, Manifest, new Pair[] { ("B", "1"), ("A", "2") },
                Verdict.Compatible, Outcome.NoSolution, Empty,
                new Pair[] { ("A", "1"), ("B", "2") }, new Pair[] { ("A", "2"), ("B", "1") });
        }

        [Test]
        public void ReturnsDistinctPairsInOrdinalOrder()
        {
            Check(Feature.Pallets, Manifest, new Pair[] { ("B", "2"), ("A", "1"), ("B", "2") },
                Verdict.Compatible, Outcome.Success, new Pair[] { ("A", "1"), ("B", "2") }, Empty, Empty);
            Check(Feature.Pallets, Manifest, new Pair[] { ("a", "1"), ("B", "2"), ("a", "1"), ("C", "3") },
                Verdict.Compatible, Outcome.Success, new Pair[] { ("B", "2") },
                new Pair[] { ("A", "1") }, new Pair[] { ("C", "3"), ("a", "1") });
        }

        [Test]
        public void RejectsInvalidDataWithoutPartialResults()
        {
            Check(Feature.Pallets, null, Empty, Verdict.Compatible, Outcome.InvalidInput, Empty, Empty, Empty);
            Check(Feature.Pallets, new Pair[] { ("", "1") }, Empty,
                Verdict.Compatible, Outcome.InvalidInput, Empty, Empty, Empty);
            Check(Feature.Pallets, Manifest, new Pair[] { ("A", "1"), ("B", " ") },
                Verdict.Compatible, Outcome.InvalidInput, Empty, Empty, Empty);
            Check(Feature.Pallets, new Pair[] { ("A", "1"), ("A", "1") }, Empty,
                Verdict.Compatible, Outcome.InvalidInput, Empty, Empty, Empty);
        }
    }
}
