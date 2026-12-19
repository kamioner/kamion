using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Filters volleyballs per hall against a closed pressure interval in Pa,
    /// covers each hall's demand with serviceable in-range balls, and reports
    /// out-of-range ball identifiers.
    /// </summary>
    public static class VolleyballBallPressure
    {
        public readonly struct Hall
        {
            public readonly string Id;
            public readonly int MinPressurePa;
            public readonly int MaxPressurePa;
            public readonly long RequiredBalls;

            public Hall(string id, int minPressurePa, int maxPressurePa, long requiredBalls)
            {
                Id = id;
                MinPressurePa = minPressurePa;
                MaxPressurePa = maxPressurePa;
                RequiredBalls = requiredBalls;
            }
        }

        public readonly struct Ball
        {
            public readonly string Id;
            public readonly string HallId;
            public readonly int PressurePa;
            public readonly bool Serviceable;

            public Ball(string id, string hallId, int pressurePa, bool serviceable)
            {
                Id = id;
                HallId = hallId;
                PressurePa = pressurePa;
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

        public sealed class HallBalance
        {
            public readonly string HallId;
            public readonly int MinPressurePa;
            public readonly int MaxPressurePa;
            public readonly long RequiredBalls;
            public readonly long InRangeServiceable;
            public readonly long AssignedBalls;
            public readonly long SpareBalls;
            public readonly long MissingBalls;
            public readonly long OutOfRangeBalls;
            public readonly long UnserviceableInRangeBalls;
            public readonly IReadOnlyList<string> AssignedBallIds;
            public readonly IReadOnlyList<string> SpareBallIds;
            public readonly IReadOnlyList<string> UnserviceableInRangeBallIds;
            public readonly IReadOnlyList<string> OutOfRangeBallIds;

            internal HallBalance(
                string hallId,
                int minPressurePa,
                int maxPressurePa,
                long requiredBalls,
                long inRangeServiceable,
                List<string> assignedBallIds,
                List<string> spareBallIds,
                List<string> unserviceableInRangeBallIds,
                List<string> outOfRangeBallIds)
            {
                HallId = hallId;
                MinPressurePa = minPressurePa;
                MaxPressurePa = maxPressurePa;
                RequiredBalls = requiredBalls;
                InRangeServiceable = inRangeServiceable;
                AssignedBalls = assignedBallIds.Count;
                SpareBalls = spareBallIds.Count;
                MissingBalls = requiredBalls > AssignedBalls ? requiredBalls - AssignedBalls : 0L;
                OutOfRangeBalls = outOfRangeBallIds.Count;
                UnserviceableInRangeBalls = unserviceableInRangeBallIds.Count;
                AssignedBallIds = assignedBallIds.AsReadOnly();
                SpareBallIds = spareBallIds.AsReadOnly();
                UnserviceableInRangeBallIds = unserviceableInRangeBallIds.AsReadOnly();
                OutOfRangeBallIds = outOfRangeBallIds.AsReadOnly();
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
            public readonly long TotalUnserviceableInRange;
            public readonly IReadOnlyList<HallBalance> ByHall;
            public readonly IReadOnlyList<string> OutOfRangeBallIds;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalRequired,
                long totalAssigned,
                long totalSpare,
                long totalMissing,
                long totalOutOfRange,
                long totalUnserviceableInRange,
                List<HallBalance> byHall,
                List<string> outOfRangeBallIds)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalRequired = totalRequired;
                TotalAssigned = totalAssigned;
                TotalSpare = totalSpare;
                TotalMissing = totalMissing;
                TotalOutOfRange = totalOutOfRange;
                TotalUnserviceableInRange = totalUnserviceableInRange;
                ByHall = byHall == null ? Array.Empty<HallBalance>() : byHall.AsReadOnly();
                OutOfRangeBallIds = outOfRangeBallIds == null
                    ? Array.Empty<string>()
                    : outOfRangeBallIds.AsReadOnly();
            }

            public bool HasResult =>
                State == Status.Complete || State == Status.Shortage;
        }

        private sealed class HallBucket
        {
            public readonly Hall Hall;
            public readonly List<string> InRangeServiceable = new List<string>();
            public readonly List<string> UnserviceableInRange = new List<string>();
            public readonly List<string> OutOfRange = new List<string>();

            public HallBucket(Hall hall)
            {
                Hall = hall;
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
                0L, 0L, 0L, 0L, 0L, 0L,
                null, null);
        }

        private static Result Invalid(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L, 0L, 0L, 0L,
                null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any pressure evaluation.
        /// Unknown or Incompatible returns the verdict without a result.
        /// Invalid identifiers, references, negative pressure/demand, inverted intervals,
        /// or arithmetic overflow return <see cref="Status.InvalidData"/>.
        /// Valid inputs that fail to cover all halls return <see cref="Status.Shortage"/>.
        /// Closed pressure bounds [MinPressurePa, MaxPressurePa] are inclusive.
        /// Input collections are never mutated. All ties resolve by ordinal ID.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Hall> halls,
            IReadOnlyList<Ball> balls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (halls == null || balls == null)
                return Invalid(fit.Status, fit.Missing);

            var buckets = new Dictionary<string, HallBucket>(StringComparer.Ordinal);
            for (int i = 0; i < halls.Count; i++)
            {
                Hall hall = halls[i];
                if (!IsValidId(hall.Id) ||
                    hall.MinPressurePa < 0 ||
                    hall.MaxPressurePa < hall.MinPressurePa ||
                    hall.RequiredBalls < 0)
                    return Invalid(fit.Status, fit.Missing);
                if (buckets.ContainsKey(hall.Id))
                    return Invalid(fit.Status, fit.Missing);
                buckets.Add(hall.Id, new HallBucket(hall));
            }

            var ballIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < balls.Count; i++)
            {
                Ball ball = balls[i];
                if (!IsValidId(ball.Id) ||
                    !ballIds.Add(ball.Id) ||
                    !IsValidId(ball.HallId) ||
                    ball.PressurePa < 0)
                    return Invalid(fit.Status, fit.Missing);
                if (!buckets.TryGetValue(ball.HallId, out HallBucket bucket))
                    return Invalid(fit.Status, fit.Missing);

                bool inRange = ball.PressurePa >= bucket.Hall.MinPressurePa &&
                               ball.PressurePa <= bucket.Hall.MaxPressurePa;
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
                    bucket.UnserviceableInRange.Add(ball.Id);
                }
            }

            var ordered = new List<HallBucket>(buckets.Values);
            ordered.Sort((a, b) => string.CompareOrdinal(a.Hall.Id, b.Hall.Id));

            var byHall = new List<HallBalance>(ordered.Count);
            var allOutOfRange = new List<string>();
            long totalRequired = 0L;
            long totalAssigned = 0L;
            long totalSpare = 0L;
            long totalMissing = 0L;
            long totalOutOfRange = 0L;
            long totalUnserviceableInRange = 0L;

            try
            {
                checked
                {
                    for (int h = 0; h < ordered.Count; h++)
                    {
                        HallBucket bucket = ordered[h];
                        bucket.InRangeServiceable.Sort(StringComparer.Ordinal);
                        bucket.UnserviceableInRange.Sort(StringComparer.Ordinal);
                        bucket.OutOfRange.Sort(StringComparer.Ordinal);

                        int serviceableCount = bucket.InRangeServiceable.Count;
                        int assignCount = bucket.Hall.RequiredBalls < serviceableCount
                            ? (int)bucket.Hall.RequiredBalls
                            : serviceableCount;

                        var assignedIds = new List<string>(assignCount);
                        for (int i = 0; i < assignCount; i++)
                            assignedIds.Add(bucket.InRangeServiceable[i]);

                        var spareIds = new List<string>(serviceableCount - assignCount);
                        for (int i = assignCount; i < serviceableCount; i++)
                            spareIds.Add(bucket.InRangeServiceable[i]);

                        var balance = new HallBalance(
                            bucket.Hall.Id,
                            bucket.Hall.MinPressurePa,
                            bucket.Hall.MaxPressurePa,
                            bucket.Hall.RequiredBalls,
                            serviceableCount,
                            assignedIds,
                            spareIds,
                            new List<string>(bucket.UnserviceableInRange),
                            new List<string>(bucket.OutOfRange));

                        totalRequired += balance.RequiredBalls;
                        totalAssigned += balance.AssignedBalls;
                        totalSpare += balance.SpareBalls;
                        totalMissing += balance.MissingBalls;
                        totalOutOfRange += balance.OutOfRangeBalls;
                        totalUnserviceableInRange += balance.UnserviceableInRangeBalls;

                        byHall.Add(balance);
                        allOutOfRange.AddRange(bucket.OutOfRange);
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            allOutOfRange.Sort(StringComparer.Ordinal);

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
                totalUnserviceableInRange,
                byHall,
                allOutOfRange);
        }
    }
}
