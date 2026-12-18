using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoReturns
    {
        public readonly struct Entry
        {
            public readonly string ContainerId;
            public readonly string StoreId;

            public Entry(string containerId, string storeId)
            {
                ContainerId = containerId;
                StoreId = storeId;
            }
        }

        public enum Outcome { Blocked, InvalidData, Reconciled }
        public enum Kind { Returned, OtherStore, Foreign, Duplicate }

        public readonly struct Finding
        {
            public readonly Entry Scan;
            public readonly string IssuingStoreId; // null for an unlisted container
            public readonly Kind Classification;

            internal Finding(Entry scan, string issuingStoreId, Kind classification)
            {
                Scan = scan;
                IssuingStoreId = issuingStoreId;
                Classification = classification;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public IReadOnlyList<Finding> Scans { get; }
            public IReadOnlyList<Entry> Missing { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                Finding[] scans = null, List<Entry> missing = null)
            {
                Fit = fit;
                Status = status;
                Scans = Array.AsReadOnly(scans ?? Array.Empty<Finding>());
                Missing = missing?.AsReadOnly() ?? (IReadOnlyList<Entry>)Array.Empty<Entry>();
            }
        }

        // Scan order is authoritative. A return anywhere closes the physical
        // outstanding item, even if the collection point differs from the issuer.
        public static Result Reconcile(CargoFit.Feature? declared, Entry[] issued, Entry[] scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, Outcome.Blocked);

            if (issued == null || scans == null)
                return new Result(fit.Status, Outcome.InvalidData);

            var stores = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in issued)
                if (!Valid(item) || !stores.TryAdd(item.ContainerId, item.StoreId))
                    return new Result(fit.Status, Outcome.InvalidData);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var findings = new Finding[scans.Length];
            for (int i = 0; i < scans.Length; i++)
            {
                var scan = scans[i];
                if (!Valid(scan))
                    return new Result(fit.Status, Outcome.InvalidData);

                stores.TryGetValue(scan.ContainerId, out var issuer);
                var kind = !seen.Add(scan.ContainerId) ? Kind.Duplicate
                    : issuer == null ? Kind.Foreign
                    : issuer == scan.StoreId ? Kind.Returned : Kind.OtherStore;
                findings[i] = new Finding(scan, issuer, kind);
            }

            var missing = new List<Entry>();
            foreach (var item in issued)
                if (!seen.Contains(item.ContainerId))
                    missing.Add(item);

            missing.Sort((a, b) =>
            {
                int store = string.CompareOrdinal(a.StoreId, b.StoreId);
                return store != 0 ? store : string.CompareOrdinal(a.ContainerId, b.ContainerId);
            });
            return new Result(fit.Status, Outcome.Reconciled, findings, missing);
        }

        private static bool Valid(Entry entry) => ValidId(entry.ContainerId) && ValidId(entry.StoreId);

        private static bool ValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim()) return false;
            foreach (char c in id)
                if (char.IsControl(c)) return false;
            return true;
        }
    }
}
