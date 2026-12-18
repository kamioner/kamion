using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourReturn
    {
        public readonly struct Placement
        {
            public readonly string FragmentId;
            public readonly string CrateId;

            public Placement(string fragmentId, string crateId)
            {
                FragmentId = fragmentId;
                CrateId = crateId;
            }

            internal void Validate(string parameter)
            {
                if (string.IsNullOrWhiteSpace(FragmentId) || string.IsNullOrWhiteSpace(CrateId))
                    throw new ArgumentException("Fragment and crate IDs are required.", parameter);
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Placement> Missing { get; }
            public IReadOnlyList<Placement> Foreign { get; }
            public IReadOnlyList<(Placement Expected, Placement Actual)> WrongCrate { get; }
            public IReadOnlyList<Placement> Repeated { get; }

            internal Report(List<Placement> missing, List<Placement> foreign,
                List<(Placement, Placement)> wrong, List<Placement> repeated)
            {
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                WrongCrate = wrong.AsReadOnly();
                Repeated = repeated.AsReadOnly();
            }
        }

        // Manifest discrepancies follow dispatch order. Foreign and repeated scans follow scan order.
        public static (CargoFit.Verdict Status, Report Result) Compare(CargoFit.Feature? declared,
            IReadOnlyList<Placement> sent, IReadOnlyList<Placement> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (sent == null) throw new ArgumentNullException(nameof(sent));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in sent)
            {
                item.Validate(nameof(sent));
                if (!ids.Add(item.FragmentId))
                    throw new ArgumentException("Duplicate fragment ID: " + item.FragmentId, nameof(sent));
            }

            var first = new Dictionary<string, Placement>(StringComparer.Ordinal);
            var foreign = new List<Placement>();
            var repeated = new List<Placement>();
            foreach (var scan in scans)
            {
                scan.Validate(nameof(scans));
                if (!first.TryAdd(scan.FragmentId, scan))
                    repeated.Add(scan);
                else if (!ids.Contains(scan.FragmentId))
                    foreign.Add(scan);
            }

            var missing = new List<Placement>();
            var wrong = new List<(Placement, Placement)>();
            foreach (var item in sent)
            {
                if (!first.TryGetValue(item.FragmentId, out var actual))
                    missing.Add(item);
                else if (item.CrateId != actual.CrateId)
                    wrong.Add((item, actual));
            }
            return (fit.Status, new Report(missing, foreign, wrong, repeated));
        }
    }
}
