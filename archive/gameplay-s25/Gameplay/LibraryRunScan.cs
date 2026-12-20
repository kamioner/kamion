using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunScan
    {
        public sealed class Receipt
        {
            public IReadOnlyList<string> Accepted { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public int Rescans { get; }

            internal Receipt(List<string> accepted, List<string> missing, List<string> foreign, int rescans)
            {
                Accepted = accepted.AsReadOnly();
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Rescans = rescans;
            }
        }

        // One branch per call. Only the missing IDs have no scan order.
        public static (CargoFit.Verdict Status, Receipt Result) Compare(
            IReadOnlyList<string> expected, IReadOnlyList<string> scans, CargoFit.Feature? declared)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (expected == null) throw new ArgumentNullException(nameof(expected));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var remaining = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in expected)
            {
                ValidateId(id, nameof(expected));
                if (!remaining.Add(id))
                    throw new ArgumentException("Duplicate copy ID in branch list.", nameof(expected));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var accepted = new List<string>();
            var foreign = new List<string>();
            int rescans = 0;
            foreach (string id in scans)
            {
                ValidateId(id, nameof(scans));
                if (!seen.Add(id))
                    rescans = checked(rescans + 1);
                else if (remaining.Remove(id))
                    accepted.Add(id);
                else
                    foreign.Add(id);
            }

            var missing = new List<string>(remaining);
            missing.Sort(StringComparer.Ordinal);
            return (status, new Receipt(accepted, missing, foreign, rescans));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Trim() != id)
                throw new ArgumentException("Copy ID must be nonempty and trimmed.", parameter);
        }
    }
}
