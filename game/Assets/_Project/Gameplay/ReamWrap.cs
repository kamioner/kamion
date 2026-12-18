using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReamWrap
    {
        public enum Condition { Clear, Torn, Damp }

        public sealed class Report
        {
            public IReadOnlyDictionary<string, (int Accepted, int Held)> ByLot { get; }
            public IReadOnlyDictionary<string, Condition> FirstDefect { get; }

            internal Report(SortedDictionary<string, (int Accepted, int Held)> totals,
                SortedDictionary<string, Condition> defects)
            {
                ByLot = totals;
                FirstDefect = defects;
            }
        }

        // Readings are chronological. Clear means no defect reported, including unread reams.
        public static (CargoFit.Verdict Status, Report Result) Inspect(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, string Lot)> reams,
            IReadOnlyList<(string Id, Condition State)> readings)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (reams == null) throw new ArgumentNullException(nameof(reams));
            if (readings == null) throw new ArgumentNullException(nameof(readings));

            var defects = new SortedDictionary<string, Condition>(StringComparer.Ordinal);
            foreach (var ream in reams)
            {
                if (string.IsNullOrWhiteSpace(ream.Id) || string.IsNullOrWhiteSpace(ream.Lot))
                    throw new ArgumentException("Missing ream or lot ID.", nameof(reams));
                if (defects.ContainsKey(ream.Id))
                    throw new ArgumentException("Duplicate ream ID.", nameof(reams));
                defects.Add(ream.Id, Condition.Clear);
            }

            foreach (var reading in readings)
            {
                if (string.IsNullOrWhiteSpace(reading.Id) ||
                    !defects.TryGetValue(reading.Id, out var first))
                    throw new ArgumentException("Unknown ream ID.", nameof(readings));
                if (reading.State != Condition.Clear && reading.State != Condition.Torn &&
                    reading.State != Condition.Damp)
                    throw new ArgumentOutOfRangeException(nameof(readings));
                if (first == Condition.Clear && reading.State != Condition.Clear)
                    defects[reading.Id] = reading.State;
            }

            var totals = new SortedDictionary<string, (int Accepted, int Held)>(StringComparer.Ordinal);
            foreach (var ream in reams)
            {
                totals.TryGetValue(ream.Lot, out var count);
                checked
                {
                    if (defects[ream.Id] == Condition.Clear) count.Accepted++;
                    else count.Held++;
                }
                totals[ream.Lot] = count;
            }
            return (status, new Report(totals, defects));
        }
    }
}
