using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class FlaxOilSort
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long Grams;

            public Batch(string id, long grams) => (Id, Grams) = (id, grams);
        }

        public readonly struct Rejection
        {
            public readonly string Id, BatchId, Reason;
            public readonly long Grams;

            public Rejection(string id, string batchId, string reason, long grams) =>
                (Id, BatchId, Reason, Grams) = (id, batchId, reason, grams);
        }

        public sealed class Result
        {
            public IReadOnlyDictionary<string, long> AcceptedByBatchGrams { get; }
            public IReadOnlyDictionary<string, long> RejectedByReasonGrams { get; }

            internal Result(SortedDictionary<string, long> accepted, SortedDictionary<string, long> rejected)
            {
                AcceptedByBatchGrams = new ReadOnlyDictionary<string, long>(accepted);
                RejectedByReasonGrams = new ReadOnlyDictionary<string, long>(rejected);
            }
        }

        // Invalid records throw ArgumentException. A valid but excessive request
        // returns ExceedsMass without exposing any partial balances.
        public static (CargoFit.Verdict Verdict, bool ExceedsMass, Result Output) Sort(
            CargoFit.Feature? declared, IEnumerable<Batch> batches, IEnumerable<Rejection> rejections)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, false, null);
            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (rejections == null) throw new ArgumentNullException(nameof(rejections));

            var remaining = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var batch in batches)
            {
                Validate(batch.Id, batch.Grams);
                remaining.Add(batch.Id, batch.Grams);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var totals = new SortedDictionary<string, long>(StringComparer.Ordinal);
            bool exceeds = false;
            foreach (var item in rejections)
            {
                Validate(item.Id, item.Grams);
                if (!ids.Add(item.Id))
                    throw new ArgumentException("Duplicate rejection ID.", nameof(rejections));
                if (string.IsNullOrWhiteSpace(item.Reason))
                    throw new ArgumentException("Missing reason.", nameof(rejections));
                if (string.IsNullOrWhiteSpace(item.BatchId) ||
                    !remaining.TryGetValue(item.BatchId, out long available))
                    throw new ArgumentException("Unknown batch.", nameof(rejections));

                // Continue validating subsequent records even after a failed allocation.
                if (item.Grams > available) exceeds = true;
                if (exceeds) continue;
                remaining[item.BatchId] = available - item.Grams;
                totals.TryGetValue(item.Reason, out long previous);
                totals[item.Reason] = checked(previous + item.Grams);
            }

            return (verdict, exceeds, exceeds ? null : new Result(remaining, totals));
        }

        private static void Validate(string id, long grams)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing ID.", nameof(id));
            if (grams <= 0) throw new ArgumentOutOfRangeException(nameof(grams));
        }
    }
}
