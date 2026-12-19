using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsDetour
    {
        public enum Status { CargoBlocked, InvalidData, Infeasible, NoBenefit, Selected }

        public readonly struct Part
        {
            public readonly string Id;
            public readonly long Units;

            public Part(string id, long units)
            {
                Id = id;
                Units = units;
            }
        }

        // All alternatives connect the same two points. Minutes never wrap at midnight.
        public sealed class Detour
        {
            public string Id;
            public long ToWarehouseMinutes, OpenMinute, CloseMinute;
            public long ServiceMinutes, ToWorkshopMinutes;
            public IReadOnlyList<Part> Stock;
        }

        public sealed class Choice
        {
            public readonly string Id;
            public readonly int CompletedLines;
            public readonly long WarehouseArrival, ServiceStart, ServiceEnd, WorkshopArrival;

            internal Choice(string id, int lines, long arrival, long start, long end, long finish)
            {
                Id = id;
                CompletedLines = lines;
                WarehouseArrival = arrival;
                ServiceStart = start;
                ServiceEnd = end;
                WorkshopArrival = finish;
            }
        }

        public static (CargoFit.Verdict Fit, Status State, Choice Result) Choose(
            CargoFit.Feature? declared, long departureMinute, long deadlineMinute,
            IReadOnlyList<Part> missing, IReadOnlyList<Detour> options)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoBlocked, null);

            var invalid = (fit, Status.InvalidData, (Choice)null);
            if (departureMinute < 0 || deadlineMinute < 0 || missing == null || options == null)
                return invalid;

            var needs = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var part in missing)
            {
                if (!ValidId(part.Id) || part.Units <= 0 || needs.ContainsKey(part.Id))
                    return invalid;
                needs.Add(part.Id, part.Units);
            }

            var routes = new HashSet<string>(StringComparer.Ordinal);
            var products = new HashSet<string>(StringComparer.Ordinal);
            Choice best = null;
            bool feasible = false;
            foreach (var route in options)
            {
                if (route == null || !ValidId(route.Id) || !routes.Add(route.Id) ||
                    route.Stock == null || route.ToWarehouseMinutes < 0 ||
                    route.OpenMinute < 0 || route.CloseMinute < route.OpenMinute ||
                    route.ServiceMinutes < 0 || route.ToWorkshopMinutes < 0)
                    return invalid;

                products.Clear();
                int lines = 0;
                foreach (var part in route.Stock)
                {
                    if (!ValidId(part.Id) || part.Units < 0 || !products.Add(part.Id))
                        return invalid;
                    if (needs.TryGetValue(part.Id, out long units) && part.Units >= units)
                        lines++;
                }

                long arrival, start, end, finish;
                try
                {
                    arrival = checked(departureMinute + route.ToWarehouseMinutes);
                    start = Math.Max(arrival, route.OpenMinute);
                    end = checked(start + route.ServiceMinutes);
                    finish = checked(end + route.ToWorkshopMinutes);
                }
                catch (OverflowException)
                {
                    return invalid;
                }

                if (end > route.CloseMinute || finish > deadlineMinute) continue;
                feasible = true;
                if (lines == 0) continue;
                if (best == null || lines > best.CompletedLines ||
                    (lines == best.CompletedLines && (finish < best.WorkshopArrival ||
                    (finish == best.WorkshopArrival && string.CompareOrdinal(route.Id, best.Id) < 0))))
                    best = new Choice(route.Id, lines, arrival, start, end, finish);
            }

            if (best != null) return (fit, Status.Selected, best);
            return (fit, feasible ? Status.NoBenefit : Status.Infeasible, null);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim() && id.IndexOf('\0') < 0;
    }
}
