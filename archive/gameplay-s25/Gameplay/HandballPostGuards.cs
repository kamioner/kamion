using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Assigns goalpost guards with closed height intervals [MinHeightMm, MaxHeightMm]
    /// to goalposts ordered ascending by height (ordinal ID tie-break).
    /// For each post, selects the free compatible guard with the lowest MaxHeightMm
    /// (ordinal ID tie-break). Reports matched pairs, unmatched posts, and unused guards.
    /// </summary>
    public static class HandballPostGuards
    {
        public readonly struct GoalPost
        {
            public readonly string Id;
            public readonly long HeightMm;

            public GoalPost(string id, long heightMm)
            {
                Id = id;
                HeightMm = heightMm;
            }
        }

        public readonly struct PostGuard
        {
            public readonly string Id;
            public readonly long MinHeightMm;
            public readonly long MaxHeightMm;

            public PostGuard(string id, long minHeightMm, long maxHeightMm)
            {
                Id = id;
                MinHeightMm = minHeightMm;
                MaxHeightMm = maxHeightMm;
            }
        }

        public readonly struct Assignment
        {
            public readonly string GoalPostId;
            public readonly long PostHeightMm;
            public readonly string GuardId;
            public readonly long GuardMinHeightMm;
            public readonly long GuardMaxHeightMm;

            public Assignment(
                string goalPostId,
                long postHeightMm,
                string guardId,
                long guardMinHeightMm,
                long guardMaxHeightMm)
            {
                GoalPostId = goalPostId;
                PostHeightMm = postHeightMm;
                GuardId = guardId;
                GuardMinHeightMm = guardMinHeightMm;
                GuardMaxHeightMm = guardMaxHeightMm;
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
            public readonly long TotalPosts;
            public readonly long TotalGuards;
            public readonly long AssignedCount;
            public readonly long MissingCount;
            public readonly long UnusedGuardCount;
            public readonly long TotalPostHeightMm;
            public readonly long TotalAssignedHeightMm;
            public readonly long TotalMissingHeightMm;
            public readonly IReadOnlyList<Assignment> Pairs;
            public readonly IReadOnlyList<string> MissingPostIds;
            public readonly IReadOnlyList<string> UnusedGuardIds;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalPosts,
                long totalGuards,
                long totalPostHeightMm,
                long totalAssignedHeightMm,
                long totalMissingHeightMm,
                List<Assignment> pairs,
                List<string> missingPostIds,
                List<string> unusedGuardIds)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalPosts = totalPosts;
                TotalGuards = totalGuards;
                Pairs = pairs == null ? Array.Empty<Assignment>() : pairs.AsReadOnly();
                MissingPostIds = missingPostIds == null
                    ? Array.Empty<string>()
                    : missingPostIds.AsReadOnly();
                UnusedGuardIds = unusedGuardIds == null
                    ? Array.Empty<string>()
                    : unusedGuardIds.AsReadOnly();
                AssignedCount = Pairs.Count;
                MissingCount = MissingPostIds.Count;
                UnusedGuardCount = UnusedGuardIds.Count;
                TotalPostHeightMm = totalPostHeightMm;
                TotalAssignedHeightMm = totalAssignedHeightMm;
                TotalMissingHeightMm = totalMissingHeightMm;
            }

            public bool HasResult =>
                State == Status.Complete || State == Status.Shortage;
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
                0L, 0L, 0L, 0L, 0L,
                null, null, null);
        }

        private static Result Invalid(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L, 0L, 0L,
                null, null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any assignment work.
        /// Unknown or Incompatible returns the verdict without a result.
        /// Invalid identifiers, duplicate IDs, non-positive heights, inverted guard intervals,
        /// or arithmetic overflow return <see cref="Status.InvalidData"/>.
        /// Valid inputs where at least one goalpost cannot be paired return <see cref="Status.Shortage"/>.
        /// Closed guard height intervals [MinHeightMm, MaxHeightMm] are inclusive.
        /// Input collections are never mutated.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<GoalPost> posts,
            IReadOnlyList<PostGuard> guards)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (posts == null || guards == null)
                return Invalid(fit.Status, fit.Missing);

            var postIds = new HashSet<string>(StringComparer.Ordinal);
            var sortedPosts = new List<GoalPost>(posts.Count);
            long totalPostHeightMm = 0L;

            try
            {
                checked
                {
                    for (int i = 0; i < posts.Count; i++)
                    {
                        GoalPost post = posts[i];
                        if (!IsValidId(post.Id) || !postIds.Add(post.Id) || post.HeightMm <= 0L)
                            return Invalid(fit.Status, fit.Missing);
                        totalPostHeightMm += post.HeightMm;
                        sortedPosts.Add(post);
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var guardIds = new HashSet<string>(StringComparer.Ordinal);
            var sortedGuards = new List<PostGuard>(guards.Count);
            for (int i = 0; i < guards.Count; i++)
            {
                PostGuard guard = guards[i];
                if (!IsValidId(guard.Id) ||
                    !guardIds.Add(guard.Id) ||
                    guard.MinHeightMm <= 0L ||
                    guard.MaxHeightMm < guard.MinHeightMm)
                    return Invalid(fit.Status, fit.Missing);
                sortedGuards.Add(guard);
            }

            sortedPosts.Sort((a, b) =>
            {
                int cmp = a.HeightMm.CompareTo(b.HeightMm);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Id, b.Id);
            });

            // Pre-sort guards by lowest upper bound, then ordinal ID,
            // so the first free compatible guard found is always optimal.
            sortedGuards.Sort((a, b) =>
            {
                int cmp = a.MaxHeightMm.CompareTo(b.MaxHeightMm);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Id, b.Id);
            });

            var used = new bool[sortedGuards.Count];
            var pairs = new List<Assignment>();
            var missingPostIds = new List<string>();
            long totalAssignedHeightMm = 0L;
            long totalMissingHeightMm = 0L;

            try
            {
                checked
                {
                    for (int p = 0; p < sortedPosts.Count; p++)
                    {
                        GoalPost post = sortedPosts[p];
                        int chosenIndex = -1;

                        for (int g = 0; g < sortedGuards.Count; g++)
                        {
                            if (used[g])
                                continue;
                            PostGuard guard = sortedGuards[g];
                            if (guard.MinHeightMm <= post.HeightMm && post.HeightMm <= guard.MaxHeightMm)
                            {
                                chosenIndex = g;
                                break;
                            }
                        }

                        if (chosenIndex >= 0)
                        {
                            used[chosenIndex] = true;
                            PostGuard guard = sortedGuards[chosenIndex];
                            pairs.Add(new Assignment(
                                post.Id,
                                post.HeightMm,
                                guard.Id,
                                guard.MinHeightMm,
                                guard.MaxHeightMm));
                            totalAssignedHeightMm += post.HeightMm;
                        }
                        else
                        {
                            missingPostIds.Add(post.Id);
                            totalMissingHeightMm += post.HeightMm;
                        }
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var unusedGuardIds = new List<string>();
            for (int g = 0; g < sortedGuards.Count; g++)
            {
                if (!used[g])
                    unusedGuardIds.Add(sortedGuards[g].Id);
            }
            unusedGuardIds.Sort(StringComparer.Ordinal);

            Status state = missingPostIds.Count == 0 ? Status.Complete : Status.Shortage;
            return new Result(
                state,
                fit.Status,
                fit.Missing,
                sortedPosts.Count,
                sortedGuards.Count,
                totalPostHeightMm,
                totalAssignedHeightMm,
                totalMissingHeightMm,
                pairs,
                missingPostIds,
                unusedGuardIds);
        }
    }
}
