using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkSkates
    {
        public enum Status { Ready, Unknown, Incompatible, InvalidData, Infeasible }

        public readonly struct Stock
        {
            public readonly string SizeId;
            public readonly int Serviceable;
            // Null means no supply limit was imposed for this size.
            public readonly int? AvailableForDelivery;

            public Stock(string sizeId, int serviceable, int? availableForDelivery = null)
            {
                SizeId = sizeId;
                Serviceable = serviceable;
                AvailableForDelivery = availableForDelivery;
            }
        }

        public readonly struct Reservation
        {
            public readonly string Id, SizeId;
            public readonly long StartMinute, ReturnMinute;
            public readonly int Pairs;

            public Reservation(string id, string sizeId, long startMinute, long returnMinute, int pairs)
            {
                Id = id;
                SizeId = sizeId;
                StartMinute = startMinute;
                ReturnMinute = returnMinute;
                Pairs = pairs;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string SizeId, int Pairs)> Peaks { get; }
            public IReadOnlyList<(string SizeId, int Pairs)> Deliveries { get; }

            internal Plan(List<(string, int)> peaks, List<(string, int)> deliveries)
            {
                Peaks = peaks.AsReadOnly();
                Deliveries = deliveries.AsReadOnly();
            }
        }

        // Define each supported size once, including sizes with zero local stock.
        public static (Status Status, Plan Plan) Check(CargoFit.Feature? declared,
            IReadOnlyList<Stock> stock, IReadOnlyList<Reservation> reservations, long preparationMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (stock == null || reservations == null || preparationMinutes < 0)
                return (Status.InvalidData, null);

            var sizes = new SortedDictionary<string, Stock>(StringComparer.Ordinal);
            var changes = new Dictionary<string, SortedDictionary<long, long>>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.SizeId) || sizes.ContainsKey(item.SizeId) ||
                    item.Serviceable < 0 || item.AvailableForDelivery < 0)
                    return (Status.InvalidData, null);
                sizes.Add(item.SizeId, item);
                changes.Add(item.SizeId, new SortedDictionary<long, long>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in reservations)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) ||
                    r.SizeId == null || !changes.TryGetValue(r.SizeId, out var timeline) ||
                    r.Pairs <= 0 || r.StartMinute < 0 || r.ReturnMinute <= r.StartMinute ||
                    r.ReturnMinute > long.MaxValue - preparationMinutes)
                    return (Status.InvalidData, null);

                // Net changes at one minute implement [start, ready) even for unsorted input.
                long ready = r.ReturnMinute + preparationMinutes;
                timeline.TryGetValue(r.StartMinute, out long starts);
                timeline.TryGetValue(ready, out long returns);
                timeline[r.StartMinute] = starts + r.Pairs;
                timeline[ready] = returns - r.Pairs;
            }

            var peaks = new List<(string, int)>();
            var deliveries = new List<(string, int)>();
            bool feasible = true;
            foreach (var item in sizes.Values)
            {
                long active = 0;
                int peak = 0;
                foreach (long delta in changes[item.SizeId].Values)
                {
                    active += delta;
                    if (active > int.MaxValue) return (Status.InvalidData, null);
                    peak = Math.Max(peak, (int)active);
                }
                peaks.Add((item.SizeId, peak));
                int needed = peak - item.Serviceable;
                if (needed <= 0) continue;
                if (needed > item.AvailableForDelivery) feasible = false;
                deliveries.Add((item.SizeId, needed));
            }
            if (!feasible) return (Status.Infeasible, null);
            return (Status.Ready, new Plan(peaks, deliveries));
        }
    }
}
