using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingRadioPeak
    {
        public enum Status { Unknown, Infeasible, InvalidData, Ok }

        // Times are continuous simulation minutes. Each reservation has its own ID.
        public static (CargoFit.Verdict Fit, Status State,
            IReadOnlyList<(string BandId, long Peak, long ToDeliver)> Bands) Calculate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string BandId, long Stock)> inventory,
            IReadOnlyList<(string Id, string BandId, long From, long Until, long Count)> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return (fit, Status.Unknown, null);
            if (fit == CargoFit.Verdict.Incompatible) return (fit, Status.Infeasible, null);
            if (inventory == null || reservations == null) return (fit, Status.InvalidData, null);

            var bands = new SortedDictionary<string, Band>(StringComparer.Ordinal);
            foreach (var item in inventory)
            {
                if (string.IsNullOrWhiteSpace(item.BandId) || item.Stock < 0 ||
                    bands.ContainsKey(item.BandId))
                    return (fit, Status.InvalidData, null);
                bands.Add(item.BandId, new Band(item.Stock));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in reservations)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) ||
                    string.IsNullOrWhiteSpace(r.BandId) || !bands.TryGetValue(r.BandId, out var band) ||
                    r.From < 0 || r.Until <= r.From || r.Count <= 0)
                    return (fit, Status.InvalidData, null);

                band.Events.Add((r.From, r.Count, r.Id));
                band.Events.Add((r.Until, -r.Count, r.Id));
            }

            var result = new List<(string, long, long)>(bands.Count);
            foreach (var entry in bands)
            {
                var band = entry.Value;
                band.Events.Sort((a, b) =>
                {
                    int time = a.Minute.CompareTo(b.Minute);
                    if (time != 0) return time;
                    // Half-open intervals release radios before new issues.
                    int kind = (a.Delta > 0).CompareTo(b.Delta > 0);
                    return kind != 0 ? kind : StringComparer.Ordinal.Compare(a.Id, b.Id);
                });

                long active = 0, peak = 0;
                foreach (var e in band.Events)
                {
                    if (e.Delta > long.MaxValue - active) return (fit, Status.InvalidData, null);
                    active += e.Delta;
                    peak = Math.Max(peak, active);
                }
                result.Add((entry.Key, peak, Math.Max(0L, peak - band.Stock)));
            }
            return (fit, Status.Ok, result.AsReadOnly());
        }

        private sealed class Band
        {
            public readonly long Stock;
            public readonly List<(long Minute, long Delta, string Id)> Events =
                new List<(long, long, string)>();

            public Band(long stock) => Stock = stock;
        }
    }
}
