using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageTourLane
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Ready }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string TheatreId;

            public Pallet(string id, string theatreId)
            {
                Id = id;
                TheatreId = theatreId;
            }
        }

        public readonly struct Stop
        {
            public readonly string LaneId;
            public readonly IReadOnlyList<string> Blockers;

            internal Stop(string laneId, List<string> blockers)
            {
                LaneId = laneId;
                Blockers = blockers.AsReadOnly();
            }
        }

        // Each physical pallet occupies one position, ordered from the door inward.
        public static (Status Status, IReadOnlyList<Stop> Order) Plan(
            CargoFit.Feature? declared, string theatreId,
            IReadOnlyList<(string Id, IReadOnlyList<Pallet> Pallets)> lanes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, Array.Empty<Stop>());
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, Array.Empty<Stop>());
            if (string.IsNullOrWhiteSpace(theatreId) || lanes == null)
                return (Status.InvalidData, Array.Empty<Stop>());

            var laneIds = new HashSet<string>(StringComparer.Ordinal);
            var palletIds = new HashSet<string>(StringComparer.Ordinal);
            var order = new List<Stop>();
            foreach (var lane in lanes)
            {
                if (string.IsNullOrWhiteSpace(lane.Id) || !laneIds.Add(lane.Id) || lane.Pallets == null)
                    return (Status.InvalidData, Array.Empty<Stop>());

                int last = -1;
                for (int i = 0; i < lane.Pallets.Count; i++)
                {
                    var pallet = lane.Pallets[i];
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !palletIds.Add(pallet.Id) ||
                        string.IsNullOrWhiteSpace(pallet.TheatreId))
                        return (Status.InvalidData, Array.Empty<Stop>());
                    if (pallet.TheatreId == theatreId) last = i;
                }

                if (last < 0) continue;
                // Scan the shared prefix once, even when several deliveries need it.
                var blockers = new List<string>();
                for (int i = 0; i < last; i++)
                {
                    var pallet = lane.Pallets[i];
                    if (pallet.TheatreId != theatreId) blockers.Add(pallet.Id);
                }
                order.Add(new Stop(lane.Id, blockers));
            }

            if (order.Count == 0) return (Status.Infeasible, Array.Empty<Stop>());
            order.Sort((a, b) =>
            {
                int count = a.Blockers.Count.CompareTo(b.Blockers.Count);
                return count != 0 ? count : string.CompareOrdinal(a.LaneId, b.LaneId);
            });
            return (Status.Ready, order.AsReadOnly());
        }
    }
}
