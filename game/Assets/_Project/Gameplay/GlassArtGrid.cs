using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtGrid
    {
        public readonly struct Pane
        {
            public readonly string Id;
            public readonly int Row;
            public readonly int Column;

            public Pane(string id, int row, int column)
            {
                Id = id;
                Row = row;
                Column = column;
            }
        }

        public sealed class Result
        {
            public long MissingCount { get; }
            public bool Complete => MissingCount == 0;
            public IEnumerable<(int Row, int Column)> Missing { get; }

            internal Result(long count, IEnumerable<(int Row, int Column)> missing)
            {
                MissingCount = count;
                Missing = missing;
            }
        }

        // Zero-based coordinates. InvalidData applies only after the pallet check.
        public static (CargoFit.Verdict Status, bool InvalidData, Result Grid) Check(
            CargoFit.Feature? declared, int rows, int columns, IReadOnlyList<Pane> panes)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, false, null);
            if (rows <= 0 || columns <= 0 || panes == null)
                return (status, true, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var occupied = new HashSet<(int, int)>();
            foreach (var pane in panes)
            {
                if (string.IsNullOrWhiteSpace(pane.Id) || !ids.Add(pane.Id) ||
                    pane.Row < 0 || pane.Row >= rows || pane.Column < 0 || pane.Column >= columns ||
                    !occupied.Add((pane.Row, pane.Column)))
                    return (status, true, null);
            }

            long count = (long)rows * columns - occupied.Count;
            return (status, false, new Result(count, FindMissing(rows, columns, occupied)));
        }

        // Only the validated snapshot is captured, even when enumeration is deferred.
        static IEnumerable<(int Row, int Column)> FindMissing(
            int rows, int columns, HashSet<(int, int)> occupied)
        {
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                    if (!occupied.Contains((row, column)))
                        yield return (row, column);
        }
    }
}
