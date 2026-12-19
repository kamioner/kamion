using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerBattery
    {
        public readonly struct Station
        {
            public readonly string Id;
            public readonly int IssuedAt, CollectionEnd, RemainingMinutes, ReserveMinutes;

            // Both timestamps use the same continuous simulation minute counter.
            public Station(string id, int issuedAt, int collectionEnd, int remainingMinutes, int reserveMinutes)
            {
                Id = id;
                IssuedAt = issuedAt;
                CollectionEnd = collectionEnd;
                RemainingMinutes = remainingMinutes;
                ReserveMinutes = reserveMinutes;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<(string Id, long Minutes)> Margins { get; }
            public IReadOnlyList<string> Replacements { get; }
            public bool FeasibleWithoutReplacement => Replacements.Count == 0;

            internal Report(List<(string Id, long Minutes)> margins, List<string> replacements)
            {
                Margins = margins.AsReadOnly();
                Replacements = replacements.AsReadOnly();
            }
        }

        // Invalid station data throws only after the cargo gate. Deficits are valid results.
        public static (CargoFit.Verdict Verdict, Report Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Station> stations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (stations == null) throw new ArgumentNullException(nameof(stations));
            if (stations.Count == 0) throw new ArgumentException("No stations.", nameof(stations));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var margins = new List<(string Id, long Minutes)>();
            var deficits = new List<(string Id, long Minutes)>();
            foreach (var s in stations)
            {
                if (string.IsNullOrWhiteSpace(s.Id) || s.Id != s.Id.Trim() || !ids.Add(s.Id))
                    throw new ArgumentException("Invalid or duplicate station ID.", nameof(stations));
                if (s.IssuedAt < 0 || s.CollectionEnd < s.IssuedAt ||
                    s.RemainingMinutes < 0 || s.ReserveMinutes < 0)
                    throw new ArgumentOutOfRangeException(nameof(stations), s.Id, "Invalid station times.");

                long margin = (long)s.RemainingMinutes - (s.CollectionEnd - s.IssuedAt) - s.ReserveMinutes;
                margins.Add((s.Id, margin));
                if (margin < 0) deficits.Add((s.Id, margin));
            }

            deficits.Sort((a, b) => a.Minutes != b.Minutes
                ? a.Minutes.CompareTo(b.Minutes)
                : string.CompareOrdinal(a.Id, b.Id));
            return (fit.Status, new Report(margins, deficits.ConvertAll(d => d.Id)));
        }
    }
}
