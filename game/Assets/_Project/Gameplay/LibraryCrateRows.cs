using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryCrateRows
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Success }

        // Zero-based input ranges [Start, EndExclusive). An empty shipment needs no crates.
        public static (Status Outcome, IReadOnlyList<(int Start, int EndExclusive, int FreeMm)> Rows) Plan(
            CargoFit.Feature? declared, int capacityMm, IReadOnlyList<(string Id, int ThicknessMm)> books)
        {
            var empty = Array.Empty<(int, int, int)>();
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, empty);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, empty);
            if (capacityMm <= 0 || books == null) return (Status.InvalidData, empty);

            // Validate the entire shipment before reporting an oversized book.
            bool oversized = false;
            foreach (var book in books)
            {
                if (string.IsNullOrWhiteSpace(book.Id) || book.ThicknessMm <= 0)
                    return (Status.InvalidData, empty);
                if (book.ThicknessMm > capacityMm) oversized = true;
            }
            if (oversized) return (Status.NoSolution, empty);

            var rows = new List<(int, int, int)>();
            int start = 0;
            int free = capacityMm;
            for (int i = 0; i < books.Count; i++)
            {
                int thickness = books[i].ThicknessMm;
                // Compare before subtracting so even int.MaxValue capacities are safe.
                if (thickness > free)
                {
                    rows.Add((start, i, free));
                    start = i;
                    free = capacityMm;
                }
                free -= thickness;
            }
            if (start < books.Count) rows.Add((start, books.Count, free));
            return (Status.Success, rows.AsReadOnly());
        }
    }
}
