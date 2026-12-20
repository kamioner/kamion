using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishHeaterPeak
    {
        public enum Status { Blocked, InvalidData, Sufficient, DeliveryRequired }

        public readonly struct Reservation
        {
            public readonly string Id, StationId, FuelId;
            public readonly long FromMinute, ToMinute, Count;

            public Reservation(string id, string stationId, string fuelId, long fromMinute,
                long toMinute, long count)
            {
                Id = id;
                StationId = stationId;
                FuelId = fuelId;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                Count = count;
            }
        }

        public readonly struct Demand
        {
            public readonly string FuelId;
            public readonly long Peak, ToDeliver;

            internal Demand(string fuelId, long peak, long stock)
            {
                FuelId = fuelId;
                Peak = peak;
                ToDeliver = Math.Max(0, peak - stock);
            }
        }

        private sealed class Fuel
        {
            public readonly long Stock;
            public long Active, Peak;

            public Fuel(long stock) => Stock = stock;
        }

        // Stock defines the fuel catalogue. A valid shortage still returns the delivery plan.
        public static (CargoFit.Verdict Fit, Status State, IReadOnlyList<Demand> Plan) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<(string FuelId, long Count)> stock,
            IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);

            if (stock == null || reservations == null || reservations.Count > int.MaxValue / 2)
                return (fit, Status.InvalidData, null);

            var fuels = new SortedDictionary<string, Fuel>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.FuelId) || item.Count < 0 ||
                    fuels.ContainsKey(item.FuelId))
                    return (fit, Status.InvalidData, null);
                fuels.Add(item.FuelId, new Fuel(item.Count));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<(long Minute, long Delta, string Id, Fuel Fuel)>();
            foreach (var r in reservations)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) ||
                    string.IsNullOrWhiteSpace(r.StationId) || string.IsNullOrWhiteSpace(r.FuelId) ||
                    !fuels.TryGetValue(r.FuelId, out var fuel) || r.Count <= 0 ||
                    r.FromMinute < 0 || r.ToMinute <= r.FromMinute)
                    return (fit, Status.InvalidData, null);

                events.Add((r.FromMinute, r.Count, r.Id, fuel));
                events.Add((r.ToMinute, -r.Count, r.Id, fuel));
            }

            events.Sort((a, b) =>
            {
                int time = a.Minute.CompareTo(b.Minute);
                if (time != 0) return time;
                // [from, to) makes returned heaters available for immediate reuse.
                int phase = Math.Sign(a.Delta).CompareTo(Math.Sign(b.Delta));
                return phase != 0 ? phase : string.CompareOrdinal(a.Id, b.Id);
            });

            foreach (var e in events)
            {
                var fuel = e.Fuel;
                if (e.Delta > 0 && fuel.Active > long.MaxValue - e.Delta)
                    return (fit, Status.InvalidData, null);
                fuel.Active += e.Delta;
                fuel.Peak = Math.Max(fuel.Peak, fuel.Active);
            }

            var plan = new List<Demand>(fuels.Count);
            var state = Status.Sufficient;
            foreach (var pair in fuels)
            {
                var demand = new Demand(pair.Key, pair.Value.Peak, pair.Value.Stock);
                if (demand.ToDeliver > 0) state = Status.DeliveryRequired;
                plan.Add(demand);
            }
            return (fit, state, plan.AsReadOnly());
        }
    }
}
