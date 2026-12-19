using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingSetterReceipt
    {
        public enum ScanKind { Accepted, Foreign, Repeated }

        public sealed class Report
        {
            public string HallId { get; }
            public IReadOnlyList<(string Serial, ScanKind Kind)> Events { get; }
            public IReadOnlyList<string> Missing { get; }
            public int AcceptedCount { get; }

            internal Report(string hallId, (string, ScanKind)[] events, SortedSet<string> missing,
                int acceptedCount)
            {
                HallId = hallId;
                Events = Array.AsReadOnly(events);
                Missing = new List<string>(missing).AsReadOnly();
                AcceptedCount = acceptedCount;
            }
        }

        // One manifest per hall. Serial IDs are exact, case-sensitive strings.
        public static (CargoFit.Verdict Status, Report Result) Check(CargoFit.Feature? declared,
            string hallId, IReadOnlyList<string> manifest, IReadOnlyList<string> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (string.IsNullOrWhiteSpace(hallId))
                throw new ArgumentException("Hall ID required.", nameof(hallId));
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));
            if (manifest.Count == 0)
                throw new ArgumentException("Empty manifest.", nameof(manifest));

            var missing = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string serial in manifest)
                if (string.IsNullOrWhiteSpace(serial) || !missing.Add(serial))
                    throw new ArgumentException("Blank or duplicate serial.", nameof(manifest));

            int expected = missing.Count;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var events = new (string Serial, ScanKind Kind)[scans.Count];
            for (int i = 0; i < events.Length; i++)
            {
                string serial = scans[i];
                if (string.IsNullOrWhiteSpace(serial))
                    throw new ArgumentException($"Blank scan at index {i}.", nameof(scans));

                ScanKind kind;
                if (!seen.Add(serial)) kind = ScanKind.Repeated;
                else if (missing.Remove(serial)) kind = ScanKind.Accepted;
                else kind = ScanKind.Foreign;
                events[i] = (serial, kind);
            }

            return (fit.Status, new Report(hallId, events, missing, expected - missing.Count));
        }
    }
}
