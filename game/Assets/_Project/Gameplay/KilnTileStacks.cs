using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileStacks
    {
        public readonly struct Tile
        {
            public readonly string Id;
            public readonly string StopId;

            public Tile(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        public readonly struct Blockage
        {
            public readonly int StackNumber;
            public readonly string BlockerId;
            public readonly string BlockedId;

            internal Blockage(int stackNumber, string blockerId, string blockedId)
            {
                StackNumber = stackNumber;
                BlockerId = blockerId;
                BlockedId = blockedId;
            }
        }

        // Null Feasible means no evaluation. Malformed manifests throw ArgumentException.
        // Stacks are numbered from 1 in input order, tiles from top to bottom.
        public static (CargoFit.Verdict Status, bool? Feasible, Blockage? Blockage) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> stops,
            IReadOnlyList<IReadOnlyList<Tile>> stacks)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null, null);

            if (stops == null) throw new ArgumentNullException(nameof(stops));
            if (stacks == null) throw new ArgumentNullException(nameof(stacks));

            var order = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < stops.Count; i++)
            {
                string id = stops[i];
                if (string.IsNullOrWhiteSpace(id) || order.ContainsKey(id))
                    throw new ArgumentException("Expected unique nonblank stop IDs.", nameof(stops));
                order.Add(id, i);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Blockage? first = null;
            int firstStop = int.MaxValue;
            for (int s = 0; s < stacks.Count; s++)
            {
                var stack = stacks[s] ?? throw new ArgumentException("Missing stack.", nameof(stacks));
                // A tile is blocked iff a later delivery lies above it.
                int latestAbove = -1;
                int earliestBlocked = int.MaxValue;
                string target = null;
                for (int i = 0; i < stack.Count; i++)
                {
                    Tile tile = stack[i];
                    if (string.IsNullOrWhiteSpace(tile.Id) || !ids.Add(tile.Id) ||
                        tile.StopId == null || !order.TryGetValue(tile.StopId, out int stop))
                        throw new ArgumentException("Expected unique tile IDs and known stops.", nameof(stacks));

                    if (stop < latestAbove && (stop < earliestBlocked ||
                        (stop == earliestBlocked && string.CompareOrdinal(tile.Id, target) < 0)))
                    {
                        earliestBlocked = stop;
                        target = tile.Id;
                    }
                    latestAbove = Math.Max(latestAbove, stop);
                }

                if (target == null || earliestBlocked > firstStop) continue;
                // Skip accessible tiles, including peers for the same stop.
                for (int i = 0; i < stack.Count; i++)
                {
                    Tile tile = stack[i];
                    if (order[tile.StopId] <= earliestBlocked) continue;
                    if (earliestBlocked < firstStop ||
                        string.CompareOrdinal(tile.Id, first.Value.BlockerId) < 0)
                    {
                        firstStop = earliestBlocked;
                        first = new Blockage(checked(s + 1), tile.Id, target);
                    }
                    break;
                }
            }
            return (status, !first.HasValue, first);
        }
    }
}
