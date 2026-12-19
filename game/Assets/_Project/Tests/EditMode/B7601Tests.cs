using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuzzleDepotSheets;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic recipes and stock snapshots.
    public sealed class B7601Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void IndependentArtworksAndOrdinalTiesAfterDivision()
        {
            var input = new[]
            {
                new Artwork("a", new[] { ("Z", 2L) }, new[] { ("Z", 11L) }),
                new Artwork("B", new[] { ("x", 1L), ("a", 3L), ("Z", 2L) },
                    new[] { ("x", 9L), ("a", 8L), ("Z", 4L), ("extra", 0L) })
            };
            var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Results.Count);
            Assert.AreEqual("B", result.Results[0].ArtworkId);
            Assert.AreEqual(2L, result.Results[0].CompleteSets);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.Results[0].LimitingPatterns);
            Assert.AreEqual("a", result.Results[1].ArtworkId);
            Assert.AreEqual(5L, result.Results[1].CompleteSets);
            CollectionAssert.AreEqual(new[] { "Z" }, result.Results[1].LimitingPatterns);
            Assert.AreEqual("a", input[0].Id);
            Assert.AreEqual("x", input[1].Recipe[0].PatternId);
            Assert.AreEqual("x", input[1].Stock[0].PatternId);
        }

        [Test]
        public void MissingAndInsufficientStockBothLimit()
        {
            var art = new Artwork("G", new[] { ("b", 1L), ("a", 2L), ("c", 1L) },
                new[] { ("a", 1L), ("c", 1L) });
            var row = Calculate(Pallets, new[] { art }).Results[0];
            Assert.AreEqual(0L, row.CompleteSets);
            CollectionAssert.AreEqual(new[] { "a", "b" }, row.LimitingPatterns);
        }

        [Test]
        public void MaximumStockIsARealMinimum()
        {
            var art = new Artwork("G", new[] { ("p", 1L) }, new[] { ("p", long.MaxValue) });
            var row = Calculate(Pallets, new[] { art }).Results[0];
            Assert.AreEqual(long.MaxValue, row.CompleteSets);
            CollectionAssert.AreEqual(new[] { "p" }, row.LimitingPatterns);
        }

        [Test]
        public void MissingDeclarationStopsBeforeValidation()
        {
            var result = Calculate(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Results);
        }

        [Test]
        public void NoPalletSupport()
        {
            var result = Calculate(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Results);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var one = new[] { ("p", 1L) };
            var twice = new[] { ("p", 1L), ("p", 2L) };
            var blank = new[] { (" ", 1L) };
            var art = new Artwork("G", one, one);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { art, art }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new Artwork[] { null }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("", one, one) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("G", twice, one) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("G", one, twice) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("G", blank, one) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("G", one, blank) }));
        }

        [Test]
        public void RejectsMissingDataAndInvalidQuantities()
        {
            var one = new[] { ("p", 1L) };
            var empty = Array.Empty<(string, long)>();
            var negative = new[] { ("p", -1L) };
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("G", null, one) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("G", empty, one) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("G", one, null) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("G", negative, one) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("G", one, negative) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Artwork("G", new[] { ("p", 0L) }, empty) }));
        }
    }
}
