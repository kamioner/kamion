using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PalletDropConflicts
    {
        public enum Status { Unknown, Incompatible, InvalidInput, Compatible }

        // Millimetres from the rear left corner, +X right, +Y inward. Stops start at 1.
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int X, Y, Width, Depth, Stop;

            public Pallet(string id, int x, int y, int width, int depth, int stop)
            {
                Id = id;
                X = x;
                Y = y;
                Width = width;
                Depth = depth;
                Stop = stop;
            }

            internal long Right => (long)X + Width;
            internal long End => (long)Y + Depth;
        }

        public readonly struct Group
        {
            public readonly int Stop;
            public readonly IReadOnlyList<(string BlockerId, string BlockedId)> Pairs;

            internal Group(int stop, List<(string, string)> pairs)
            {
                Stop = stop;
                Pairs = pairs.AsReadOnly();
            }
        }

        // Only affected delivery stops, in route order. A clear route requires Compatible.
        public static (Status State, IReadOnlyList<Group> Groups) Check(
            CargoFit.Feature? declared, int widthMm, int depthMm, IReadOnlyList<Pallet> pallets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Unknown ? Status.Unknown : Status.Incompatible,
                    Array.Empty<Group>());

            var invalid = (Status.InvalidInput, Array.Empty<Group>());
            if (widthMm <= 0 || depthMm <= 0 || pallets == null) return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var byStop = new SortedDictionary<int, List<(string, string)>>();
            for (int i = 0; i < pallets.Count; i++)
            {
                var a = pallets[i];
                if (string.IsNullOrWhiteSpace(a.Id) || !ids.Add(a.Id) || a.Stop <= 0 ||
                    a.X < 0 || a.Y < 0 || a.Width <= 0 || a.Depth <= 0 ||
                    a.Right > widthMm || a.End > depthMm)
                    return invalid;

                for (int j = 0; j < i; j++)
                {
                    var b = pallets[j];
                    if (a.Right <= b.X || b.Right <= a.X) continue;

                    var near = a.Y < b.Y ? a : b;
                    var far = a.Y < b.Y ? b : a;
                    if (near.End > far.Y) return invalid;
                    if (near.Stop <= far.Stop) continue;

                    if (!byStop.TryGetValue(far.Stop, out var pairs))
                        byStop.Add(far.Stop, pairs = new List<(string, string)>());
                    pairs.Add((near.Id, far.Id));
                }
            }

            var groups = new List<Group>(byStop.Count);
            foreach (var entry in byStop)
                groups.Add(new Group(entry.Key, entry.Value));
            return (Status.Compatible, groups.AsReadOnly());
        }
    }
}
