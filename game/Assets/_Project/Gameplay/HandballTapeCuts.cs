using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Computes how many whole handball court line segments can be cut from each tape roll
    /// after subtracting damaged start and end sections, with a kerf counted only between
    /// consecutive segments (the last segment may end flush on the usable roll edge).
    /// Returns totals across all rolls and any shortage to order.
    /// </summary>
    public static class HandballTapeCuts
    {
        public readonly struct Spec
        {
            public readonly long SegmentLengthMm;
            public readonly long KerfMm;
            public readonly long RequiredSegments;

            public Spec(long segmentLengthMm, long kerfMm, long requiredSegments)
            {
                SegmentLengthMm = segmentLengthMm;
                KerfMm = kerfMm;
                RequiredSegments = requiredSegments;
            }
        }

        public readonly struct Roll
        {
            public readonly string Id;
            public readonly long TotalLengthMm;
            public readonly long DamagedStartMm;
            public readonly long DamagedEndMm;

            public Roll(string id, long totalLengthMm, long damagedStartMm, long damagedEndMm)
            {
                Id = id;
                TotalLengthMm = totalLengthMm;
                DamagedStartMm = damagedStartMm;
                DamagedEndMm = damagedEndMm;
            }
        }

        public sealed class RollCut
        {
            public readonly string RollId;
            public readonly long TotalLengthMm;
            public readonly long DamagedStartMm;
            public readonly long DamagedEndMm;
            public readonly long UsableLengthMm;
            public readonly long SegmentCount;
            public readonly long KerfCount;
            public readonly long UsedLengthMm;
            public readonly long WasteLengthMm;
            public readonly bool EndsOnRollEdge;

            internal RollCut(
                string rollId,
                long totalLengthMm,
                long damagedStartMm,
                long damagedEndMm,
                long usableLengthMm,
                long segmentCount,
                long kerfCount,
                long usedLengthMm,
                long wasteLengthMm,
                bool endsOnRollEdge)
            {
                RollId = rollId;
                TotalLengthMm = totalLengthMm;
                DamagedStartMm = damagedStartMm;
                DamagedEndMm = damagedEndMm;
                UsableLengthMm = usableLengthMm;
                SegmentCount = segmentCount;
                KerfCount = kerfCount;
                UsedLengthMm = usedLengthMm;
                WasteLengthMm = wasteLengthMm;
                EndsOnRollEdge = endsOnRollEdge;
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

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly long RequiredSegments;
            public readonly long TotalSegments;
            public readonly long MissingSegments;
            public readonly long SurplusSegments;
            public readonly long TotalDamagedLengthMm;
            public readonly long TotalUsableLengthMm;
            public readonly long TotalUsedLengthMm;
            public readonly long TotalWasteLengthMm;
            public readonly IReadOnlyList<RollCut> ByRoll;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long requiredSegments,
                long totalSegments,
                long missingSegments,
                long surplusSegments,
                long totalDamagedLengthMm,
                long totalUsableLengthMm,
                long totalUsedLengthMm,
                long totalWasteLengthMm,
                List<RollCut> byRoll)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                RequiredSegments = requiredSegments;
                TotalSegments = totalSegments;
                MissingSegments = missingSegments;
                SurplusSegments = surplusSegments;
                TotalDamagedLengthMm = totalDamagedLengthMm;
                TotalUsableLengthMm = totalUsableLengthMm;
                TotalUsedLengthMm = totalUsedLengthMm;
                TotalWasteLengthMm = totalWasteLengthMm;
                ByRoll = byRoll == null ? Array.Empty<RollCut>() : byRoll.AsReadOnly();
            }

            public bool HasPlan =>
                State == Status.Complete || State == Status.Shortage;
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
                0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L,
                null);
        }

        private static Result Invalid(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L,
                null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any validation or cutting work.
        /// Unknown or Incompatible returns the verdict without a cutting result.
        /// Invalid identifiers, duplicate roll IDs, negative/invalid lengths or overflows yield
        /// <see cref="Status.InvalidData"/>. A valid roll set that produces fewer segments than
        /// required yields <see cref="Status.Shortage"/> with <see cref="Result.MissingSegments"/>.
        /// Input collections are never mutated. Roll results are ordered by ordinal ID.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            Spec spec,
            IReadOnlyList<Roll> rolls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (rolls == null ||
                spec.SegmentLengthMm <= 0L ||
                spec.KerfMm < 0L ||
                spec.RequiredSegments < 0L)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var byRoll = new List<RollCut>(rolls.Count);
            long totalSegments = 0L;
            long totalDamagedLengthMm = 0L;
            long totalUsableLengthMm = 0L;
            long totalUsedLengthMm = 0L;
            long totalWasteLengthMm = 0L;

            try
            {
                checked
                {
                    bool stepFits = spec.SegmentLengthMm <= long.MaxValue - spec.KerfMm;
                    long stepMm = stepFits ? spec.SegmentLengthMm + spec.KerfMm : 0L;

                    for (int i = 0; i < rolls.Count; i++)
                    {
                        Roll roll = rolls[i];
                        if (!IsValidId(roll.Id) || !seenIds.Add(roll.Id))
                            return Invalid(fit.Status, fit.Missing);

                        if (roll.TotalLengthMm < 0L ||
                            roll.DamagedStartMm < 0L ||
                            roll.DamagedEndMm < 0L)
                        {
                            return Invalid(fit.Status, fit.Missing);
                        }

                        long damagedMm = roll.DamagedStartMm + roll.DamagedEndMm;
                        if (damagedMm > roll.TotalLengthMm)
                            return Invalid(fit.Status, fit.Missing);

                        long usableMm = roll.TotalLengthMm - damagedMm;
                        long count = 0L;
                        long kerfCount = 0L;
                        long usedMm = 0L;
                        long wasteMm = usableMm;

                        if (usableMm >= spec.SegmentLengthMm)
                        {
                            long extra = stepFits
                                ? (usableMm - spec.SegmentLengthMm) / stepMm
                                : 0L;
                            count = 1L + extra;
                            kerfCount = extra;
                            usedMm = extra == 0L
                                ? spec.SegmentLengthMm
                                : spec.SegmentLengthMm + extra * stepMm;
                            wasteMm = usableMm - usedMm;
                        }

                        bool endsOnRollEdge = count > 0L && wasteMm == 0L;

                        totalSegments += count;
                        totalDamagedLengthMm += damagedMm;
                        totalUsableLengthMm += usableMm;
                        totalUsedLengthMm += usedMm;
                        totalWasteLengthMm += wasteMm;

                        byRoll.Add(new RollCut(
                            roll.Id,
                            roll.TotalLengthMm,
                            roll.DamagedStartMm,
                            roll.DamagedEndMm,
                            usableMm,
                            count,
                            kerfCount,
                            usedMm,
                            wasteMm,
                            endsOnRollEdge));
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            byRoll.Sort((a, b) => string.CompareOrdinal(a.RollId, b.RollId));

            long missingSegments = spec.RequiredSegments > totalSegments
                ? spec.RequiredSegments - totalSegments
                : 0L;
            long surplusSegments = totalSegments > spec.RequiredSegments
                ? totalSegments - spec.RequiredSegments
                : 0L;
            Status state = missingSegments == 0L ? Status.Complete : Status.Shortage;

            return new Result(
                state,
                fit.Status,
                fit.Missing,
                spec.RequiredSegments,
                totalSegments,
                missingSegments,
                surplusSegments,
                totalDamagedLengthMm,
                totalUsableLengthMm,
                totalUsedLengthMm,
                totalWasteLengthMm,
                byRoll);
        }
    }
}
