using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragSetTrace
    {
        public enum ScanKind { Returned, Duplicate, UnknownId }

        public readonly struct Entry
        {
            public readonly string SetId;
            public readonly string HallId;
            public readonly string OwnerId;
            public readonly ScanKind Kind;
            public bool ForeignHall => OwnerId != null && OwnerId != HallId;

            internal Entry(string setId, string hallId, string ownerId, ScanKind kind)
            {
                SetId = setId;
                HallId = hallId;
                OwnerId = ownerId;
                Kind = kind;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Entry> Events { get; }
            public IReadOnlyList<(string SetId, string OwnerId)> Missing { get; }
            public int ReturnedCount { get; }
            public bool Complete => Missing.Count == 0;

            internal Report(Entry[] events, List<(string, string)> missing, int returned)
            {
                Events = Array.AsReadOnly(events);
                Missing = missing.AsReadOnly();
                ReturnedCount = returned;
            }
        }

        // One manifest row per set. Scanning halls need not own any sets.
        // Invalid rows throw. Valid but incomplete returns retain the full audit trail.
        public static (CargoFit.Verdict Status, Report Plan) Compare(
            CargoFit.Feature? declared,
            (string SetId, string OwnerId)[] manifest,
            (string SetId, string HallId)[] scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var row in manifest)
            {
                ValidateIds(row.SetId, row.OwnerId, nameof(manifest));
                if (!owners.TryAdd(row.SetId, row.OwnerId))
                    throw new ArgumentException("Repeated set ID.", nameof(manifest));
            }

            var returned = new HashSet<string>(StringComparer.Ordinal);
            var events = new Entry[scans.Length];
            for (int i = 0; i < scans.Length; i++)
            {
                var scan = scans[i];
                ValidateIds(scan.SetId, scan.HallId, nameof(scans));
                ScanKind kind;
                if (!owners.TryGetValue(scan.SetId, out var owner))
                    kind = ScanKind.UnknownId;
                else
                    kind = returned.Add(scan.SetId) ? ScanKind.Returned : ScanKind.Duplicate;
                events[i] = new Entry(scan.SetId, scan.HallId, owner, kind);
            }

            var missing = new List<(string SetId, string OwnerId)>();
            foreach (var row in manifest)
                if (!returned.Contains(row.SetId)) missing.Add(row);
            missing.Sort((x, y) => string.CompareOrdinal(x.SetId, y.SetId));
            return (status, new Report(events, missing, returned.Count));
        }

        private static void ValidateIds(string set, string hall, string parameter)
        {
            if (string.IsNullOrWhiteSpace(set) || string.IsNullOrWhiteSpace(hall))
                throw new ArgumentException("Set and hall IDs are required.", parameter);
        }
    }
}
