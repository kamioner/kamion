using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaInventory
    {
        public sealed class Manifest
        {
            public string KitId { get; }
            public IReadOnlyList<string> Serials { get; }

            public Manifest(string kitId, IReadOnlyList<string> serials)
            {
                KitId = kitId;
                Serials = serials;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<string> CompleteKits { get; }
            public IReadOnlyList<Manifest> MissingByKit { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Repeated { get; }

            internal Report(List<string> complete, List<Manifest> missing,
                List<string> foreign, List<string> repeated)
            {
                CompleteKits = complete.AsReadOnly();
                MissingByKit = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Repeated = repeated.AsReadOnly();
            }
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty ID without surrounding whitespace.", parameter);
        }

        // CargoFit gates the operation. Invalid inventory data raises ArgumentException.
        public static (CargoFit.Verdict Status, Report Result) Reconcile(
            CargoFit.Feature? declared, IReadOnlyList<Manifest> manifests, IReadOnlyList<string> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (manifests == null) throw new ArgumentNullException(nameof(manifests));
            if (scans == null) throw new ArgumentNullException(nameof(scans));
            if (manifests.Count == 0) throw new ArgumentException("No kits.", nameof(manifests));

            var kits = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            var expected = new HashSet<string>(StringComparer.Ordinal);
            foreach (var kit in manifests)
            {
                if (kit?.Serials == null || kit.Serials.Count == 0)
                    throw new ArgumentException("Missing kit or contents.", nameof(manifests));
                ValidateId(kit.KitId, nameof(manifests));
                if (kits.ContainsKey(kit.KitId))
                    throw new ArgumentException("Duplicate kit ID.", nameof(manifests));

                var serials = new List<string>();
                foreach (var serial in kit.Serials)
                {
                    ValidateId(serial, nameof(manifests));
                    if (!expected.Add(serial))
                        throw new ArgumentException("Serial defined more than once.", nameof(manifests));
                    serials.Add(serial);
                }
                kits.Add(kit.KitId, serials);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var foreign = new List<string>();
            var repeated = new List<string>();
            foreach (var serial in scans)
            {
                ValidateId(serial, nameof(scans));
                // First unknown occurrence is foreign. Every later occurrence is a repeat.
                if (!seen.Add(serial)) repeated.Add(serial);
                else if (!expected.Contains(serial)) foreign.Add(serial);
            }

            var complete = new List<string>();
            var missing = new List<Manifest>();
            foreach (var kit in kits)
            {
                var absent = kit.Value;
                absent.RemoveAll(seen.Contains);
                if (absent.Count == 0) complete.Add(kit.Key);
                else
                {
                    absent.Sort(StringComparer.Ordinal);
                    missing.Add(new Manifest(kit.Key, absent.AsReadOnly()));
                }
            }
            return (fit.Status, new Report(complete, missing, foreign, repeated));
        }
    }
}
