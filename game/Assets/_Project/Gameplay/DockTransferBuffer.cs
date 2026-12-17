using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferBuffer
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long FromMinute, ToMinute;
            public readonly int Pallets;

            public Batch(string id, long fromMinute, long toMinute, int pallets)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                Pallets = pallets;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Status;
            public readonly long? PeakPallets;
            public readonly (long FromMinute, long ToMinute)? FirstOverload;

            internal Result(CargoFit.Verdict status, long? peak, (long, long)? first)
            {
                Status = status;
                PeakPallets = peak;
                FirstOverload = first;
            }
        }

        // Times are nonnegative simulation minutes from one epoch, [from, to).
        // A missing peak means CargoFit prevented evaluation, even for an empty buffer.
        public static Result Check(CargoFit.Feature? declared, long capacity, IReadOnlyList<Batch> batches)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, null, null);

            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (batches == null) throw new ArgumentNullException(nameof(batches));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var changes = new SortedDictionary<long, long>();
            for (int i = 0; i < batches.Count; i++)
            {
                var batch = batches[i];
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    batch.FromMinute < 0 || batch.ToMinute <= batch.FromMinute || batch.Pallets <= 0)
                    throw new ArgumentException("Expected unique IDs, valid intervals and positive pallet counts.", nameof(batches));

                AddChange(batch.FromMinute, batch.Pallets);
                AddChange(batch.ToMinute, -batch.Pallets);
            }

            long occupied = 0, peak = 0;
            long? start = null;
            (long, long)? first = null;
            foreach (var change in changes)
            {
                // One net change per minute keeps adjacent overloads continuous.
                occupied = checked(occupied + change.Value);
                peak = Math.Max(peak, occupied);
                if (first.HasValue) continue;
                if (occupied > capacity)
                    start ??= change.Key;
                else if (start.HasValue)
                    first = (start.Value, change.Key);
            }
            return new Result(status, peak, first);

            void AddChange(long minute, long delta)
            {
                changes.TryGetValue(minute, out long previous);
                changes[minute] = checked(previous + delta);
            }
        }
    }
}
