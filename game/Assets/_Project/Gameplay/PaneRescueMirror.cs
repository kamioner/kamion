using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueMirror
    {
        public enum Outcome { Match, Mismatch, InvalidData }

        // Zero-based coordinates in the outside inventory, read row by row.
        public readonly struct Difference
        {
            public readonly int Row, Column;
            public readonly string ExpectedId, ActualId;

            internal Difference(int row, int column, string expectedId, string actualId)
            {
                Row = row;
                Column = column;
                ExpectedId = expectedId;
                ActualId = actualId;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Result, Difference? FirstDifference)
            Check(CargoFit.Feature? declared, string[][] inside, string[][] outside)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (inside == null || outside == null || inside.Length == 0 ||
                inside.Length != outside.Length || inside[0] == null)
                return (fit, Outcome.InvalidData, null);

            int width = inside[0].Length;
            if (width == 0 || (long)width * inside.Length > int.MaxValue ||
                !Valid(inside, width) || !Valid(outside, width))
                return (fit, Outcome.InvalidData, null);

            for (int row = 0; row < inside.Length; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    string expected = inside[row][width - 1 - column];
                    string actual = outside[row][column];
                    if (!string.Equals(expected, actual, StringComparison.Ordinal))
                        return (fit, Outcome.Mismatch, new Difference(row, column, expected, actual));
                }
            }
            return (fit, Outcome.Match, null);
        }

        private static bool Valid(string[][] grid, int width)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in grid)
            {
                if (row == null || row.Length != width)
                    return false;
                foreach (string id in row)
                    if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                        return false;
            }
            return true;
        }
    }
}
