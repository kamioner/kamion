using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessReturns
    {
        public readonly struct Manifest
        {
            public readonly string ClubId;
            public readonly IReadOnlyList<string> SetIds;

            public Manifest(string clubId, params string[] setIds)
            {
                ClubId = clubId;
                SetIds = setIds;
            }
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string ClubId;

            public Crate(string id, string clubId)
            {
                Id = id;
                ClubId = clubId;
            }
        }

        public readonly struct Scan
        {
            public readonly string CrateId;
            public readonly string SetId;

            public Scan(string crateId, string setId)
            {
                CrateId = crateId;
                SetId = setId;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Scan> Returned { get; }
            public IReadOnlyList<Scan> Foreign { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Multiple { get; }

            internal Report(List<Scan> returned, List<Scan> foreign,
                List<string> missing, List<string> multiple)
            {
                Returned = returned.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Missing = missing.AsReadOnly();
                Multiple = multiple.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Report Result) Reconcile(
            CargoFit.Feature? declared, IReadOnlyList<Manifest> manifests,
            IReadOnlyList<Crate> crates, IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (manifests == null) throw new ArgumentNullException(nameof(manifests));
            if (crates == null) throw new ArgumentNullException(nameof(crates));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var clubs = new HashSet<string>(StringComparer.Ordinal);
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var manifest in manifests)
            {
                if (string.IsNullOrWhiteSpace(manifest.ClubId) || !clubs.Add(manifest.ClubId)
                    || manifest.SetIds == null)
                    throw new ArgumentException("Invalid or duplicate club manifest.", nameof(manifests));

                foreach (string id in manifest.SetIds)
                    if (string.IsNullOrWhiteSpace(id) || !owners.TryAdd(id, manifest.ClubId))
                        throw new ArgumentException("Invalid or duplicate set ID.", nameof(manifests));
            }

            var destinations = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var crate in crates)
                if (string.IsNullOrWhiteSpace(crate.Id) || !clubs.Contains(crate.ClubId)
                    || !destinations.TryAdd(crate.Id, crate.ClubId))
                    throw new ArgumentException("Invalid crate or unknown club.", nameof(crates));

            var seen = new HashSet<(string Crate, string Set)>();
            var first = new List<Scan>();
            var observed = new HashSet<string>(StringComparer.Ordinal);
            var ambiguous = new HashSet<string>(StringComparer.Ordinal);
            var foreign = new List<Scan>();
            foreach (var scan in scans)
            {
                if (string.IsNullOrWhiteSpace(scan.SetId) || string.IsNullOrWhiteSpace(scan.CrateId)
                    || !destinations.TryGetValue(scan.CrateId, out string club))
                    throw new ArgumentException("Invalid scan or unknown crate.", nameof(scans));

                if (!seen.Add((scan.CrateId, scan.SetId))) continue;
                if (observed.Add(scan.SetId)) first.Add(scan);
                else ambiguous.Add(scan.SetId);

                // Keep evidence for each foreign crate, including unlisted sets.
                if (!owners.TryGetValue(scan.SetId, out string owner) || owner != club)
                    foreign.Add(scan);
            }

            // Only a unique location confirms a return. Preserve first scan order.
            var returned = new List<Scan>();
            var multiple = new List<string>();
            foreach (var scan in first)
            {
                if (ambiguous.Contains(scan.SetId)) multiple.Add(scan.SetId);
                else if (owners.TryGetValue(scan.SetId, out string owner)
                    && owner == destinations[scan.CrateId]) returned.Add(scan);
            }

            var missing = new List<string>();
            foreach (string id in owners.Keys)
                if (!observed.Contains(id)) missing.Add(id);
            missing.Sort(StringComparer.Ordinal);
            return (fit.Status, new Report(returned, foreign, missing, multiple));
        }
    }
}
