using System;
using Game.Gameplay;
using NUnit.Framework;
using Pair = Game.Gameplay.FossilTourPairs.Pair;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public class B6102Tests
    {
        // WORKING_VALUE: two specimens of the same species.
        static Pair[] Catalog() => new[] { new Pair("A", "a"), new Pair("B", "b") };

        [Test]
        public void SwappedImpressionsFollowCatalogAndFirstOccurrence()
        {
            var catalog = Catalog();
            var ids = new[] { "b", "A", "a", "B" };
            for (int run = 0; run < 2; run++)
            {
                var check = FossilTourPairs.Check(catalog, ids, Feature.Pallets | Feature.LooseBulk);
                Assert.AreEqual(Verdict.Compatible, check.Status);
                CollectionAssert.AreEqual(new[] { new Pair("B", "b"), new Pair("A", "a") }, check.Result.Complete);
                Assert.IsEmpty(check.Result.Singles);
            }
            CollectionAssert.AreEqual(Catalog(), catalog);
            CollectionAssert.AreEqual(new[] { "b", "A", "a", "B" }, ids);
        }

        [Test]
        public void CrossedHalvesStaySingle()
        {
            var result = FossilTourPairs.Check(Catalog(), new[] { "b", "A" }, Feature.Pallets).Result;
            Assert.IsEmpty(result.Complete);
            CollectionAssert.AreEqual(new[] { ("b", "B"), ("A", "a") }, result.Singles);
        }

        [Test]
        public void MixedManifest()
        {
            var result = FossilTourPairs.Check(Catalog(), new[] { "a", "B", "A" }, Feature.Pallets).Result;
            CollectionAssert.AreEqual(new[] { new Pair("A", "a") }, result.Complete);
            CollectionAssert.AreEqual(new[] { ("B", "b") }, result.Singles);
        }

        [Test]
        public void AbsentPairsAreSkipped()
        {
            var result = FossilTourPairs.Check(Catalog(), Array.Empty<string>(), Feature.Pallets).Result;
            Assert.IsEmpty(result.Complete);
            Assert.IsEmpty(result.Singles);
        }

        [TestCase("X", "X")]
        [TestCase("a", "X")]
        [TestCase("X", "A")]
        [TestCase("A", "a")]
        [TestCase(null, "X")]
        [TestCase("X", " ")]
        public void InvalidCatalogEvenWhenUnused(string slab, string impression)
        {
            var catalog = new[] { new Pair("A", "a"), new Pair(slab, impression) };
            Assert.Throws<ArgumentException>(() => FossilTourPairs.Check(catalog, Array.Empty<string>(), Feature.Pallets));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("X")]
        [TestCase("A")]
        public void InvalidManifest(string id)
        {
            Assert.Throws<ArgumentException>(() => FossilTourPairs.Check(Catalog(), new[] { "A", id }, Feature.Pallets));
        }

        [Test]
        public void MissingInputs()
        {
            Assert.Throws<ArgumentNullException>(() => FossilTourPairs.Check(null, Array.Empty<string>(), Feature.Pallets));
            Assert.Throws<ArgumentNullException>(() => FossilTourPairs.Check(Catalog(), null, Feature.Pallets));
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)int.MaxValue, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        public void BlockedBeforeValidation(Feature? declared, Verdict expected)
        {
            var check = FossilTourPairs.Check(null, null, declared);
            Assert.AreEqual(expected, check.Status);
            Assert.IsNull(check.Result);
        }
    }
}
