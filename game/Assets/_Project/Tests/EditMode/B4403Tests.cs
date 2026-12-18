using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CeramicRooms;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic areas in mm².
    public class B4403Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static void Expect(Status expected, Room[] rooms, Batch[] batches,
            CargoFit.Feature? declared = Pallets)
        {
            var result = Allocate(declared, rooms, batches);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(0, result.Assignments.Length);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            Expect(Status.Unknown, null, null, null);
            Expect(Status.Unknown, null, null, (CargoFit.Feature)128);
            Expect(Status.Incompatible, null, null, CargoFit.Feature.None);
            Expect(Status.InvalidData, null, null);
        }

        [Test]
        public void BacktracksAndPreservesInputs()
        {
            var rooms = new[] { new Room("2", "P", 6), new Room("1", "P", 4) };
            var batches = new[] { new Batch("B", "P", 4), new Batch("A", "P", 6) };
            var result = Allocate(Pallets, rooms, batches);
            Assert.AreEqual(Status.Assigned, result.Status);
            Assert.AreEqual(2, result.Assignments.Length);
            Assert.AreEqual("1", result.Assignments[0].RoomId);
            Assert.AreEqual("B", result.Assignments[0].BatchId);
            Assert.AreEqual(4L, result.Assignments[0].AreaMm2);
            Assert.AreEqual("2", result.Assignments[1].RoomId);
            Assert.AreEqual("A", result.Assignments[1].BatchId);
            Assert.AreEqual("2", rooms[0].Id);
            Assert.AreEqual("B", batches[0].Id);
        }

        [Test]
        public void FirstOrdinalPlanSharesStockAndRepeats()
        {
            var rooms = new[] { new Room("b", "P", 1), new Room("Z", "P", 2), new Room("a", "P", 1) };
            var batches = new[] { new Batch("a", "P", 4), new Batch("Z", "P", 3) };
            for (int i = 0; i < 2; i++)
            {
                var plan = Allocate(Pallets, rooms, batches).Assignments;
                Assert.AreEqual("Z", plan[0].RoomId);
                Assert.AreEqual("Z", plan[0].BatchId);
                Assert.AreEqual("Z", plan[1].BatchId);
                Assert.AreEqual("a", plan[2].BatchId);
                Array.Reverse(rooms);
                Array.Reverse(batches);
            }
        }

        [Test]
        public void NeverMixesBatchesOrProductsOrReturnsPartialPlans()
        {
            var rooms = new[] { new Room("1", "P", 4) };
            Expect(Status.NoSolution, rooms, Array.Empty<Batch>());
            Expect(Status.NoSolution, rooms, new[] { new Batch("A", "P", 2),
                new Batch("B", "P", 2), new Batch("C", "p", 4) });
            Expect(Status.NoSolution, new[] { rooms[0], new Room("2", "P", 1) },
                new[] { new Batch("A", "P", 4), new Batch("B", "P", 0) });
        }

        [Test]
        public void RejectsMalformedDefinitions()
        {
            var rooms = new[] { new Room("1", "P", 1) };
            var batches = new[] { new Batch("A", "P", 1) };
            Expect(Status.InvalidData, rooms, null);
            Expect(Status.InvalidData, Array.Empty<Room>(), batches);
            Expect(Status.InvalidData, new[] { rooms[0], rooms[0] }, batches);
            Expect(Status.InvalidData, rooms, new[] { batches[0], batches[0] });
            Expect(Status.InvalidData, new[] { new Room(" ", "P", 1) }, batches);
            Expect(Status.InvalidData, new[] { new Room("1", null, 1) }, batches);
            Expect(Status.InvalidData, rooms, new[] { new Batch("", "P", 1) });
            Expect(Status.InvalidData, rooms, new[] { new Batch("A", " ", 1) });
            Expect(Status.InvalidData, new[] { new Room("1", "P", 0) }, batches);
            Expect(Status.InvalidData, rooms, new[] { new Batch("A", "P", -1) });
        }

        [Test]
        public void HandlesTotalsBeyondLongRange()
        {
            var rooms = new[] { new Room("1", "P", 1), new Room("2", "P", long.MaxValue) };
            var batches = new[] { new Batch("A", "P", long.MaxValue), new Batch("B", "P", 1) };
            Assert.AreEqual("B", Allocate(Pallets, rooms, batches).Assignments[0].BatchId);
            Expect(Status.NoSolution, rooms, new[] { batches[0] });
        }

        [Test]
        public void SeparatesSizeLimitFromFailure()
        {
            var rooms = new Room[MaxRooms];
            var batches = new Batch[MaxBatches];
            for (int i = 0; i < rooms.Length; i++) rooms[i] = new Room(i.ToString(), "P", 1);
            for (int i = 0; i < batches.Length; i++) batches[i] = new Batch(i.ToString(), "P", MaxRooms);
            Assert.AreEqual(Status.Assigned, Allocate(Pallets, rooms, batches).Status);
            Expect(Status.LimitExceeded, new Room[MaxRooms + 1], batches);
            Expect(Status.LimitExceeded, rooms, new Batch[MaxBatches + 1]);
        }
    }
}
