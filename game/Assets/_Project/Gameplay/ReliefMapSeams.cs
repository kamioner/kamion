using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapSeams
    {
        public enum Outcome { Skipped, InvalidData, Fits, Infeasible }
        public enum Reason { SampleCount, Height }

        // Heights in mm relative to a common datum, clockwise around each tile.
        public sealed class Tile
        {
            public readonly string Id;
            public readonly int[] North, East, South, West;

            public Tile(string id, int[] north, int[] east, int[] south, int[] west)
            {
                Id = id;
                North = north;
                East = east;
                South = south;
                West = west;
            }
        }

        public readonly struct Mismatch
        {
            public readonly string FirstId, SecondId;
            public readonly Reason Cause;

            internal Mismatch(string first, string second, Reason cause)
            {
                FirstId = first;
                SecondId = second;
                Cause = cause;
            }
        }

        // Grid indexed [row from north, column from west]. Each internal seam is visited once.
        public static (CargoFit.Verdict Cargo, Outcome Status, IReadOnlyList<Mismatch> Pairs)
            Check(CargoFit.Feature? declared, Tile[,] grid, int toleranceMm)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<Mismatch>();
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, Outcome.Skipped, empty);
            if (toleranceMm < 0 || grid == null || grid.LongLength == 0 ||
                grid.GetLowerBound(0) != 0 || grid.GetLowerBound(1) != 0)
                return (cargo, Outcome.InvalidData, empty);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tile in grid)
            {
                if (tile == null || string.IsNullOrWhiteSpace(tile.Id) || !ids.Add(tile.Id) ||
                    !Present(tile.North) || !Present(tile.East) ||
                    !Present(tile.South) || !Present(tile.West))
                    return (cargo, Outcome.InvalidData, empty);
            }

            var pairs = new List<Mismatch>();
            int rows = grid.GetLength(0), columns = grid.GetLength(1);
            for (int row = 0; row < rows; row++)
            for (int col = 0; col < columns; col++)
            {
                var tile = grid[row, col];
                if (col + 1 < columns)
                {
                    var east = grid[row, col + 1];
                    Compare(tile.Id, tile.East, east.Id, east.West);
                }
                if (row + 1 < rows)
                {
                    var south = grid[row + 1, col];
                    Compare(tile.Id, tile.South, south.Id, south.North);
                }
            }

            pairs.Sort((a, b) =>
            {
                int order = string.CompareOrdinal(a.FirstId, b.FirstId);
                return order != 0 ? order : string.CompareOrdinal(a.SecondId, b.SecondId);
            });
            return (cargo, pairs.Count == 0 ? Outcome.Fits : Outcome.Infeasible, pairs.AsReadOnly());

            void Compare(string first, int[] a, string second, int[] b)
            {
                if (a.Length != b.Length)
                {
                    pairs.Add(new Mismatch(first, second, Reason.SampleCount));
                    return;
                }
                for (int i = 0; i < a.Length; i++)
                {
                    if (Math.Abs((long)a[i] - b[b.Length - 1 - i]) <= toleranceMm) continue;
                    pairs.Add(new Mismatch(first, second, Reason.Height));
                    return;
                }
            }
        }

        private static bool Present(int[] profile) => profile != null && profile.Length > 0;
    }
}
