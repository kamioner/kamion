using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PickupRow
    {
        public enum Place { Disabled, Free, Occupied }
        public enum Status { Unknown, Incompatible, Invalid, NoFit, Found }

        public readonly struct Row
        {
            public readonly string Id;
            public readonly Place[] Places;

            public Row(string id, Place[] places)
            {
                Id = id;
                Places = places;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string RowId;
            public readonly int? Start;

            internal Result(Status state, string rowId = null, int? start = null)
            {
                State = state;
                RowId = rowId;
                Start = start;
            }
        }

        // Start is zero-based. Rank maximal free runs by length, ordinal ID, then start.
        public static Result Plan(CargoFit.Feature? declared, int? pallets, Row[] rows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);
            if (rows == null || !pallets.HasValue) return new Result(Status.Unknown);
            if (pallets.Value <= 0) return new Result(Status.Invalid);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Status.NoFit);
            int shortest = int.MaxValue;
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || !ids.Add(row.Id))
                    return new Result(Status.Invalid);
                if (row.Places == null) return new Result(Status.Unknown);

                int start = 0;
                foreach (var place in row.Places)
                {
                    if (place != Place.Free && place != Place.Occupied && place != Place.Disabled)
                        return new Result(Status.Invalid);
                }

                while (start < row.Places.Length)
                {
                    if (row.Places[start] != Place.Free)
                    {
                        start++;
                        continue;
                    }

                    int end = start;
                    while (end < row.Places.Length && row.Places[end] == Place.Free) end++;
                    int length = end - start;
                    if (length >= pallets.Value && (best.State == Status.NoFit || length < shortest ||
                        (length == shortest && string.CompareOrdinal(row.Id, best.RowId) < 0)))
                    {
                        best = new Result(Status.Found, row.Id, start);
                        shortest = length;
                    }
                    start = end;
                }
            }
            return best;
        }
    }
}
