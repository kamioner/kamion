using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Filters handballs per age category against a closed circumference interval in mm,
    /// covers each category's demand with serviceable in-range balls, and reports
    /// rejected ball identifiers (out of range or damaged).
    /// </summary>
    public static class HandballBallSize
    {
        public readonly struct AgeCategory
        {
            public readonly string Id;
            public readonly long MinCircumferenceMm;
            public readonly long MaxCircumferenceMm;
            public readonly long RequiredBalls;

            public AgeCategory(string id, long minCircumferenceMm, long maxCircumferenceMm, long requiredBalls)
            {
                Id = id;
                MinCircumferenceMm = minCircumferenceMm;
                MaxCircumferenceMm = maxCircumferenceMm;
                RequiredBalls = requiredBalls;
            }
        }

        public readonly struct Ball
        {
            public readonly string Id;
            public readonly string CategoryId;
            public readonly long CircumferenceMm;
            public readonly bool Serviceable;

            public Ball(string id, string categoryId, long circumferenceMm, bool serviceable)
            {
                Id = id;
                CategoryId = categoryId;
                CircumferenceMm = circumferenceMm;
                Serviceable = serviceable;
            }
        }

        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Shortage,
            Complete
        }

        public sealed class CategoryBalance
        {
            public readonly string CategoryId;
            public readonly long MinCircumferenceMm;
            public readonly long MaxCircumferenceMm;
            public readonly long RequiredBalls;
            public readonly long InRangeServiceable;
            public readonly long AssignedBalls;
            public readonly long SpareBalls;
            public readonly long MissingBalls;
            public readonly long OutOfRangeBalls;
            public readonly long DamagedInRangeBalls;
            public readonly IReadOnlyList<string> AssignedBallIds;
            public readonly IReadOnlyList<string> SpareBallIds;
            public readonly IReadOnlyList<string> DamagedInRangeBallIds;
            public readonly IReadOnlyList<string> OutOfRangeBallIds;
            public readonly IReadOnlyList<string> RejectedBallIds;

            internal CategoryBalance(
                string categoryId,
                long minCircumferenceMm,
                long maxCircumferenceMm,
                long requiredBalls,
                long inRangeServiceable,
                List<string> assignedBallIds,
                List<string> spareBallIds,
                List<string> damagedInRangeBallIds,
                List<string> outOfRangeBallIds,
                List<string> rejectedBallIds)
            {
                CategoryId = categoryId;
                MinCircumferenceMm = minCircumferenceMm;
                MaxCircumferenceMm = maxCircumferenceMm;
                RequiredBalls = requiredBalls;
                InRangeServiceable = inRangeServiceable;
                AssignedBalls = assignedBallIds.Count;
                SpareBalls = spareBallIds.Count;
                MissingBalls = requiredBalls > AssignedBalls ? requiredBalls - AssignedBalls : 0L;
                OutOfRangeBalls = outOfRangeBallIds.Count;
                DamagedInRangeBalls = damagedInRangeBallIds.Count;
                AssignedBallIds = assignedBallIds.AsReadOnly();
                SpareBallIds = spareBallIds.AsReadOnly();
                DamagedInRangeBallIds = damagedInRangeBallIds.AsReadOnly();
                OutOfRangeBallIds = outOfRangeBallIds.AsReadOnly();
                RejectedBallIds = rejectedBallIds.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly long TotalRequired;
            public readonly long TotalAssigned;
            public readonly long TotalSpare;
            public readonly long TotalMissing;
            public readonly long TotalOutOfRange;
            public readonly long TotalDamagedInRange;
            public readonly long TotalRejected;
            public readonly IReadOnlyList<CategoryBalance> ByCategory;
            public readonly IReadOnlyList<string> RejectedBallIds;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalRequired,
                long totalAssigned,
                long totalSpare,
                long totalMissing,
                long totalOutOfRange,
                long totalDamagedInRange,
                long totalRejected,
                List<CategoryBalance> byCategory,
                List<string> rejectedBallIds)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalRequired = totalRequired;
                TotalAssigned = totalAssigned;
                TotalSpare = totalSpare;
                TotalMissing = totalMissing;
                TotalOutOfRange = totalOutOfRange;
                TotalDamagedInRange = totalDamagedInRange;
                TotalRejected = totalRejected;
                ByCategory = byCategory == null ? Array.Empty<CategoryBalance>() : byCategory.AsReadOnly();
                RejectedBallIds = rejectedBallIds == null
                    ? Array.Empty<string>()
                    : rejectedBallIds.AsReadOnly();
            }

            public bool HasResult =>
                State == Status.Complete || State == Status.Shortage;
        }

        private sealed class CategoryBucket
        {
            public readonly AgeCategory Category;
            public readonly List<string> InRangeServiceable = new List<string>();
            public readonly List<string> DamagedInRange = new List<string>();
            public readonly List<string> OutOfRange = new List<string>();

            public CategoryBucket(AgeCategory category)
            {
                Category = category;
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static Result Blocked(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(
                state, verdict, missing,
                0L, 0L, 0L, 0L, 0L, 0L, 0L,
                null, null);
        }

        private static Result Invalid(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L, 0L, 0L, 0L, 0L,
                null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any circumference evaluation.
        /// Unknown or Incompatible returns the verdict without a result.
        /// Invalid identifiers, references, negative circumference/demand, inverted intervals,
        /// or arithmetic overflow return <see cref="Status.InvalidData"/>.
        /// Valid inputs that fail to cover all categories return <see cref="Status.Shortage"/>.
        /// Closed circumference bounds [MinCircumferenceMm, MaxCircumferenceMm] are inclusive;
        /// a ball exactly on a bound is in range. Input collections are never mutated.
        /// All ties resolve by ordinal ID.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<AgeCategory> categories,
            IReadOnlyList<Ball> balls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (categories == null || balls == null)
                return Invalid(fit.Status, fit.Missing);

            var buckets = new Dictionary<string, CategoryBucket>(StringComparer.Ordinal);
            for (int i = 0; i < categories.Count; i++)
            {
                AgeCategory category = categories[i];
                if (!IsValidId(category.Id) ||
                    category.MinCircumferenceMm < 0 ||
                    category.MaxCircumferenceMm < category.MinCircumferenceMm ||
                    category.RequiredBalls < 0)
                    return Invalid(fit.Status, fit.Missing);
                if (buckets.ContainsKey(category.Id))
                    return Invalid(fit.Status, fit.Missing);
                buckets.Add(category.Id, new CategoryBucket(category));
            }

            var ballIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < balls.Count; i++)
            {
                Ball ball = balls[i];
                if (!IsValidId(ball.Id) ||
                    !ballIds.Add(ball.Id) ||
                    !IsValidId(ball.CategoryId) ||
                    ball.CircumferenceMm < 0)
                    return Invalid(fit.Status, fit.Missing);
                if (!buckets.TryGetValue(ball.CategoryId, out CategoryBucket bucket))
                    return Invalid(fit.Status, fit.Missing);

                bool inRange = ball.CircumferenceMm >= bucket.Category.MinCircumferenceMm &&
                               ball.CircumferenceMm <= bucket.Category.MaxCircumferenceMm;
                if (!inRange)
                {
                    bucket.OutOfRange.Add(ball.Id);
                }
                else if (ball.Serviceable)
                {
                    bucket.InRangeServiceable.Add(ball.Id);
                }
                else
                {
                    bucket.DamagedInRange.Add(ball.Id);
                }
            }

            var ordered = new List<CategoryBucket>(buckets.Values);
            ordered.Sort((a, b) => string.CompareOrdinal(a.Category.Id, b.Category.Id));

            var byCategory = new List<CategoryBalance>(ordered.Count);
            var allRejected = new List<string>();
            long totalRequired = 0L;
            long totalAssigned = 0L;
            long totalSpare = 0L;
            long totalMissing = 0L;
            long totalOutOfRange = 0L;
            long totalDamagedInRange = 0L;
            long totalRejected = 0L;

            try
            {
                checked
                {
                    for (int c = 0; c < ordered.Count; c++)
                    {
                        CategoryBucket bucket = ordered[c];
                        bucket.InRangeServiceable.Sort(StringComparer.Ordinal);
                        bucket.DamagedInRange.Sort(StringComparer.Ordinal);
                        bucket.OutOfRange.Sort(StringComparer.Ordinal);

                        int serviceableCount = bucket.InRangeServiceable.Count;
                        int assignCount = bucket.Category.RequiredBalls < serviceableCount
                            ? (int)bucket.Category.RequiredBalls
                            : serviceableCount;

                        var assignedIds = new List<string>(assignCount);
                        for (int i = 0; i < assignCount; i++)
                            assignedIds.Add(bucket.InRangeServiceable[i]);

                        var spareIds = new List<string>(serviceableCount - assignCount);
                        for (int i = assignCount; i < serviceableCount; i++)
                            spareIds.Add(bucket.InRangeServiceable[i]);

                        var rejectedIds = new List<string>(
                            bucket.OutOfRange.Count + bucket.DamagedInRange.Count);
                        rejectedIds.AddRange(bucket.OutOfRange);
                        rejectedIds.AddRange(bucket.DamagedInRange);
                        rejectedIds.Sort(StringComparer.Ordinal);

                        var balance = new CategoryBalance(
                            bucket.Category.Id,
                            bucket.Category.MinCircumferenceMm,
                            bucket.Category.MaxCircumferenceMm,
                            bucket.Category.RequiredBalls,
                            serviceableCount,
                            assignedIds,
                            spareIds,
                            new List<string>(bucket.DamagedInRange),
                            new List<string>(bucket.OutOfRange),
                            rejectedIds);

                        totalRequired += balance.RequiredBalls;
                        totalAssigned += balance.AssignedBalls;
                        totalSpare += balance.SpareBalls;
                        totalMissing += balance.MissingBalls;
                        totalOutOfRange += balance.OutOfRangeBalls;
                        totalDamagedInRange += balance.DamagedInRangeBalls;
                        totalRejected += balance.RejectedBallIds.Count;

                        byCategory.Add(balance);
                        allRejected.AddRange(bucket.OutOfRange);
                        allRejected.AddRange(bucket.DamagedInRange);
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            allRejected.Sort(StringComparer.Ordinal);

            Status state = totalMissing == 0L ? Status.Complete : Status.Shortage;
            return new Result(
                state,
                fit.Status,
                fit.Missing,
                totalRequired,
                totalAssigned,
                totalSpare,
                totalMissing,
                totalOutOfRange,
                totalDamagedInRange,
                totalRejected,
                byCategory,
                allRejected);
        }
    }
}
