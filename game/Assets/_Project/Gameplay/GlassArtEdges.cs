using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtEdges
    {
        // Zero-based rows increase downwards. Codes describe the installed orientation.
        public readonly struct Pane
        {
            public readonly string Id, Top, Right, Bottom, Left;
            public readonly int Row, Column;

            public Pane(string id, int row, int column, string top, string right, string bottom, string left)
            {
                Id = id;
                Row = row;
                Column = column;
                Top = top;
                Right = right;
                Bottom = bottom;
                Left = left;
            }
        }

        public enum Side { Top, Right, Bottom, Left }

        // NeighborId is null only for an unchecked edge facing an empty cell.
        public readonly struct Edge
        {
            public readonly string PaneId, NeighborId;
            public readonly Side Side;

            internal Edge(string paneId, Side side, string neighborId)
            {
                PaneId = paneId;
                Side = side;
                NeighborId = neighborId;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Edge> Mismatches { get; }
            public IReadOnlyList<Edge> UncheckedEdges { get; }
            public long EmptyCells { get; }

            internal Report(List<Edge> mismatches, List<Edge> uncheckedEdges, long emptyCells)
            {
                Mismatches = mismatches.AsReadOnly();
                UncheckedEdges = uncheckedEdges.AsReadOnly();
                EmptyCells = emptyCells;
            }
        }

        // Compatible with a null report means invalid input. Missing panes are valid.
        public static (CargoFit.Verdict Status, Report Result) Check(
            CargoFit.Feature? declared, int rows, int columns, IReadOnlyList<Pane> panes)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible || rows <= 0 || columns <= 0 || panes == null)
                return (status, null);

            var grid = new Dictionary<(int, int), Pane>();
            var ordered = new SortedDictionary<string, Pane>(StringComparer.Ordinal);
            foreach (var pane in panes)
            {
                var cell = (pane.Row, pane.Column);
                if (pane.Row < 0 || pane.Row >= rows || pane.Column < 0 || pane.Column >= columns ||
                    string.IsNullOrWhiteSpace(pane.Id) || string.IsNullOrWhiteSpace(pane.Top) ||
                    string.IsNullOrWhiteSpace(pane.Right) || string.IsNullOrWhiteSpace(pane.Bottom) ||
                    string.IsNullOrWhiteSpace(pane.Left) || grid.ContainsKey(cell) || ordered.ContainsKey(pane.Id))
                    return (status, null);

                grid.Add(cell, pane);
                ordered.Add(pane.Id, pane);
            }

            var mismatches = new List<Edge>();
            var gaps = new List<Edge>();
            foreach (var pane in ordered.Values)
            {
                int row = pane.Row, col = pane.Column;
                // Only the upper or left pane compares a shared edge.
                if (row > 0 && !grid.ContainsKey((row - 1, col)))
                    gaps.Add(new Edge(pane.Id, Side.Top, null));
                if (col + 1 < columns)
                {
                    if (!grid.TryGetValue((row, col + 1), out var right))
                        gaps.Add(new Edge(pane.Id, Side.Right, null));
                    else if (pane.Right != right.Left)
                        mismatches.Add(new Edge(pane.Id, Side.Right, right.Id));
                }
                if (row + 1 < rows)
                {
                    if (!grid.TryGetValue((row + 1, col), out var below))
                        gaps.Add(new Edge(pane.Id, Side.Bottom, null));
                    else if (pane.Bottom != below.Top)
                        mismatches.Add(new Edge(pane.Id, Side.Bottom, below.Id));
                }
                if (col > 0 && !grid.ContainsKey((row, col - 1)))
                    gaps.Add(new Edge(pane.Id, Side.Left, null));
            }
            return (status, new Report(mismatches, gaps, (long)rows * columns - grid.Count));
        }
    }
}
