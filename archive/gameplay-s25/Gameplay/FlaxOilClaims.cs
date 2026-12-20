using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FlaxOilClaims
    {
        public readonly struct StoreManifest
        {
            public readonly string StoreId;
            public readonly IReadOnlyList<string> CartonIds;

            public StoreManifest(string storeId, IReadOnlyList<string> cartonIds)
            {
                StoreId = storeId;
                CartonIds = cartonIds;
            }
        }

        public readonly struct StoreResult
        {
            public readonly string StoreId;
            public readonly int Good;
            public readonly int Damaged;

            internal StoreResult(string storeId, int total, int damaged)
            {
                StoreId = storeId;
                Good = checked(total - damaged);
                Damaged = damaged;
            }
        }

        // Only compatible trips have results. Each store and carton is defined once.
        public static (CargoFit.Verdict Status, IReadOnlyList<StoreResult> Stores) Reconcile(
            CargoFit.Feature? declared, IReadOnlyList<StoreManifest> manifest,
            IEnumerable<string> damagedScans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (damagedScans == null) throw new ArgumentNullException(nameof(damagedScans));

            var totals = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var store in manifest)
            {
                ValidateId(store.StoreId, nameof(manifest));
                if (store.CartonIds == null)
                    throw new ArgumentException("Missing carton list for " + store.StoreId, nameof(manifest));
                totals.Add(store.StoreId, store.CartonIds.Count);
                foreach (string carton in store.CartonIds)
                {
                    ValidateId(carton, nameof(manifest));
                    owners.Add(carton, store.StoreId);
                }
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var losses = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string carton in damagedScans)
            {
                ValidateId(carton, nameof(damagedScans));
                if (!owners.TryGetValue(carton, out string storeId))
                    throw new ArgumentException("Unknown carton: " + carton, nameof(damagedScans));
                if (!seen.Add(carton)) continue;

                losses.TryGetValue(storeId, out int damaged);
                losses[storeId] = checked(damaged + 1);
            }

            var results = new List<StoreResult>(totals.Count);
            foreach (var store in totals)
            {
                losses.TryGetValue(store.Key, out int damaged);
                results.Add(new StoreResult(store.Key, store.Value, damaged));
            }
            return (status, results.AsReadOnly());
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Trim() != id)
                throw new ArgumentException("Expected a nonblank, trimmed ID.", parameter);
        }
    }
}
