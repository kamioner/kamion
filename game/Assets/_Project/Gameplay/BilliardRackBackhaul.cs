using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardRackBackhaul
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long Racks;

            public Stop(string id, long racks)
            {
                Id = id;
                Racks = racks;
            }
        }

        public readonly struct Occupancy
        {
            public readonly string StopId;
            public readonly long TotalRacks;
            public readonly long Places;

            internal Occupancy(string stopId, long totalRacks, long places)
            {
                StopId = stopId;
                TotalRacks = totalRacks;
                Places = places;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public IReadOnlyList<Occupancy> AfterStops { get; }
            public string FirstOverLimitId { get; }
            public bool Feasible => Fit == CargoFit.Verdict.Compatible && FirstOverLimitId == null;

            internal Result(CargoFit.Verdict fit, Occupancy[] rows, string firstOverLimitId)
            {
                Fit = fit;
                AfterStops = Array.AsReadOnly(rows);
                FirstOverLimitId = firstOverLimitId;
            }
        }

        // Project the whole route, including stops beyond the first capacity breach.
        public static Result Evaluate(CargoFit.Feature? declared, long racksPerStack,
            long placeLimit, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Array.Empty<Occupancy>(), null);

            if (racksPerStack <= 0) throw new ArgumentOutOfRangeException(nameof(racksPerStack));
            if (placeLimit < 0) throw new ArgumentOutOfRangeException(nameof(placeLimit));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rows = new Occupancy[stops.Count];
            long total = 0;
            string first = null;
            for (int i = 0; i < rows.Length; i++)
            {
                Stop stop = stops[i];
                if (string.IsNullOrWhiteSpace(stop.Id) || !ids.Add(stop.Id))
                    throw new ArgumentException($"Missing or duplicate stop ID at index {i}.", nameof(stops));
                if (stop.Racks < 0)
                    throw new ArgumentOutOfRangeException(nameof(stops), $"Negative rack count at index {i}.");

                total = checked(total + stop.Racks);
                // Round once across clubs without adding capacity to a near-maximal total.
                long places = total == 0 ? 0 : 1 + (total - 1) / racksPerStack;
                rows[i] = new Occupancy(stop.Id, total, places);
                if (first == null && places > placeLimit) first = stop.Id;
            }
            return new Result(fit, rows, first);
        }
    }
}
