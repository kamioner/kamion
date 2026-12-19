using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuzzleDepotSleeves;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic batches.
    public class B7606Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Box A => new Box("A", "E", "pl");
        private static Sleeve Bilingual => new Sleeve("1", "E", new[] { "pl", "en" });

        [Test]
        public void ReassignsBilingualSleeve()
        {
            var boxes = new[] { A, new Box("B", "E", "en") };
            var sleeves = new[] { Bilingual, new Sleeve("2", "E", new[] { "pl" }) };
            var result = Match(Pallets, boxes, sleeves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { ("A", "2"), ("B", "1") }, result.Assignment.Pairs);
            Assert.AreEqual(0, result.Assignment.UnmatchedBoxes.Count);
            Assert.AreEqual(0, result.Assignment.UnmatchedSleeves.Count);
        }

        [Test]
        public void OrdinalTiesAndNoInputMutation()
        {
            var boxes = new[] { new Box("a", "E", "pl"), A };
            var sleeves = new[] { new Sleeve("2", "E", new[] { "pl" }), Bilingual };
            var result = Match(Pallets, boxes, sleeves).Assignment;
            Assert.AreEqual(new[] { ("A", "1"), ("a", "2") }, result.Pairs);
            Assert.AreEqual("a", boxes[0].Id);
            Assert.AreEqual("2", sleeves[0].Id);
        }

        [Test]
        public void RequiresExactEditionAndLanguage()
        {
            var result = Match(Pallets, new[] { A }, new[] {
                new Sleeve("Z", "e", new[] { "pl" }), new Sleeve("B", "E", new[] { "PL" })
            }).Assignment;
            Assert.AreEqual(0, result.Pairs.Count);
            Assert.AreEqual(new[] { "A" }, result.UnmatchedBoxes);
            Assert.AreEqual(new[] { "B", "Z" }, result.UnmatchedSleeves);
        }

        [Test]
        public void UsesEachSleeveOnce()
        {
            var result = Match(Pallets, new[] { new Box("B", "E", "en"), A },
                new[] { Bilingual }).Assignment;
            Assert.AreEqual(new[] { ("A", "1") }, result.Pairs);
            Assert.AreEqual(new[] { "B" }, result.UnmatchedBoxes);
        }

        [Test]
        public void RejectsBadDefinitions()
        {
            var boxes = new[] { A };
            var sleeves = new[] { Bilingual };
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null, sleeves));
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, boxes, null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { A, A }, sleeves));
            Assert.Throws<ArgumentException>(() => Match(Pallets, boxes, new[] { Bilingual, Bilingual }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Box(" ", "E", "pl") }, sleeves));
            Assert.Throws<ArgumentException>(() => Match(Pallets, boxes, new[] { new Sleeve("1", "E", null) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, boxes, new[] { new Sleeve("1", "E", Array.Empty<string>()) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, boxes, new[] { new Sleeve("1", "E", new[] { "pl", "pl" }) }));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = Match(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Assignment);
        }

        [Test]
        public void NoPalletSupport()
        {
            var result = Match(CargoFit.Feature.None, new[] { A }, new[] { Bilingual });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Assignment);
        }
    }
}
