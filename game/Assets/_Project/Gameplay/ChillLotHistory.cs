using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillLotHistory
    {
        // Simulation seconds [From, To). A lot can change compartments between stays.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string Id, long Seconds)> Exposure) Calculate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, string Chamber, long From, long To)> stays,
            IReadOnlyList<(string Chamber, long From, long To)> alarms)
        {
            var status = CargoFit.Check(CargoFit.Feature.Refrigeration, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<(string, long)>());
            if (stays == null) throw new ArgumentNullException(nameof(stays));
            if (alarms == null) throw new ArgumentNullException(nameof(alarms));

            var byChamber = new Dictionary<string, List<(long From, long To)>>(StringComparer.Ordinal);
            foreach (var alarm in alarms)
            {
                Validate(alarm.Chamber, alarm.From, alarm.To, nameof(alarms));
                if (!byChamber.TryGetValue(alarm.Chamber, out var periods))
                    byChamber.Add(alarm.Chamber, periods = new List<(long, long)>());
                periods.Add((alarm.From, alarm.To));
            }
            foreach (var periods in byChamber.Values)
            {
                periods.Sort((a, b) => a.From.CompareTo(b.From));
                for (int i = 1; i < periods.Count; i++)
                    if (periods[i].From < periods[i - 1].To)
                        throw new ArgumentException("Overlapping alarms in one chamber.", nameof(alarms));
            }

            var lots = new SortedDictionary<string, List<(string Chamber, long From, long To)>>(StringComparer.Ordinal);
            foreach (var stay in stays)
            {
                Validate(stay.Chamber, stay.From, stay.To, nameof(stays));
                if (string.IsNullOrWhiteSpace(stay.Id))
                    throw new ArgumentException("Missing lot ID.", nameof(stays));
                if (!lots.TryGetValue(stay.Id, out var periods))
                    lots.Add(stay.Id, periods = new List<(string, long, long)>());
                periods.Add((stay.Chamber, stay.From, stay.To));
            }

            var result = new List<(string, long)>(lots.Count);
            foreach (var lot in lots)
            {
                lot.Value.Sort((a, b) => a.From.CompareTo(b.From));
                long previousEnd = 0;
                long seconds = 0;
                foreach (var stay in lot.Value)
                {
                    if (stay.From < previousEnd)
                        throw new ArgumentException("Overlapping stays for one lot.", nameof(stays));
                    previousEnd = stay.To;
                    if (!byChamber.TryGetValue(stay.Chamber, out var periods)) continue;

                    // Disjoint alarms have increasing end times. Skip those ending at or before loading.
                    int lo = 0, hi = periods.Count;
                    while (lo < hi)
                    {
                        int mid = lo + (hi - lo) / 2;
                        if (periods[mid].To <= stay.From) lo = mid + 1;
                        else hi = mid;
                    }
                    for (int i = lo; i < periods.Count && periods[i].From < stay.To; i++)
                    {
                        long start = Math.Max(stay.From, periods[i].From);
                        long end = Math.Min(stay.To, periods[i].To);
                        seconds = checked(seconds + (end - start));
                    }
                }
                result.Add((lot.Key, seconds));
            }
            return (status, result.AsReadOnly());
        }

        static void Validate(string chamber, long from, long to, string parameter)
        {
            if (string.IsNullOrWhiteSpace(chamber) || from < 0 || to <= from)
                throw new ArgumentException("Expected a chamber and 0 <= From < To.", parameter);
        }
    }
}
