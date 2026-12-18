using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraReceipt
    {
        public readonly struct Entry
        {
            public readonly string CaseId;
            public readonly string SealId;

            public Entry(string caseId, string sealId)
            {
                CaseId = caseId;
                SealId = sealId;
            }

            internal void Validate(string parameter)
            {
                if (string.IsNullOrWhiteSpace(CaseId) || string.IsNullOrWhiteSpace(SealId))
                    throw new ArgumentException("Case and seal IDs are required.", parameter);
            }
        }

        public sealed class Plan
        {
            public string HallId { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Mismatched { get; }
            public IReadOnlyList<string> Accepted { get; }
            public IReadOnlyList<string> Conflicting { get; }
            public bool CanConfirm => Missing.Count == 0 && Foreign.Count == 0 &&
                Mismatched.Count == 0 && Conflicting.Count == 0;

            internal Plan(string hallId, List<string> missing, List<string> foreign,
                List<string> mismatched, List<string> accepted, List<string> conflicting)
            {
                HallId = hallId;
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Mismatched = mismatched.AsReadOnly();
                Accepted = accepted.AsReadOnly();
                Conflicting = conflicting.AsReadOnly();
            }
        }

        // Both sequences belong to this hall. Scan order is the event order.
        public static (CargoFit.Verdict Status, Plan Receipt) Check(CargoFit.Feature? declared,
            string hallId, IEnumerable<Entry> manifest, IEnumerable<Entry> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (string.IsNullOrWhiteSpace(hallId))
                throw new ArgumentException("Hall ID is required.", nameof(hallId));
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var expected = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                item.Validate(nameof(manifest));
                if (!expected.TryAdd(item.CaseId, item.SealId))
                    throw new ArgumentException("Duplicate case ID.", nameof(manifest));
            }
            if (expected.Count == 0)
                throw new ArgumentException("Empty delivery manifest.", nameof(manifest));

            var firstSeal = new Dictionary<string, string>(StringComparer.Ordinal);
            var conflicts = new HashSet<string>(StringComparer.Ordinal);
            var order = new List<string>();
            var conflicting = new List<string>();
            foreach (var scan in scans)
            {
                scan.Validate(nameof(scans));
                if (firstSeal.TryAdd(scan.CaseId, scan.SealId))
                    order.Add(scan.CaseId);
                else if (firstSeal[scan.CaseId] != scan.SealId && conflicts.Add(scan.CaseId))
                    conflicting.Add(scan.CaseId);
            }

            var foreign = new List<string>();
            var mismatched = new List<string>();
            var accepted = new List<string>();
            foreach (string id in order)
            {
                // A foreign case remains foreign even when its scans conflict.
                if (!expected.TryGetValue(id, out string seal)) foreign.Add(id);
                else if (!conflicts.Contains(id))
                {
                    if (firstSeal[id] == seal) accepted.Add(id);
                    else mismatched.Add(id);
                }
                expected.Remove(id);
            }

            var missing = new List<string>(expected.Keys);
            missing.Sort(StringComparer.Ordinal);
            return (status, new Plan(hallId, missing, foreign, mismatched, accepted, conflicting));
        }
    }
}
