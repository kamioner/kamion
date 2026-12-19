using System;
using Game.Gameplay;
using NUnit.Framework;
using Item = Game.Gameplay.BalloonMeetSleeves.Item;
using static Game.Gameplay.BalloonMeetSleeves;

namespace Game.Tests.EditMode
{
    public sealed class B7305Tests
    {
        // WORKING_VALUE: synthetic IDs and dimensions in mm.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ShortestFirstThenOrdinalWithoutChangingInputs()
        {
            var requests = new[] { new Item("z", 10, 20), new Item("a", 10, 20), new Item("b", 10, 20) };
            var stock = new[] { new Item("A", 10, 21), new Item("a", 10, 20),
                new Item("Z", 11, 20), new Item("B", 10, 19) };
            var originalRequests = (Item[])requests.Clone();
            var originalStock = (Item[])stock.Clone();
            var result = Assign(Pallets | CargoFit.Feature.LooseBulk, requests, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual("Z", result.Assignments[0].SleeveId);
            Assert.AreEqual("a", result.Assignments[1].SleeveId);
            Assert.AreEqual("A", result.Assignments[2].SleeveId);
            CollectionAssert.AreEqual(originalRequests, requests);
            CollectionAssert.AreEqual(originalStock, stock);
            CollectionAssert.AreEqual(result.Assignments, Assign(Pallets, requests, stock).Assignments);
        }

        [Test]
        public void LastSleeveGoesToFirstRequestAndNarrowSpareRemains()
        {
            var requests = new[] { new Item("z", 10, 20), new Item("a", 10, 20), new Item("b", 9, 21) };
            var stock = new[] { new Item("last", 10, 20), new Item("narrow", 9, 21) };
            var rows = Assign(Pallets, requests, stock).Assignments;
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("z", rows[0].RequestId);
            Assert.AreEqual("last", rows[0].SleeveId);
            Assert.AreEqual("a", rows[1].RequestId);
            Assert.IsNull(rows[1].SleeveId);
            Assert.AreEqual("narrow", rows[2].SleeveId);
        }

        [Test]
        public void EmptyListsAndMaximumDimensions()
        {
            var empty = Array.Empty<Item>();
            var large = new[] { new Item("max", int.MaxValue, int.MaxValue) };
            Assert.AreEqual(0, Assign(Pallets, empty, large).Assignments.Count);
            Assert.IsNull(Assign(Pallets, large, empty).Assignments[0].SleeveId);
            Assert.AreEqual("max", Assign(Pallets, large, large).Assignments[0].SleeveId);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Assignments);
            var invalid = Assign((CargoFit.Feature)int.MaxValue, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Assignments);
            var blocked = Assign(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Assignments);
        }

        [Test]
        public void RejectsMalformedDefinitionsOnEitherSide()
        {
            var empty = Array.Empty<Item>();
            var duplicate = new[] { new Item("x", 1, 2), new Item("x", 2, 1) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, duplicate, empty));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, empty, duplicate));
            foreach (string id in new[] { null, "", " ", " x" })
            {
                var bad = new[] { new Item(id, 1, 1) };
                Assert.Throws<ArgumentException>(() => Assign(Pallets, bad, empty));
                Assert.Throws<ArgumentException>(() => Assign(Pallets, empty, bad));
            }
            foreach (int size in new[] { 0, int.MinValue })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, new[] { new Item("x", size, 1) }, empty));
                Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, empty, new[] { new Item("x", 1, size) }));
            }
        }
    }
}
