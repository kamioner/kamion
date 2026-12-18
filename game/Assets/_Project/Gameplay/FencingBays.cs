using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FencingBays
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSpace, Found }

        public readonly struct Row
        {
            public readonly string Id;
            public readonly IReadOnlyList<bool> Occupied;

            public Row(string id, IReadOnlyList<bool> occupied)
            {
                Id = id;
                Occupied = occupied;
            }
        }

        // Indeksy od zera, zakres pól [Start, EndExclusive).
        public readonly struct Placement
        {
            public readonly string RowId;
            public readonly int Start;
            public readonly int EndExclusive;

            internal Placement(string rowId, int start, int endExclusive)
            {
                RowId = rowId;
                Start = start;
                EndExclusive = endExclusive;
            }
        }

        public static (Status Status, Placement? Match) Find(
            IReadOnlyList<Row> rows, int required, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (rows == null || required <= 0) return (Status.InvalidData, null);

            // Sprawdź też definicje po pierwszym pasującym rzędzie.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
                if (string.IsNullOrWhiteSpace(row.Id) || !ids.Add(row.Id) || row.Occupied == null)
                    return (Status.InvalidData, null);

            foreach (var row in rows)
            {
                if (row.Occupied.Count < required) continue;
                int free = 0;
                for (int i = 0; i < row.Occupied.Count; i++)
                {
                    free = row.Occupied[i] ? 0 : free + 1;
                    if (free == required)
                    {
                        int end = i + 1; // Co najwyżej Count.
                        return (Status.Found, new Placement(row.Id, end - required, end));
                    }
                }
            }
            return (Status.NoSpace, null);
        }
    }
}
