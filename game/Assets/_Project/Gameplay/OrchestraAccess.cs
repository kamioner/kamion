using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraAccess
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string HallId;

            public Pallet(string id, string hallId)
            {
                Id = id;
                HallId = hallId;
            }
        }

        public readonly struct Lane
        {
            public readonly string Id;
            public readonly IReadOnlyList<Pallet> FromDoor;

            public Lane(string id, IReadOnlyList<Pallet> fromDoor)
            {
                Id = id;
                FromDoor = fromDoor;
            }
        }

        public sealed class Blockage
        {
            public string LaneId { get; }
            public IReadOnlyList<string> PalletIds { get; }

            internal Blockage(string laneId, List<string> ids)
            {
                LaneId = laneId;
                PalletIds = ids.AsReadOnly();
            }
        }

        public sealed class Plan
        {
            public string FirstBlockedHallId { get; }
            public IReadOnlyList<Blockage> Blockages { get; }

            internal Plan(string hallId, List<Blockage> blockages)
            {
                FirstBlockedHallId = hallId;
                Blockages = blockages.AsReadOnly();
            }
        }

        // Invalid compatible manifests throw. A clear plan has no blocked hall.
        public static (CargoFit.Verdict Status, Plan Plan) Check(CargoFit.Feature? declared,
            IReadOnlyList<string> halls, IReadOnlyList<Lane> lanes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (halls == null) throw new ArgumentNullException(nameof(halls));
            if (lanes == null) throw new ArgumentNullException(nameof(lanes));

            var order = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < halls.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(halls[i]) || !order.TryAdd(halls[i], i))
                    throw new ArgumentException("Missing or duplicate hall ID.", nameof(halls));
            }

            var laneIds = new HashSet<string>(StringComparer.Ordinal);
            var palletIds = new HashSet<string>(StringComparer.Ordinal);
            int first = halls.Count;
            foreach (var lane in lanes)
            {
                if (string.IsNullOrWhiteSpace(lane.Id) || !laneIds.Add(lane.Id) || lane.FromDoor == null)
                    throw new ArgumentException("Invalid or duplicate lane.", nameof(lanes));

                // A later stop closer to the door blocks this pallet, even after earlier stops unload.
                int latest = -1;
                foreach (var pallet in lane.FromDoor)
                {
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !palletIds.Add(pallet.Id) ||
                        string.IsNullOrWhiteSpace(pallet.HallId) || !order.TryGetValue(pallet.HallId, out int stop))
                        throw new ArgumentException("Invalid or duplicate pallet or unknown hall.", nameof(lanes));
                    if (stop < latest) first = Math.Min(first, stop);
                    latest = Math.Max(latest, stop);
                }
            }

            var blocked = new List<Blockage>();
            if (first == halls.Count) return (fit.Status, new Plan(null, blocked));
            foreach (var lane in lanes)
            {
                var pallets = lane.FromDoor;
                int last = pallets.Count - 1;
                while (last >= 0 && pallets[last].HallId != halls[first]) last--;

                var ids = new List<string>();
                for (int i = 0; i < last; i++)
                    if (order[pallets[i].HallId] > first) ids.Add(pallets[i].Id);
                if (ids.Count > 0) blocked.Add(new Blockage(lane.Id, ids));
            }
            blocked.Sort((a, b) => string.CompareOrdinal(a.LaneId, b.LaneId));
            return (fit.Status, new Plan(halls[first], blocked));
        }
    }
}
