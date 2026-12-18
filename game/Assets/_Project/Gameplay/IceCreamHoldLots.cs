using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamHoldLots
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // All intervals are [From, To) in minutes from the same epoch.
        // Repeated lot IDs represent separate stays. Report only the first exposure.
        public static (Status State, IReadOnlyList<(string Id, long Minute)> Holds) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, string Chamber, long From, long To)> stays,
            IReadOnlyList<(string Chamber, long From, long To)> alarms)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            var empty = Array.Empty<(string Id, long Minute)>();
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, empty);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, empty);
            if (stays == null || alarms == null) return (Status.InvalidInput, empty);

            var byChamber = new Dictionary<string, List<(long From, long To)>>(StringComparer.Ordinal);
            foreach (var alarm in alarms)
            {
                if (string.IsNullOrWhiteSpace(alarm.Chamber) || alarm.From < 0 || alarm.To < alarm.From)
                    return (Status.InvalidInput, empty);
                if (!byChamber.TryGetValue(alarm.Chamber, out var intervals))
                    byChamber.Add(alarm.Chamber, intervals = new List<(long, long)>());
                intervals.Add((alarm.From, alarm.To));
            }

            var first = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var stay in stays)
            {
                if (string.IsNullOrWhiteSpace(stay.Id) || string.IsNullOrWhiteSpace(stay.Chamber) ||
                    stay.From < 0 || stay.To < stay.From)
                    return (Status.InvalidInput, empty);
                if (!byChamber.TryGetValue(stay.Chamber, out var intervals)) continue;

                foreach (var alarm in intervals)
                {
                    long start = Math.Max(stay.From, alarm.From);
                    if (start >= Math.Min(stay.To, alarm.To)) continue;
                    if (!first.TryGetValue(stay.Id, out long previous) || start < previous)
                        first[stay.Id] = start;
                }
            }

            if (first.Count == 0) return (Status.NoSolution, empty);
            var holds = new List<(string Id, long Minute)>(first.Count);
            foreach (var pair in first) holds.Add((pair.Key, pair.Value));
            holds.Sort((a, b) => a.Minute != b.Minute
                ? a.Minute.CompareTo(b.Minute)
                : StringComparer.Ordinal.Compare(a.Id, b.Id));
            return (Status.Success, holds);
        }
    }
}
