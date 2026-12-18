using System;

namespace Game.Gameplay
{
    public static class CeramicRooms
    {
        // WORKING_VALUE: at most 6^8 complete assignments.
        public const int MaxRooms = 8;
        public const int MaxBatches = 6;

        public enum Status { Unknown, Incompatible, InvalidData, LimitExceeded, NoSolution, Assigned }

        public readonly struct Room
        {
            public readonly string Id, ProductId;
            public readonly long RequiredMm2;

            public Room(string id, string productId, long requiredMm2)
                => (Id, ProductId, RequiredMm2) = (id, productId, requiredMm2);
        }

        public readonly struct Batch
        {
            public readonly string Id, ProductId;
            public readonly long AvailableMm2;

            public Batch(string id, string productId, long availableMm2)
                => (Id, ProductId, AvailableMm2) = (id, productId, availableMm2);
        }

        public readonly struct Assignment
        {
            public readonly string RoomId, BatchId;
            public readonly long AreaMm2;

            internal Assignment(Room room, Batch batch)
                => (RoomId, BatchId, AreaMm2) = (room.Id, batch.Id, room.RequiredMm2);
        }

        public static (Status Status, Assignment[] Assignments) Allocate(
            CargoFit.Feature? declared, Room[] rooms, Batch[] batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            var empty = Array.Empty<Assignment>();
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, empty);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, empty);
            if (rooms == null || batches == null || rooms.Length == 0)
                return (Status.InvalidData, empty);
            if (rooms.Length > MaxRooms || batches.Length > MaxBatches)
                return (Status.LimitExceeded, empty);

            rooms = (Room[])rooms.Clone();
            batches = (Batch[])batches.Clone();
            Array.Sort(rooms, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            Array.Sort(batches, (a, b) => string.CompareOrdinal(a.Id, b.Id));

            for (int i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                if (string.IsNullOrWhiteSpace(room.Id) || string.IsNullOrWhiteSpace(room.ProductId)
                    || room.RequiredMm2 <= 0 || (i > 0 && room.Id == rooms[i - 1].Id))
                    return (Status.InvalidData, empty);
            }

            var remaining = new long[batches.Length];
            for (int i = 0; i < batches.Length; i++)
            {
                var batch = batches[i];
                if (string.IsNullOrWhiteSpace(batch.Id) || string.IsNullOrWhiteSpace(batch.ProductId)
                    || batch.AvailableMm2 < 0 || (i > 0 && batch.Id == batches[i - 1].Id))
                    return (Status.InvalidData, empty);
                remaining[i] = batch.AvailableMm2;
            }

            var plan = new Assignment[rooms.Length];
            return Search(0) ? (Status.Assigned, plan) : (Status.NoSolution, empty);

            bool Search(int index)
            {
                if (index == rooms.Length) return true;
                var room = rooms[index];
                for (int i = 0; i < batches.Length; i++)
                {
                    if (batches[i].ProductId != room.ProductId || remaining[i] < room.RequiredMm2)
                        continue;

                    // Never sum stocks. Undo restores exactly the previous nonnegative value.
                    remaining[i] -= room.RequiredMm2;
                    plan[index] = new Assignment(room, batches[i]);
                    if (Search(index + 1)) return true;
                    remaining[i] = checked(remaining[i] + room.RequiredMm2);
                }
                return false;
            }
        }
    }
}
