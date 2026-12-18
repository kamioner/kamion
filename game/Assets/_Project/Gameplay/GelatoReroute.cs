using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoReroute
    {
        public enum Outcome { Blocked, InvalidInput, Unreachable, Selected }

        // Arrival and window bounds are absolute simulation minutes.
        // Energy inputs are totals for each leg, including any wait until opening.
        public readonly struct Warehouse
        {
            public readonly string Id;
            public readonly long Arrival, Opens, Closes, DriveWh, WaitWh;

            public Warehouse(string id, long arrival, long opens, long closes, long driveWh, long waitWh)
            {
                Id = id;
                Arrival = arrival;
                Opens = opens;
                Closes = closes;
                DriveWh = driveWh;
                WaitWh = waitWh;
            }
        }

        public readonly struct Selection
        {
            public readonly string Id;
            public readonly long Start, End, RemainingWh;

            internal Selection(string id, long start, long end, long remainingWh)
            {
                Id = id;
                Start = start;
                End = end;
                RemainingWh = remainingWh;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Selection? Choice) Choose(
            CargoFit.Feature? declared, long energyWh, long reserveWh, long unloadMinutes,
            IReadOnlyList<Warehouse> warehouses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);
            if (energyWh < 0 || reserveWh < 0 || unloadMinutes <= 0 || warehouses == null)
                return (fit, Outcome.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Selection? best = null;
            foreach (var w in warehouses)
            {
                if (string.IsNullOrWhiteSpace(w.Id) || w.Id.Trim() != w.Id || !ids.Add(w.Id) ||
                    w.Arrival < 0 || w.Opens < 0 || w.Closes <= w.Opens ||
                    w.DriveWh < 0 || w.WaitWh < 0 || w.DriveWh > long.MaxValue - w.WaitWh)
                    return (fit, Outcome.InvalidInput, null);

                long start = Math.Max(w.Arrival, w.Opens);
                if (start > long.MaxValue - unloadMinutes)
                    return (fit, Outcome.InvalidInput, null);

                long end = start + unloadMinutes;
                // Nonnegative costs make the remaining energy lowest after waiting.
                long remaining = energyWh - (w.DriveWh + w.WaitWh);
                if (remaining < reserveWh || end > w.Closes)
                    continue;

                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(w.Id, best.Value.Id) < 0))
                    best = new Selection(w.Id, start, end, remaining);
            }

            return (fit, best.HasValue ? Outcome.Selected : Outcome.Unreachable, best);
        }
    }
}
