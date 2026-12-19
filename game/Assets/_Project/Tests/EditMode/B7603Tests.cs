using System;
using NUnit.Framework;
using Game.Gameplay;
using Bags = Game.Gameplay.PuzzleDepotBags;

namespace Game.Tests.EditMode
{
    public class B7603Tests
    {
        // WORKING_VALUE: fixture IDs, recipes and scans.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Bags.Recipe Recipe => new Bags.Recipe("E", new[] { "A", "A", "B" });

        [Test]
        public void RepeatedScansMatchInAnyOrder()
        {
            var scans = new[] { "B", "A", "A" };
            var recipe = Recipe;
            var result = Bags.Check(Pallets | CargoFit.Feature.LooseBulk,
                new[] { recipe }, new[] { new Bags.Box("P", "E", scans) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(1, result.Reports.Count);
            Assert.IsEmpty(result.Reports[0].Missing);
            Assert.IsEmpty(result.Reports[0].Surplus);
            Assert.AreEqual(new[] { "B", "A", "A" }, scans);
            Assert.AreEqual(new[] { "A", "A", "B" }, recipe.Codes);
        }

        [Test]
        public void TwoSwapsCancelOnlyAcrossThePallet()
        {
            var recipes = new[] { Recipe, new Bags.Recipe("F", new[] { "C", "D", "B" }) };
            var boxes = new[]
            {
                new Bags.Box("a", "F", new[] { "A", "B", "A" }),
                new Bags.Box("Z", "E", new[] { "D", "B", "C" })
            };
            var reports = Bags.Check(Pallets, recipes, boxes).Reports;
            Assert.AreEqual(2, reports.Count);
            Assert.AreEqual("Z", reports[0].BoxId);
            Assert.AreEqual(new[] { ("A", 2) }, reports[0].Missing);
            Assert.AreEqual(new[] { ("C", 1), ("D", 1) }, reports[0].Surplus);
            Assert.AreEqual("a", reports[1].BoxId);
            Assert.AreEqual(new[] { ("C", 1), ("D", 1) }, reports[1].Missing);
            Assert.AreEqual(new[] { ("A", 2) }, reports[1].Surplus);
            Assert.AreEqual("a", boxes[0].Id);
        }

        [Test]
        public void SameEditionKeepsIndependentBalances()
        {
            var boxes = new[]
            {
                new Bags.Box("1", "E", Array.Empty<string>()),
                new Bags.Box("2", "E", new[] { "A", "B", "a", "Z", "Z" })
            };
            var reports = Bags.Check(Pallets, new[] { Recipe }, boxes).Reports;
            Assert.AreEqual(new[] { ("A", 2), ("B", 1) }, reports[0].Missing);
            Assert.IsEmpty(reports[0].Surplus);
            Assert.AreEqual(new[] { ("A", 1) }, reports[1].Missing);
            Assert.AreEqual(new[] { ("Z", 2), ("a", 1) }, reports[1].Surplus);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndScans()
        {
            var recipes = new[] { Recipe };
            var box = new Bags.Box("P", "E", new[] { "A" });
            Assert.Throws<ArgumentNullException>(() => Bags.Check(Pallets, null, new[] { box }));
            Assert.Throws<ArgumentNullException>(() => Bags.Check(Pallets, recipes, null));
            Assert.Throws<ArgumentException>(() => Bags.Check(Pallets, new[] { Recipe, Recipe }, new[] { box }));
            Assert.Throws<ArgumentException>(() => Bags.Check(Pallets, recipes, new[] { box, box }));
            Assert.Throws<ArgumentException>(() => Bags.Check(Pallets, recipes,
                new[] { new Bags.Box("P", "F", box.Scans) }));
            Assert.Throws<ArgumentException>(() => Bags.Check(Pallets, recipes,
                new[] { new Bags.Box(" ", "E", box.Scans) }));
            Assert.Throws<ArgumentException>(() => Bags.Check(Pallets, recipes,
                new[] { new Bags.Box("P", "E", new[] { "A " }) }));
            Assert.Throws<ArgumentNullException>(() => Bags.Check(Pallets, recipes,
                new[] { new Bags.Box("P", "E", null) }));
            Assert.Throws<ArgumentException>(() => Bags.Check(Pallets,
                new[] { new Bags.Recipe("E", Array.Empty<string>()) }, new[] { box }));
            Assert.Throws<ArgumentException>(() => Bags.Check(Pallets,
                new[] { new Bags.Recipe("E", new string[] { null }) }, new[] { box }));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = Bags.Check(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Reports);
        }

        [Test]
        public void NoPalletSupport()
        {
            var result = Bags.Check(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Reports);
        }
    }
}
