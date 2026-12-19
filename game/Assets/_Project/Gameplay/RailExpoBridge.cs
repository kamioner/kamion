using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoBridge
    {
        public readonly struct Insert
        {
            public readonly string Id;
            public readonly int LengthMm;

            public Insert(string id, int lengthMm)
            {
                Id = id;
                LengthMm = lengthMm;
            }
        }

        public sealed class Selection
        {
            public IReadOnlyList<string> Ids { get; }
            public int MissingMm { get; }

            internal Selection(List<string> ids, int missingMm)
            {
                Ids = ids.AsReadOnly();
                MissingMm = missingMm;
            }
        }

        private sealed class Path
        {
            public readonly string Id;
            public readonly Path Next;
            public readonly int Count;

            public Path(string id, Path next)
            {
                Id = id;
                Next = next;
                Count = checked(1 + (next?.Count ?? 0));
            }
        }

        // Invalid inventory throws. A valid inventory may leave the entire gap open.
        public static (CargoFit.Verdict Status, Selection Result) Select(
            CargoFit.Feature? declared, int gapMm, IReadOnlyList<Insert> stock)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (gapMm < 0) throw new ArgumentOutOfRangeException(nameof(gapMm));
            if (stock == null) throw new ArgumentNullException(nameof(stock));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var usable = new List<Insert>();
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !seen.Add(item.Id))
                    throw new ArgumentException("Expected unique, nonblank IDs.", nameof(stock));
                if (item.LengthMm <= 0) throw new ArgumentOutOfRangeException(nameof(stock));
                if (item.LengthMm <= gapMm) usable.Add(item);
            }

            // Descending IDs make the new path lexicographically first on equal counts.
            usable.Sort((a, b) => string.CompareOrdinal(b.Id, a.Id));
            var paths = new Dictionary<int, Path> { [0] = null };
            int best = 0;
            foreach (var item in usable)
            {
                // Snapshot both lengths and paths so each physical insert is used once.
                foreach (var entry in new List<KeyValuePair<int, Path>>(paths))
                {
                    if (entry.Key > gapMm - item.LengthMm) continue;
                    int sum = entry.Key + item.LengthMm;
                    if (paths.TryGetValue(sum, out var old) && old.Count <= (entry.Value?.Count ?? 0))
                        continue;
                    paths[sum] = new Path(item.Id, entry.Value);
                    best = Math.Max(best, sum);
                }
            }

            var ids = new List<string>();
            for (var path = paths[best]; path != null; path = path.Next) ids.Add(path.Id);
            return (status, new Selection(ids, gapMm - best));
        }
    }
}
