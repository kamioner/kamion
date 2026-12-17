using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageTourLane;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all identifiers and manifests.
    public class B3206Tests
    {
        static (string Id, IReadOnlyList<Pallet> Pallets) Row(string id, params Pallet[] pallets)
            => (id, pallets);

        [Test]
        public void OrdersNeededLanesAndCountsSharedBlockerOnce()
        {
            var lanes = new[]
            {
                Row("a", new Pallet("x", "U"), new Pallet("1", "T"), new Pallet("2", "T")),
                Row("B", new Pallet("z", "U"), new Pallet("3", "T"),
                    new Pallet("b", "U"), new Pallet("4", "T"), new Pallet("tail", "U")),
                Row("Z", new Pallet("y", "U"), new Pallet("5", "T")),
                Row("D", new Pallet("6", "T")),
                Row("E", new Pallet("other", "U"))
            };
            var result = Plan(Pallets, "T", lanes);
            Assert.AreEqual(Status.Ready, result.Status);
            Assert.AreEqual(4, result.Order.Count);
            Assert.AreEqual("D", result.Order[0].LaneId);
            Assert.AreEqual(0, result.Order[0].Blockers.Count);
            Assert.AreEqual("Z", result.Order[1].LaneId);
            CollectionAssert.AreEqual(new[] { "y" }, result.Order[1].Blockers);
            Assert.AreEqual("a", result.Order[2].LaneId);
            CollectionAssert.AreEqual(new[] { "x" }, result.Order[2].Blockers);
            Assert.AreEqual("B", result.Order[3].LaneId);
            CollectionAssert.AreEqual(new[] { "z", "b" }, result.Order[3].Blockers);
            Assert.AreEqual("a", lanes[0].Id);
            Assert.AreEqual("tail", lanes[1].Pallets[4].Id);
        }

        static void ExpectEmpty(Status expected, (Status Status, IReadOnlyList<Stop> Order) result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(0, result.Order.Count);
        }

        [Test]
        public void ChecksDeclarationBeforeManifest()
        {
            ExpectEmpty(Status.Unknown, Plan(null, "", null));
            ExpectEmpty(Status.Incompatible, Plan(None, "", null));
            ExpectEmpty(Status.InvalidData, Plan(Pallets, "", null));
        }

        [Test]
        public void RejectsInvalidManifestWithoutPartialOrder()
        {
            var first = Row("A", new Pallet("1", "T"));
            ExpectEmpty(Status.InvalidData, Plan(Pallets, " ", new[] { first }));
            ExpectEmpty(Status.InvalidData, Plan(Pallets, "T", null));
            ExpectEmpty(Status.InvalidData, Plan(Pallets, "T", new[] { first, Row("") }));
            ExpectEmpty(Status.InvalidData, Plan(Pallets, "T", new[] { first, Row("A") }));
            ExpectEmpty(Status.InvalidData, Plan(Pallets, "T", new[] { first, Row("B", null) }));
            ExpectEmpty(Status.InvalidData, Plan(Pallets, "T", new[] { first, Row("B", new Pallet("1", "U")) }));
            ExpectEmpty(Status.InvalidData, Plan(Pallets, "T", new[] { Row("A", new Pallet("", "T")) }));
            ExpectEmpty(Status.InvalidData, Plan(Pallets, "T", new[] { Row("A", new Pallet("2", " ")) }));
        }

        [Test]
        public void MissingTheatreIsInfeasible()
        {
            ExpectEmpty(Status.Infeasible, Plan(Pallets, "T", new[] { Row("A"), Row("B", new Pallet("1", "t")) }));
        }
    }
}
