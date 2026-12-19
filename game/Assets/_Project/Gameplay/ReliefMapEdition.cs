using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapEdition
    {
        public enum Outcome { Skipped, InvalidData, Infeasible, Selected }

        public readonly struct Panel
        {
            public readonly string Id;
            public readonly int Edition, Row, Column;

            public Panel(string id, int edition, int row, int column)
            {
                Id = id;
                Edition = edition;
                Row = row;
                Column = column;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome Status { get; }
            public int? Edition { get; }
            public IReadOnlyList<string> PanelIds { get; }

            internal Result(CargoFit.Verdict verdict, Outcome status,
                int? edition = null, string[] ids = null)
            {
                Verdict = verdict;
                Status = status;
                Edition = edition;
                PanelIds = ids == null ? Array.Empty<string>() : Array.AsReadOnly(ids);
            }
        }

        // Coordinates are zero-based within the order. Editions start at one.
        // Each physical copy has a globally unique ID.
        public static Result Select(CargoFit.Feature? declared, int rows, int columns,
            IReadOnlyList<Panel> stock)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.Skipped);

            if (rows <= 0 || columns <= 0 || rows > int.MaxValue / columns || stock == null)
                return new Result(verdict, Outcome.InvalidData);

            int area = rows * columns;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var editions = new Dictionary<int, Dictionary<int, string>>();
            int best = 0;
            foreach (var panel in stock)
            {
                if (panel.Edition <= 0 || panel.Row < 0 || panel.Row >= rows ||
                    panel.Column < 0 || panel.Column >= columns ||
                    string.IsNullOrWhiteSpace(panel.Id) || !ids.Add(panel.Id))
                    return new Result(verdict, Outcome.InvalidData);

                if (!editions.TryGetValue(panel.Edition, out var cells))
                {
                    cells = new Dictionary<int, string>();
                    editions.Add(panel.Edition, cells);
                }

                int index = panel.Row * columns + panel.Column;
                if (!cells.TryGetValue(index, out var current) ||
                    string.CompareOrdinal(panel.Id, current) < 0)
                    cells[index] = panel.Id;

                if (cells.Count == area && panel.Edition > best)
                    best = panel.Edition;
            }

            if (best == 0)
                return new Result(verdict, Outcome.Infeasible);

            var selected = new string[area];
            foreach (var cell in editions[best])
                selected[cell.Key] = cell.Value;
            return new Result(verdict, Outcome.Selected, best, selected);
        }
    }
}
