using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageFeedStock
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly int Portions;

            public Stop(string id, int portions)
            {
                Id = id;
                Portions = portions;
            }
        }

        public enum Outcome { InvalidData, Unavailable, Infeasible, Planned }

        public sealed class Plan
        {
            public long Cartons { get; }
            public IReadOnlyList<(string Id, long Remaining)> Stops { get; }

            internal Plan(long cartons, (string Id, long Remaining)[] stops)
            {
                Cartons = cartons;
                Stops = Array.AsReadOnly(stops);
            }
        }

        // Remaining counts all portions on board, including unopened cartons.
        public static (CargoFit.Verdict Fit, Outcome Status, Plan Load) Calculate(
            CargoFit.Feature? declared, int portionsPerCarton, IReadOnlyList<Stop> stops,
            long? availableCartons = null)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Unavailable, null);

            if (portionsPerCarton <= 0 || availableCartons < 0 || stops == null || stops.Count == 0)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            // Int32 count and demand bound even the rounded load below Int64.MaxValue.
            long total = 0;
            for (int i = 0; i < stops.Count; i++)
            {
                var stop = stops[i];
                if (string.IsNullOrWhiteSpace(stop.Id) || !ids.Add(stop.Id) || stop.Portions < 0)
                    return (fit, Outcome.InvalidData, null);
                total += stop.Portions;
            }

            long cartons = (total + portionsPerCarton - 1) / portionsPerCarton;
            if (cartons > availableCartons)
                return (fit, Outcome.Infeasible, null);

            long remaining = cartons * portionsPerCarton;
            var balances = new (string Id, long Remaining)[stops.Count];
            for (int i = 0; i < stops.Count; i++)
            {
                var stop = stops[i];
                remaining -= stop.Portions;
                balances[i] = (stop.Id, remaining);
            }
            return (fit, Outcome.Planned, new Plan(cartons, balances));
        }
    }
}
