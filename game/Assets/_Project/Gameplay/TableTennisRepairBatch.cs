using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Groups damaged table tennis racket returns by workshop and fault type,
    /// orders returns within each group by reported simulation minute and ordinal ID,
    /// and closes full batches upon reaching the piece limit without creating empty batches.
    /// </summary>
    public static class TableTennisRepairBatch
    {
        public readonly struct ReturnItem
        {
            public readonly string Id;
            public readonly string WorkshopId;
            public readonly string FaultTypeId;
            public readonly long ReportedMinute;

            public ReturnItem(string id, string workshopId, string faultTypeId, long reportedMinute)
            {
                Id = id;
                WorkshopId = workshopId;
                FaultTypeId = faultTypeId;
                ReportedMinute = reportedMinute;
            }
        }

        public sealed class Batch
        {
            public readonly string WorkshopId;
            public readonly string FaultTypeId;
            public readonly int BatchNumber;
            public readonly bool IsFull;
            public readonly long FirstMinute;
            public readonly long LastMinute;
            public readonly IReadOnlyList<string> ReturnIds;

            internal Batch(
                string workshopId,
                string faultTypeId,
                int batchNumber,
                bool isFull,
                long firstMinute,
                long lastMinute,
                List<string> returnIds)
            {
                WorkshopId = workshopId;
                FaultTypeId = faultTypeId;
                BatchNumber = batchNumber;
                IsFull = isFull;
                FirstMinute = firstMinute;
                LastMinute = lastMinute;
                ReturnIds = returnIds.AsReadOnly();
            }
        }

        public sealed class Plan
        {
            public readonly IReadOnlyList<Batch> FullBatches;
            public readonly IReadOnlyList<Batch> Remainders;
            public readonly long TotalReturns;

            internal Plan(List<Batch> fullBatches, List<Batch> remainders, long totalReturns)
            {
                FullBatches = fullBatches.AsReadOnly();
                Remainders = remainders.AsReadOnly();
                TotalReturns = totalReturns;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly Plan Output;

            internal Result(
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Plan output)
            {
                Verdict = verdict;
                MissingFeatures = missingFeatures;
                Output = output;
            }
        }

        private sealed class GroupKeyComparer : IEqualityComparer<(string WorkshopId, string FaultTypeId)>
        {
            public static readonly GroupKeyComparer Instance = new GroupKeyComparer();

            public bool Equals((string WorkshopId, string FaultTypeId) x, (string WorkshopId, string FaultTypeId) y) =>
                string.Equals(x.WorkshopId, y.WorkshopId, StringComparison.Ordinal) &&
                string.Equals(x.FaultTypeId, y.FaultTypeId, StringComparison.Ordinal);

            public int GetHashCode((string WorkshopId, string FaultTypeId) obj)
            {
                unchecked
                {
                    int h1 = StringComparer.Ordinal.GetHashCode(obj.WorkshopId);
                    int h2 = StringComparer.Ordinal.GetHashCode(obj.FaultTypeId);
                    return (h1 * 397) ^ h2;
                }
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static HashSet<string> BuildReferenceSet(IReadOnlyList<string> ids, string paramName)
        {
            if (ids == null) throw new ArgumentNullException(paramName);

            var set = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                if (!IsValidId(id))
                    throw new ArgumentException("Reference ID must be non-blank and trimmed.", paramName);
                if (!set.Add(id))
                    throw new ArgumentException("Reference list contains a duplicate ID.", paramName);
            }
            return set;
        }

        /// <summary>
        /// Splits returns into full batches of size <paramref name="batchLimit"/> and non-empty remainders.
        /// Calls <see cref="CargoFit.Check"/> for <see cref="CargoFit.Feature.Pallets"/> before validation.
        /// Returns a verdict without a plan when CargoFit is Unknown or Incompatible.
        /// Does not mutate input collections.
        /// </summary>
        public static Result Group(
            CargoFit.Feature? declared,
            IReadOnlyList<string> workshops,
            IReadOnlyList<string> faultTypes,
            IReadOnlyList<ReturnItem> returns,
            long batchLimit)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, null);

            var knownWorkshops = BuildReferenceSet(workshops, nameof(workshops));
            var knownFaultTypes = BuildReferenceSet(faultTypes, nameof(faultTypes));
            if (returns == null) throw new ArgumentNullException(nameof(returns));
            if (batchLimit <= 0)
                throw new ArgumentOutOfRangeException(nameof(batchLimit), "Batch limit must be positive.");

            var seenReturnIds = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<(string WorkshopId, string FaultTypeId), List<ReturnItem>>(
                GroupKeyComparer.Instance);

            for (int i = 0; i < returns.Count; i++)
            {
                ReturnItem item = returns[i];
                if (!IsValidId(item.Id))
                    throw new ArgumentException("Return ID must be non-blank and trimmed.", nameof(returns));
                if (!seenReturnIds.Add(item.Id))
                    throw new ArgumentException("Return list contains a duplicate ID.", nameof(returns));
                if (!IsValidId(item.WorkshopId) || !knownWorkshops.Contains(item.WorkshopId))
                    throw new ArgumentException("Return references an unknown workshop ID.", nameof(returns));
                if (!IsValidId(item.FaultTypeId) || !knownFaultTypes.Contains(item.FaultTypeId))
                    throw new ArgumentException("Return references an unknown fault type ID.", nameof(returns));
                if (item.ReportedMinute < 0)
                    throw new ArgumentOutOfRangeException(nameof(returns), "Reported minute must be non-negative.");

                var key = (item.WorkshopId, item.FaultTypeId);
                if (!groups.TryGetValue(key, out List<ReturnItem> bucket))
                {
                    bucket = new List<ReturnItem>();
                    groups.Add(key, bucket);
                }
                bucket.Add(item);
            }

            var keys = new List<(string WorkshopId, string FaultTypeId)>(groups.Keys);
            keys.Sort((a, b) =>
            {
                int w = string.CompareOrdinal(a.WorkshopId, b.WorkshopId);
                return w != 0 ? w : string.CompareOrdinal(a.FaultTypeId, b.FaultTypeId);
            });

            var fullBatches = new List<Batch>();
            var remainders = new List<Batch>();
            long totalReturns = 0;

            checked
            {
                for (int k = 0; k < keys.Count; k++)
                {
                    var key = keys[k];
                    List<ReturnItem> items = groups[key];
                    items.Sort((a, b) =>
                    {
                        int t = a.ReportedMinute.CompareTo(b.ReportedMinute);
                        return t != 0 ? t : string.CompareOrdinal(a.Id, b.Id);
                    });

                    int count = items.Count;
                    totalReturns += count;

                    int offset = 0;
                    int batchNumber = 1;
                    while (offset < count)
                    {
                        int remaining = count - offset;
                        bool isFull = remaining >= batchLimit;
                        int take = isFull ? (int)batchLimit : remaining;

                        var ids = new List<string>(take);
                        for (int j = 0; j < take; j++)
                            ids.Add(items[offset + j].Id);

                        long firstMinute = items[offset].ReportedMinute;
                        long lastMinute = items[offset + take - 1].ReportedMinute;
                        var batch = new Batch(
                            key.WorkshopId,
                            key.FaultTypeId,
                            batchNumber,
                            isFull,
                            firstMinute,
                            lastMinute,
                            ids);

                        if (isFull)
                            fullBatches.Add(batch);
                        else
                            remainders.Add(batch);

                        offset += take;
                        batchNumber++;
                    }
                }
            }

            return new Result(fit.Status, fit.Missing, new Plan(fullBatches, remainders, totalReturns));
        }
    }
}
