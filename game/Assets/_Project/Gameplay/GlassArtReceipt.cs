using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class GlassArtReceipt
    {
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long PriceGrosze;
            public readonly IReadOnlyList<string> Required;

            public Window(string id, long priceGrosze, params string[] required)
            {
                Id = id;
                PriceGrosze = priceGrosze;
                Required = required;
            }
        }

        public readonly struct Acceptance
        {
            public readonly string PaneId;
            public readonly long Minute;

            public Acceptance(string paneId, long minute)
            {
                PaneId = paneId;
                Minute = minute;
            }
        }

        public sealed class Report
        {
            public IReadOnlyDictionary<long, long> GroszeByDay { get; }
            public IReadOnlyList<string> Incomplete { get; }

            internal Report(SortedDictionary<long, long> totals, List<string> incomplete)
            {
                GroszeByDay = new ReadOnlyDictionary<long, long>(totals);
                Incomplete = incomplete.AsReadOnly();
            }
        }

        // A compatible vehicle with a null report indicates invalid scenario data.
        // History starts at day zero and must be chronological, including repeats.
        public static (CargoFit.Verdict Status, Report Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Window> windows,
            IReadOnlyList<Acceptance> history)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible || windows == null || history == null)
                return (status, null);

            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            var owners = new Dictionary<string, Window>(StringComparer.Ordinal);
            foreach (var window in windows)
            {
                if (string.IsNullOrWhiteSpace(window.Id) || window.PriceGrosze < 0 ||
                    window.Required == null || window.Required.Count == 0 ||
                    !remaining.TryAdd(window.Id, window.Required.Count))
                    return (status, null);

                foreach (var pane in window.Required)
                    if (string.IsNullOrWhiteSpace(pane) || !owners.TryAdd(pane, window))
                        return (status, null);
            }

            const int minutesPerDay = 24 * 60;
            var totals = new SortedDictionary<long, long>();
            var accepted = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var entry in history)
            {
                if (entry.Minute < previous || string.IsNullOrWhiteSpace(entry.PaneId) ||
                    !owners.TryGetValue(entry.PaneId, out var window))
                    return (status, null);

                previous = entry.Minute;
                if (!accepted.Add(entry.PaneId) || --remaining[window.Id] != 0)
                    continue;

                long day = entry.Minute / minutesPerDay;
                totals.TryGetValue(day, out long total);
                if (window.PriceGrosze > long.MaxValue - total)
                    return (status, null);
                totals[day] = total + window.PriceGrosze;
            }

            var incomplete = new List<string>();
            foreach (var pair in remaining)
                if (pair.Value > 0) incomplete.Add(pair.Key);
            incomplete.Sort(StringComparer.Ordinal);
            return (status, new Report(totals, incomplete));
        }
    }
}
