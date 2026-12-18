using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandBayAccess
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int Stop;

            public Pallet(string id, int stop) => (Id, Stop) = (id, stop);
        }

        public readonly struct Lane
        {
            public readonly string Id;
            public readonly IReadOnlyList<Pallet> FromDoor;

            public Lane(string id, params Pallet[] fromDoor) => (Id, FromDoor) = (id, fromDoor);
        }

        public readonly struct Block
        {
            public readonly string LaneId;
            public readonly Pallet Blocker;
            public readonly Pallet Blocked;

            internal Block(string laneId, Pallet blocker, Pallet blocked) =>
                (LaneId, Blocker, Blocked) = (laneId, blocker, blocked);
        }

        // Null means no operation. An empty list means all lanes are accessible.
        public static (CargoFit.Verdict Status, IReadOnlyList<Block> Blocks) Check(
            CargoFit.Feature? declared, IReadOnlyList<Lane> lanes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (lanes == null) throw new ArgumentNullException(nameof(lanes));
            var laneIds = new HashSet<string>(StringComparer.Ordinal);
            var palletIds = new HashSet<string>(StringComparer.Ordinal);
            var blocks = new List<Block>();
            foreach (var lane in lanes)
            {
                var row = lane.FromDoor;
                if (string.IsNullOrWhiteSpace(lane.Id) || !laneIds.Add(lane.Id) || row == null)
                    throw new ArgumentException("Invalid or duplicate lane.", nameof(lanes));

                // The minimum behind each position identifies every blocker.
                // Scanning backwards leaves the one closest to the door.
                int minimum = int.MaxValue;
                int first = -1;
                for (int i = row.Count - 1; i >= 0; --i)
                {
                    var pallet = row[i];
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !palletIds.Add(pallet.Id))
                        throw new ArgumentException("Missing or duplicate pallet ID.", nameof(lanes));
                    if (pallet.Stop < 1)
                        throw new ArgumentOutOfRangeException(nameof(lanes), "Stops start at one.");

                    if (pallet.Stop > minimum) first = i;
                    else minimum = pallet.Stop;
                }

                if (first < 0) continue;
                for (int j = first + 1; j < row.Count; ++j)
                {
                    if (row[j].Stop >= row[first].Stop) continue;
                    blocks.Add(new Block(lane.Id, row[first], row[j]));
                    break;
                }
            }
            return (fit.Status, blocks.AsReadOnly());
        }
    }
}
