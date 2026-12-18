using System;
using Game.Gameplay;
using static Game.Gameplay.ExhibitLabels;
using static Game.Gameplay.CargoFit;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2911Tests
    {
        // WORKING_VALUE
        private readonly (string, string)[] pairs = { ("E", "pl"), ("E", "en") };
        private readonly Label[] labels =
        {
            new Label("a", "E", "pl", 3, true, true),
            new Label("draft", "E", "pl", 5, false, true),
            new Label("Z", "E", "pl", 3, true, true),
            new Label("old", "E", "pl", 1, true, true),
            new Label("out", "E", "pl", 4, true, false),
            new Label("en", "E", "en", int.MaxValue, true, true),
            new Label("x", "X", "pl", 1, false, true)
        };

        [Test]
        public void HighestApprovedAvailable()
        {
            var result = Select(Feature.Pallets, pairs, labels);
            Assert.IsTrue(result.Fit == Verdict.Compatible);
            Assert.IsTrue(result.Status == Outcome.Complete);
            Assert.IsTrue(result.Selected.Count == 2 && result.Missing.Count == 0);
            Assert.IsTrue(result.Selected[0].Id == "Z" && result.Selected[0].Revision == 3);
            Assert.IsTrue(result.Selected[1].Id == "en" && result.Selected[1].Revision == int.MaxValue);
        }

        [Test]
        public void MissingPairs()
        {
            var result = Select(Feature.Pallets, new[] { ("X", "en"), ("E", "pl"), ("X", "pl") }, labels);
            Assert.IsTrue(result.Status == Outcome.NoSolution);
            Assert.IsTrue(result.Selected.Count == 1 && result.Selected[0].Id == "Z");
            Assert.IsTrue(result.Missing.Count == 2);
            Assert.IsTrue(result.Missing[0] == ("X", "en") && result.Missing[1] == ("X", "pl"));
            Assert.IsTrue(Select(Feature.Pallets, pairs, Array.Empty<Label>()).Missing.Count == 2);
        }

        [Test]
        public void InvalidData()
        {
            Assert.IsTrue(Select(Feature.Pallets, null, labels).Status == Outcome.InvalidInput);
            Assert.IsTrue(Select(Feature.Pallets, new[] { (" ", "pl") }, labels).Status == Outcome.InvalidInput);
            Assert.IsTrue(Select(Feature.Pallets, new[] { pairs[0], pairs[0] }, labels).Status == Outcome.InvalidInput);
            Assert.IsTrue(Select(Feature.Pallets, pairs, new[] { labels[0], labels[0] }).Status == Outcome.InvalidInput);
            Assert.IsTrue(Select(Feature.Pallets, pairs, new[] { new Label("b", "E", "pl", -1, true, true) }).Status == Outcome.InvalidInput);
            Assert.IsTrue(Select(Feature.Pallets, pairs, new[] { default(Label) }).Status == Outcome.InvalidInput);
        }

        [Test]
        public void GateBeforeValidation()
        {
            var unknown = Select(null, null, null);
            var incompatible = Select(Feature.None, null, null);
            Assert.IsTrue(unknown.Fit == Verdict.Unknown && unknown.Status == Outcome.Skipped);
            Assert.IsTrue(incompatible.Fit == Verdict.Incompatible && incompatible.Status == Outcome.Skipped);
            Assert.IsTrue(unknown.Selected.Count + unknown.Missing.Count == 0);
            Assert.IsTrue(incompatible.Selected.Count + incompatible.Missing.Count == 0);
        }
    }
}
