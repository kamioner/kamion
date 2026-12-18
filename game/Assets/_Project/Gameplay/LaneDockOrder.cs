using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneDockOrder
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string LaneId;
            public readonly string StopId;

            public Pallet(string id, string laneId, string stopId)
            {
                Id = id;
                LaneId = laneId;
                StopId = stopId;
            }
        }

        public readonly struct Blockage
        {
            public readonly string LaneId;
            public readonly string PalletId;
            public readonly IReadOnlyList<string> BlockerIds;

            internal Blockage(Pallet pallet, List<string> blockers)
            {
                LaneId = pallet.LaneId;
                PalletId = pallet.Id;
                BlockerIds = blockers.AsReadOnly();
            }
        }

        // Stops are in delivery order. Pallets may interleave lanes, rear doors first in each.
        // Null means no assessment, empty means accessible. Invalid manifests throw ArgumentException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Blockage> Blockages) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> stops, IReadOnlyList<Pallet> pallets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (stops == null) throw new ArgumentNullException(nameof(stops));
            if (pallets == null) throw new ArgumentNullException(nameof(pallets));

            var order = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < stops.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(stops[i]) || !order.TryAdd(stops[i], i))
                    throw new ArgumentException("Missing or duplicate stop ID.", nameof(stops));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var lanes = new SortedDictionary<string, List<Pallet>>(StringComparer.Ordinal);
            foreach (var pallet in pallets)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Missing or duplicate pallet ID.", nameof(pallets));
                if (string.IsNullOrWhiteSpace(pallet.LaneId))
                    throw new ArgumentException("Missing lane ID.", nameof(pallets));
                if (string.IsNullOrWhiteSpace(pallet.StopId) || !order.ContainsKey(pallet.StopId))
                    throw new ArgumentException("Missing or unknown stop ID.", nameof(pallets));

                if (!lanes.TryGetValue(pallet.LaneId, out var lane))
                    lanes.Add(pallet.LaneId, lane = new List<Pallet>());
                lane.Add(pallet);
            }

            var result = new List<Blockage>();
            foreach (var lane in lanes.Values)
            {
                // Before the first descent the prefix is sorted, so blockers form a suffix.
                for (int i = 1; i < lane.Count; i++)
                {
                    int stop = order[lane[i].StopId];
                    if (order[lane[i - 1].StopId] <= stop) continue;

                    int first = i - 1;
                    while (first > 0 && order[lane[first - 1].StopId] > stop) first--;
                    var blockers = new List<string>(i - first);
                    for (int j = first; j < i; j++) blockers.Add(lane[j].Id);
                    result.Add(new Blockage(lane[i], blockers));
                    break;
                }
            }
            return (fit.Status, result.AsReadOnly());
        }
    }
}
