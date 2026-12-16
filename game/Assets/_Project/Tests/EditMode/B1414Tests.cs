using System;
using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public sealed class B1414Tests
    {
        // WORKING_VALUE: synthetic offers and continuous simulation seconds.
        [Test]
        public void GroupsOnlyAvailableReturnsWithoutChangingInputs()
        {
            var index = new BackhaulIndex(new[] {
                ("P", "D", "B", true), ("p", "D", "B", true), ("?", "D", "B", true),
                ("X", "D", "B", false), ("P", "D", "B", true), ("R", "B", "D", true)
            });
            var cargo = new Dictionary<string, Feature?> {
                ["p"] = Feature.LooseBulk, ["P"] = Feature.Pallets, ["X"] = Feature.Pallets
            };
            var original = cargo.ToArray();
            var result = BackhaulCargoFilter.Find(index, "D", "B", cargo, Feature.Pallets);
            CollectionAssert.AreEqual(new[] { "P" }, result.Compatible);
            CollectionAssert.AreEqual(new[] { "p" }, result.Incompatible);
            CollectionAssert.AreEqual(new[] { "?" }, result.Unknown);

            var empty = BackhaulCargoFilter.Find(index, "D", "C", cargo, Feature.Pallets);
            Assert.IsEmpty(empty.Compatible);
            Assert.IsEmpty(empty.Incompatible);
            Assert.IsEmpty(empty.Unknown);
            var missing = BackhaulCargoFilter.Find(index, "D", "B", cargo, null);
            CollectionAssert.AreEqual(new[] { "P", "p", "?" }, missing.Unknown);
            CollectionAssert.AreEqual(new[] { "P", "p", "?", "P" }, index.Find("D", "B"));
            CollectionAssert.AreEqual(original, cargo.ToArray());
        }

        [TestCase(86399)]
        [TestCase(86401)]
        public void PreservesOrderAndOrdinalIdsAcrossSnapshots(int seconds)
        {
            var cargo = new Dictionary<string, Feature?>(StringComparer.OrdinalIgnoreCase) {
                ["P"] = Feature.Pallets, ["Z"] = Feature.None
            };
            var index = new BackhaulIndex(new[] {
                ("Z", "D", "B", true), ("p", "D", "B", true),
                ("P", "D", "B", seconds >= 86400), ("Z", "D", "B", true)
            });
            var result = BackhaulCargoFilter.Find(index, "D", "B", cargo, Feature.Pallets);
            CollectionAssert.AreEqual(seconds < 86400 ? new[] { "Z" } : new[] { "Z", "P" }, result.Compatible);
            CollectionAssert.AreEqual(new[] { "p" }, result.Unknown);
            Assert.IsEmpty(result.Incompatible);
        }
    }
}
