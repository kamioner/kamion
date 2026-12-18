using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomLabels
    {
        public readonly struct Label
        {
            public readonly string Bale;
            public readonly string Workshop;

            public Label(string bale, string workshop)
            {
                Bale = bale;
                Workshop = workshop;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Label> Missing { get; }
            public IReadOnlyList<Label> Foreign { get; }
            public IReadOnlyList<(Label Expected, Label Actual)> WrongAddress { get; }
            public IReadOnlyList<Label> Repeated { get; }

            // Extra scans cannot change whether every planned bale reached its destination.
            public bool PlanFulfilled => Missing.Count == 0 && WrongAddress.Count == 0;

            internal Report(List<Label> missing, List<Label> foreign,
                List<(Label, Label)> wrong, List<Label> repeated)
            {
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                WrongAddress = wrong.AsReadOnly();
                Repeated = repeated.AsReadOnly();
            }
        }

        // Invalid data throws. A valid but unfulfilled plan retains all discrepancies.
        public static (CargoFit.Verdict Status, Report Result) Compare(
            CargoFit.Feature? declared, IReadOnlyList<Label> plan, IReadOnlyList<Label> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (scans == null) throw new ArgumentNullException(nameof(scans));
            if (plan.Count <= 0 || scans.Count < 0)
                throw new ArgumentException("Expected a nonempty plan and a valid scan count.");

            var expected = new Dictionary<string, Label>(StringComparer.Ordinal);
            foreach (var label in plan)
            {
                Validate(label, nameof(plan));
                if (!expected.TryAdd(label.Bale, label))
                    throw new ArgumentException("Duplicate bale in plan.", nameof(plan));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var foreign = new List<Label>();
            var wrong = new List<(Label, Label)>();
            var repeated = new List<Label>();
            foreach (var scan in scans)
            {
                Validate(scan, nameof(scans));
                if (!seen.Add(scan.Bale))
                    repeated.Add(scan);
                else if (!expected.TryGetValue(scan.Bale, out var label))
                    foreign.Add(scan);
                else if (label.Workshop != scan.Workshop)
                    wrong.Add((label, scan));
            }

            var missing = new List<Label>();
            foreach (var label in plan)
                if (!seen.Contains(label.Bale))
                    missing.Add(label);
            missing.Sort((a, b) => string.CompareOrdinal(a.Bale, b.Bale));
            return (status, new Report(missing, foreign, wrong, repeated));
        }

        private static void Validate(Label label, string parameter)
        {
            if (string.IsNullOrWhiteSpace(label.Bale) || string.IsNullOrWhiteSpace(label.Workshop)
                || label.Bale.Trim() != label.Bale || label.Workshop.Trim() != label.Workshop)
                throw new ArgumentException("Expected nonblank, trimmed IDs.", parameter);
        }
    }
}
