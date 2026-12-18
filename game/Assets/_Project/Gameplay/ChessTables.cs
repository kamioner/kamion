using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessTables
    {
        public readonly struct Table
        {
            public readonly string Id;
            public readonly int LengthMm, DepthMm;

            public Table(string id, int lengthMm, int depthMm)
            {
                Id = id;
                LengthMm = lengthMm;
                DepthMm = depthMm;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyDictionary<string, int> CapacityById { get; }
            public IReadOnlyList<string> SelectedIds { get; }
            public int MissingBoards { get; }
            public bool Feasible => MissingBoards == 0;

            internal Plan(Dictionary<string, int> capacities, List<string> selected, int missing)
            {
                CapacityById = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(capacities);
                SelectedIds = selected.AsReadOnly();
                MissingBoards = missing;
            }
        }

        // Margins apply at both ends of each axis. Invalid input throws only after cargo approval.
        public static (CargoFit.Verdict Status, Plan Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Table> tables, int requiredBoards,
            int boardSideMm, int gapMm, int endMarginMm, int depthMarginMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (tables == null) throw new ArgumentNullException(nameof(tables));
            if (requiredBoards < 0) throw new ArgumentOutOfRangeException(nameof(requiredBoards));
            if (boardSideMm <= 0) throw new ArgumentOutOfRangeException(nameof(boardSideMm));
            if (gapMm < 0) throw new ArgumentOutOfRangeException(nameof(gapMm));
            if (endMarginMm < 0) throw new ArgumentOutOfRangeException(nameof(endMarginMm));
            if (depthMarginMm < 0) throw new ArgumentOutOfRangeException(nameof(depthMarginMm));

            var capacities = new Dictionary<string, int>(StringComparer.Ordinal);
            var candidates = new List<string>();
            foreach (var table in tables)
            {
                if (string.IsNullOrWhiteSpace(table.Id) || capacities.ContainsKey(table.Id))
                    throw new ArgumentException("Expected unique nonblank table IDs.", nameof(tables));
                if (table.LengthMm <= 0 || table.DepthMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(tables));

                long length = table.LengthMm - 2L * endMarginMm;
                long depth = table.DepthMm - 2L * depthMarginMm;
                // The first board needs no gap. Each additional board needs one.
                int count = length < boardSideMm || depth < boardSideMm ? 0
                    : checked((int)(1 + (length - boardSideMm) / (boardSideMm + (long)gapMm)));
                capacities.Add(table.Id, count);
                if (count > 0) candidates.Add(table.Id);
            }

            // The first k tables maximize capacity among all k-table subsets.
            candidates.Sort((a, b) =>
            {
                int order = capacities[b].CompareTo(capacities[a]);
                return order != 0 ? order : string.CompareOrdinal(a, b);
            });

            int remaining = requiredBoards;
            var selected = new List<string>();
            foreach (string id in candidates)
            {
                if (remaining == 0) break;
                remaining = Math.Max(0, remaining - capacities[id]);
                selected.Add(id);
            }

            if (remaining > 0) selected.Clear();
            return (fit.Status, new Plan(capacities, selected, remaining));
        }
    }
}
