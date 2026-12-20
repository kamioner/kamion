using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotAssortment
    {
        public readonly struct Stock
        {
            public readonly string Id;
            public readonly int Count;

            public Stock(string id, int count)
            {
                Id = id;
                Count = count;
            }
        }

        public sealed class Plan
        {
            public long CartonCount { get; }
            public int Size { get; }
            public IReadOnlyList<Stock> Remaining { get; }
            readonly List<(long End, string Id)> runs = new List<(long, string)>();

            internal Plan(List<Stock> sorted, int size, long count)
            {
                CartonCount = count;
                Size = size;
                var rest = new List<Stock>();
                long used = 0;
                foreach (var item in sorted)
                {
                    long take = Math.Min(item.Count, Math.Min(count, count * size - used));
                    used += take;
                    if (take > 0) runs.Add((used, item.Id));
                    rest.Add(new Stock(item.Id, item.Count - (int)take));
                }
                Remaining = rest.AsReadOnly();
            }

            // Fill round-robin. Each run spans at most one round, so an ID
            // cannot occur twice in any carton. Indices start at zero.
            public IReadOnlyList<string> GetCarton(long index)
            {
                if (index < 0 || index >= CartonCount)
                    throw new ArgumentOutOfRangeException(nameof(index));

                var ids = new string[Size];
                for (int slot = 0; slot < Size; slot++)
                {
                    long position = slot * CartonCount + index;
                    int lo = 0, hi = runs.Count;
                    while (lo < hi)
                    {
                        int mid = lo + (hi - lo) / 2;
                        if (runs[mid].End <= position) lo = mid + 1;
                        else hi = mid;
                    }
                    ids[slot] = runs[lo].Id;
                }
                return ids;
            }
        }

        // Invalid definitions throw. Valid but insufficient stock yields zero cartons.
        public static (CargoFit.Verdict Status, Plan Result) Pack(
            IReadOnlyList<Stock> stock, int size, CargoFit.Feature? declared)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));

            var sorted = new List<Stock>(stock);
            sorted.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            long total = 0;
            string previous = null;
            foreach (var item in sorted)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() || item.Id == previous)
                    throw new ArgumentException("Expected unique illustration IDs without outer whitespace.", nameof(stock));
                if (item.Count < 0) throw new ArgumentOutOfRangeException(nameof(stock));
                previous = item.Id;
                total += item.Count;
            }

            // Both list length and quantities are Int32. Their product fits Int64.
            // For k cartons each illustration contributes at most k boxes.
            long low = 0, high = total / size;
            while (low < high)
            {
                long k = low + (high - low + 1) / 2;
                long available = 0;
                foreach (var item in sorted) available += Math.Min(k, item.Count);
                if (available >= k * size) low = k;
                else high = k - 1;
            }
            return (status, new Plan(sorted, size, low));
        }
    }
}
