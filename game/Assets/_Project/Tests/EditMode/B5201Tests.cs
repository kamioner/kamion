using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessBoards;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic tournament data.
    public class B5201Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(4, -1, false)]
        [TestCase(5, 0, true)]
        [TestCase(6, 1, true)]
        public void OddGroupsStaySeparateAndReserveIsPerRoom(int delivered, int difference, bool feasible)
        {
            var groups = new[] { new Group("z", 5), new Group("A", 3) };
            var plan = Plan(Pallets | CargoFit.Feature.Refrigeration, new[]
            {
                new Room("B", groups, 2, delivered),
                new Room("A", new[] { new Group("a", 4) }, 1, 4)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Status);
            Assert.AreEqual(feasible, plan.Feasible);
            Assert.AreEqual(2, plan.Rooms.Count);
            var first = plan.Rooms[0];
            Assert.AreEqual("B", first.RoomId);
            Assert.AreEqual(3, first.Pairs);
            Assert.AreEqual(2, first.Byes);
            Assert.AreEqual(5, first.Required);
            Assert.AreEqual(difference, first.Difference);
            Assert.AreEqual(2, first.Groups[0].Pairs);
            Assert.AreEqual(1, first.Groups[0].Byes);
            Assert.AreEqual(1, first.Groups[1].Pairs);
            Assert.AreEqual(1, first.Groups[1].Byes);
            Assert.AreEqual(3, plan.Rooms[1].Required);
            Assert.AreEqual(1, plan.Rooms[1].Difference);
            Assert.AreEqual(0, plan.Rooms[1].Byes);
        }

        [TestCase(0, 0, 0)]
        [TestCase(1, 0, 1)]
        [TestCase(int.MaxValue, 1073741823, 1)]
        public void PlayerBoundaries(int players, int pairs, int byes)
        {
            var room = new Room("R", new[] { new Group("G", players) }, 0, pairs);
            var result = Plan(Pallets, new[] { room });
            Assert.IsTrue(result.Feasible == true);
            Assert.AreEqual(pairs, result.Rooms[0].Required);
            Assert.AreEqual(byes, result.Rooms[0].Byes);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void CargoCheckedBeforeRooms(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Plan(declared, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Rooms);
            Assert.IsNull(result.Feasible);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            var groups = new[] { new Group("G", 1) };
            var room = new Room("R", groups, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, null));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { new Room("R", null, 0, 0) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { new Room(" ", groups, 0, 0) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { new Room("R", new Group[1], 0, 0) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { room, new Room("R", Array.Empty<Group>(), 0, 0) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { room, new Room("S", groups, 0, 0) }));
        }

        [TestCase(-1, 0, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(0, 0, -1)]
        public void RejectsNegativeCounts(int players, int reserve, int delivered)
        {
            var room = new Room("R", new[] { new Group("G", players) }, reserve, delivered);
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, new[] { room }));
        }

        [Test]
        public void ChecksBothSums()
        {
            var groups = new[] { new Group("A", int.MaxValue), new Group("B", int.MaxValue) };
            var exact = new Room("R", groups, 1, int.MaxValue);
            Assert.AreEqual(0, Plan(Pallets, new[] { exact }).Rooms[0].Difference);
            var excess = new Room("R", groups, 2, 0);
            Assert.Throws<OverflowException>(() => Plan(Pallets, new[] { excess }));
            var more = new Room("R", new[] { groups[0], groups[1], new Group("C", 4) }, 0, 0);
            Assert.Throws<OverflowException>(() => Plan(Pallets, new[] { more }));
        }

        [Test]
        public void RepeatPreservesOrderAndSnapshots()
        {
            var groups = new[] { new Group("Z", 1), new Group("A", 2) };
            var rooms = new[] { new Room("Z", groups, 0, 1), new Room("A", Array.Empty<Group>(), 1, 0) };
            var first = Plan(Pallets, rooms);
            var second = Plan(Pallets, rooms);
            Assert.AreEqual("Z", rooms[0].Id);
            Assert.AreEqual("Z", groups[0].Id);
            Assert.AreEqual(first.Feasible, second.Feasible);
            Assert.AreEqual(-1, second.Rooms[1].Difference);
            CollectionAssert.AreEqual(first.Rooms[0].Groups, second.Rooms[0].Groups);
            groups[0] = default;
            Assert.AreEqual("Z", first.Rooms[0].Groups[0].Id);
        }
    }
}
