using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryGrade
    {
        public enum Grade { First = 1, Second, Reject }

        public readonly struct Scan
        {
            public readonly string Id;
            public readonly Grade Grade;

            public Scan(string id, Grade grade)
            {
                Id = id;
                Grade = grade;
            }
        }

        public sealed class Balance
        {
            public IReadOnlyList<string> First { get; }
            public IReadOnlyList<string> Second { get; }
            public IReadOnlyList<string> Rejected { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            // Includes conflicting foreign IDs, which never enter the manifest totals.
            public IReadOnlyList<string> Conflicts { get; }
            public int AcceptedCount => checked(First.Count + Second.Count);
            public int GradedCount => checked(AcceptedCount + Rejected.Count);

            internal Balance(SortedSet<string> manifest, SortedDictionary<string, Grade?> grades)
            {
                var first = new List<string>();
                var second = new List<string>();
                var rejected = new List<string>();
                var foreign = new List<string>();
                var conflicts = new List<string>();
                foreach (var entry in grades)
                {
                    if (!entry.Value.HasValue) conflicts.Add(entry.Key);
                    if (!manifest.Remove(entry.Key))
                    {
                        foreign.Add(entry.Key);
                        continue;
                    }

                    switch (entry.Value)
                    {
                        case Grade.First: first.Add(entry.Key); break;
                        case Grade.Second: second.Add(entry.Key); break;
                        case Grade.Reject: rejected.Add(entry.Key); break;
                    }
                }

                First = first.AsReadOnly();
                Second = second.AsReadOnly();
                Rejected = rejected.AsReadOnly();
                Missing = new List<string>(manifest).AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Conflicts = conflicts.AsReadOnly();
            }
        }

        // Invalid crate data throws ArgumentException only after the equipment check.
        // Each declared ID represents one crate, so all totals fit in the array length.
        public static (CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> MissingFeatures,
            Balance Result) Reconcile(CargoFit.Feature? declared, string[] ids, Scan[] scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, fit.Missing, null);

            if (ids == null) throw new ArgumentNullException(nameof(ids));
            if (scans == null) throw new ArgumentNullException(nameof(scans));
            if (ids.Length == 0) throw new ArgumentException("Empty manifest.", nameof(ids));

            var manifest = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                ValidateId(id, nameof(ids));
                if (!manifest.Add(id))
                    throw new ArgumentException("Duplicate crate ID.", nameof(ids));
            }

            var grades = new SortedDictionary<string, Grade?>(StringComparer.Ordinal);
            foreach (Scan scan in scans)
            {
                ValidateId(scan.Id, nameof(scans));
                if (scan.Grade < Grade.First || scan.Grade > Grade.Reject)
                    throw new ArgumentOutOfRangeException(nameof(scans), "Invalid grade.");

                if (!grades.TryGetValue(scan.Id, out Grade? previous))
                    grades.Add(scan.Id, scan.Grade);
                else if (previous != scan.Grade)
                    grades[scan.Id] = null; // A conflict is permanent, even on a third scan.
            }

            return (fit.Status, fit.Missing, new Balance(manifest, grades));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || Array.Exists(id.ToCharArray(), char.IsControl))
                throw new ArgumentException("Invalid crate ID.", parameter);
        }
    }
}
