using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CrateScanAudit
    {
        public enum Error { None, InvalidManifest, InvalidScans }

        // Matched is absent when the audit was blocked or input was invalid.
        public static (CargoFit.Verdict Fit, Error Problem, int? Matched,
            IReadOnlyList<string> Missing, IReadOnlyList<string> Foreign,
            IReadOnlyList<string> Repeated) Compare(
            CargoFit.Feature? declared, string[] manifest, string[] scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<string>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Error.None, null, empty, empty, empty);

            if (manifest == null || manifest.Length == 0)
                return (fit, Error.InvalidManifest, null, empty, empty, empty);

            var missing = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var id in manifest)
                if (string.IsNullOrWhiteSpace(id) || !missing.Add(id))
                    return (fit, Error.InvalidManifest, null, empty, empty, empty);

            if (scans == null)
                return (fit, Error.InvalidScans, null, empty, empty, empty);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var foreign = new SortedSet<string>(StringComparer.Ordinal);
            var repeated = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var id in scans)
            {
                if (string.IsNullOrWhiteSpace(id))
                    return (fit, Error.InvalidScans, null, empty, empty, empty);

                if (!seen.Add(id))
                    repeated.Add(id);
                else if (!missing.Remove(id))
                    foreign.Add(id);
            }

            // Only unique manifest entries can be removed, so the difference fits Int32.
            return (fit, Error.None, checked(manifest.Length - missing.Count),
                Snapshot(missing), Snapshot(foreign), Snapshot(repeated));
        }

        private static IReadOnlyList<string> Snapshot(SortedSet<string> ids)
            => new List<string>(ids).AsReadOnly();
    }
}
