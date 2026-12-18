using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyDropOrder
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string StoreId;

            public Pallet(string id, string storeId)
            {
                Id = id;
                StoreId = storeId;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, Clear, MoveRequired }

        public readonly struct Result
        {
            public readonly Status Status;
            public readonly string StoreId;
            public readonly IReadOnlyList<string> BlockingIds;

            internal Result(Status status, string storeId = null, List<string> blockers = null)
            {
                Status = status;
                StoreId = storeId;
                BlockingIds = blockers == null ? Array.Empty<string>() : blockers.AsReadOnly();
            }
        }

        // Stops define unique destinations. A stop without cargo is a no-op.
        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Pallet> fromDoor,
            IReadOnlyList<string> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Unknown);

            var invalid = new Result(Status.InvalidData);
            if (fromDoor == null || stops == null || fromDoor.Count < 0 || stops.Count < 0)
                return invalid;

            var last = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string store in stops)
                if (string.IsNullOrWhiteSpace(store) || !last.TryAdd(store, -1))
                    return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < fromDoor.Count; i++)
            {
                Pallet pallet = fromDoor[i];
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                    string.IsNullOrWhiteSpace(pallet.StoreId) || !last.ContainsKey(pallet.StoreId))
                    return invalid;
                last[pallet.StoreId] = i;
            }

            // Until the first obstruction, every delivery removes a contiguous prefix.
            int door = 0;
            foreach (string store in stops)
            {
                int end = last[store];
                List<string> blockers = null;
                while (door <= end)
                {
                    Pallet pallet = fromDoor[door++];
                    if (pallet.StoreId == store) continue;
                    blockers ??= new List<string>();
                    blockers.Add(pallet.Id);
                }
                if (blockers == null) continue;
                blockers.Sort(StringComparer.Ordinal);
                return new Result(Status.MoveRequired, store, blockers);
            }
            return new Result(Status.Clear);
        }
    }
}
