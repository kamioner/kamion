using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkStops
    {
        public enum Status { InvalidData, Unknown, Incompatible, Blocked, Ready }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string StopId;

            public Pallet(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        public readonly struct Stack
        {
            public readonly string Id;
            public readonly IReadOnlyList<Pallet> TopFirst;

            public Stack(string id, params Pallet[] topFirst)
            {
                Id = id;
                TopFirst = topFirst;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<string> Sequence { get; }
            public string BlockedId { get; }
            public string ObstacleId { get; }

            internal Result(Status state, IReadOnlyList<string> sequence = null,
                string blockedId = null, string obstacleId = null)
            {
                State = state;
                Sequence = sequence ?? Array.Empty<string>();
                BlockedId = blockedId;
                ObstacleId = obstacleId;
            }
        }

        private sealed class Stop
        {
            public int Remaining;
            public readonly SortedSet<string> Available = new SortedSet<string>(StringComparer.Ordinal);
        }

        // Unique stop IDs in route order. Empty stacks and stops without deliveries are allowed.
        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<string> route,
            IReadOnlyList<Stack> stacks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);

            var invalid = new Result(Status.InvalidData);
            if (route == null || route.Count <= 0 || stacks == null || stacks.Count <= 0)
                return invalid;

            var stops = new Dictionary<string, Stop>(StringComparer.Ordinal);
            foreach (string id in route)
            {
                if (string.IsNullOrWhiteSpace(id) || stops.ContainsKey(id)) return invalid;
                stops.Add(id, new Stop());
            }

            var stackIds = new HashSet<string>(StringComparer.Ordinal);
            var positions = new Dictionary<string, (int stack, int depth)>(StringComparer.Ordinal);
            var tops = new int[stacks.Count];
            int total = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                var stack = stacks[i];
                var items = stack.TopFirst;
                if (string.IsNullOrWhiteSpace(stack.Id) || !stackIds.Add(stack.Id) ||
                    items == null || items.Count > int.MaxValue - total) return invalid;
                total += items.Count;
                for (int j = 0; j < items.Count; j++)
                {
                    var item = items[j];
                    if (string.IsNullOrWhiteSpace(item.Id) || positions.ContainsKey(item.Id) ||
                        string.IsNullOrWhiteSpace(item.StopId) ||
                        !stops.TryGetValue(item.StopId, out var stop)) return invalid;

                    positions.Add(item.Id, (i, j));
                    stop.Remaining++;
                    if (j == 0) stop.Available.Add(item.Id);
                }
            }
            if (total == 0) return invalid;

            var sequence = new List<string>(total);
            foreach (string id in route)
            {
                var stop = stops[id];
                while (stop.Available.Count > 0)
                {
                    string next = stop.Available.Min;
                    stop.Available.Remove(next);
                    stop.Remaining--;
                    sequence.Add(next);
                    int i = positions[next].stack;
                    var items = stacks[i].TopFirst;
                    int depth = ++tops[i];
                    if (depth < items.Count)
                    {
                        var exposed = items[depth];
                        stops[exposed.StopId].Available.Add(exposed.Id);
                    }
                }

                if (stop.Remaining == 0) continue;

                // Only on failure: choose the ordinal-first undelivered ID at this stop.
                string blocked = null;
                string obstacle = null;
                foreach (var pair in positions)
                {
                    var (i, depth) = pair.Value;
                    var items = stacks[i].TopFirst;
                    if (depth < tops[i] || items[depth].StopId != id) continue;
                    if (blocked != null && string.CompareOrdinal(pair.Key, blocked) >= 0) continue;
                    blocked = pair.Key;
                    obstacle = items[tops[i]].Id;
                }
                return new Result(Status.Blocked, blockedId: blocked, obstacleId: obstacle);
            }
            return new Result(Status.Ready, sequence.AsReadOnly());
        }
    }
}
