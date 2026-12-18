using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightLane
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int StopIndex;

            public Pallet(string id, int stopIndex)
            {
                Id = id;
                StopIndex = stopIndex;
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

        public enum Outcome { Unknown, Incompatible, InvalidData, Clear, Blocked }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string LaneId;
            public readonly string BlockingId;
            public readonly string BlockedId;

            internal Result(Outcome status, string laneId = null, string blockingId = null, string blockedId = null)
            {
                Status = status;
                LaneId = laneId;
                BlockingId = blockingId;
                BlockedId = blockedId;
            }
        }

        // Stop indices start at zero. Empty lanes are valid. Across lanes compare
        // depth from the door first, then blocker ID. Report the first obstruction behind it.
        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Lane> lanes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(Outcome.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(Outcome.Incompatible);
            if (lanes == null) return new Result(Outcome.InvalidData);

            var laneIds = new HashSet<string>(StringComparer.Ordinal);
            var palletIds = new HashSet<string>(StringComparer.Ordinal);
            int bestDepth = int.MaxValue;
            Lane best = default;
            string blocker = null;
            foreach (var lane in lanes)
            {
                var pallets = lane.FromDoor;
                if (string.IsNullOrWhiteSpace(lane.Id) || !laneIds.Add(lane.Id) || pallets == null)
                    return new Result(Outcome.InvalidData);

                // Minimum stop strictly deeper in this lane, including non-adjacent pallets.
                int earliest = int.MaxValue;
                for (int i = pallets.Count - 1; i >= 0; --i)
                {
                    var p = pallets[i];
                    if (p.StopIndex < 0 || string.IsNullOrWhiteSpace(p.Id) || !palletIds.Add(p.Id))
                        return new Result(Outcome.InvalidData);

                    if (p.StopIndex > earliest &&
                        (i < bestDepth || (i == bestDepth && string.CompareOrdinal(p.Id, blocker) < 0)))
                    {
                        best = lane;
                        bestDepth = i;
                        blocker = p.Id;
                    }
                    earliest = Math.Min(earliest, p.StopIndex);
                }
            }

            if (blocker == null) return new Result(Outcome.Clear);
            var row = best.FromDoor;
            int stop = row[bestDepth].StopIndex;
            for (int i = bestDepth + 1; i < row.Count; ++i)
                if (row[i].StopIndex < stop)
                    return new Result(Outcome.Blocked, best.Id, blocker, row[i].Id);

            return new Result(Outcome.InvalidData);
        }
    }
}
