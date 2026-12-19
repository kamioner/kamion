using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuzzleDepotLids;

namespace Game.Tests.EditMode
{
    public class B7604Tests
    {
        // WORKING_VALUE: both languages use the same forest illustration.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Part Forest(string id, string language = "pl") =>
            new Part(id, "forest", language, "square");

        [Test]
        public void UnequalGroupsUseOrdinalIdsAndPreserveInputs()
        {
            var lids = new[] { Forest("L2"), Forest("L10"), Forest("L1"), Forest("L3", "en") };
            var bases = new[] { Forest("B2"), Forest("B4", "en"), Forest("B10"), Forest("B3", "en") };
            var outcome = Match(Pallets | CargoFit.Feature.Refrigeration, lids, bases);
            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Status);
            Assert.AreEqual(new[] { ("L1", "B10"), ("L10", "B2"), ("L3", "B3") }, outcome.Result.Pairs);
            Assert.AreEqual(new[] { "L2" }, outcome.Result.RemainingLids);
            Assert.AreEqual(new[] { "B4" }, outcome.Result.RemainingBases);
            Assert.AreEqual("L2", lids[0].Id);
            Assert.AreEqual("B2", bases[0].Id);
        }

        [Test]
        public void SameArtworkCannotBridgeLanguageEditionOrFormat()
        {
            var bases = new[] { Forest("c", "en"), new Part("A", "forest", "pl", "wide"),
                new Part("B", "forest-reprint", "pl", "square") };
            var result = Match(Pallets, new[] { Forest("L") }, bases).Result;
            Assert.IsEmpty(result.Pairs);
            Assert.AreEqual(new[] { "L" }, result.RemainingLids);
            Assert.AreEqual(new[] { "A", "B", "c" }, result.RemainingBases);
        }

        [Test]
        public void EmptyInventoryHasAnEmptyResult()
        {
            var result = Match(Pallets, Array.Empty<Part>(), Array.Empty<Part>()).Result;
            Assert.IsEmpty(result.Pairs);
            Assert.IsEmpty(result.RemainingLids);
            Assert.IsEmpty(result.RemainingBases);
        }

        [Test]
        public void DuplicateDefinitionsAreInvalid()
        {
            var one = new[] { Forest("X") };
            var repeated = new[] { Forest("X"), Forest("X", "en") };
            Assert.Throws<ArgumentException>(() => Match(Pallets, repeated, Array.Empty<Part>()));
            Assert.Throws<ArgumentException>(() => Match(Pallets, Array.Empty<Part>(), repeated));
            Assert.Throws<ArgumentException>(() => Match(Pallets, one, one));
        }

        [Test]
        public void MissingDefinitionsAreInvalid()
        {
            var empty = Array.Empty<Part>();
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new Part[] { null }, empty));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { Forest(" ") }, empty));
            Assert.Throws<ArgumentException>(() => Match(Pallets, empty, new[] { Forest("B", null) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Part("L", "", "pl", "s") }, empty));
            Assert.Throws<ArgumentException>(() => Match(Pallets, empty, new[] { new Part("B", "e", "pl", " ") }));
        }

        [Test]
        public void MissingDeclarationStopsBeforeMatching()
        {
            var outcome = Match(null, new[] { Forest("L") }, new[] { Forest("B") });
            Assert.AreEqual(CargoFit.Verdict.Unknown, outcome.Status);
            Assert.IsNull(outcome.Result);
        }

        [Test]
        public void TrailerWithoutPalletsStopsBeforeMatching()
        {
            var outcome = Match(CargoFit.Feature.None, new[] { Forest("L") }, new[] { Forest("B") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, outcome.Status);
            Assert.IsNull(outcome.Result);
        }
    }
}
