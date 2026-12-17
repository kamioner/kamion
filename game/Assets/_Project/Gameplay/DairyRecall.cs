using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyRecall
    {
        public enum Status { Unknown, Incompatible, InvalidInput, BatchNotFound, Success }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyDictionary<string, IReadOnlyList<string>> ByStore { get; }
            public IReadOnlyList<string> OnTruck { get; }

            internal Result(Status state,
                SortedDictionary<string, IReadOnlyList<string>> byStore = null,
                IReadOnlyList<string> onTruck = null)
            {
                State = state;
                ByStore = byStore ?? new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
                OnTruck = onTruck ?? Array.Empty<string>();
            }
        }

        // Pallet IDs are unique across the entire manifest, including unrelated batches.
        public static Result Trace(string batchId,
            IReadOnlyList<(string PalletId, string BatchId)> manifest,
            IReadOnlyList<(string PalletId, string StoreId)> deliveries,
            CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (string.IsNullOrWhiteSpace(batchId) || manifest == null || deliveries == null ||
                deliveries.Count > manifest.Count)
                return new Result(Status.InvalidInput);

            var pallets = new HashSet<string>(StringComparer.Ordinal);
            var recalled = new List<string>();
            foreach (var item in manifest)
            {
                if (string.IsNullOrWhiteSpace(item.PalletId) || string.IsNullOrWhiteSpace(item.BatchId) ||
                    !pallets.Add(item.PalletId))
                    return new Result(Status.InvalidInput);
                if (item.BatchId == batchId) recalled.Add(item.PalletId);
            }

            var destinations = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var delivery in deliveries)
            {
                if (string.IsNullOrWhiteSpace(delivery.StoreId) || !pallets.Remove(delivery.PalletId))
                    return new Result(Status.InvalidInput);
                destinations.Add(delivery.PalletId, delivery.StoreId);
            }

            if (recalled.Count == 0) return new Result(Status.BatchNotFound);

            recalled.Sort(StringComparer.Ordinal);
            var groups = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var onTruck = new List<string>();
            foreach (string id in recalled)
            {
                if (!destinations.TryGetValue(id, out string store))
                {
                    onTruck.Add(id);
                    continue;
                }
                if (!groups.TryGetValue(store, out var ids))
                    groups.Add(store, ids = new List<string>());
                ids.Add(id);
            }

            var byStore = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            foreach (var group in groups) byStore.Add(group.Key, group.Value.AsReadOnly());
            return new Result(Status.Success, byStore, onTruck.AsReadOnly());
        }
    }
}
