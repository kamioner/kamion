using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetSweep
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Planned }

        public readonly struct Stop
        {
            public readonly string PlaceId;
            public readonly IReadOnlyList<(string TypeId, long Count)> Stock;

            public Stop(string placeId, params (string TypeId, long Count)[] stock)
            {
                PlaceId = placeId;
                Stock = stock;
            }
        }

        // Equal stacks at one visit occupy StackCount slots. StopIndex is zero-based.
        public readonly struct Pickup
        {
            public readonly int StopIndex;
            public readonly string PlaceId, TypeId;
            public readonly long PerStack, StackCount;

            internal Pickup(int stop, string place, string type, long size, long count)
            {
                StopIndex = stop;
                PlaceId = place;
                TypeId = type;
                PerStack = size;
                StackCount = count;
            }
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly long Collected;
            public readonly IReadOnlyList<Pickup> Pickups;
            public readonly IReadOnlyList<(string PlaceId, string TypeId, long Count)> Backlog;

            internal Result(Status state, long collected = 0, List<Pickup> pickups = null,
                List<(string, string, long)> backlog = null)
            {
                State = state;
                Collected = collected;
                Pickups = pickups?.AsReadOnly();
                Backlog = backlog?.AsReadOnly();
            }
        }

        // Each visit supplies fresh stock. Only the backlog combines repeated visits.
        public static Result Plan(CargoFit.Feature? declared, long freeSlots,
            IReadOnlyList<(string TypeId, long Limit)> types, IReadOnlyList<Stop> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (freeSlots < 0 || types == null || route == null) return new Result(Status.InvalidData);

            var limits = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var type in types)
            {
                if (string.IsNullOrWhiteSpace(type.TypeId) || type.Limit <= 0 ||
                    !limits.TryAdd(type.TypeId, type.Limit)) return new Result(Status.InvalidData);
            }

            var candidates = new List<Pickup>();
            var remaining = new Dictionary<(string Place, string Type), long>();
            long total = 0;
            for (int i = 0; i < route.Count; i++)
            {
                var stop = route[i];
                if (string.IsNullOrWhiteSpace(stop.PlaceId) || stop.Stock == null)
                    return new Result(Status.InvalidData);

                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var (type, count) in stop.Stock)
                {
                    if (string.IsNullOrWhiteSpace(type) || !limits.TryGetValue(type, out long limit) ||
                        !seen.Add(type) || count < 0 || count > long.MaxValue - total)
                        return new Result(Status.InvalidData);

                    total += count; // Bounds every subtotal and selected product below.
                    var key = (stop.PlaceId, type);
                    remaining.TryGetValue(key, out long previous);
                    remaining[key] = previous + count;
                    if (count >= limit)
                        candidates.Add(new Pickup(i, stop.PlaceId, type, limit, count / limit));
                    if (count % limit != 0)
                        candidates.Add(new Pickup(i, stop.PlaceId, type, count % limit, 1));
                }
            }

            // Each slot costs the same. Full stacks followed by the remainder give
            // the maximum gain for any number of slots assigned to this visit/type.
            candidates.Sort((a, b) => b.PerStack != a.PerStack
                ? b.PerStack.CompareTo(a.PerStack) : RouteOrder(a, b));
            var selected = new List<Pickup>();
            long collected = 0;
            foreach (var item in candidates)
            {
                if (freeSlots == 0) break;
                long stacks = Math.Min(freeSlots, item.StackCount);
                long units = stacks * item.PerStack;
                selected.Add(new Pickup(item.StopIndex, item.PlaceId, item.TypeId, item.PerStack, stacks));
                freeSlots -= stacks;
                collected += units;
                remaining[(item.PlaceId, item.TypeId)] -= units;
            }

            selected.Sort(RouteOrder);
            var backlog = new List<(string Place, string Type, long Count)>();
            foreach (var pair in remaining)
                if (pair.Value > 0) backlog.Add((pair.Key.Place, pair.Key.Type, pair.Value));
            backlog.Sort((a, b) => a.Place != b.Place ? string.CompareOrdinal(a.Place, b.Place)
                : string.CompareOrdinal(a.Type, b.Type));
            var state = total > 0 && collected == 0 ? Status.Infeasible : Status.Planned;
            return new Result(state, collected, selected, backlog);
        }

        static int RouteOrder(Pickup a, Pickup b)
        {
            if (a.StopIndex != b.StopIndex) return a.StopIndex.CompareTo(b.StopIndex);
            int type = string.CompareOrdinal(a.TypeId, b.TypeId);
            return type != 0 ? type : b.PerStack.CompareTo(a.PerStack);
        }
    }
}
