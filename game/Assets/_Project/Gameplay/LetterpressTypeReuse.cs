using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressTypeReuse
    {
        public readonly struct Batch
        {
            public readonly string Id, Symbol;
            public readonly long Count, StartMinute, EndMinute, BreakdownMinutes;

            public Batch(string id, string symbol, long count, long startMinute,
                long endMinute, long breakdownMinutes)
            {
                Id = id;
                Symbol = symbol;
                Count = count;
                StartMinute = startMinute;
                EndMinute = endMinute;
                BreakdownMinutes = breakdownMinutes;
            }
        }

        public readonly struct Peak
        {
            public readonly string Symbol;
            public readonly long Count, FirstMinute;

            internal Peak(string symbol, long count, long firstMinute)
            {
                Symbol = symbol;
                Count = count;
                FirstMinute = firstMinute;
            }
        }

        public enum Outcome { CargoUnknown, Incompatible, InvalidData, Planned }

        // Times are absolute simulation minutes, including across midnight.
        public static (CargoFit.Verdict Cargo, Outcome Status, IReadOnlyList<Peak> Peaks)
            Calculate(CargoFit.Feature? declared, IReadOnlyList<Batch> batches)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, cargo == CargoFit.Verdict.Unknown ? Outcome.CargoUnknown :
                    Outcome.Incompatible, Array.Empty<Peak>());

            var invalid = (cargo, Outcome.InvalidData, Array.Empty<Peak>());
            if (batches == null) return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new SortedDictionary<string, SortedDictionary<long, long>>(StringComparer.Ordinal);
            try
            {
                foreach (var b in batches)
                {
                    if (string.IsNullOrWhiteSpace(b.Id) || !ids.Add(b.Id) ||
                        string.IsNullOrWhiteSpace(b.Symbol) || b.Count <= 0 ||
                        b.StartMinute < 0 || b.EndMinute <= b.StartMinute || b.BreakdownMinutes < 0)
                        return invalid;

                    if (!events.TryGetValue(b.Symbol, out var changes))
                        events.Add(b.Symbol, changes = new SortedDictionary<long, long>());
                    AddChange(changes, b.StartMinute, b.Count);
                    AddChange(changes, checked(b.EndMinute + b.BreakdownMinutes), -b.Count);
                }

                var peaks = new List<Peak>(events.Count);
                foreach (var symbol in events)
                {
                    long active = 0;
                    var peak = new Peak(symbol.Key, 0, 0);
                    foreach (var change in symbol.Value)
                    {
                        // One net change per minute makes returned type available immediately.
                        active = checked(active + change.Value);
                        if (active > peak.Count)
                            peak = new Peak(symbol.Key, active, change.Key);
                    }
                    peaks.Add(peak);
                }
                return (cargo, Outcome.Planned, peaks.AsReadOnly());
            }
            catch (OverflowException)
            {
                return invalid;
            }
        }

        private static void AddChange(SortedDictionary<long, long> changes, long minute, long delta)
        {
            changes.TryGetValue(minute, out long previous);
            changes[minute] = checked(previous + delta);
        }
    }
}
