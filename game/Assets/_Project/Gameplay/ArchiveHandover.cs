using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveHandover
    {
        public sealed class Report
        {
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<(string CrateId, string BranchId)> Foreign { get; }
            public IReadOnlyList<string> Unknown { get; }
            public IReadOnlyList<string> Excess { get; }

            internal Report(List<string> missing, List<(string, string)> foreign,
                List<string> unknown, List<string> excess)
            {
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Unknown = unknown.AsReadOnly();
                Excess = excess.AsReadOnly();
            }
        }

        // The manifest covers all branches. Each repeated scan contributes one excess ID.
        public static (CargoFit.Verdict Status, Report Result) Compare(
            CargoFit.Feature? declared, string recipientId,
            IReadOnlyList<(string CrateId, string BranchId)> manifest,
            IReadOnlyList<string> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            ValidateId(recipientId, nameof(recipientId));
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var destinations = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in manifest)
            {
                ValidateId(entry.CrateId, nameof(manifest));
                ValidateId(entry.BranchId, nameof(manifest));
                if (!destinations.TryAdd(entry.CrateId, entry.BranchId))
                    throw new ArgumentException("Duplicate crate ID.", nameof(manifest));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var foreign = new List<(string, string)>();
            var unknown = new List<string>();
            var excess = new List<string>();
            foreach (string id in scans)
            {
                ValidateId(id, nameof(scans));
                if (!seen.Add(id))
                    excess.Add(id);
                else if (!destinations.TryGetValue(id, out string branch))
                    unknown.Add(id);
                else if (branch != recipientId)
                    foreign.Add((id, branch));
            }

            var missing = new List<string>();
            foreach (var entry in destinations)
                if (entry.Value == recipientId && !seen.Contains(entry.Key))
                    missing.Add(entry.Key);
            missing.Sort(StringComparer.Ordinal);
            return (fit.Status, new Report(missing, foreign, unknown, excess));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty, trimmed ID.", parameter);
        }
    }
}
