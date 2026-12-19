using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Computes how many whole volleyball court perimeters can be cut from each tape roll
    /// after subtracting damaged start and end sections, with a kerf counted only between
    /// consecutive perimeters (the last perimeter may end flush on the usable roll edge).
    /// Returns totals across all rolls and any shortage to order.
    /// </summary>
    public static class VolleyballLineTape
    {
        public readonly struct Spec
        {
            public readonly long PerimeterLengthMm;
            public readonly long KerfMm;
            public readonly long RequiredPerimeters;

            public Spec(long perimeterLengthMm, long kerfMm, long requiredPerimeters)
            {
                PerimeterLengthMm = perimeterLengthMm;
                KerfMm = kerfMm;
                RequiredPerimeters = requiredPerimeters;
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
            public readonly long PerimeterCount;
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
                long perimeterCount,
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
                PerimeterCount = perimeterCount;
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
            public readonly long RequiredPerimeters;
            public readonly long TotalPerimeters;
            public readonly long MissingPerimeters;
            public readonly long SurplusPerimeters;
            public readonly long TotalDamagedLengthMm;
            public readonly long TotalUsableLengthMm;
            public readonly long TotalUsedLengthMm;
            public readonly long TotalWasteLengthMm;
            public readonly IReadOnlyList<RollCut> ByRoll;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long requiredPerimeters,
                long totalPerimeters,
                long missingPerimeters,
                long surplusPerimeters,
                long totalDamagedLengthMm,
                long totalUsableLengthMm,
                long totalUsedLengthMm,
                long totalWasteLengthMm,
                List<RollCut> byRoll)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                RequiredPerimeters = requiredPerimeters;
                TotalPerimeters = totalPerimeters;
                MissingPerimeters = missingPerimeters;
                SurplusPerimeters = surplusPerimeters;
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
        /// <see cref="Status.InvalidData"/>. A valid roll set that produces fewer perimeters than
        /// required yields <see cref="Status.Shortage"/> with <see cref="Result.MissingPerimeters"/>.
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
                spec.PerimeterLengthMm <= 0L ||
                spec.KerfMm < 0L ||
                spec.RequiredPerimeters < 0L)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var byRoll = new List<RollCut>(rolls.Count);
            long totalPerimeters = 0L;
            long totalDamagedLengthMm = 0L;
            long totalUsableLengthMm = 0L;
            long totalUsedLengthMm = 0L;
            long totalWasteLengthMm = 0L;

            try
            {
                checked
                {
                    bool stepFits = spec.PerimeterLengthMm <= long.MaxValue - spec.KerfMm;
                    long stepMm = stepFits ? spec.PerimeterLengthMm + spec.KerfMm : 0L;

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

                        if (usableMm >= spec.PerimeterLengthMm)
                        {
                            long extra = stepFits
                                ? (usableMm - spec.PerimeterLengthMm) / stepMm
                                : 0L;
                            count = 1L + extra;
                            kerfCount = extra;
                            usedMm = extra == 0L
                                ? spec.PerimeterLengthMm
                                : spec.PerimeterLengthMm + extra * stepMm;
                            wasteMm = usableMm - usedMm;
                        }

                        bool endsOnRollEdge = count > 0L && wasteMm == 0L;

                        totalPerimeters += count;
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

            long missingPerimeters = spec.RequiredPerimeters > totalPerimeters
                ? spec.RequiredPerimeters - totalPerimeters
                : 0L;
            long surplusPerimeters = totalPerimeters > spec.RequiredPerimeters
                ? totalPerimeters - spec.RequiredPerimeters
                : 0L;
            Status state = missingPerimeters == 0L ? Status.Complete : Status.Shortage;

            return new Result(
                state,
                fit.Status,
                fit.Missing,
                spec.RequiredPerimeters,
                totalPerimeters,
                missingPerimeters,
                surplusPerimeters,
                totalDamagedLengthMm,
                totalUsableLengthMm,
                totalUsedLengthMm,
                totalWasteLengthMm,
                byRoll);
        }
    }
}
