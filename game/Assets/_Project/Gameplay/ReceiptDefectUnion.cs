using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class ReceiptDefectUnion
    {
        public sealed class Summary
        {
            public IReadOnlyDictionary<string, IReadOnlyList<string>> CausesByCarton { get; }
            public IReadOnlyDictionary<string, int> CountsByCause { get; }
            public int AffectedCount => CausesByCarton.Count;

            internal Summary(SortedDictionary<string, SortedSet<string>> groups)
            {
                var cartons = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
                var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
                foreach (var group in groups)
                {
                    cartons.Add(group.Key, new List<string>(group.Value).AsReadOnly());
                    foreach (string cause in group.Value)
                    {
                        counts.TryGetValue(cause, out int count);
                        counts[cause] = checked(count + 1);
                    }
                }
                CausesByCarton = new ReadOnlyDictionary<string, IReadOnlyList<string>>(cartons);
                CountsByCause = new ReadOnlyDictionary<string, int>(counts);
            }
        }

        // One delivery per call. A missing summary means the cargo check blocked counting.
        public static (CargoFit.Verdict Status, Summary Data) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<(string CartonId, string Cause)> reports)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (reports == null) throw new ArgumentNullException(nameof(reports));
            var groups = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            for (int i = 0; i < reports.Count; i++)
            {
                var (id, cause) = reports[i];
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(cause))
                    throw new ArgumentException($"Missing carton ID or cause at index {i}.", nameof(reports));

                if (!groups.TryGetValue(id, out var causes))
                {
                    causes = new SortedSet<string>(StringComparer.Ordinal);
                    groups.Add(id, causes);
                }
                causes.Add(cause);
            }
            return (fit.Status, new Summary(groups));
        }
    }
}
