using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// B-9805: assigns each hall a free referee stand whose platform height is not lower
    /// than the required height (equality fits). Among the free sufficient stands the one
    /// with the smallest platform height is chosen, ties by ordinal stand ID. Halls without
    /// any free sufficient stand are listed. Heights are in mm.
    /// </summary>
    public static class VolleyballRefereeStand
    {
        public readonly struct Hall
        {
            public readonly string Id;
            public readonly long RequiredHeightMm;

            public Hall(string id, long requiredHeightMm)
            {
                Id = id;
                RequiredHeightMm = requiredHeightMm;
            }
        }

        public readonly struct Stand
        {
            public readonly string Id;
            public readonly long PlatformHeightMm;

            public Stand(string id, long platformHeightMm)
            {
                Id = id;
                PlatformHeightMm = platformHeightMm;
            }
        }

        public readonly struct Assignment : IEquatable<Assignment>
        {
            public readonly string HallId;
            public readonly string StandId;
            public readonly long PlatformHeightMm;

            public Assignment(string hallId, string standId, long platformHeightMm)
            {
                HallId = hallId;
                StandId = standId;
                PlatformHeightMm = platformHeightMm;
            }

            public bool Equals(Assignment other) =>
                string.Equals(HallId, other.HallId, StringComparison.Ordinal) &&
                string.Equals(StandId, other.StandId, StringComparison.Ordinal) &&
                PlatformHeightMm == other.PlatformHeightMm;

            public override bool Equals(object obj) => obj is Assignment other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (HallId == null ? 0 : StringComparer.Ordinal.GetHashCode(HallId));
                    hash = hash * 31 + (StandId == null ? 0 : StringComparer.Ordinal.GetHashCode(StandId));
                    hash = hash * 31 + PlatformHeightMm.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"Assignment({HallId}, {StandId}, {PlatformHeightMm} mm)";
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
            public readonly long TotalHalls;
            public readonly long TotalStands;
            public readonly long AssignedHalls;
            // Event order: assignments and missing halls follow the input hall order.
            public readonly IReadOnlyList<Assignment> Assignments;
            public readonly IReadOnlyList<string> HallsWithoutStand;
            // Remaining free stands, ordinal by ID.
            public readonly IReadOnlyList<string> UnusedStandIds;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalHalls,
                long totalStands,
                long assignedHalls,
                List<Assignment> assignments,
                List<string> hallsWithoutStand,
                List<string> unusedStandIds)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalHalls = totalHalls;
                TotalStands = totalStands;
                AssignedHalls = assignedHalls;
                Assignments = assignments == null ? Array.Empty<Assignment>() : assignments.AsReadOnly();
                HallsWithoutStand = hallsWithoutStand == null
                    ? Array.Empty<string>()
                    : hallsWithoutStand.AsReadOnly();
                UnusedStandIds = unusedStandIds == null
                    ? Array.Empty<string>()
                    : unusedStandIds.AsReadOnly();
            }

            public bool HasInventory =>
                State == Status.Shortage || State == Status.Complete;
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
                0L, 0L, 0L,
                null, null, null);
        }

        private static Result Invalid(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L,
                null, null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any assignment work.
        /// Unknown or Incompatible returns the verdict without an assignment result.
        /// Invalid identifiers, ranges or duplicates yield <see cref="Status.InvalidData"/>;
        /// valid data where some hall has no free sufficient stand is <see cref="Status.Shortage"/>.
        /// Heights are only compared, never added, so Int64 millimetres cannot overflow.
        /// Input collections are not mutated; stands tie-break by ordinal ID.
        /// </summary>
        public static Result Assign(
            CargoFit.Feature? declared,
            IReadOnlyList<Hall> halls,
            IReadOnlyList<Stand> stands)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (halls == null || stands == null)
                return Invalid(fit.Status, fit.Missing);

            var hallIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < halls.Count; i++)
            {
                Hall hall = halls[i];
                if (!IsValidId(hall.Id) || !hallIds.Add(hall.Id) || hall.RequiredHeightMm <= 0L)
                    return Invalid(fit.Status, fit.Missing);
            }

            var free = new List<Stand>(stands.Count);
            var standIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < stands.Count; i++)
            {
                Stand stand = stands[i];
                if (!IsValidId(stand.Id) || !standIds.Add(stand.Id) || stand.PlatformHeightMm <= 0L)
                    return Invalid(fit.Status, fit.Missing);
                free.Add(stand);
            }

            var assignments = new List<Assignment>(halls.Count);
            var hallsWithoutStand = new List<string>();
            long assigned = 0L;

            // Halls are served in input (event) order.
            for (int i = 0; i < halls.Count; i++)
            {
                Hall hall = halls[i];
                int best = -1;
                for (int s = 0; s < free.Count; s++)
                {
                    Stand stand = free[s];
                    if (stand.PlatformHeightMm < hall.RequiredHeightMm) continue;
                    // Smallest sufficient height first, then ordinal stand ID.
                    if (best < 0 ||
                        stand.PlatformHeightMm < free[best].PlatformHeightMm ||
                        (stand.PlatformHeightMm == free[best].PlatformHeightMm &&
                         string.CompareOrdinal(stand.Id, free[best].Id) < 0))
                        best = s;
                }

                if (best < 0)
                {
                    hallsWithoutStand.Add(hall.Id);
                    continue;
                }

                Stand chosen = free[best];
                free.RemoveAt(best);
                assignments.Add(new Assignment(hall.Id, chosen.Id, chosen.PlatformHeightMm));
                assigned++;
            }

            var unused = new List<string>(free.Count);
            foreach (Stand stand in free) unused.Add(stand.Id);
            unused.Sort(StringComparer.Ordinal);

            Status state = hallsWithoutStand.Count == 0 ? Status.Complete : Status.Shortage;
            return new Result(
                state,
                fit.Status,
                fit.Missing,
                halls.Count,
                stands.Count,
                assigned,
                assignments,
                hallsWithoutStand,
                unused);
        }
    }
}
