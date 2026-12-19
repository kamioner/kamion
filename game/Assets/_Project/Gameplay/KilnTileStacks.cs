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
                // The earliest delivery below must pass every later-stop tile above it.
                // Walking upwards replaces deeper blockers with the first exposed one.
                int earliest = int.MaxValue;
                string target = null;
                string blocker = null;
                for (int n = stack.Count; n > 0; n--)
                {
                    Tile tile = stack[n - 1];
                    if (string.IsNullOrWhiteSpace(tile.Id) || !ids.Add(tile.Id) ||
                        tile.StopId == null || !order.TryGetValue(tile.StopId, out int stop))
                        throw new ArgumentException("Invalid tile ID, duplicate or unknown stop.", nameof(stacks));

                    if (stop > earliest)
                        blocker = tile.Id;
                    else if (stop < earliest)
                    {
                        // Keep any deeper conflict before considering an earlier target.
                        Consider();
                        earliest = stop;
                        target = tile.Id;
                        blocker = null;
                    }
                    else if (string.CompareOrdinal(tile.Id, target) < 0 && blocker == null)
                        target = tile.Id;
                }
                Consider();

                void Consider()
                {
                    if (blocker == null) return;
                    if (earliest < firstStop || (earliest == firstStop &&
                        string.CompareOrdinal(blocker, first.Value.BlockerId) < 0))
                    {
                        firstStop = earliest;
                        first = new Blockage(checked(s + 1), blocker, target);
                    }
                }
            }
            return (status, !first.HasValue, first);
        }
    }
}
