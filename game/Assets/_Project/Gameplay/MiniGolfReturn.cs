using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfReturn
    {
        public enum Outcome { InvalidData, Infeasible, Selected }

        // Arrival includes travel. UnloadMinutes covers the entire return load.
        public readonly struct Depot
        {
            public readonly string Id;
            public readonly int FreeSlots, FuelMl;
            public readonly long Arrival, Open, Close, UnloadMinutes, EntryGrosze;

            public Depot(string id, int freeSlots, long arrival, long open, long close,
                long unloadMinutes, long entryGrosze, int fuelMl)
            {
                Id = id;
                FreeSlots = freeSlots;
                Arrival = arrival;
                Open = open;
                Close = close;
                UnloadMinutes = unloadMinutes;
                EntryGrosze = entryGrosze;
                FuelMl = fuelMl;
            }
        }

        public readonly struct Choice
        {
            public readonly string Id;
            public readonly long WaitMinutes, Start, Finish, FuelGrosze, TotalGrosze;

            internal Choice(Depot depot, long start, long fuel, long total)
            {
                Id = depot.Id;
                WaitMinutes = start - depot.Arrival;
                Start = start;
                Finish = start + depot.UnloadMinutes;
                FuelGrosze = fuel;
                TotalGrosze = total;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Choice? Best) Choose(
            CargoFit.Feature? declared, int pallets, int groszePerLitre, IReadOnlyList<Depot> depots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);
            if (pallets <= 0 || groszePerLitre <= 0 || depots == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Choice? best = null;
            foreach (var d in depots)
            {
                if (string.IsNullOrWhiteSpace(d.Id) || d.Id != d.Id.Trim() || !ids.Add(d.Id) ||
                    d.FreeSlots < 0 || d.Arrival < 0 || d.Open < 0 || d.Close <= d.Open ||
                    d.UnloadMinutes <= 0 || d.EntryGrosze < 0 || d.FuelMl < 0)
                    return (fit, Outcome.InvalidData, null);

                // Two nonnegative Int32 factors plus half a grosz fit in Int64.
                long fuel = ((long)d.FuelMl * groszePerLitre + 500) / 1000;
                if (d.EntryGrosze > long.MaxValue - fuel)
                    return (fit, Outcome.InvalidData, null);

                long start = Math.Max(d.Arrival, d.Open);
                if (d.FreeSlots < pallets || d.UnloadMinutes > d.Close - start)
                    continue;

                long total = d.EntryGrosze + fuel;
                if (!best.HasValue || total < best.Value.TotalGrosze ||
                    (total == best.Value.TotalGrosze && string.CompareOrdinal(d.Id, best.Value.Id) < 0))
                    best = new Choice(d, start, fuel, total);
            }
            return (fit, best.HasValue ? Outcome.Selected : Outcome.Infeasible, best);
        }
    }
}
