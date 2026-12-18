using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtSeal
    {
        public enum Status { Match, MissingScan, ForeignSeal, OtherCrateSeal }
        public enum Error { None, InvalidManifest, InvalidScan, ConflictingScans }

        public readonly struct Entry
        {
            public readonly string CrateId;
            public readonly string SealId;

            public Entry(string crateId, string sealId)
            {
                CrateId = crateId;
                SealId = sealId;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(CrateId) &&
                                   !string.IsNullOrWhiteSpace(SealId);
        }

        public sealed class Report
        {
            public IReadOnlyList<(Entry Expected, string ObservedSeal, Status Status)> Checks { get; }
            public IReadOnlyList<Entry> ExtraCrates { get; }
            public int Mismatches { get; }

            internal Report(List<(Entry, string, Status)> checks, List<Entry> extras, int mismatches)
            {
                Checks = checks.AsReadOnly();
                ExtraCrates = extras.AsReadOnly();
                Mismatches = mismatches;
            }
        }

        // Checks follow the manifest. Extra crates follow their first scan.
        public static (CargoFit.Verdict Fit, Error Error, Report Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Entry> manifest, IReadOnlyList<Entry> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Error.None, null);
            if (manifest == null || manifest.Count == 0) return (fit, Error.InvalidManifest, null);

            var crates = new HashSet<string>(StringComparer.Ordinal);
            var seals = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in manifest)
                if (!entry.Valid || !crates.Add(entry.CrateId) || !seals.Add(entry.SealId))
                    return (fit, Error.InvalidManifest, null);

            if (scans == null) return (fit, Error.InvalidScan, null);
            var observed = new Dictionary<string, string>(StringComparer.Ordinal);
            var extras = new List<Entry>();
            foreach (var scan in scans)
            {
                if (!scan.Valid) return (fit, Error.InvalidScan, null);
                if (observed.TryGetValue(scan.CrateId, out var previous))
                {
                    if (previous != scan.SealId) return (fit, Error.ConflictingScans, null);
                    continue;
                }

                observed.Add(scan.CrateId, scan.SealId);
                if (!crates.Contains(scan.CrateId)) extras.Add(scan);
            }

            var checks = new List<(Entry, string, Status)>(manifest.Count);
            int mismatches = 0;
            foreach (var entry in manifest)
            {
                Status status;
                if (!observed.TryGetValue(entry.CrateId, out var seal)) status = Status.MissingScan;
                else if (seal == entry.SealId) status = Status.Match;
                else if (seals.Contains(seal)) status = Status.OtherCrateSeal;
                else status = Status.ForeignSeal;

                if (status != Status.Match) mismatches = checked(mismatches + 1);
                checks.Add((entry, seal, status));
            }
            return (fit, Error.None, new Report(checks, extras, mismatches));
        }
    }
}
