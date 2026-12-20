using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Groups damaged volleyball ball returns by workshop and fault type, orders returns
    /// within each group by reported simulation minute and ordinal ID, and closes full
    /// batches upon reaching the workshop piece limit without creating empty batches.
    /// </summary>
    public static class VolleyballBallRepair
    {
        public readonly struct Workshop : IEquatable<Workshop>
        {
            public readonly string Id;
            public readonly long BatchLimit;

            public Workshop(string id, long batchLimit)
            {
                Id = id;
                BatchLimit = batchLimit;
            }

            public bool Equals(Workshop other) =>
                string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                BatchLimit == other.BatchLimit;

            public override bool Equals(object obj) => obj is Workshop other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id);
                    return (hash * 397) ^ BatchLimit.GetHashCode();
                }
            }

            public override string ToString() => $"Workshop({Id}, limit={BatchLimit})";
        }

        public readonly struct FaultType : IEquatable<FaultType>
        {
            public readonly string Id;

            public FaultType(string id)
            {
                Id = id;
            }

            public bool Equals(FaultType other) =>
                string.Equals(Id, other.Id, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is FaultType other && Equals(other);

            public override int GetHashCode() =>
                Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id);

            public override string ToString() => $"FaultType({Id})";
        }

        public readonly struct BallReturn : IEquatable<BallReturn>
        {
            public readonly string Id;
            public readonly string WorkshopId;
            public readonly string FaultTypeId;
            public readonly long ReportedMinute;

            public BallReturn(string id, string workshopId, string faultTypeId, long reportedMinute)
            {
                Id = id;
                WorkshopId = workshopId;
                FaultTypeId = faultTypeId;
                ReportedMinute = reportedMinute;
            }

            public bool Equals(BallReturn other) =>
                string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                string.Equals(WorkshopId, other.WorkshopId, StringComparison.Ordinal) &&
                string.Equals(FaultTypeId, other.FaultTypeId, StringComparison.Ordinal) &&
                ReportedMinute == other.ReportedMinute;

            public override bool Equals(object obj) => obj is BallReturn other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id));
                    hash = hash * 31 + (WorkshopId == null ? 0 : StringComparer.Ordinal.GetHashCode(WorkshopId));
                    hash = hash * 31 + (FaultTypeId == null ? 0 : StringComparer.Ordinal.GetHashCode(FaultTypeId));
                    hash = hash * 31 + ReportedMinute.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"BallReturn({Id}, {WorkshopId}, {FaultTypeId}, min={ReportedMinute})";
        }

        public sealed class Batch
        {
            public readonly string WorkshopId;
            public readonly string FaultTypeId;
            public readonly long BatchNumber;
            public readonly bool IsFull;
            public readonly long BatchLimit;
            public readonly long FirstMinute;
            public readonly long LastMinute;
            public readonly IReadOnlyList<string> ReturnIds;

            internal Batch(
                string workshopId,
                string faultTypeId,
                long batchNumber,
                bool isFull,
                long batchLimit,
                long firstMinute,
                long lastMinute,
                List<string> returnIds)
            {
                WorkshopId = workshopId;
                FaultTypeId = faultTypeId;
                BatchNumber = batchNumber;
                IsFull = isFull;
                BatchLimit = batchLimit;
                FirstMinute = firstMinute;
                LastMinute = lastMinute;
                ReturnIds = returnIds.AsReadOnly();
            }

            public override string ToString() =>
                $"Batch({WorkshopId}/{FaultTypeId} #{BatchNumber}, full={IsFull}, count={ReturnIds.Count}/{BatchLimit}, min={FirstMinute}..{LastMinute})";
        }

        public sealed class GroupSummary
        {
            public readonly string WorkshopId;
            public readonly string FaultTypeId;
            public readonly long BatchLimit;
            public readonly long TotalReturns;
            public readonly long FullBatchCount;
            public readonly long FullBatchItems;
            public readonly long RemainderItems;
            public readonly bool HasRemainder;

            internal GroupSummary(
                string workshopId,
                string faultTypeId,
                long batchLimit,
                long totalReturns,
                long fullBatchCount,
                long fullBatchItems,
                long remainderItems)
            {
                WorkshopId = workshopId;
                FaultTypeId = faultTypeId;
                BatchLimit = batchLimit;
                TotalReturns = totalReturns;
                FullBatchCount = fullBatchCount;
                FullBatchItems = fullBatchItems;
                RemainderItems = remainderItems;
                HasRemainder = remainderItems > 0L;
            }
        }

        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Empty,
            Partial,
            Complete
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly long TotalReturns;
            public readonly long TotalFullBatches;
            public readonly long TotalRemainderBatches;
            public readonly long TotalFullBatchItems;
            public readonly long TotalRemainderItems;
            public readonly IReadOnlyList<Batch> FullBatches;
            public readonly IReadOnlyList<Batch> Remainders;
            public readonly IReadOnlyList<GroupSummary> GroupSummaries;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalReturns,
                long totalFullBatches,
                long totalRemainderBatches,
                long totalFullBatchItems,
                long totalRemainderItems,
                List<Batch> fullBatches,
                List<Batch> remainders,
                List<GroupSummary> groupSummaries)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalReturns = totalReturns;
                TotalFullBatches = totalFullBatches;
                TotalRemainderBatches = totalRemainderBatches;
                TotalFullBatchItems = totalFullBatchItems;
                TotalRemainderItems = totalRemainderItems;
                FullBatches = fullBatches == null ? Array.Empty<Batch>() : fullBatches.AsReadOnly();
                Remainders = remainders == null ? Array.Empty<Batch>() : remainders.AsReadOnly();
                GroupSummaries = groupSummaries == null
                    ? Array.Empty<GroupSummary>()
                    : groupSummaries.AsReadOnly();
            }

            public bool HasPlan =>
                State == Status.Empty || State == Status.Partial || State == Status.Complete;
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

        private static Result Blocked(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(
                state, verdict, missing,
                0L, 0L, 0L, 0L, 0L,
                null, null, null);
        }

        private static Result Invalid(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L, 0L, 0L,
                null, null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any validation or batching.
        /// Unknown or Incompatible returns the verdict without a repair plan.
        /// Invalid identifiers, references, ranges or overflow yield <see cref="Status.InvalidData"/>.
        /// Exact multiples of a workshop batch limit close cleanly without creating empty batches.
        /// Input collections are not mutated. Groups and ties are ordered with ordinal IDs.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Workshop> workshops,
            IReadOnlyList<FaultType> faultTypes,
            IReadOnlyList<BallReturn> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (workshops == null || faultTypes == null || returns == null)
                return Invalid(fit.Status, fit.Missing);

            var workshopLimits = new Dictionary<string, long>(StringComparer.Ordinal);
            for (int i = 0; i < workshops.Count; i++)
            {
                Workshop workshop = workshops[i];
                if (!IsValidId(workshop.Id) || workshop.BatchLimit <= 0L)
                    return Invalid(fit.Status, fit.Missing);
                if (workshopLimits.ContainsKey(workshop.Id))
                    return Invalid(fit.Status, fit.Missing);

                workshopLimits.Add(workshop.Id, workshop.BatchLimit);
            }

            var knownFaultTypes = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < faultTypes.Count; i++)
            {
                FaultType faultType = faultTypes[i];
                if (!IsValidId(faultType.Id) || !knownFaultTypes.Add(faultType.Id))
                    return Invalid(fit.Status, fit.Missing);
            }

            var seenReturnIds = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<(string WorkshopId, string FaultTypeId), List<BallReturn>>(
                GroupKeyComparer.Instance);

            for (int i = 0; i < returns.Count; i++)
            {
                BallReturn item = returns[i];
                if (!IsValidId(item.Id) || !seenReturnIds.Add(item.Id))
                    return Invalid(fit.Status, fit.Missing);
                if (!IsValidId(item.WorkshopId) || !workshopLimits.ContainsKey(item.WorkshopId))
                    return Invalid(fit.Status, fit.Missing);
                if (!IsValidId(item.FaultTypeId) || !knownFaultTypes.Contains(item.FaultTypeId))
                    return Invalid(fit.Status, fit.Missing);
                if (item.ReportedMinute < 0L)
                    return Invalid(fit.Status, fit.Missing);

                var key = (item.WorkshopId, item.FaultTypeId);
                if (!groups.TryGetValue(key, out List<BallReturn> bucket))
                {
                    bucket = new List<BallReturn>();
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
            var groupSummaries = new List<GroupSummary>(keys.Count);
            long totalReturns = 0L;
            long totalFullBatches = 0L;
            long totalRemainderBatches = 0L;
            long totalFullBatchItems = 0L;
            long totalRemainderItems = 0L;

            try
            {
                checked
                {
                    for (int k = 0; k < keys.Count; k++)
                    {
                        var key = keys[k];
                        long batchLimit = workshopLimits[key.WorkshopId];
                        List<BallReturn> items = groups[key];
                        items.Sort((a, b) =>
                        {
                            int t = a.ReportedMinute.CompareTo(b.ReportedMinute);
                            return t != 0 ? t : string.CompareOrdinal(a.Id, b.Id);
                        });

                        int count = items.Count;
                        totalReturns += count;

                        int offset = 0;
                        long batchNumber = 1L;
                        long groupFullBatches = 0L;
                        long groupFullItems = 0L;
                        long groupRemainderItems = 0L;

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
                                batchLimit,
                                firstMinute,
                                lastMinute,
                                ids);

                            if (isFull)
                            {
                                fullBatches.Add(batch);
                                groupFullBatches++;
                                groupFullItems += take;
                                totalFullBatches++;
                                totalFullBatchItems += take;
                            }
                            else
                            {
                                remainders.Add(batch);
                                groupRemainderItems += take;
                                totalRemainderBatches++;
                                totalRemainderItems += take;
                            }

                            offset += take;
                            batchNumber++;
                        }

                        groupSummaries.Add(new GroupSummary(
                            key.WorkshopId,
                            key.FaultTypeId,
                            batchLimit,
                            count,
                            groupFullBatches,
                            groupFullItems,
                            groupRemainderItems));
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            Status state;
            if (totalReturns == 0L)
                state = Status.Empty;
            else if (remainders.Count == 0)
                state = Status.Complete;
            else
                state = Status.Partial;

            return new Result(
                state,
                fit.Status,
                fit.Missing,
                totalReturns,
                totalFullBatches,
                totalRemainderBatches,
                totalFullBatchItems,
                totalRemainderItems,
                fullBatches,
                remainders,
                groupSummaries);
        }
    }
}
