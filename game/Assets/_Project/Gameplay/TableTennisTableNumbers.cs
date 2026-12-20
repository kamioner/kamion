using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class TableTennisTableNumbers
    {
        public sealed class Report
        {
            public string HallId { get; }
            public IReadOnlyList<(int First, int Last)> Gaps { get; }
            public IReadOnlyList<int> Duplicates { get; }
            public bool IsExact => Gaps.Count == 0 && Duplicates.Count == 0;

            internal Report(string hallId, List<(int, int)> gaps, List<int> duplicates)
            {
                HallId = hallId;
                Gaps = gaps.AsReadOnly();
                Duplicates = duplicates.AsReadOnly();
            }
        }

        // Both endpoints are inclusive. Each ID identifies one physical plate in this hall.
        public static (CargoFit.Verdict Status, Report Result) Check(
            CargoFit.Feature? declared, string hallId, int first, int last,
            IReadOnlyList<(string Id, int Number)> plates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (string.IsNullOrWhiteSpace(hallId))
                throw new ArgumentException("Missing hall ID.", nameof(hallId));
            if (first < 1) throw new ArgumentOutOfRangeException(nameof(first));
            if (last < first) throw new ArgumentOutOfRangeException(nameof(last));
            if (plates == null) throw new ArgumentNullException(nameof(plates));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var repeated = new SortedDictionary<int, bool>();
            foreach (var plate in plates)
            {
                if (string.IsNullOrWhiteSpace(plate.Id) || !ids.Add(plate.Id))
                    throw new ArgumentException("Missing or repeated plate ID.", nameof(plates));
                if (plate.Number < first || plate.Number > last)
                    throw new ArgumentOutOfRangeException(nameof(plates), plate.Number, "Outside hall range.");
                repeated[plate.Number] = repeated.ContainsKey(plate.Number);
            }

            var gaps = new List<(int, int)>();
            var duplicates = new List<int>();
            long next = first; // Can advance one past int.MaxValue.
            foreach (var entry in repeated)
            {
                if (next < entry.Key) gaps.Add(((int)next, entry.Key - 1));
                if (entry.Value) duplicates.Add(entry.Key);
                next = (long)entry.Key + 1;
            }
            if (next <= last) gaps.Add(((int)next, last));
            return (fit.Status, new Report(hallId, gaps, duplicates));
        }
    }
}
