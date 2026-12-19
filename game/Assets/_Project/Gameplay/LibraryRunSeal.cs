using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunSeal
    {
        public readonly struct Entry
        {
            public readonly string CrateId;
            public readonly string SealId;

            public Entry(string crateId, string sealId)
            {
                CrateId = crateId;
                SealId = sealId;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<string> Matched { get; }
            public IReadOnlyList<string> Tampered { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }

            internal Report(List<string> matched, List<string> tampered,
                List<string> missing, List<string> foreign)
            {
                Matched = matched.AsReadOnly();
                Tampered = tampered.AsReadOnly();
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
            }
        }

        // Readings are events. Missing crates have no event, so use ordinal ID order.
        public static (CargoFit.Verdict Status, Report Result) Compare(
            CargoFit.Feature? declared, IReadOnlyList<Entry> manifest, IReadOnlyList<Entry> readings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (readings == null) throw new ArgumentNullException(nameof(readings));

            var expected = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in manifest)
            {
                Validate(entry, nameof(manifest));
                if (!expected.TryAdd(entry.CrateId, entry.SealId))
                    throw new ArgumentException("Duplicate crate ID.", nameof(manifest));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var matched = new List<string>();
            var tampered = new List<string>();
            var foreign = new List<string>();
            foreach (var entry in readings)
            {
                Validate(entry, nameof(readings));
                string id = entry.CrateId;
                if (!seen.Add(id))
                    throw new ArgumentException("Duplicate crate ID.", nameof(readings));

                if (!expected.TryGetValue(id, out string seal))
                    foreign.Add(id);
                else if (string.Equals(seal, entry.SealId, StringComparison.Ordinal))
                    matched.Add(id);
                else
                    tampered.Add(id);
            }

            var missing = new List<string>();
            foreach (string id in expected.Keys)
                if (!seen.Contains(id)) missing.Add(id);
            missing.Sort(StringComparer.Ordinal);
            return (fit.Status, new Report(matched, tampered, missing, foreign));
        }

        private static void Validate(Entry entry, string parameter)
        {
            if (string.IsNullOrWhiteSpace(entry.CrateId) || string.IsNullOrWhiteSpace(entry.SealId))
                throw new ArgumentException("Crate and seal IDs are required.", parameter);
        }
    }
}
