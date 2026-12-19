using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Issues the smallest sufficient free tape roll of the required color to each
    /// court's antenna pair in input court order. Returns ID pairs for assignments
    /// and courts left without tape. Exact length equality is a valid fit.
    /// </summary>
    public static class VolleyballAntennaTape
    {
        public readonly struct TapeColor
        {
            public readonly string Id;

            public TapeColor(string id)
            {
                Id = id;
            }
        }

        public readonly struct AntennaPair
        {
            public readonly string CourtId;
            public readonly string PairId;
            public readonly string ColorId;
            public readonly long RequiredLengthMm;

            public AntennaPair(string courtId, string pairId, string colorId, long requiredLengthMm)
            {
                CourtId = courtId;
                PairId = pairId;
                ColorId = colorId;
                RequiredLengthMm = requiredLengthMm;
            }
        }

        public readonly struct TapeRoll
        {
            public readonly string Id;
            public readonly string ColorId;
            public readonly long LengthMm;
            public readonly bool IsFree;

            public TapeRoll(string id, string colorId, long lengthMm, bool isFree = true)
            {
                Id = id;
                ColorId = colorId;
                LengthMm = lengthMm;
                IsFree = isFree;
            }
        }

        public readonly struct Assignment : IEquatable<Assignment>
        {
            public readonly string CourtId;
            public readonly string PairId;
            public readonly string RollId;
            public readonly string ColorId;
            public readonly long RequiredLengthMm;
            public readonly long RollLengthMm;

            public long ExcessLengthMm => RollLengthMm - RequiredLengthMm;

            public Assignment(
                string courtId,
                string pairId,
                string rollId,
                string colorId,
                long requiredLengthMm,
                long rollLengthMm)
            {
                CourtId = courtId;
                PairId = pairId;
                RollId = rollId;
                ColorId = colorId;
                RequiredLengthMm = requiredLengthMm;
                RollLengthMm = rollLengthMm;
            }

            public bool Equals(Assignment other) =>
                string.Equals(CourtId, other.CourtId, StringComparison.Ordinal) &&
                string.Equals(PairId, other.PairId, StringComparison.Ordinal) &&
                string.Equals(RollId, other.RollId, StringComparison.Ordinal) &&
                string.Equals(ColorId, other.ColorId, StringComparison.Ordinal) &&
                RequiredLengthMm == other.RequiredLengthMm &&
                RollLengthMm == other.RollLengthMm;

            public override bool Equals(object obj) => obj is Assignment other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (CourtId == null ? 0 : StringComparer.Ordinal.GetHashCode(CourtId));
                    hash = hash * 31 + (PairId == null ? 0 : StringComparer.Ordinal.GetHashCode(PairId));
                    hash = hash * 31 + (RollId == null ? 0 : StringComparer.Ordinal.GetHashCode(RollId));
                    hash = hash * 31 + (ColorId == null ? 0 : StringComparer.Ordinal.GetHashCode(ColorId));
                    hash = hash * 31 + RequiredLengthMm.GetHashCode();
                    hash = hash * 31 + RollLengthMm.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"Assignment({CourtId}, {PairId}, {RollId}, {ColorId}, {RequiredLengthMm}/{RollLengthMm} mm)";
        }

        public readonly struct UnassignedCourt : IEquatable<UnassignedCourt>
        {
            public readonly string CourtId;
            public readonly string PairId;
            public readonly string ColorId;
            public readonly long RequiredLengthMm;

            public UnassignedCourt(string courtId, string pairId, string colorId, long requiredLengthMm)
            {
                CourtId = courtId;
                PairId = pairId;
                ColorId = colorId;
                RequiredLengthMm = requiredLengthMm;
            }

            public bool Equals(UnassignedCourt other) =>
                string.Equals(CourtId, other.CourtId, StringComparison.Ordinal) &&
                string.Equals(PairId, other.PairId, StringComparison.Ordinal) &&
                string.Equals(ColorId, other.ColorId, StringComparison.Ordinal) &&
                RequiredLengthMm == other.RequiredLengthMm;

            public override bool Equals(object obj) => obj is UnassignedCourt other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (CourtId == null ? 0 : StringComparer.Ordinal.GetHashCode(CourtId));
                    hash = hash * 31 + (PairId == null ? 0 : StringComparer.Ordinal.GetHashCode(PairId));
                    hash = hash * 31 + (ColorId == null ? 0 : StringComparer.Ordinal.GetHashCode(ColorId));
                    hash = hash * 31 + RequiredLengthMm.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"UnassignedCourt({CourtId}, {PairId}, {ColorId}, {RequiredLengthMm} mm)";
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
            public readonly IReadOnlyList<Assignment> Assignments;
            public readonly IReadOnlyList<UnassignedCourt> UnassignedCourts;
            public readonly IReadOnlyList<string> UnassignedCourtIds;
            public readonly IReadOnlyList<string> RemainingFreeRollIds;
            public readonly IReadOnlyList<string> UnavailableRollIds;
            public readonly long TotalRequiredLengthMm;
            public readonly long TotalAvailableFreeLengthMm;
            public readonly long TotalIssuedLengthMm;
            public readonly long TotalRemainingFreeLengthMm;
            public readonly long TotalExcessLengthMm;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                List<Assignment> assignments,
                List<UnassignedCourt> unassignedCourts,
                List<string> unassignedCourtIds,
                List<string> remainingFreeRollIds,
                List<string> unavailableRollIds,
                long totalRequiredLengthMm,
                long totalAvailableFreeLengthMm,
                long totalIssuedLengthMm,
                long totalRemainingFreeLengthMm,
                long totalExcessLengthMm)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Assignments = assignments == null ? Array.Empty<Assignment>() : assignments.AsReadOnly();
                UnassignedCourts = unassignedCourts == null
                    ? Array.Empty<UnassignedCourt>()
                    : unassignedCourts.AsReadOnly();
                UnassignedCourtIds = unassignedCourtIds == null
                    ? Array.Empty<string>()
                    : unassignedCourtIds.AsReadOnly();
                RemainingFreeRollIds = remainingFreeRollIds == null
                    ? Array.Empty<string>()
                    : remainingFreeRollIds.AsReadOnly();
                UnavailableRollIds = unavailableRollIds == null
                    ? Array.Empty<string>()
                    : unavailableRollIds.AsReadOnly();
                TotalRequiredLengthMm = totalRequiredLengthMm;
                TotalAvailableFreeLengthMm = totalAvailableFreeLengthMm;
                TotalIssuedLengthMm = totalIssuedLengthMm;
                TotalRemainingFreeLengthMm = totalRemainingFreeLengthMm;
                TotalExcessLengthMm = totalExcessLengthMm;
            }

            public bool HasAllocation =>
                State == Status.Complete || State == Status.Shortage;
        }

        private sealed class RollPool
        {
            public readonly List<TapeRoll> Rolls = new List<TapeRoll>();
            public bool[] Used;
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
                null, null, null, null, null,
                0L, 0L, 0L, 0L, 0L);
        }

        private static Result Invalid(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                null, null, null, null, null,
                0L, 0L, 0L, 0L, 0L);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any validation or allocation.
        /// Unknown or Incompatible returns the verdict without a result.
        /// Invalid identifiers, references, ranges or overflow yield <see cref="Status.InvalidData"/>.
        /// Valid inputs where at least one court cannot receive tape yield <see cref="Status.Shortage"/>.
        /// Input collections are never mutated. Court order is preserved; equal-length roll ties
        /// are broken by ordinal roll ID.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<TapeColor> colors,
            IReadOnlyList<AntennaPair> pairs,
            IReadOnlyList<TapeRoll> rolls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (colors == null || pairs == null || rolls == null)
                return Invalid(fit.Status, fit.Missing);

            var colorPools = new Dictionary<string, RollPool>(StringComparer.Ordinal);
            for (int i = 0; i < colors.Count; i++)
            {
                TapeColor color = colors[i];
                if (!IsValidId(color.Id) || colorPools.ContainsKey(color.Id))
                    return Invalid(fit.Status, fit.Missing);
                colorPools.Add(color.Id, new RollPool());
            }

            var courtIds = new HashSet<string>(StringComparer.Ordinal);
            var pairIds = new HashSet<string>(StringComparer.Ordinal);
            long totalRequiredLengthMm = 0L;

            try
            {
                checked
                {
                    for (int i = 0; i < pairs.Count; i++)
                    {
                        AntennaPair pair = pairs[i];
                        if (!IsValidId(pair.CourtId) || !courtIds.Add(pair.CourtId))
                            return Invalid(fit.Status, fit.Missing);
                        if (!IsValidId(pair.PairId) || !pairIds.Add(pair.PairId))
                            return Invalid(fit.Status, fit.Missing);
                        if (!IsValidId(pair.ColorId) || !colorPools.ContainsKey(pair.ColorId))
                            return Invalid(fit.Status, fit.Missing);
                        if (pair.RequiredLengthMm <= 0L)
                            return Invalid(fit.Status, fit.Missing);

                        totalRequiredLengthMm += pair.RequiredLengthMm;
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var rollIds = new HashSet<string>(StringComparer.Ordinal);
            var unavailableRollIds = new List<string>();
            long totalAvailableFreeLengthMm = 0L;

            try
            {
                checked
                {
                    for (int i = 0; i < rolls.Count; i++)
                    {
                        TapeRoll roll = rolls[i];
                        if (!IsValidId(roll.Id) || !rollIds.Add(roll.Id))
                            return Invalid(fit.Status, fit.Missing);
                        if (!IsValidId(roll.ColorId) || !colorPools.TryGetValue(roll.ColorId, out RollPool pool))
                            return Invalid(fit.Status, fit.Missing);
                        if (roll.LengthMm <= 0L)
                            return Invalid(fit.Status, fit.Missing);

                        if (roll.IsFree)
                        {
                            pool.Rolls.Add(roll);
                            totalAvailableFreeLengthMm += roll.LengthMm;
                        }
                        else
                        {
                            unavailableRollIds.Add(roll.Id);
                        }
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            foreach (RollPool pool in colorPools.Values)
            {
                pool.Rolls.Sort((a, b) =>
                {
                    int byLength = a.LengthMm.CompareTo(b.LengthMm);
                    return byLength != 0
                        ? byLength
                        : string.CompareOrdinal(a.Id, b.Id);
                });
                pool.Used = new bool[pool.Rolls.Count];
            }

            var assignments = new List<Assignment>();
            var unassignedCourts = new List<UnassignedCourt>();
            var unassignedCourtIds = new List<string>();
            long totalIssuedLengthMm = 0L;
            long totalExcessLengthMm = 0L;

            try
            {
                checked
                {
                    for (int i = 0; i < pairs.Count; i++)
                    {
                        AntennaPair pair = pairs[i];
                        RollPool pool = colorPools[pair.ColorId];
                        int chosenIndex = FindSmallestSufficientFreeIndex(pool, pair.RequiredLengthMm);

                        if (chosenIndex >= 0)
                        {
                            pool.Used[chosenIndex] = true;
                            TapeRoll chosen = pool.Rolls[chosenIndex];
                            assignments.Add(new Assignment(
                                pair.CourtId,
                                pair.PairId,
                                chosen.Id,
                                pair.ColorId,
                                pair.RequiredLengthMm,
                                chosen.LengthMm));
                            totalIssuedLengthMm += chosen.LengthMm;
                            totalExcessLengthMm += chosen.LengthMm - pair.RequiredLengthMm;
                        }
                        else
                        {
                            unassignedCourts.Add(new UnassignedCourt(
                                pair.CourtId,
                                pair.PairId,
                                pair.ColorId,
                                pair.RequiredLengthMm));
                            unassignedCourtIds.Add(pair.CourtId);
                        }
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var remainingFreeRollIds = new List<string>();
            long totalRemainingFreeLengthMm = 0L;

            try
            {
                checked
                {
                    foreach (RollPool pool in colorPools.Values)
                    {
                        for (int i = 0; i < pool.Rolls.Count; i++)
                        {
                            if (!pool.Used[i])
                            {
                                remainingFreeRollIds.Add(pool.Rolls[i].Id);
                                totalRemainingFreeLengthMm += pool.Rolls[i].LengthMm;
                            }
                        }
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            remainingFreeRollIds.Sort(StringComparer.Ordinal);
            unavailableRollIds.Sort(StringComparer.Ordinal);

            Status state = unassignedCourts.Count == 0 ? Status.Complete : Status.Shortage;
            return new Result(
                state,
                fit.Status,
                fit.Missing,
                assignments,
                unassignedCourts,
                unassignedCourtIds,
                remainingFreeRollIds,
                unavailableRollIds,
                totalRequiredLengthMm,
                totalAvailableFreeLengthMm,
                totalIssuedLengthMm,
                totalRemainingFreeLengthMm,
                totalExcessLengthMm);
        }

        private static int FindSmallestSufficientFreeIndex(RollPool pool, long requiredLengthMm)
        {
            List<TapeRoll> list = pool.Rolls;
            bool[] used = pool.Used;

            // Lower bound binary search: first index with LengthMm >= requiredLengthMm.
            int low = 0;
            int high = list.Count;
            while (low < high)
            {
                int mid = low + ((high - low) >> 1);
                if (list[mid].LengthMm < requiredLengthMm)
                    low = mid + 1;
                else
                    high = mid;
            }

            for (int i = low; i < list.Count; i++)
            {
                if (!used[i])
                    return i;
            }

            return -1;
        }
    }
}
