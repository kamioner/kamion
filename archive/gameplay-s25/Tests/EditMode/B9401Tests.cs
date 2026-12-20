using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressGlyphDemand;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample typefaces, quantities and print runs.
    public class B9401Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Faces = { "a", "Z" };
        private static readonly (string, char, int)[] Empty = Array.Empty<(string, char, int)>();

        [Test]
        public void SimultaneousLinesKeepDistinctFacesAndLetters()
        {
            var stock = new[] { ("a", 'Ł', 4), ("Z", 'Ł', 1), ("Z", 'L', 3) };
            var lines = new[] { ("a", "Ł L"), ("Z", "Ł LŁ"), ("Z", " Ł") };
            var result = Calculate(Pallets, Faces, stock, lines, int.MaxValue);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(4, result.Plan.Count);
            Check(result.Plan[0], "Z", 'L', 1, 3, 0);
            Check(result.Plan[1], "Z", 'Ł', 3, 1, 2);
            Check(result.Plan[2], "a", 'L', 1, 0, 1);
            Check(result.Plan[3], "a", 'Ł', 1, 4, 0);

            var single = Calculate(Pallets, Faces, stock, lines, 1);
            var repeat = Calculate(Pallets, Faces, stock, lines, int.MaxValue);
            CollectionAssert.AreEqual(result.Plan, single.Plan);
            CollectionAssert.AreEqual(result.Plan, repeat.Plan);
            CollectionAssert.AreEqual(new[] { ("a", "Ł L"), ("Z", "Ł LŁ"), ("Z", " Ł") }, lines);
            CollectionAssert.AreEqual(new[] { ("a", 'Ł', 4), ("Z", 'Ł', 1), ("Z", 'L', 3) }, stock);
            CollectionAssert.AreEqual(new[] { "a", "Z" }, Faces);
        }

        private static void Check(Demand d, string id, char glyph, long required, int stock, long missing)
        {
            Assert.AreEqual((id, glyph, required, stock, missing),
                (d.TypefaceId, d.Glyph, d.Required, d.Available, d.Missing));
        }

        [Test]
        public void OnlyOrdinarySpacesAreSkipped()
        {
            var result = Calculate(Pallets, Faces, new[] { ("a", '\u00a0', 1) },
                new[] { ("a", "  \u00a0 ") }, 1);
            Assert.AreEqual(1, result.Plan.Count);
            Check(result.Plan[0], "a", '\u00a0', 1, 1, 0);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Calculate(null, null, null, null, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var incompatible = Calculate(CargoFit.Feature.None, null, null, null, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitionsReferencesAndCounts()
        {
            var lines = new[] { ("a", "L") };
            var duplicate = new[] { ("a", 'L', 1), ("a", 'L', 2) };
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { "a", "a" }, Empty, lines, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Faces, duplicate, lines, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Faces, new[] { ("A", 'L', 1) }, lines, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Faces, new[] { ("a", 'L', -1) }, lines, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Faces, Empty, new[] { ("A", "L") }, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, Faces, Empty, lines, 0));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, Faces, Empty, null, 1));
        }

        [Test]
        public void RejectsNonNfcAndNonBmp()
        {
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Faces, Empty, new[] { ("a", "o\u0301") }, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Faces, Empty, new[] { ("a", "\U0001F600") }, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Faces, new[] { ("a", '\ud800', 1) },
                new[] { ("a", "L") }, 1));
        }
    }
}
