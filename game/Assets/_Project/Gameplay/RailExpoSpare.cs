using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoSpare
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Selected }

        public sealed class Warehouse
        {
            public string Id;
            public long OutboundMinutes, ReturnMinutes, PickingMinutes;
            public (string PartId, int Quantity)[] Stock;
            public (long Open, long Close)[] Windows;
        }

        public readonly struct Trip
        {
            public readonly string WarehouseId;
            public readonly long Arrival, PickingStart, PickingEnd, HallReturn, MarginMinutes;
            public long WaitingMinutes => PickingStart - Arrival;

            internal Trip(string id, long arrival, long start, long end, long back, long show)
            {
                WarehouseId = id;
                Arrival = arrival;
                PickingStart = start;
                PickingEnd = end;
                HallReturn = back;
                MarginMinutes = show - back;
            }
        }

        // Continuous simulation minutes. A negative margin reports a late return.
        public static (CargoFit.Verdict Verdict, Outcome Status, Trip? Plan) Select(
            CargoFit.Feature? declared, long departure, long show, string[] catalogue,
            (string PartId, int Quantity)[] requiredParts, Warehouse[] warehouses)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Blocked, null);

            var invalid = (verdict, Outcome.InvalidData, (Trip?)null);
            if (departure < 0 || show < departure || catalogue == null || warehouses == null ||
                requiredParts == null || requiredParts.Length == 0)
                return invalid;

            var parts = new HashSet<string>(StringComparer.Ordinal);
            foreach (string part in catalogue)
                if (string.IsNullOrWhiteSpace(part) || !parts.Add(part))
                    return invalid;

            if (!TryIndex(requiredParts, parts, out var needs))
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Trip? best = null;
            foreach (var site in warehouses)
            {
                if (site == null || string.IsNullOrWhiteSpace(site.Id) || !ids.Add(site.Id) ||
                    site.OutboundMinutes < 0 || site.ReturnMinutes < 0 || site.PickingMinutes <= 0 ||
                    site.Windows == null || site.OutboundMinutes > long.MaxValue - departure ||
                    !TryIndex(site.Stock, parts, out var stock))
                    return invalid;

                long arrival = departure + site.OutboundMinutes;
                bool complete = true;
                foreach (var need in needs)
                    if (!stock.TryGetValue(need.Key, out int count) || count < need.Value)
                    {
                        complete = false;
                        break;
                    }

                var seen = new HashSet<(long, long)>();
                foreach (var window in site.Windows)
                {
                    if (window.Open < 0 || window.Close <= window.Open || !seen.Add(window))
                        return invalid;

                    long start = Math.Max(arrival, window.Open);
                    // Never join partial windows. Check room before adding the duration.
                    if (!complete || site.PickingMinutes > window.Close - start)
                        continue;

                    long end = start + site.PickingMinutes;
                    if (site.ReturnMinutes > long.MaxValue - end)
                        return invalid;
                    long back = end + site.ReturnMinutes;
                    if (!best.HasValue || back < best.Value.HallReturn ||
                        (back == best.Value.HallReturn &&
                         string.CompareOrdinal(site.Id, best.Value.WarehouseId) < 0))
                        best = new Trip(site.Id, arrival, start, end, back, show);
                }
            }

            return (verdict, best.HasValue ? Outcome.Selected : Outcome.Infeasible, best);
        }

        private static bool TryIndex((string PartId, int Quantity)[] items,
            HashSet<string> catalogue, out Dictionary<string, int> index)
        {
            index = new Dictionary<string, int>(StringComparer.Ordinal);
            if (items == null) return false;
            foreach (var item in items)
            {
                if (item.Quantity <= 0 || !catalogue.Contains(item.PartId) ||
                    index.ContainsKey(item.PartId))
                    return false;
                index.Add(item.PartId, item.Quantity);
            }
            return true;
        }
    }
}
