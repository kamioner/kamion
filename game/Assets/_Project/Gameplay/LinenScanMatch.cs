using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenScanMatch
    {
        public sealed class Report
        {
            public int MatchedCount { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Repeated { get; }

            internal Report(int matchedCount, SortedSet<string> missing,
                SortedSet<string> foreign, SortedSet<string> repeated)
            {
                MatchedCount = matchedCount;
                Missing = new List<string>(missing).AsReadOnly();
                Foreign = new List<string>(foreign).AsReadOnly();
                Repeated = new List<string>(repeated).AsReadOnly();
            }
        }

        // One destination per call. A blocked course has no report.
        // Invalid data throws only after pallet compatibility is confirmed.
        public static (CargoFit.Verdict Status, Report Details) Compare(
            CargoFit.Feature? declared, IReadOnlyList<string> manifest, IReadOnlyList<string> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var missing = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in manifest)
            {
                if (string.IsNullOrWhiteSpace(id) || !missing.Add(id))
                    throw new ArgumentException("Expected unique nonblank package IDs.", nameof(manifest));
            }

            int expected = missing.Count;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var foreign = new SortedSet<string>(StringComparer.Ordinal);
            var repeated = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in scans)
            {
                if (string.IsNullOrWhiteSpace(id))
                    throw new ArgumentException("Expected a nonblank package ID.", nameof(scans));

                if (!seen.Add(id)) repeated.Add(id);
                else if (!missing.Remove(id)) foreign.Add(id);
            }

            // Only first scans remove entries, so the difference is in [0, expected].
            return (status, new Report(expected - missing.Count, missing, foreign, repeated));
        }
    }
}
