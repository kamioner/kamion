using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmSeparation;

namespace Game.Tests.EditMode
{
    public sealed class B8403Tests
    {
        // WORKING_VALUE: fictional catalog and manifests.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Pair A = new Pair("A", "01", "02");
        static readonly Pair B = new Pair("B", "02", "01");
        static readonly Reel[] Empty = Array.Empty<Reel>();

        [Test]
        public void CompleteSplitIsAccepted()
        {
            var check = Compare(Pallets | CargoFit.Feature.Refrigeration, new[] { A, B },
                new[] { A.Backup, B.Original }, new[] { B.Backup, A.Original });
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.IsTrue(check.Result.IsSeparated);
            Assert.AreEqual(0, check.Result.Together.Count);
            Assert.AreEqual(0, check.Result.Missing.Count);
        }

        [Test]
        public void EqualNumbersAcrossCollectionsDoNotPair()
        {
            var result = Compare(Pallets, new[] { B, A }, new[] { A.Original, B.Backup }, Empty).Result;
            Assert.IsFalse(result.IsSeparated);
            Assert.AreEqual(0, result.Together.Count);
            CollectionAssert.AreEqual(new[] { A.Backup, B.Original }, result.Missing);
        }

        [Test]
        public void ReportsBothTripsAndAbsentPairInOrdinalOrderWithoutMutation()
        {
            var lower = new Pair("a", "1", "1");
            var catalog = new[] { lower, B, A };
            var first = new[] { lower.Backup, lower.Original };
            var second = new[] { A.Original, A.Backup };
            var result = Compare(Pallets, catalog, first, second).Result;
            var repeat = Compare(Pallets, catalog, first, second).Result;
            Assert.IsFalse(result.IsSeparated);
            CollectionAssert.AreEqual(new[] { (Trip.Second, A), (Trip.First, lower) }, result.Together);
            CollectionAssert.AreEqual(new[] { B.Original, B.Backup }, result.Missing);
            CollectionAssert.AreEqual(result.Together, repeat.Together);
            CollectionAssert.AreEqual(result.Missing, repeat.Missing);
            CollectionAssert.AreEqual(new[] { lower, B, A }, catalog);
            CollectionAssert.AreEqual(new[] { lower.Backup, lower.Original }, first);
            CollectionAssert.AreEqual(new[] { A.Original, A.Backup }, second);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Compare(null, null, null, null);
            var unsupported = Compare((CargoFit.Feature)8, null, null, null);
            var incompatible = Compare(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unsupported.Status);
            Assert.IsNull(unsupported.Result);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RejectsMalformedOrRepeatedDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, Empty, Empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, new[] { A }, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, new[] { A }, Empty, null));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { A, A }, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { default(Pair) }, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { new Pair("A", "1", " ") }, Empty, Empty));
        }

        [Test]
        public void RejectsUnknownAndDoubleBookedReels()
        {
            var catalog = new[] { A };
            Assert.Throws<ArgumentException>(() => Compare(Pallets, catalog, Empty, new[] { B.Backup }));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, catalog, new[] { default(Reel) }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, catalog,
                new[] { new Reel("A", (Role)2, "02") }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, catalog,
                new[] { new Reel("A", Role.Original, "1") }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, catalog, new[] { A.Backup, A.Backup }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, catalog, new[] { A.Original }, new[] { A.Original }));
        }
    }
}
