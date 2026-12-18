using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleGrid
    {
        public enum Outcome { NotEvaluated, InvalidData, NoFit, Selected }

        // Zero-based (row, column). Damage belongs to this insert only.
        public sealed class Insert
        {
            public readonly string Id;
            public readonly int WidthMm, DepthMm, Rows, Columns;
            public readonly IReadOnlyList<(int Row, int Column)> Damaged;

            public Insert(string id, int widthMm, int depthMm, int rows, int columns,
                IReadOnlyList<(int Row, int Column)> damaged)
            {
                Id = id;
                WidthMm = widthMm;
                DepthMm = depthMm;
                Rows = rows;
                Columns = columns;
                Damaged = damaged;
            }
        }

        public sealed class Choice
        {
            public readonly string Id;
            public readonly bool Rotated;
            public readonly int Count;
            private readonly int columns;
            private readonly HashSet<int> blocked;

            internal Choice(Insert insert, bool rotated, HashSet<int> blocked)
            {
                Id = insert.Id;
                Rotated = rotated;
                columns = insert.Columns;
                this.blocked = blocked;
                Count = checked(insert.Rows * columns - blocked.Count);
            }

            // Stream row-major coordinates without allocating the whole grid.
            public IEnumerable<(int Row, int Column)> Cells()
            {
                int total = Count + blocked.Count;
                for (int i = 0; i < total; i++)
                    if (!blocked.Contains(i))
                        yield return (i / columns, i % columns);
            }
        }

        public static (CargoFit.Verdict Verdict, Outcome Status, Choice Best) Choose(
            CargoFit.Feature? declared, int widthMm, int depthMm, IReadOnlyList<Insert> inserts)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.NotEvaluated, null);
            if (widthMm <= 0 || depthMm <= 0 || inserts == null)
                return (verdict, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Choice best = null;
            foreach (var item in inserts)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.WidthMm <= 0 || item.DepthMm <= 0 || item.Rows <= 0 || item.Columns <= 0 ||
                    (long)item.Rows * item.Columns > int.MaxValue || item.Damaged == null)
                    return (verdict, Outcome.InvalidData, null);

                var blocked = new HashSet<int>();
                foreach (var cell in item.Damaged)
                {
                    if (cell.Row < 0 || cell.Row >= item.Rows ||
                        cell.Column < 0 || cell.Column >= item.Columns ||
                        !blocked.Add(cell.Row * item.Columns + cell.Column))
                        return (verdict, Outcome.InvalidData, null);
                }

                bool rotate = widthMm > item.WidthMm || depthMm > item.DepthMm;
                if (rotate && (depthMm > item.WidthMm || widthMm > item.DepthMm))
                    continue;

                var candidate = new Choice(item, rotate, blocked);
                if (candidate.Count > 0 && (best == null || candidate.Count > best.Count ||
                    (candidate.Count == best.Count && string.CompareOrdinal(candidate.Id, best.Id) < 0)))
                    best = candidate;
            }
            return (verdict, best == null ? Outcome.NoFit : Outcome.Selected, best);
        }
    }
}
