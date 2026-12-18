using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessDraw
    {
        public readonly struct Assignment
        {
            public readonly int Station;
            public readonly string RoomId;

            public Assignment(int station, string roomId)
            {
                Station = station;
                RoomId = roomId;
            }
        }

        public enum Change { Move, Issue, Return }

        public sealed class Group
        {
            // Null denotes stock, never a room ID in the input.
            public string From { get; }
            public string To { get; }
            public Change Kind => From == null ? Change.Issue :
                To == null ? Change.Return : Change.Move;
            public IReadOnlyList<int> Stations { get; }

            internal Group(string from, string to, List<int> stations)
            {
                From = from;
                To = to;
                Stations = stations.AsReadOnly();
            }
        }

        // Invalid snapshots throw only after the pallet check succeeds.
        public static (CargoFit.Verdict Status, IReadOnlyList<Group> Groups) Compare(
            CargoFit.Feature? declared, IReadOnlyList<Assignment> before,
            IReadOnlyList<Assignment> after)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            var oldRooms = Index(before, nameof(before));
            var newRooms = Index(after, nameof(after));
            var routes = new Dictionary<(string From, string To), List<int>>();

            void Add(string from, string to, int station)
            {
                if (!routes.TryGetValue((from, to), out var numbers))
                    routes.Add((from, to), numbers = new List<int>());
                numbers.Add(station);
            }

            // Preserve the original order within each route.
            foreach (var item in before)
            {
                newRooms.TryGetValue(item.Station, out var destination);
                if (item.RoomId != destination)
                    Add(item.RoomId, destination, item.Station);
            }
            foreach (var item in after)
                if (!oldRooms.ContainsKey(item.Station))
                    Add(null, item.RoomId, item.Station);

            var groups = new List<Group>(routes.Count);
            foreach (var route in routes)
                groups.Add(new Group(route.Key.From, route.Key.To, route.Value));
            groups.Sort((left, right) =>
            {
                int source = string.CompareOrdinal(left.From, right.From);
                return source != 0 ? source : string.CompareOrdinal(left.To, right.To);
            });
            return (fit.Status, groups.AsReadOnly());
        }

        private static Dictionary<int, string> Index(IReadOnlyList<Assignment> items, string name)
        {
            if (items == null) throw new ArgumentNullException(name);
            var rooms = new Dictionary<int, string>();
            foreach (var item in items)
            {
                if (item.Station <= 0)
                    throw new ArgumentOutOfRangeException(name, item.Station, "Station must be positive.");
                if (string.IsNullOrWhiteSpace(item.RoomId))
                    throw new ArgumentException("Missing room ID.", name);
                if (rooms.ContainsKey(item.Station))
                    throw new ArgumentException($"Duplicate station {item.Station}.", name);
                rooms.Add(item.Station, item.RoomId);
            }
            return rooms;
        }
    }
}
