using System;
using Game.Gameplay;
using NUnit.Framework;
using I = Game.Gameplay.ChessLabels.Interval;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic board and crate manifests.
    public class B5212Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void AdjacentLabelsCoverExactly()
        {
            var result = ChessLabels.Compare(P | CargoFit.Feature.LooseBulk, new[] { new I("A", 1, 8) },
                new[] { ("right", new I("A", 5, 8)), ("left", new I("A", 1, 4)) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Result.Feasible);
        }

        [Test]
        public void SharedEndpointAndGapDoNotCancel()
        {
            var report = ChessLabels.Compare(P, new[] { new I("A", 1, 8) },
                new[] { ("x", new I("A", 1, 4)), ("y", new I("A", 4, 7)) }).Result;
            Assert.IsFalse(report.Feasible);
            CollectionAssert.AreEqual(new[] { new I("A", 4, 4) }, report.Overlaps);
            CollectionAssert.AreEqual(new[] { new I("A", 8, 8) }, report.Gaps);
            Assert.AreEqual(0, report.Outside.Count);
        }

        [Test]
        public void MergeAcrossMultiplicityAndRequirementBoundaries()
        {
            var report = ChessLabels.Compare(P, new[] { new I("A", 4, 6) },
                new[] { ("x", new I("A", 1, 9)), ("y", new I("A", 2, 8)), ("z", new I("A", 5, 5)) }).Result;
            CollectionAssert.AreEqual(new[] { new I("A", 2, 8) }, report.Overlaps);
            CollectionAssert.AreEqual(new[] { new I("A", 1, 3), new I("A", 7, 9) }, report.Outside);
            Assert.AreEqual(0, report.Gaps.Count);
        }

        [Test]
        public void SectionsAreIndependentAndRepeatable()
        {
            var required = new[] { new I("a", 1, 2), new I("Z", 1, 2) };
            var labels = new[] { ("b", new I("B", 1, 2)), ("a", new I("a", 2, 2)) };
            var first = ChessLabels.Compare(P, required, labels).Result;
            var second = ChessLabels.Compare(P, required, labels).Result;
            CollectionAssert.AreEqual(new[] { new I("Z", 1, 2), new I("a", 1, 1) }, first.Gaps);
            CollectionAssert.AreEqual(new[] { new I("B", 1, 2) }, first.Outside);
            CollectionAssert.AreEqual(first.Gaps, second.Gaps);
            CollectionAssert.AreEqual(first.Outside, second.Outside);
            CollectionAssert.AreEqual(first.Overlaps, second.Overlaps);
            CollectionAssert.AreEqual(new[] { new I("a", 1, 2), new I("Z", 1, 2) }, required);
            CollectionAssert.AreEqual(new[] { ("b", new I("B", 1, 2)), ("a", new I("a", 2, 2)) }, labels);
        }

        [Test]
        public void MaximumEndpointDoesNotWrap()
        {
            var all = new I("A", 1, int.MaxValue);
            var end = new I("A", int.MaxValue, int.MaxValue);
            var report = ChessLabels.Compare(P, new[] { all }, new[] { ("x", all), ("y", end) }).Result;
            CollectionAssert.AreEqual(new[] { end }, report.Overlaps);
            Assert.IsFalse(report.Feasible);
            CollectionAssert.AreEqual(new[] { all }, ChessLabels.Compare(P, new[] { all }, Array.Empty<(string, I)>()).Result.Gaps);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = ChessLabels.Compare(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = ChessLabels.Compare(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RejectMalformedManifest()
        {
            var a = new I("A", 1, 1);
            var empty = Array.Empty<(string, I)>();
            Assert.Throws<ArgumentNullException>(() => ChessLabels.Compare(P, null, empty));
            Assert.Throws<ArgumentNullException>(() => ChessLabels.Compare(P, new[] { a }, null));
            Assert.Throws<ArgumentException>(() => ChessLabels.Compare(P, new[] { a, a }, empty));
            Assert.Throws<ArgumentException>(() => ChessLabels.Compare(P, new[] { new I(" ", 1, 2) }, empty));
            Assert.Throws<ArgumentException>(() => ChessLabels.Compare(P, new[] { new I("A", 0, 1) }, empty));
            Assert.Throws<ArgumentException>(() => ChessLabels.Compare(P, new[] { a }, new[] { ("x", new I("A", 3, 2)) }));
            Assert.Throws<ArgumentException>(() => ChessLabels.Compare(P, new[] { a }, new[] { ("x", new I(null, 1, 1)) }));
            Assert.Throws<ArgumentException>(() => ChessLabels.Compare(P, new[] { a }, new[] { (" ", a) }));
            Assert.Throws<ArgumentException>(() => ChessLabels.Compare(P, new[] { a }, new[] { ("x", a), ("x", a) }));
        }
    }
}
