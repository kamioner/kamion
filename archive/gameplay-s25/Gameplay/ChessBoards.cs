using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessBoards
    {
        public readonly struct Group
        {
            public readonly string Id;
            public readonly int Players;
            public int Pairs => Players / 2;
            public int Byes => Players % 2;

            public Group(string id, int players)
            {
                Id = id;
                Players = players;
            }
        }

        public readonly struct Room
        {
            public readonly string Id;
            public readonly IReadOnlyList<Group> Groups;
            public readonly int Reserve;
            public readonly int Delivered;

            public Room(string id, IReadOnlyList<Group> groups, int reserve, int delivered)
            {
                Id = id;
                Groups = groups;
                Reserve = reserve;
                Delivered = delivered;
            }
        }

        public readonly struct Occupancy
        {
            public readonly string RoomId;
            public readonly IReadOnlyList<Group> Groups;
            public readonly int Pairs;
            public readonly int Byes;
            public readonly int Required;
            // Delivered minus required. A negative value means missing boards.
            public readonly int Difference;

            internal Occupancy(Room room, Group[] groups, int pairs, int byes)
            {
                RoomId = room.Id;
                Groups = Array.AsReadOnly(groups);
                Pairs = pairs;
                Byes = byes;
                Required = checked(pairs + room.Reserve);
                Difference = room.Delivered - Required;
            }
        }

        // Invalid definitions throw. A shortage keeps the complete room breakdown.
        public static (CargoFit.Verdict Status, IReadOnlyList<Occupancy> Rooms, bool? Feasible)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Room> rooms)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null, null);
            if (rooms == null) throw new ArgumentNullException(nameof(rooms));

            var roomIds = new HashSet<string>(StringComparer.Ordinal);
            var groupIds = new HashSet<string>(StringComparer.Ordinal);
            var result = new Occupancy[rooms.Count];
            bool feasible = true;
            for (int i = 0; i < rooms.Count; i++)
            {
                Room room = rooms[i];
                if (string.IsNullOrWhiteSpace(room.Id) || !roomIds.Add(room.Id))
                    throw new ArgumentException("Missing or duplicate room ID.", nameof(rooms));
                if (room.Groups == null)
                    throw new ArgumentException("Missing group list.", nameof(rooms));
                if (room.Reserve < 0 || room.Delivered < 0)
                    throw new ArgumentOutOfRangeException(nameof(rooms), "Negative board count.");

                var groups = new Group[room.Groups.Count];
                int pairs = 0, byes = 0;
                for (int j = 0; j < groups.Length; j++)
                {
                    Group group = room.Groups[j];
                    if (string.IsNullOrWhiteSpace(group.Id) || !groupIds.Add(group.Id))
                        throw new ArgumentException("Missing or duplicate group ID.", nameof(rooms));
                    if (group.Players < 0)
                        throw new ArgumentOutOfRangeException(nameof(rooms), "Negative player count.");
                    groups[j] = group;
                    pairs = checked(pairs + group.Pairs);
                    byes += group.Byes;
                }

                result[i] = new Occupancy(room, groups, pairs, byes);
                if (result[i].Difference < 0) feasible = false;
            }
            return (status, Array.AsReadOnly(result), feasible);
        }
    }
}
