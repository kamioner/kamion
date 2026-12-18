using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetSweep;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B4915Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, long)[] Types = { ("a", 4), ("Z", 5) };

        [Test]
        public void SmallEarlyStackLosesToFullLaterStack()
        {
            var r = Plan(Pallets, 1, Types, new[] { new Stop("A", ("a", 2)), new Stop("B", ("a", 4)) });
            Assert.AreEqual(Status.Planned, r.State);
            Assert.AreEqual(4L, r.Collected);
            Assert.AreEqual(1, r.Pickups.Count);
            Assert.AreEqual("B", r.Pickups[0].PlaceId);
            Assert.AreEqual(1, r.Backlog.Count);
            Assert.AreEqual(("A", "a", 2L), r.Backlog[0]);
        }

        [Test]
        public void TiesUseVisitThenOrdinalTypeAndPreserveInputs()
        {
            var route = new[] { new Stop("Z", ("a", 4), ("Z", 4)), new Stop("A", ("Z", 4)) };
            var first = Plan(Pallets, 1, Types, route);
            var again = Plan(Pallets, 1, Types, route);
            Assert.AreEqual(0, first.Pickups[0].StopIndex);
            Assert.AreEqual("Z", first.Pickups[0].TypeId);
            Assert.AreEqual(("A", "Z", 4L), first.Backlog[0]);
            Assert.AreEqual(("Z", "a", 4L), first.Backlog[1]);
            Assert.AreEqual(first.Pickups[0], again.Pickups[0]);
            Assert.AreEqual(first.Backlog[1], again.Backlog[1]);
            Assert.AreEqual("Z", route[0].PlaceId);
            Assert.AreEqual(("a", 4L), route[0].Stock[0]);
            Assert.AreEqual(("a", 4L), Types[0]);
        }

        [Test]
        public void FullGroupsAndRemaindersReturnInRouteOrder()
        {
            var route = new[] { new Stop("X", ("a", 10)), new Stop("Y", ("Z", 5)) };
            var r = Plan(Pallets | CargoFit.Feature.Refrigeration, 4, Types, route);
            Assert.AreEqual(15L, r.Collected);
            Assert.AreEqual(3, r.Pickups.Count);
            Assert.AreEqual(2L, r.Pickups[0].StackCount);
            Assert.AreEqual(4L, r.Pickups[0].PerStack);
            Assert.AreEqual(2L, r.Pickups[1].PerStack);
            Assert.AreEqual(5L, r.Pickups[2].PerStack);
            Assert.AreEqual(0, r.Backlog.Count);
            Assert.AreEqual(("X", "a", 2L), Plan(Pallets, 3, Types, route).Backlog[0]);
        }

        [Test]
        public void SeparateVisitsAndTypesCannotShareSpace()
        {
            var route = new[] { new Stop("X", ("a", 2), ("Z", 1)), new Stop("X", ("a", 2)) };
            var r = Plan(Pallets, 1, Types, route);
            Assert.AreEqual(2L, r.Collected);
            Assert.AreEqual(0, r.Pickups[0].StopIndex);
            Assert.AreEqual(("X", "Z", 1L), r.Backlog[0]);
            Assert.AreEqual(("X", "a", 2L), r.Backlog[1]);
            var blocked = Plan(Pallets, 0, Types, route);
            Assert.AreEqual(Status.Infeasible, blocked.State);
            Assert.AreEqual(0, blocked.Pickups.Count);
            Assert.AreEqual(("X", "a", 4L), blocked.Backlog[1]);
        }

        [Test]
        public void NoStockNeedsNoSlots()
        {
            Assert.AreEqual(Status.Planned, Plan(Pallets, 0, Types, new Stop[0]).State);
            var r = Plan(Pallets, 0, Types, new[] { new Stop("X", ("a", 0)) });
            Assert.AreEqual(Status.Planned, r.State);
            Assert.AreEqual(0, r.Backlog.Count);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, -1, null, null);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsNull(unknown.Pickups);
            Assert.IsNull(unknown.Backlog);
            Assert.AreEqual(Status.Unknown, Plan((CargoFit.Feature)9, 1, Types, new Stop[0]).State);
            var denied = Plan(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(Status.Incompatible, denied.State);
            Assert.IsNull(denied.Pickups);
            Assert.IsNull(denied.Backlog);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndStock()
        {
            var empty = new Stop[0];
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, -1, Types, empty).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, null, empty).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, Types, null).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, new[] { ("a", 0L) }, empty).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, new[] { (" ", 1L) }, empty).State);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, new[] { ("a", 1L), ("a", 2L) }, empty).State);
            foreach (var bad in new[] { new Stop(" "), new Stop("X", null), new Stop("X", ("?", 1)),
                new Stop("X", (null, 1)), new Stop("X", ("a", -1)), new Stop("X", ("a", 1), ("a", 2)) })
            {
                var r = Plan(Pallets, 0, Types, new[] { bad });
                Assert.AreEqual(Status.InvalidData, r.State);
                Assert.IsNull(r.Pickups);
            }
        }

        [Test]
        public void MaximumCountIsCompressedAndOverflowRejected()
        {
            var stock = new Stop("X", ("a", long.MaxValue));
            var r = Plan(Pallets, long.MaxValue, new[] { ("a", 1L) }, new[] { stock });
            Assert.AreEqual(long.MaxValue, r.Collected);
            Assert.AreEqual(long.MaxValue, r.Pickups[0].StackCount);
            Assert.AreEqual(1, r.Pickups.Count);
            var overflow = Plan(Pallets, 1, Types, new[] { stock, new Stop("Y", ("Z", 1)) });
            Assert.AreEqual(Status.InvalidData, overflow.State);
            Assert.IsNull(overflow.Backlog);
        }
    }
}
