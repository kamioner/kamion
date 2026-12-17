using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BikeRescueStop
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Selected }

        public sealed class Stop
        {
            public string Id;
            // Absolute simulation minutes from the same epoch. Arrival includes the diversion.
            public long ArrivalMinute;
            public long ClosingMinute;
            public int DetourMinutes;
            public IReadOnlyDictionary<string, int> Shortages;
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string StopId;
            public readonly long Total;
            public readonly IReadOnlyDictionary<string, int> Delivery;

            internal Result(Status state, string id = null, long total = 0,
                Dictionary<string, int> delivery = null)
            {
                State = state;
                StopId = id;
                Total = total;
                Delivery = delivery ?? new Dictionary<string, int>(StringComparer.Ordinal);
            }
        }

        public static Result Choose(CargoFit.Feature? declared, int maxDetourMinutes,
            IReadOnlyDictionary<string, int> stock, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);

            if (maxDetourMinutes < 0 || stock == null || stops == null)
                return new Result(Status.InvalidInput);

            var available = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.Key) || item.Value < 0 ||
                    !available.TryAdd(item.Key, item.Value))
                    return new Result(Status.InvalidInput);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Stop best = null;
            long bestTotal = 0;
            foreach (var stop in stops)
            {
                if (stop == null || string.IsNullOrWhiteSpace(stop.Id) || !ids.Add(stop.Id) ||
                    stop.ArrivalMinute < 0 || stop.ClosingMinute < 0 ||
                    stop.DetourMinutes < 0 || stop.Shortages == null)
                    return new Result(Status.InvalidInput);

                // At most int.MaxValue dictionary entries of at most int.MaxValue bikes fit in long.
                long total = 0;
                foreach (var need in stop.Shortages)
                {
                    if (string.IsNullOrWhiteSpace(need.Key) || need.Value < 0)
                        return new Result(Status.InvalidInput);
                    if (available.TryGetValue(need.Key, out int count))
                        total = checked(total + Math.Min(count, need.Value));
                }

                if (stop.ArrivalMinute >= stop.ClosingMinute ||
                    stop.DetourMinutes > maxDetourMinutes || total == 0) continue;

                if (best == null || total > bestTotal ||
                    (total == bestTotal && (stop.DetourMinutes < best.DetourMinutes ||
                    (stop.DetourMinutes == best.DetourMinutes &&
                     string.CompareOrdinal(stop.Id, best.Id) < 0))))
                {
                    best = stop;
                    bestTotal = total;
                }
            }

            if (best == null) return new Result(Status.NoSolution);
            var delivery = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var need in best.Shortages)
                if (need.Value > 0 && available.TryGetValue(need.Key, out int count) && count > 0)
                    delivery.Add(need.Key, Math.Min(count, need.Value));

            return new Result(Status.Selected, best.Id, bestTotal, delivery);
        }
    }
}
