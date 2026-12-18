using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamLoadDepth
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // Inclusive, one-based rows from the rear doors. Fill consecutive slots
        // starting at FirstSlot, wrapping at rowCapacity. Includes missing rows.
        public readonly struct Placement
        {
            public readonly string Id;
            public readonly int Stop, Pallets, FirstSlot;
            public readonly long FirstRow, LastRow;

            internal Placement(string id, int stop, int pallets, long row, int slot, long last)
            {
                Id = id;
                Stop = stop;
                Pallets = pallets;
                FirstRow = row;
                FirstSlot = slot;
                LastRow = last;
            }
        }

        public static (Status State, IReadOnlyList<Placement> Plan, long MissingRows) PlanLoad(
            CargoFit.Feature? declared, IReadOnlyList<(string Id, int Stop, int Pallets)> loads,
            int rowCapacity, int availableRows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            var empty = Array.Empty<Placement>();
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, empty, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, empty, 0);
            if (loads == null || rowCapacity <= 0 || availableRows < 0)
                return (Status.InvalidInput, empty, 0);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<(string Id, int Stop, int Pallets)>();
            foreach (var load in loads)
            {
                if (string.IsNullOrWhiteSpace(load.Id) || !ids.Add(load.Id) ||
                    load.Stop < 0 || load.Pallets < 0)
                    return (Status.InvalidInput, empty, 0);
                if (load.Pallets > 0) sorted.Add(load);
            }
            sorted.Sort((a, b) => a.Stop != b.Stop
                ? a.Stop.CompareTo(b.Stop) : string.CompareOrdinal(a.Id, b.Id));

            // At most int.MaxValue loads of int.MaxValue pallets fit in long.
            var plan = new List<Placement>(sorted.Count);
            long rows = 0;
            int previousStop = -1, used = 0;
            foreach (var load in sorted)
            {
                if (load.Stop != previousStop) used = 0;
                long first = used == 0 ? rows + 1 : rows;
                long total = (long)used + load.Pallets;
                rows = first + (total - 1) / rowCapacity;
                plan.Add(new Placement(load.Id, load.Stop, load.Pallets, first, used + 1, rows));
                used = (int)(total % rowCapacity);
                previousStop = load.Stop;
            }
            long missing = Math.Max(0L, rows - availableRows);
            return (missing == 0 ? Status.Success : Status.NoSolution, plan.AsReadOnly(), missing);
        }
    }
}
