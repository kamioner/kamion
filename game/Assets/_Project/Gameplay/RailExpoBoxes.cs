using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class RailExpoBoxes
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly IReadOnlyList<(string ClassId, long Deliver, long Collect)> Lines;

            public Stop(string id, params (string ClassId, long Deliver, long Collect)[] lines)
            {
                Id = id;
                Lines = lines;
            }
        }

        public sealed class Result
        {
            public IReadOnlyDictionary<string, long> Initial { get; }
            public long Peak { get; }
            // Null means departure when FirstExcess has a value.
            public (string StopId, long Units)? FirstExcess { get; }
            public bool Feasible => !FirstExcess.HasValue;

            internal Result(SortedDictionary<string, long> initial, long peak,
                (string StopId, long Units)? firstExcess)
            {
                Initial = new ReadOnlyDictionary<string, long>(initial);
                Peak = peak;
                FirstExcess = firstExcess;
            }
        }

        // Invalid definitions throw ArgumentException. Counts must fit Int64.
        public static (CargoFit.Verdict Status, Result Plan) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<string> classes,
            IReadOnlyList<Stop> route, long limit)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (limit < 0) throw new ArgumentOutOfRangeException(nameof(limit));
            if (classes == null) throw new ArgumentNullException(nameof(classes));
            if (route == null) throw new ArgumentNullException(nameof(route));

            var initial = new SortedDictionary<string, long>(StringComparer.Ordinal);
            var balance = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (string id in classes)
            {
                if (string.IsNullOrWhiteSpace(id) || balance.ContainsKey(id))
                    throw new ArgumentException("Expected unique class IDs.", nameof(classes));
                initial.Add(id, 0);
                balance.Add(id, 0);
            }

            var stops = new HashSet<string>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            checked
            {
                foreach (var stop in route)
                {
                    if (string.IsNullOrWhiteSpace(stop.Id) || !stops.Add(stop.Id) || stop.Lines == null)
                        throw new ArgumentException("Invalid or duplicate stop.", nameof(route));
                    seen.Clear();
                    foreach (var (id, deliver, collect) in stop.Lines)
                    {
                        if (id == null || !balance.ContainsKey(id) || !seen.Add(id))
                            throw new ArgumentException("Expected one line per referenced class.", nameof(route));
                        if (deliver < 0 || collect < 0)
                            throw new ArgumentOutOfRangeException(nameof(route));

                        // A pickup cannot cover a delivery at this same stop.
                        long afterDelivery = balance[id] - deliver;
                        initial[id] = Math.Max(initial[id], -afterDelivery);
                        balance[id] = afterDelivery + collect;
                    }
                }

                long load = 0;
                foreach (long count in initial.Values) load += count;
                long peak = load;
                (string StopId, long Units)? excess = null;
                if (load > limit) excess = (null, load - limit);

                foreach (var stop in route)
                {
                    // Only departure and completed pickups can set a new maximum.
                    foreach (var line in stop.Lines) load -= line.Deliver;
                    foreach (var line in stop.Lines) load += line.Collect;
                    peak = Math.Max(peak, load);
                    if (!excess.HasValue && load > limit) excess = (stop.Id, load - limit);
                }
                return (status, new Result(initial, peak, excess));
            }
        }
    }
}
