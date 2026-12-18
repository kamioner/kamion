using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CandlePairs;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: przykładowe ID i dopuszczone pary.
    public class B4802Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void StopsBeforeReadingInventory(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Match(declared, null, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Matching);
        }

        [Test]
        public void FirstLanternMustGiveUpItsInsert()
        {
            var result = Match(Pallets | CargoFit.Feature.Refrigeration,
                new[] { "B", "A" }, new[] { "2", "1" },
                new[] { new Pair("A", "1"), new Pair("A", "2"), new Pair("B", "1") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { new Pair("A", "2"), new Pair("B", "1") }, result.Matching.Pairs);
            Assert.IsEmpty(result.Matching.FreeLanterns);
            Assert.IsEmpty(result.Matching.FreeInserts);
        }

        [Test]
        public void OrdinalTiesAndLeftoversPreserveInputs()
        {
            var left = new[] { "z", "a", "B", "C" };
            var right = new[] { "y", "x", "Z", "Y" };
            var edges = new[] { new Pair("C", "Z"), new Pair("C", "Y"), new Pair("B", "Z"), new Pair("B", "Y") };
            var copy = (Pair[])edges.Clone();
            var m = Match(Pallets, left, right, edges).Matching;
            CollectionAssert.AreEqual(new[] { new Pair("B", "Y"), new Pair("C", "Z") }, m.Pairs);
            CollectionAssert.AreEqual(new[] { "a", "z" }, m.FreeLanterns);
            CollectionAssert.AreEqual(new[] { "x", "y" }, m.FreeInserts);
            CollectionAssert.AreEqual(new[] { "z", "a", "B", "C" }, left);
            CollectionAssert.AreEqual(new[] { "y", "x", "Z", "Y" }, right);
            CollectionAssert.AreEqual(copy, edges);
        }

        [Test]
        public void EmptyInventoryAndNoEdgesAreValid()
        {
            Assert.IsEmpty(Match(Pallets, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<Pair>()).Matching.Pairs);
            var m = Match(Pallets, new[] { "A" }, new[] { "1" }, Array.Empty<Pair>()).Matching;
            Assert.IsEmpty(m.Pairs);
            CollectionAssert.AreEqual(new[] { "A" }, m.FreeLanterns);
            CollectionAssert.AreEqual(new[] { "1" }, m.FreeInserts);
        }

        [Test]
        public void RejectsMissingOrRepeatedDefinitions()
        {
            var l = new[] { "A" };
            var r = new[] { "1" };
            var e = Array.Empty<Pair>();
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null, r, e));
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, l, null, e));
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, l, r, null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { "A", "A" }, r, e));
            Assert.Throws<ArgumentException>(() => Match(Pallets, l, new[] { "1", "1" }, e));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { " " }, r, e));
            Assert.Throws<ArgumentException>(() => Match(Pallets, l, new string[] { null }, e));
            var pair = new Pair("A", "1");
            Assert.Throws<ArgumentException>(() => Match(Pallets, l, r, new[] { pair, pair }));
        }

        [TestCase("B", "1")]
        [TestCase("A", "2")]
        [TestCase(null, "1")]
        [TestCase("A", "")]
        public void RejectsUnknownEndpoints(string lantern, string insert)
        {
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { "A" }, new[] { "1" },
                new[] { new Pair(lantern, insert) }));
        }
    }
}
