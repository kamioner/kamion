using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveShelfFit
    {
        public sealed class Result
        {
            public IReadOnlyList<(string SeriesId, string ShelfId, long OffsetMm)> Placements { get; }
            public string FirstUnplacedId { get; }
            public bool Fits => FirstUnplacedId == null;

            internal Result(List<(string, string, long)> placements, string firstUnplacedId)
            {
                Placements = placements.AsReadOnly();
                FirstUnplacedId = firstUnplacedId;
            }
        }

        // A blocked course has no result. A valid but infeasible plan retains its placed prefix.
        public static (CargoFit.Verdict Status, Result Plan) Check(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, long WidthMm)> shelves,
            IReadOnlyList<(string Id, long WidthMm)> series)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            Validate(shelves, nameof(shelves));
            Validate(series, nameof(series));

            var placements = new List<(string, string, long)>();
            int shelf = 0;
            long offset = 0;
            foreach (var item in series)
            {
                // Compare against remaining space so even a failed attempt cannot overflow.
                while (shelf < shelves.Count && item.WidthMm > shelves[shelf].WidthMm - offset)
                {
                    shelf++;
                    offset = 0;
                }
                if (shelf == shelves.Count)
                    return (status, new Result(placements, item.Id));

                placements.Add((item.Id, shelves[shelf].Id, offset));
                offset = checked(offset + item.WidthMm);
            }
            return (status, new Result(placements, null));
        }

        private static void Validate(IReadOnlyList<(string Id, long WidthMm)> entries, string name)
        {
            if (entries == null) throw new ArgumentNullException(name);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || entry.Id != entry.Id.Trim())
                    throw new ArgumentException("Expected a nonblank, trimmed ID.", name);
                if (!ids.Add(entry.Id))
                    throw new ArgumentException("Duplicate ID: " + entry.Id, name);
                if (entry.WidthMm <= 0)
                    throw new ArgumentOutOfRangeException(name, "Width must be positive in mm.");
            }
        }
    }
}
