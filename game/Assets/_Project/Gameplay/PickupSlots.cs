using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupSlots
    {
        public enum Status { Unknown, Incompatible, Invalid, Overflow, Fits, Exceeded }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long? Minute;
            public readonly long? Pallets;

            public Stop(string id, long? minute, long? pallets)
            {
                Id = id;
                Minute = minute;
                Pallets = pallets;
            }
        }

        public readonly struct Balance
        {
            public readonly string Id;
            public readonly long Free;
            public readonly long Shortage;

            internal Balance(string id, long available, long demand)
            {
                Id = id;
                Free = Math.Max(0, available - demand);
                Shortage = Math.Max(0, demand - available);
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? InitiallyFree;
            public readonly IReadOnlyList<Balance> AfterStops;
            public readonly Balance? FirstExceeded;

            internal Result(Status state, long? initiallyFree = null,
                Balance[] balances = null, Balance? firstExceeded = null)
            {
                State = state;
                InitiallyFree = initiallyFree;
                AfterStops = Array.AsReadOnly(balances ?? Array.Empty<Balance>());
                FirstExceeded = firstExceeded;
            }
        }

        // Point events in whole simulation minutes since the scenario epoch.
        public static Result Check(CargoFit.Feature? declared, long? capacity, long? occupied,
            long? disabled, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (capacity == null || occupied == null || disabled == null || stops == null)
                return new Result(Status.Unknown);
            if (capacity < 0 || occupied < 0 || disabled < 0 || occupied > capacity ||
                disabled > capacity - occupied)
                return new Result(Status.Invalid);

            var ordered = new Stop[stops.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < ordered.Length; i++)
            {
                Stop stop = stops[i];
                if (stop.Id == null || stop.Minute == null || stop.Pallets == null)
                    return new Result(Status.Unknown);
                if (string.IsNullOrWhiteSpace(stop.Id) || !ids.Add(stop.Id) ||
                    stop.Minute < 0 || stop.Pallets < 0)
                    return new Result(Status.Invalid);
                ordered[i] = stop;
            }
            Array.Sort(ordered, (a, b) =>
            {
                int time = a.Minute.Value.CompareTo(b.Minute.Value);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            long available = capacity.Value - occupied.Value - disabled.Value;
            long demand = 0;
            Balance? first = null;
            var balances = new Balance[ordered.Length];
            for (int i = 0; i < ordered.Length; i++)
            {
                long pallets = ordered[i].Pallets.Value;
                if (pallets > long.MaxValue - demand) return new Result(Status.Overflow);
                demand += pallets;
                balances[i] = new Balance(ordered[i].Id, available, demand);
                if (!first.HasValue && demand > available) first = balances[i];
            }
            return new Result(first.HasValue ? Status.Exceeded : Status.Fits, available, balances, first);
        }
    }
}
