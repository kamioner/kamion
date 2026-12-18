using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class LanePinSets
    {
        public sealed class Result
        {
            public IReadOnlyList<(string LaneId, string SeriesId, int Issued, int Shortage)> Lanes { get; }
            public IReadOnlyDictionary<string, int> Remaining { get; }

            internal Result(List<(string, string, int, int)> lanes, Dictionary<string, int> remaining)
            {
                Lanes = lanes.AsReadOnly();
                Remaining = new ReadOnlyDictionary<string, int>(remaining);
            }
        }

        // Define a known but depleted series with zero pins. Shortage is measured
        // before skipping the lane, so the next lane can still use the full stock.
        public static (CargoFit.Verdict Status, Result Allocation) Allocate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string SeriesId, int Count)> stock,
            IReadOnlyList<(string LaneId, string SeriesId, int Required)> lanes)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (lanes == null) throw new ArgumentNullException(nameof(lanes));

            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var (series, count) in stock)
            {
                if (string.IsNullOrWhiteSpace(series) || remaining.ContainsKey(series))
                    throw new ArgumentException("Expected a unique series ID.", nameof(stock));
                if (count < 0) throw new ArgumentOutOfRangeException(nameof(stock));
                remaining.Add(series, count);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<(string, string, int, int)>(lanes.Count);
            foreach (var (lane, series, required) in lanes)
            {
                if (string.IsNullOrWhiteSpace(lane) || !seen.Add(lane))
                    throw new ArgumentException("Expected a unique lane ID.", nameof(lanes));
                if (string.IsNullOrWhiteSpace(series) || !remaining.TryGetValue(series, out int available))
                    throw new ArgumentException("Expected a defined series ID.", nameof(lanes));
                if (required <= 0) throw new ArgumentOutOfRangeException(nameof(lanes));

                if (available < required)
                    results.Add((lane, series, 0, checked(required - available)));
                else
                {
                    remaining[series] = checked(available - required);
                    results.Add((lane, series, required, 0));
                }
            }
            return (status, new Result(results, remaining));
        }
    }
}
