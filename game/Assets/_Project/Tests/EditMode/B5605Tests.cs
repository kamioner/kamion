using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StandStairPairs;

namespace Game.Tests.EditMode
{
    public class B5605Tests
    {
        // WORKING_VALUE: synthetic manifest IDs, versions and heights in mm.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MatchesOrdinalRanksAndReturnsSurplusFromBothSides()
        {
            var input = new[]
            {
                new Package("R2", "A", 900, Side.Right),
                new Package("L3", "A", 900, Side.Left),
                new Package("z", "B", 900, Side.Right),
                new Package("L2", "A", 900, Side.Left),
                new Package("R10", "A", 900, Side.Right),
                new Package("L10", "A", 900, Side.Left),
                new Package("Z", "B", 900, Side.Right),
                new Package("L1", "B", 900, Side.Left)
            };
            var original = (Package[])input.Clone();
            var result = MatchPackages(Pallets | CargoFit.Feature.Refrigeration, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("L1", "Z"), ("L10", "R10"), ("L2", "R2") }, result.Match.Pairs);
            CollectionAssert.AreEqual(new[] { "L3", "z" }, result.Match.UnpairedIds);
            CollectionAssert.AreEqual(original, input);
            var repeat = MatchPackages(Pallets, input).Match;
            Array.Reverse(input);
            var reversed = MatchPackages(Pallets, input).Match;
            CollectionAssert.AreEqual(result.Match.Pairs, repeat.Pairs);
            CollectionAssert.AreEqual(result.Match.UnpairedIds, repeat.UnpairedIds);
            CollectionAssert.AreEqual(result.Match.Pairs, reversed.Pairs);
            CollectionAssert.AreEqual(result.Match.UnpairedIds, reversed.UnpairedIds);
        }

        [Test]
        public void RequiresExactVersionAndHeight()
        {
            var match = MatchPackages(Pallets, new[]
            {
                new Package("a", "A", 1, Side.Left),
                new Package("A", "a", 1, Side.Right),
                new Package("b", "A", 2, Side.Right)
            }).Match;
            Assert.IsEmpty(match.Pairs);
            CollectionAssert.AreEqual(new[] { "A", "a", "b" }, match.UnpairedIds);
        }

        [Test]
        public void AcceptsMaximumHeightWithoutAddingHeights()
        {
            var match = MatchPackages(Pallets, new[]
            {
                new Package("R", "V", int.MaxValue, Side.Right),
                new Package("L", "V", int.MaxValue, Side.Left)
            }).Match;
            CollectionAssert.AreEqual(new[] { ("L", "R") }, match.Pairs);
            Assert.IsEmpty(match.UnpairedIds);
        }

        [Test]
        public void EmptyManifestIsComplete()
        {
            var match = MatchPackages(Pallets, Array.Empty<Package>()).Match;
            Assert.IsEmpty(match.Pairs);
            Assert.IsEmpty(match.UnpairedIds);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var absent = MatchPackages(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, absent.Status);
            Assert.IsNull(absent.Match);
            var unknown = MatchPackages(Pallets | (CargoFit.Feature)8, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Match);
            var empty = MatchPackages(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, empty.Status);
            Assert.IsNull(empty.Match);
            var bulk = MatchPackages(CargoFit.Feature.LooseBulk, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, bulk.Status);
            Assert.IsNull(bulk.Match);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => MatchPackages(Pallets, null));
            Assert.Throws<ArgumentException>(() => MatchPackages(Pallets, new[] { default(Package) }));
            Assert.Throws<ArgumentException>(() => MatchPackages(Pallets, new[] { new Package(" ", "V", 1, Side.Left) }));
            Assert.Throws<ArgumentException>(() => MatchPackages(Pallets, new[] { new Package("L", null, 1, Side.Left) }));
            Assert.Throws<ArgumentException>(() => MatchPackages(Pallets, new[]
            {
                new Package("X", "A", 1, Side.Left),
                new Package("X", "B", 2, Side.Right)
            }));
        }

        [Test]
        public void RejectsInvalidRanges()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MatchPackages(Pallets, new[] { new Package("L", "V", 0, Side.Left) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => MatchPackages(Pallets, new[] { new Package("L", "V", int.MinValue, Side.Left) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => MatchPackages(Pallets, new[] { new Package("L", "V", 1, (Side)2) }));
        }
    }
}
