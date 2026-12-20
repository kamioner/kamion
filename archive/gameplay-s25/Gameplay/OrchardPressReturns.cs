using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressReturns
    {
        public enum Status { Unknown, Incompatible, InvalidData, Reconciled }

        public readonly struct Crate
        {
            public readonly string Serial;
            public readonly string OrchardId;

            public Crate(string serial, string orchardId)
            {
                Serial = serial;
                OrchardId = orchardId;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Serial) &&
                                   !string.IsNullOrWhiteSpace(OrchardId);
        }

        public sealed class Report
        {
            public Status State { get; }
            public IReadOnlyList<Crate> Returned { get; }
            public IReadOnlyList<Crate> Missing { get; }
            public IReadOnlyList<Crate> Foreign { get; }
            public IReadOnlyList<Crate> Unknown { get; }
            public IReadOnlyList<Crate> Repeated { get; }

            internal Report(Status state, List<Crate> returned = null, List<Crate> missing = null,
                List<Crate> foreign = null, List<Crate> unknown = null, List<Crate> repeated = null)
            {
                State = state;
                Returned = Ordered(returned);
                Missing = Ordered(missing);
                Foreign = Ordered(foreign);
                Unknown = Ordered(unknown);
                Repeated = Ordered(repeated);
            }

            static IReadOnlyList<Crate> Ordered(List<Crate> items)
            {
                if (items == null) return Array.Empty<Crate>();
                items.Sort((a, b) =>
                {
                    int serial = string.CompareOrdinal(a.Serial, b.Serial);
                    return serial != 0 ? serial : string.CompareOrdinal(a.OrchardId, b.OrchardId);
                });
                return items.AsReadOnly();
            }
        }

        // Each serial has one owner. Only subsequent scans at the same orchard are repeats.
        public static Report Reconcile(CargoFit.Feature? declared, Crate[] issued, Crate[] scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Report(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Report(Status.Unknown);
            if (issued == null || scans == null) return new Report(Status.InvalidData);

            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var crate in issued)
                if (!crate.Valid || !owners.TryAdd(crate.Serial, crate.OrchardId))
                    return new Report(Status.InvalidData);

            var seen = new HashSet<(string Serial, string OrchardId)>();
            var returned = new List<Crate>();
            var foreign = new List<Crate>();
            var unknown = new List<Crate>();
            var repeated = new List<Crate>();
            foreach (var scan in scans)
            {
                if (!scan.Valid) return new Report(Status.InvalidData);
                if (!seen.Add((scan.Serial, scan.OrchardId))) repeated.Add(scan);
                else if (!owners.TryGetValue(scan.Serial, out var owner)) unknown.Add(scan);
                else if (owner != scan.OrchardId) foreign.Add(scan);
                else returned.Add(scan);
            }

            var missing = new List<Crate>();
            foreach (var crate in issued)
                if (!seen.Contains((crate.Serial, crate.OrchardId))) missing.Add(crate);

            return new Report(Status.Reconciled, returned, missing, foreign, unknown, repeated);
        }
    }
}
