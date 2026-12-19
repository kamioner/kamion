using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Counts serviceable volleyball posts (left/right) and floor sleeves per height class,
    /// forming the maximum number of complete court sets (1 left post, 1 right post, 2 sleeves)
    /// without mixing items across different height classes.
    /// </summary>
    public static class VolleyballPostSleeves
    {
        public enum PostSide
        {
            Left,
            Right
        }

        public readonly struct HeightClass
        {
            public readonly string Id;
            public readonly int HeightMm;
            public readonly long RequiredSets;

            public HeightClass(string id, int heightMm, long requiredSets)
            {
                Id = id;
                HeightMm = heightMm;
                RequiredSets = requiredSets;
            }
        }

        public readonly struct Post
        {
            public readonly string Id;
            public readonly string HeightClassId;
            public readonly PostSide Side;
            public readonly bool Serviceable;

            public Post(string id, string heightClassId, PostSide side, bool serviceable)
            {
                Id = id;
                HeightClassId = heightClassId;
                Side = side;
                Serviceable = serviceable;
            }
        }

        public readonly struct FloorSleeve
        {
            public readonly string Id;
            public readonly string HeightClassId;
            public readonly bool Serviceable;

            public FloorSleeve(string id, string heightClassId, bool serviceable)
            {
                Id = id;
                HeightClassId = heightClassId;
                Serviceable = serviceable;
            }
        }

        public readonly struct CourtSet
        {
            public readonly string HeightClassId;
            public readonly string LeftPostId;
            public readonly string RightPostId;
            public readonly string FirstSleeveId;
            public readonly string SecondSleeveId;

            public CourtSet(
                string heightClassId,
                string leftPostId,
                string rightPostId,
                string firstSleeveId,
                string secondSleeveId)
            {
                HeightClassId = heightClassId;
                LeftPostId = leftPostId;
                RightPostId = rightPostId;
                FirstSleeveId = firstSleeveId;
                SecondSleeveId = secondSleeveId;
            }
        }

        public sealed class HeightClassBalance
        {
            public readonly string HeightClassId;
            public readonly int HeightMm;
            public readonly long RequiredSets;
            public readonly long ServiceableLeftPosts;
            public readonly long ServiceableRightPosts;
            public readonly long ServiceableSleeves;
            public readonly long CompleteSets;
            public readonly long LooseLeftPosts;
            public readonly long LooseRightPosts;
            public readonly long LooseSleeves;
            public readonly long MissingSets;
            public readonly long MissingLeftPosts;
            public readonly long MissingRightPosts;
            public readonly long MissingSleeves;
            public readonly IReadOnlyList<string> LooseLeftPostIds;
            public readonly IReadOnlyList<string> LooseRightPostIds;
            public readonly IReadOnlyList<string> LooseSleeveIds;

            internal HeightClassBalance(
                string heightClassId,
                int heightMm,
                long requiredSets,
                long serviceableLeftPosts,
                long serviceableRightPosts,
                long serviceableSleeves,
                long completeSets,
                long missingSleeves,
                List<string> looseLeftPostIds,
                List<string> looseRightPostIds,
                List<string> looseSleeveIds)
            {
                HeightClassId = heightClassId;
                HeightMm = heightMm;
                RequiredSets = requiredSets;
                ServiceableLeftPosts = serviceableLeftPosts;
                ServiceableRightPosts = serviceableRightPosts;
                ServiceableSleeves = serviceableSleeves;
                CompleteSets = completeSets;
                LooseLeftPosts = looseLeftPostIds.Count;
                LooseRightPosts = looseRightPostIds.Count;
                LooseSleeves = looseSleeveIds.Count;
                MissingSets = requiredSets > completeSets ? requiredSets - completeSets : 0L;
                MissingLeftPosts = requiredSets > serviceableLeftPosts ? requiredSets - serviceableLeftPosts : 0L;
                MissingRightPosts = requiredSets > serviceableRightPosts ? requiredSets - serviceableRightPosts : 0L;
                MissingSleeves = missingSleeves;
                LooseLeftPostIds = looseLeftPostIds.AsReadOnly();
                LooseRightPostIds = looseRightPostIds.AsReadOnly();
                LooseSleeveIds = looseSleeveIds.AsReadOnly();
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
            public readonly long TotalCompleteSets;
            public readonly long TotalMissingSets;
            public readonly IReadOnlyList<CourtSet> CourtSets;
            public readonly IReadOnlyList<HeightClassBalance> ByHeightClass;
            public readonly IReadOnlyList<string> LooseLeftPostIds;
            public readonly IReadOnlyList<string> LooseRightPostIds;
            public readonly IReadOnlyList<string> LooseSleeveIds;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalCompleteSets,
                long totalMissingSets,
                List<CourtSet> courtSets,
                List<HeightClassBalance> byHeightClass,
                List<string> looseLeftPostIds,
                List<string> looseRightPostIds,
                List<string> looseSleeveIds)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalCompleteSets = totalCompleteSets;
                TotalMissingSets = totalMissingSets;
                CourtSets = courtSets == null ? Array.Empty<CourtSet>() : courtSets.AsReadOnly();
                ByHeightClass = byHeightClass == null
                    ? Array.Empty<HeightClassBalance>()
                    : byHeightClass.AsReadOnly();
                LooseLeftPostIds = looseLeftPostIds == null
                    ? Array.Empty<string>()
                    : looseLeftPostIds.AsReadOnly();
                LooseRightPostIds = looseRightPostIds == null
                    ? Array.Empty<string>()
                    : looseRightPostIds.AsReadOnly();
                LooseSleeveIds = looseSleeveIds == null
                    ? Array.Empty<string>()
                    : looseSleeveIds.AsReadOnly();
            }

            public bool HasInventory =>
                State == Status.Complete || State == Status.Shortage;
        }

        private sealed class ClassBucket
        {
            public readonly HeightClass HeightClass;
            public readonly List<string> LeftPosts = new List<string>();
            public readonly List<string> RightPosts = new List<string>();
            public readonly List<string> Sleeves = new List<string>();

            public ClassBucket(HeightClass heightClass)
            {
                HeightClass = heightClass;
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static bool IsValidSide(PostSide side) =>
            side == PostSide.Left || side == PostSide.Right;

        private static Result Blocked(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(state, verdict, missing, 0L, 0L, null, null, null, null, null);
        }

        private static Result Invalid(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(Status.InvalidData, verdict, missing, 0L, 0L, null, null, null, null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any inventory work.
        /// Unknown or Incompatible returns the verdict without a computed set result.
        /// Invalid identifiers, references, enum values, ranges, or overflow yield
        /// <see cref="Status.InvalidData"/>. A valid inventory that cannot satisfy all
        /// required court sets yields <see cref="Status.Shortage"/>.
        /// Input collections are never mutated. Pairing stays strictly inside one height class,
        /// and ties are broken by ordinal ID.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<HeightClass> heightClasses,
            IReadOnlyList<Post> posts,
            IReadOnlyList<FloorSleeve> sleeves)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (heightClasses == null || posts == null || sleeves == null)
                return Invalid(fit.Status, fit.Missing);

            var buckets = new Dictionary<string, ClassBucket>(StringComparer.Ordinal);
            for (int i = 0; i < heightClasses.Count; i++)
            {
                HeightClass heightClass = heightClasses[i];
                if (!IsValidId(heightClass.Id) || heightClass.HeightMm <= 0 || heightClass.RequiredSets < 0)
                    return Invalid(fit.Status, fit.Missing);
                if (buckets.ContainsKey(heightClass.Id))
                    return Invalid(fit.Status, fit.Missing);
                buckets.Add(heightClass.Id, new ClassBucket(heightClass));
            }

            var postIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < posts.Count; i++)
            {
                Post post = posts[i];
                if (!IsValidId(post.Id) || !postIds.Add(post.Id) || !IsValidId(post.HeightClassId))
                    return Invalid(fit.Status, fit.Missing);
                if (!IsValidSide(post.Side))
                    return Invalid(fit.Status, fit.Missing);
                if (!buckets.TryGetValue(post.HeightClassId, out ClassBucket bucket))
                    return Invalid(fit.Status, fit.Missing);
                if (post.Serviceable)
                {
                    if (post.Side == PostSide.Left)
                        bucket.LeftPosts.Add(post.Id);
                    else
                        bucket.RightPosts.Add(post.Id);
                }
            }

            var sleeveIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < sleeves.Count; i++)
            {
                FloorSleeve sleeve = sleeves[i];
                if (!IsValidId(sleeve.Id) || !sleeveIds.Add(sleeve.Id) || !IsValidId(sleeve.HeightClassId))
                    return Invalid(fit.Status, fit.Missing);
                if (!buckets.TryGetValue(sleeve.HeightClassId, out ClassBucket bucket))
                    return Invalid(fit.Status, fit.Missing);
                if (sleeve.Serviceable)
                    bucket.Sleeves.Add(sleeve.Id);
            }

            var ordered = new List<ClassBucket>(buckets.Values);
            ordered.Sort((a, b) => string.CompareOrdinal(a.HeightClass.Id, b.HeightClass.Id));

            var courtSets = new List<CourtSet>();
            var byHeightClass = new List<HeightClassBalance>(ordered.Count);
            var looseLeftPosts = new List<string>();
            var looseRightPosts = new List<string>();
            var looseSleeves = new List<string>();
            long totalCompleteSets = 0L;
            long totalMissingSets = 0L;

            try
            {
                checked
                {
                    for (int c = 0; c < ordered.Count; c++)
                    {
                        ClassBucket bucket = ordered[c];
                        bucket.LeftPosts.Sort(StringComparer.Ordinal);
                        bucket.RightPosts.Sort(StringComparer.Ordinal);
                        bucket.Sleeves.Sort(StringComparer.Ordinal);

                        int leftCount = bucket.LeftPosts.Count;
                        int rightCount = bucket.RightPosts.Count;
                        int sleeveCount = bucket.Sleeves.Count;
                        int sleevePairs = sleeveCount / 2;

                        int setCount = leftCount < rightCount ? leftCount : rightCount;
                        if (sleevePairs < setCount)
                            setCount = sleevePairs;

                        for (int i = 0; i < setCount; i++)
                        {
                            courtSets.Add(new CourtSet(
                                bucket.HeightClass.Id,
                                bucket.LeftPosts[i],
                                bucket.RightPosts[i],
                                bucket.Sleeves[2 * i],
                                bucket.Sleeves[2 * i + 1]));
                        }

                        var leftoverLeft = new List<string>();
                        for (int i = setCount; i < leftCount; i++)
                            leftoverLeft.Add(bucket.LeftPosts[i]);

                        var leftoverRight = new List<string>();
                        for (int i = setCount; i < rightCount; i++)
                            leftoverRight.Add(bucket.RightPosts[i]);

                        var leftoverSleeves = new List<string>();
                        for (int i = setCount * 2; i < sleeveCount; i++)
                            leftoverSleeves.Add(bucket.Sleeves[i]);

                        long requiredSleeves = bucket.HeightClass.RequiredSets * 2L;
                        long missingSleeves = requiredSleeves > sleeveCount
                            ? requiredSleeves - sleeveCount
                            : 0L;

                        var balance = new HeightClassBalance(
                            bucket.HeightClass.Id,
                            bucket.HeightClass.HeightMm,
                            bucket.HeightClass.RequiredSets,
                            leftCount,
                            rightCount,
                            sleeveCount,
                            setCount,
                            missingSleeves,
                            leftoverLeft,
                            leftoverRight,
                            leftoverSleeves);

                        totalCompleteSets += setCount;
                        totalMissingSets += balance.MissingSets;
                        byHeightClass.Add(balance);
                        looseLeftPosts.AddRange(leftoverLeft);
                        looseRightPosts.AddRange(leftoverRight);
                        looseSleeves.AddRange(leftoverSleeves);
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            courtSets.Sort((a, b) =>
            {
                int cmp = string.CompareOrdinal(a.HeightClassId, b.HeightClassId);
                if (cmp != 0) return cmp;
                cmp = string.CompareOrdinal(a.LeftPostId, b.LeftPostId);
                if (cmp != 0) return cmp;
                cmp = string.CompareOrdinal(a.RightPostId, b.RightPostId);
                if (cmp != 0) return cmp;
                cmp = string.CompareOrdinal(a.FirstSleeveId, b.FirstSleeveId);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.SecondSleeveId, b.SecondSleeveId);
            });
            looseLeftPosts.Sort(StringComparer.Ordinal);
            looseRightPosts.Sort(StringComparer.Ordinal);
            looseSleeves.Sort(StringComparer.Ordinal);

            Status state = totalMissingSets == 0L ? Status.Complete : Status.Shortage;
            return new Result(
                state,
                fit.Status,
                fit.Missing,
                totalCompleteSets,
                totalMissingSets,
                courtSets,
                byHeightClass,
                looseLeftPosts,
                looseRightPosts,
                looseSleeves);
        }
    }
}
