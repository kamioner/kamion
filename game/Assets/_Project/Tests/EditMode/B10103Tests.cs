using Game.Gameplay;
using NUnit.Framework;
using GoalPost = Game.Gameplay.HandballPostGuards.GoalPost;
using PostGuard = Game.Gameplay.HandballPostGuards.PostGuard;
using Status = Game.Gameplay.HandballPostGuards.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie handball tournament data (WORKING_VALUE). Heights in mm.
    public sealed class B10103Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static GoalPost[] TypicalPosts() => new[]
        {
            new GoalPost("P-sen-B", 2000L),
            new GoalPost("P-mini", 1600L),
            new GoalPost("P-sen-A", 2000L),
            new GoalPost("P-jun", 1850L)
        };

        private static PostGuard[] TypicalGuards() => new[]
        {
            new PostGuard("G-wide", 1500L, 2200L),
            new PostGuard("G-tie-B", 1800L, 2050L),
            new PostGuard("G-mini", 1550L, 1700L),
            new PostGuard("G-tie-A", 1900L, 2050L),
            new PostGuard("G-spare", 2100L, 2300L),
            new PostGuard("G-jun", 1750L, 1900L)
        };

        [Test]
        public void TypicalScenarioAssignsLowestUpperLimitAndBreaksTiesOrdinal()
        {
            var result = HandballPostGuards.Evaluate(Pallets, TypicalPosts(), TypicalGuards());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(4L, result.TotalPosts);
            Assert.AreEqual(6L, result.TotalGuards);
            Assert.AreEqual(4L, result.AssignedCount);
            Assert.AreEqual(0L, result.MissingCount);
            Assert.AreEqual(2L, result.UnusedGuardCount);
            Assert.AreEqual(7450L, result.TotalPostHeightMm);
            Assert.AreEqual(7450L, result.TotalAssignedHeightMm);
            Assert.AreEqual(0L, result.TotalMissingHeightMm);
            Assert.AreEqual(4, result.Pairs.Count);
            Assert.AreEqual(0, result.MissingPostIds.Count);
            CollectionAssert.AreEqual(new[] { "G-spare", "G-wide" }, result.UnusedGuardIds);

            // Order: ascending post height (1600, 1850, 2000 P-sen-A, 2000 P-sen-B).
            var p0 = result.Pairs[0];
            Assert.AreEqual("P-mini", p0.GoalPostId);
            Assert.AreEqual(1600L, p0.PostHeightMm);
            Assert.AreEqual("G-mini", p0.GuardId);
            Assert.AreEqual(1550L, p0.GuardMinHeightMm);
            Assert.AreEqual(1700L, p0.GuardMaxHeightMm);

            var p1 = result.Pairs[1];
            Assert.AreEqual("P-jun", p1.GoalPostId);
            Assert.AreEqual(1850L, p1.PostHeightMm);
            Assert.AreEqual("G-jun", p1.GuardId);
            Assert.AreEqual(1750L, p1.GuardMinHeightMm);
            Assert.AreEqual(1900L, p1.GuardMaxHeightMm);

            // Tie on MaxHeightMm = 2050 between G-tie-A and G-tie-B resolves ordinal: G-tie-A first.
            var p2 = result.Pairs[2];
            Assert.AreEqual("P-sen-A", p2.GoalPostId);
            Assert.AreEqual(2000L, p2.PostHeightMm);
            Assert.AreEqual("G-tie-A", p2.GuardId);
            Assert.AreEqual(1900L, p2.GuardMinHeightMm);
            Assert.AreEqual(2050L, p2.GuardMaxHeightMm);

            var p3 = result.Pairs[3];
            Assert.AreEqual("P-sen-B", p3.GoalPostId);
            Assert.AreEqual(2000L, p3.PostHeightMm);
            Assert.AreEqual("G-tie-B", p3.GuardId);
            Assert.AreEqual(1800L, p3.GuardMinHeightMm);
            Assert.AreEqual(2050L, p3.GuardMaxHeightMm);
        }

        [Test]
        public void TallestPostGetsOnlyUniversalGuard()
        {
            // Boundary case: P-tall (2400 mm) only fits G-univ [1500, 2500].
            // Lower posts must take narrower guards with lower max height so G-univ remains free.
            var posts = new[]
            {
                new GoalPost("P-tall", 2400L),
                new GoalPost("P-low", 2000L),
                new GoalPost("P-mid", 2150L)
            };
            var guards = new[]
            {
                new PostGuard("G-0-univ", 1500L, 2500L),
                new PostGuard("G-low", 2000L, 2000L),
                new PostGuard("G-mid", 2000L, 2150L)
            };

            var result = HandballPostGuards.Evaluate(Pallets, posts, guards);

            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(3L, result.AssignedCount);
            Assert.AreEqual(0L, result.MissingCount);
            Assert.AreEqual(0L, result.UnusedGuardCount);
            Assert.AreEqual(6550L, result.TotalAssignedHeightMm);

            // P-low matches exact point interval [2000, 2000] (also tests inclusive bounds).
            Assert.AreEqual("P-low", result.Pairs[0].GoalPostId);
            Assert.AreEqual("G-low", result.Pairs[0].GuardId);

            // P-mid matches exact upper bound [2000, 2150].
            Assert.AreEqual("P-mid", result.Pairs[1].GoalPostId);
            Assert.AreEqual("G-mid", result.Pairs[1].GuardId);

            // P-tall receives the preserved sole universal guard G-0-univ.
            Assert.AreEqual("P-tall", result.Pairs[2].GoalPostId);
            Assert.AreEqual("G-0-univ", result.Pairs[2].GuardId);
        }

        [Test]
        public void ShortageReportsUnmatchedPostsAndUnusedGuards()
        {
            var posts = new[]
            {
                new GoalPost("P-gap", 1950L),
                new GoalPost("P-low", 1700L),
                new GoalPost("P-high", 2300L)
            };
            var guards = new[]
            {
                new PostGuard("G-low", 1600L, 1800L),
                new PostGuard("G-too-tall", 2400L, 2600L)
            };

            var result = HandballPostGuards.Evaluate(Pallets, posts, guards);

            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(3L, result.TotalPosts);
            Assert.AreEqual(2L, result.TotalGuards);
            Assert.AreEqual(1L, result.AssignedCount);
            Assert.AreEqual(2L, result.MissingCount);
            Assert.AreEqual(1L, result.UnusedGuardCount);
            Assert.AreEqual(5950L, result.TotalPostHeightMm);
            Assert.AreEqual(1700L, result.TotalAssignedHeightMm);
            Assert.AreEqual(4250L, result.TotalMissingHeightMm);
            Assert.AreEqual("P-low", result.Pairs[0].GoalPostId);
            Assert.AreEqual("G-low", result.Pairs[0].GuardId);
            CollectionAssert.AreEqual(new[] { "P-gap", "P-high" }, result.MissingPostIds);
            CollectionAssert.AreEqual(new[] { "G-too-tall" }, result.UnusedGuardIds);

            var noPosts = HandballPostGuards.Evaluate(Pallets, new GoalPost[0], guards);
            Assert.AreEqual(Status.Complete, noPosts.State);
            Assert.AreEqual(0L, noPosts.AssignedCount);
            Assert.AreEqual(2L, noPosts.UnusedGuardCount);
            CollectionAssert.AreEqual(new[] { "G-low", "G-too-tall" }, noPosts.UnusedGuardIds);

            var noGuards = HandballPostGuards.Evaluate(Pallets, posts, new PostGuard[0]);
            Assert.AreEqual(Status.Shortage, noGuards.State);
            Assert.AreEqual(0L, noGuards.AssignedCount);
            Assert.AreEqual(3L, noGuards.MissingCount);
            CollectionAssert.AreEqual(new[] { "P-low", "P-gap", "P-high" }, noGuards.MissingPostIds);

            var empty = HandballPostGuards.Evaluate(Pallets, new GoalPost[0], new PostGuard[0]);
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.AreEqual(0L, empty.TotalPosts);
            Assert.AreEqual(0L, empty.TotalGuards);
        }

        [Test]
        public void CargoFitVerdictsAreReturnedWithoutResult()
        {
            var unknownNull = HandballPostGuards.Evaluate(null, TypicalPosts(), TypicalGuards());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasResult);
            Assert.AreEqual(0, unknownNull.Pairs.Count);
            Assert.AreEqual(0L, unknownNull.TotalPosts);
            Assert.AreEqual(0L, unknownNull.TotalGuards);
            Assert.AreEqual(0, unknownNull.MissingPostIds.Count);
            Assert.AreEqual(0, unknownNull.UnusedGuardIds.Count);

            var unknownBits = HandballPostGuards.Evaluate(
                (CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasResult);

            var incompatibleNone = HandballPostGuards.Evaluate(
                CargoFit.Feature.None, TypicalPosts(), TypicalGuards());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatibleNone.State);
            Assert.IsFalse(incompatibleNone.HasResult);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleNone.MissingFeatures);

            var incompatibleRefrig = HandballPostGuards.Evaluate(
                CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatibleRefrig.State);
            Assert.IsFalse(incompatibleRefrig.HasResult);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleRefrig.MissingFeatures);

            var compatibleExtra = HandballPostGuards.Evaluate(
                Pallets | CargoFit.Feature.LooseBulk, TypicalPosts(), TypicalGuards());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Complete, compatibleExtra.State);
            Assert.AreEqual(4L, compatibleExtra.AssignedCount);
        }

        [Test]
        public void RejectsInvalidIdentifiersRangesAndOverflow()
        {
            var posts = TypicalPosts();
            var guards = TypicalGuards();

            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets, null, guards).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets, posts, null).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets,
                    new[] { new GoalPost("", 2000L) }, guards).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets,
                    new[] { new GoalPost(" ", 2000L) }, guards).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets,
                    new[] { new GoalPost(" P1", 2000L) }, guards).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets,
                    new[]
                    {
                        new GoalPost("P1", 2000L),
                        new GoalPost("P1", 2100L)
                    },
                    guards).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets,
                    new[] { new GoalPost("P1", 0L) }, guards).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets,
                    new[] { new GoalPost("P1", -100L) }, guards).State);

            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets, posts,
                    new[] { new PostGuard(" ", 1800L, 2100L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets, posts,
                    new[] { new PostGuard("G1 ", 1800L, 2100L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets, posts,
                    new[]
                    {
                        new PostGuard("G1", 1800L, 2100L),
                        new PostGuard("G1", 1900L, 2200L)
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets, posts,
                    new[] { new PostGuard("G1", 0L, 2100L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets, posts,
                    new[] { new PostGuard("G1", -50L, 2100L) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballPostGuards.Evaluate(Pallets, posts,
                    new[] { new PostGuard("G1", 2200L, 2100L) }).State);

            var overflow = HandballPostGuards.Evaluate(
                Pallets,
                new[]
                {
                    new GoalPost("P1", long.MaxValue),
                    new GoalPost("P2", long.MaxValue)
                },
                new[] { new PostGuard("G1", 1000L, long.MaxValue) });
            Assert.AreEqual(Status.InvalidData, overflow.State);
            Assert.IsFalse(overflow.HasResult);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var posts = TypicalPosts();
            var guards = TypicalGuards();
            var postsBefore = (GoalPost[])posts.Clone();
            var guardsBefore = (PostGuard[])guards.Clone();

            var first = HandballPostGuards.Evaluate(Pallets, posts, guards);
            var second = HandballPostGuards.Evaluate(Pallets, posts, guards);

            var reversedPosts = new GoalPost[posts.Length];
            for (int i = 0; i < posts.Length; i++)
                reversedPosts[i] = posts[posts.Length - 1 - i];
            var reversedGuards = new PostGuard[guards.Length];
            for (int i = 0; i < guards.Length; i++)
                reversedGuards[i] = guards[guards.Length - 1 - i];
            var reversed = HandballPostGuards.Evaluate(Pallets, reversedPosts, reversedGuards);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.State, reversed.State);
            Assert.AreEqual(first.AssignedCount, second.AssignedCount);
            Assert.AreEqual(first.MissingCount, second.MissingCount);
            Assert.AreEqual(first.UnusedGuardCount, second.UnusedGuardCount);
            Assert.AreEqual(first.TotalPostHeightMm, second.TotalPostHeightMm);
            Assert.AreEqual(first.TotalAssignedHeightMm, reversed.TotalAssignedHeightMm);
            CollectionAssert.AreEqual(first.MissingPostIds, second.MissingPostIds);
            CollectionAssert.AreEqual(first.UnusedGuardIds, second.UnusedGuardIds);
            CollectionAssert.AreEqual(first.UnusedGuardIds, reversed.UnusedGuardIds);
            Assert.AreEqual(first.Pairs.Count, second.Pairs.Count);
            Assert.AreEqual(first.Pairs.Count, reversed.Pairs.Count);
            for (int i = 0; i < first.Pairs.Count; i++)
            {
                Assert.AreEqual(first.Pairs[i], second.Pairs[i]);
                Assert.AreEqual(first.Pairs[i], reversed.Pairs[i]);
            }

            CollectionAssert.AreEqual(postsBefore, posts);
            CollectionAssert.AreEqual(guardsBefore, guards);
        }
    }
}
