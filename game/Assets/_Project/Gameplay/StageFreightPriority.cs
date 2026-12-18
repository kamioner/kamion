using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightPriority
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int Slots;
            public readonly long Points;

            public Pallet(string id, int slots, long points)
            {
                Id = id;
                Slots = slots;
                Points = points;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, Empty, Loaded }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly int Slots;
            public readonly long Points;
            public readonly IReadOnlyList<string> Ids;

            internal Result(Status state, int slots = 0, long points = 0, string[] ids = null)
            {
                State = state;
                Slots = slots;
                Points = points;
                Ids = Array.AsReadOnly(ids ?? Array.Empty<string>());
            }
        }

        private sealed class Load
        {
            public readonly string Id;
            public readonly Load Tail;
            public readonly long Points;

            public Load(string id, Load tail, long points)
            {
                Id = id;
                Tail = tail;
                Points = points;
            }
        }

        public static Result Select(CargoFit.Feature? declared, int capacity, IReadOnlyList<Pallet> pallets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (capacity < 0 || pallets == null) return new Result(Status.InvalidData);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var items = new List<Pallet>();
            foreach (var item in pallets)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !seen.Add(item.Id) ||
                    item.Slots <= 0 || item.Points < 0)
                    return new Result(Status.InvalidData);
                if (item.Slots <= capacity && item.Points > 0) items.Add(item);
            }

            // For equal scores at the same occupancy, taking the new smallest ID wins.
            items.Sort((a, b) => string.CompareOrdinal(b.Id, a.Id));
            var loads = new Dictionary<int, Load> { [0] = new Load(null, null, 0) };
            foreach (var item in items)
            {
                // Snapshot reachable occupancies so each pallet is used at most once.
                foreach (var entry in new List<KeyValuePair<int, Load>>(loads))
                {
                    if (entry.Key > capacity - item.Slots) continue;
                    int slots = entry.Key + item.Slots;
                    if (entry.Value.Points > long.MaxValue - item.Points)
                        return new Result(Status.InvalidData);
                    long points = entry.Value.Points + item.Points;
                    if (!loads.TryGetValue(slots, out var current) || points >= current.Points)
                        loads[slots] = new Load(item.Id, entry.Value, points);
                }
            }

            int used = 0;
            Load best = loads[0];
            foreach (var entry in loads)
            {
                if (entry.Value.Points > best.Points ||
                    (entry.Value.Points == best.Points && entry.Key < used))
                {
                    used = entry.Key;
                    best = entry.Value;
                }
            }

            if (used == 0) return new Result(Status.Empty);
            var ids = new List<string>();
            for (var node = best; node.Id != null; node = node.Tail) ids.Add(node.Id);
            return new Result(Status.Loaded, used, best.Points, ids.ToArray());
        }
    }
}
