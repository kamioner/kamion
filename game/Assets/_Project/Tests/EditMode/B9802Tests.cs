using Game.Gameplay;
using NUnit.Framework;
using CourtSet = Game.Gameplay.VolleyballPostSleeves.CourtSet;
using FloorSleeve = Game.Gameplay.VolleyballPostSleeves.FloorSleeve;
using HeightClass = Game.Gameplay.VolleyballPostSleeves.HeightClass;
using Post = Game.Gameplay.VolleyballPostSleeves.Post;
using PostSide = Game.Gameplay.VolleyballPostSleeves.PostSide;
using Status = Game.Gameplay.VolleyballPostSleeves.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie volleyball tournament stock (WORKING_VALUE). Heights in mm.
    public sealed class B9802Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static HeightClass[] TypicalClasses() => new[]
        {
            new HeightClass("men", 2430, 2),
            new HeightClass("women", 2240, 1)
        };

        private static Post[] TypicalPosts() => new[]
        {
            new Post("PL-m2", "men", PostSide.Left, true),
            new Post("PR-m2", "men", PostSide.Right, true),
            new Post("PL-w1", "women", PostSide.Left, true),
            new Post("PL-mX", "men", PostSide.Left, false),
            new Post("PR-w2", "women", PostSide.Right, true),
            new Post("PL-m3", "men", PostSide.Left, true),
            new Post("PR-m1", "men", PostSide.Right, true),
            new Post("PL-m1", "men", PostSide.Left, true),
            new Post("PR-w1", "women", PostSide.Right, true),
            new Post("PR-wX", "women", PostSide.Right, false)
        };

        private static FloorSleeve[] TypicalSleeves() => new[]
        {
            new FloorSleeve("SL-m4", "men", true),
            new FloorSleeve("SL-w2", "women", true),
            new FloorSleeve("SL-m2", "men", true),
            new FloorSleeve("SL-mX", "men", false),
            new FloorSleeve("SL-m1", "men", true),
            new FloorSleeve("SL-w3", "women", true),
            new FloorSleeve("SL-m3", "men", true),
            new FloorSleeve("SL-w1", "women", true)
        };

        [Test]
        public void TypicalStockFormsMaximumSetsPerClassAndReportsLeftovers()
        {
            var result = VolleyballPostSleeves.Evaluate(
                Pallets, TypicalClasses(), TypicalPosts(), TypicalSleeves());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasInventory);
            Assert.AreEqual(3L, result.TotalCompleteSets);
            Assert.AreEqual(0L, result.TotalMissingSets);
            Assert.AreEqual(2, result.ByHeightClass.Count);

            var men = result.ByHeightClass[0];
            Assert.AreEqual("men", men.HeightClassId);
            Assert.AreEqual(2430, men.HeightMm);
            Assert.AreEqual(2L, men.RequiredSets);
            Assert.AreEqual(3L, men.ServiceableLeftPosts);
            Assert.AreEqual(2L, men.ServiceableRightPosts);
            Assert.AreEqual(4L, men.ServiceableSleeves);
            Assert.AreEqual(2L, men.CompleteSets);
            Assert.AreEqual(1L, men.LooseLeftPosts);
            Assert.AreEqual(0L, men.LooseRightPosts);
            Assert.AreEqual(0L, men.LooseSleeves);
            Assert.AreEqual(0L, men.MissingSets);
            Assert.AreEqual(0L, men.MissingLeftPosts);
            Assert.AreEqual(0L, men.MissingRightPosts);
            Assert.AreEqual(0L, men.MissingSleeves);
            CollectionAssert.AreEqual(new[] { "PL-m3" }, men.LooseLeftPostIds);
            Assert.AreEqual(0, men.LooseRightPostIds.Count);
            Assert.AreEqual(0, men.LooseSleeveIds.Count);

            var women = result.ByHeightClass[1];
            Assert.AreEqual("women", women.HeightClassId);
            Assert.AreEqual(2240, women.HeightMm);
            Assert.AreEqual(1L, women.RequiredSets);
            Assert.AreEqual(1L, women.ServiceableLeftPosts);
            Assert.AreEqual(2L, women.ServiceableRightPosts);
            Assert.AreEqual(3L, women.ServiceableSleeves);
            Assert.AreEqual(1L, women.CompleteSets);
            Assert.AreEqual(0L, women.LooseLeftPosts);
            Assert.AreEqual(1L, women.LooseRightPosts);
            Assert.AreEqual(1L, women.LooseSleeves);
            Assert.AreEqual(0L, women.MissingSets);
            Assert.AreEqual(0, women.LooseLeftPostIds.Count);
            CollectionAssert.AreEqual(new[] { "PR-w2" }, women.LooseRightPostIds);
            CollectionAssert.AreEqual(new[] { "SL-w3" }, women.LooseSleeveIds);

            CollectionAssert.AreEqual(
                new[]
                {
                    new CourtSet("men", "PL-m1", "PR-m1", "SL-m1", "SL-m2"),
                    new CourtSet("men", "PL-m2", "PR-m2", "SL-m3", "SL-m4"),
                    new CourtSet("women", "PL-w1", "PR-w1", "SL-w1", "SL-w2")
                },
                result.CourtSets);
            CollectionAssert.AreEqual(new[] { "PL-m3" }, result.LooseLeftPostIds);
            CollectionAssert.AreEqual(new[] { "PR-w2" }, result.LooseRightPostIds);
            CollectionAssert.AreEqual(new[] { "SL-w3" }, result.LooseSleeveIds);
        }

        [Test]
        public void OddSleeveCountLimitsSetsAndLeavesSingleSleeve()
        {
            var classes = new[] { new HeightClass("std", 2430, 2) };
            var posts = new[]
            {
                new Post("PL-2", "std", PostSide.Left, true),
                new Post("PL-1", "std", PostSide.Left, true),
                new Post("PR-1", "std", PostSide.Right, true),
                new Post("PR-2", "std", PostSide.Right, true)
            };
            var sleeves = new[]
            {
                new FloorSleeve("SL-3", "std", true),
                new FloorSleeve("SL-1", "std", true),
                new FloorSleeve("SL-2", "std", true)
            };

            var shortage = VolleyballPostSleeves.Evaluate(Pallets, classes, posts, sleeves);
            Assert.AreEqual(Status.Shortage, shortage.State);
            Assert.IsTrue(shortage.HasInventory);
            Assert.AreEqual(1L, shortage.TotalCompleteSets);
            Assert.AreEqual(1L, shortage.TotalMissingSets);
            CollectionAssert.AreEqual(
                new[] { new CourtSet("std", "PL-1", "PR-1", "SL-1", "SL-2") },
                shortage.CourtSets);

            var balance = shortage.ByHeightClass[0];
            Assert.AreEqual(1L, balance.CompleteSets);
            Assert.AreEqual(1L, balance.MissingSets);
            Assert.AreEqual(0L, balance.MissingLeftPosts);
            Assert.AreEqual(0L, balance.MissingRightPosts);
            Assert.AreEqual(1L, balance.MissingSleeves);
            CollectionAssert.AreEqual(new[] { "PL-2" }, balance.LooseLeftPostIds);
            CollectionAssert.AreEqual(new[] { "PR-2" }, balance.LooseRightPostIds);
            CollectionAssert.AreEqual(new[] { "SL-3" }, balance.LooseSleeveIds);

            var satisfiedClasses = new[] { new HeightClass("std", 2430, 1) };
            var satisfied = VolleyballPostSleeves.Evaluate(Pallets, satisfiedClasses, posts, sleeves);
            Assert.AreEqual(Status.Complete, satisfied.State);
            Assert.AreEqual(1L, satisfied.TotalCompleteSets);
            Assert.AreEqual(0L, satisfied.TotalMissingSets);
            CollectionAssert.AreEqual(new[] { "SL-3" }, satisfied.LooseSleeveIds);
        }

        [Test]
        public void SparePartsFromAnotherClassNeverCoverSinglePieceShortage()
        {
            var classes = new[]
            {
                new HeightClass("youth", 2100, 1),
                new HeightClass("men", 2430, 0)
            };
            var posts = new[]
            {
                new Post("PL-y1", "youth", PostSide.Left, true),
                new Post("PR-m1", "men", PostSide.Right, true)
            };
            var sleeves = new[]
            {
                new FloorSleeve("SL-y1", "youth", true),
                new FloorSleeve("SL-y2", "youth", true),
                new FloorSleeve("SL-m1", "men", true),
                new FloorSleeve("SL-m2", "men", true)
            };

            var result = VolleyballPostSleeves.Evaluate(Pallets, classes, posts, sleeves);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.AreEqual(0L, result.TotalCompleteSets);
            Assert.AreEqual(1L, result.TotalMissingSets);
            Assert.AreEqual(0, result.CourtSets.Count);

            var men = result.ByHeightClass[0];
            Assert.AreEqual("men", men.HeightClassId);
            Assert.AreEqual(0L, men.CompleteSets);
            Assert.AreEqual(0L, men.MissingSets);
            CollectionAssert.AreEqual(new[] { "PR-m1" }, men.LooseRightPostIds);
            CollectionAssert.AreEqual(new[] { "SL-m1", "SL-m2" }, men.LooseSleeveIds);

            var youth = result.ByHeightClass[1];
            Assert.AreEqual("youth", youth.HeightClassId);
            Assert.AreEqual(0L, youth.CompleteSets);
            Assert.AreEqual(1L, youth.MissingSets);
            Assert.AreEqual(0L, youth.MissingLeftPosts);
            Assert.AreEqual(1L, youth.MissingRightPosts);
            Assert.AreEqual(0L, youth.MissingSleeves);
            CollectionAssert.AreEqual(new[] { "PL-y1" }, youth.LooseLeftPostIds);
            CollectionAssert.AreEqual(new[] { "SL-y1", "SL-y2" }, youth.LooseSleeveIds);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesEnumsRangesAndOverflow()
        {
            var classes = TypicalClasses();
            var posts = TypicalPosts();
            var sleeves = TypicalSleeves();

            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets, null, posts, sleeves).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets, classes, null, sleeves).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets, classes, posts, null).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets,
                    new[] { new HeightClass(" ", 2430, 1) }, posts, sleeves).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets,
                    new[] { new HeightClass("men ", 2430, 1) }, posts, sleeves).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets,
                    new[] { new HeightClass("men", 0, 1) },
                    new Post[0], new FloorSleeve[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets,
                    new[] { new HeightClass("men", 2430, -1) },
                    new Post[0], new FloorSleeve[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets,
                    new[] { new HeightClass("men", 2430, 1), new HeightClass("men", 2240, 1) },
                    new Post[0], new FloorSleeve[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets, classes,
                    new[]
                    {
                        new Post("PL-1", "men", PostSide.Left, true),
                        new Post("PL-1", "women", PostSide.Right, true)
                    },
                    new FloorSleeve[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets, classes,
                    new[] { new Post(" PL-1", "men", PostSide.Left, true) },
                    new FloorSleeve[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets, classes,
                    new[] { new Post("PL-1", "ghost", PostSide.Left, true) },
                    new FloorSleeve[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets, classes,
                    new[] { new Post("PL-1", "men", (PostSide)99, true) },
                    new FloorSleeve[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets, classes, posts,
                    new[]
                    {
                        new FloorSleeve("SL-1", "men", true),
                        new FloorSleeve("SL-1", "women", true)
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets, classes, posts,
                    new[] { new FloorSleeve("SL-1", "unknown", true) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets,
                    new[] { new HeightClass("a", 2430, long.MaxValue / 2L + 1L) },
                    new Post[0], new FloorSleeve[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballPostSleeves.Evaluate(Pallets,
                    new[]
                    {
                        new HeightClass("a", 2430, long.MaxValue / 2L),
                        new HeightClass("b", 2240, long.MaxValue / 2L),
                        new HeightClass("c", 2100, 2L)
                    },
                    new Post[0], new FloorSleeve[0]).State);

            var invalid = VolleyballPostSleeves.Evaluate(Pallets, null, posts, sleeves);
            Assert.IsFalse(invalid.HasInventory);
            Assert.AreEqual(0, invalid.CourtSets.Count);
        }

        [Test]
        public void CargoFitVerdictsGateEvaluation()
        {
            var unknown = VolleyballPostSleeves.Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.HasInventory);
            Assert.AreEqual(0, unknown.CourtSets.Count);
            Assert.AreEqual(0, unknown.ByHeightClass.Count);

            var unknownFlag = VolleyballPostSleeves.Evaluate(
                (CargoFit.Feature)8, TypicalClasses(), TypicalPosts(), TypicalSleeves());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Verdict);
            Assert.AreEqual(Status.Unknown, unknownFlag.State);
            Assert.IsFalse(unknownFlag.HasInventory);

            var incompatible = VolleyballPostSleeves.Evaluate(
                CargoFit.Feature.Refrigeration, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.IsFalse(incompatible.HasInventory);
            Assert.AreEqual(0, incompatible.CourtSets.Count);
            CollectionAssert.AreEqual(
                new[] { CargoFit.Feature.Pallets },
                incompatible.MissingFeatures);

            var compatibleExtra = VolleyballPostSleeves.Evaluate(
                Pallets | CargoFit.Feature.LooseBulk,
                TypicalClasses(), TypicalPosts(), TypicalSleeves());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Complete, compatibleExtra.State);
            Assert.AreEqual(3L, compatibleExtra.TotalCompleteSets);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInput()
        {
            var classes = TypicalClasses();
            var posts = TypicalPosts();
            var sleeves = TypicalSleeves();
            var origClasses = (HeightClass[])classes.Clone();
            var origPosts = (Post[])posts.Clone();
            var origSleeves = (FloorSleeve[])sleeves.Clone();

            var first = VolleyballPostSleeves.Evaluate(Pallets, classes, posts, sleeves);
            var second = VolleyballPostSleeves.Evaluate(Pallets, classes, posts, sleeves);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalCompleteSets, second.TotalCompleteSets);
            Assert.AreEqual(first.TotalMissingSets, second.TotalMissingSets);
            CollectionAssert.AreEqual(first.CourtSets, second.CourtSets);
            CollectionAssert.AreEqual(first.LooseLeftPostIds, second.LooseLeftPostIds);
            CollectionAssert.AreEqual(first.LooseRightPostIds, second.LooseRightPostIds);
            CollectionAssert.AreEqual(first.LooseSleeveIds, second.LooseSleeveIds);
            CollectionAssert.AreEqual(origClasses, classes);
            CollectionAssert.AreEqual(origPosts, posts);
            CollectionAssert.AreEqual(origSleeves, sleeves);

            var reversedClasses = new[] { classes[1], classes[0] };
            var reversedPosts = new Post[posts.Length];
            for (int i = 0; i < posts.Length; i++)
                reversedPosts[i] = posts[posts.Length - 1 - i];
            var reversedSleeves = new FloorSleeve[sleeves.Length];
            for (int i = 0; i < sleeves.Length; i++)
                reversedSleeves[i] = sleeves[sleeves.Length - 1 - i];

            var permuted = VolleyballPostSleeves.Evaluate(
                Pallets, reversedClasses, reversedPosts, reversedSleeves);
            CollectionAssert.AreEqual(first.CourtSets, permuted.CourtSets);
            CollectionAssert.AreEqual(first.LooseLeftPostIds, permuted.LooseLeftPostIds);
            CollectionAssert.AreEqual(first.LooseRightPostIds, permuted.LooseRightPostIds);
            CollectionAssert.AreEqual(first.LooseSleeveIds, permuted.LooseSleeveIds);
        }

        [Test]
        public void DamagedItemsAreIgnoredAndEmptyCatalogIsComplete()
        {
            var classes = new[] { new HeightClass("men", 2430, 1) };
            var posts = new[]
            {
                new Post("PL-ok", "men", PostSide.Left, true),
                new Post("PL-bad", "men", PostSide.Left, false),
                new Post("PR-ok", "men", PostSide.Right, true),
                new Post("PR-bad", "men", PostSide.Right, false)
            };
            var sleeves = new[]
            {
                new FloorSleeve("SL-1", "men", true),
                new FloorSleeve("SL-2", "men", true),
                new FloorSleeve("SL-bad", "men", false)
            };

            var ready = VolleyballPostSleeves.Evaluate(Pallets, classes, posts, sleeves);
            Assert.AreEqual(Status.Complete, ready.State);
            Assert.AreEqual(1L, ready.TotalCompleteSets);
            CollectionAssert.AreEqual(
                new[] { new CourtSet("men", "PL-ok", "PR-ok", "SL-1", "SL-2") },
                ready.CourtSets);
            Assert.AreEqual(0, ready.LooseLeftPostIds.Count);
            Assert.AreEqual(0, ready.LooseRightPostIds.Count);
            Assert.AreEqual(0, ready.LooseSleeveIds.Count);

            var empty = VolleyballPostSleeves.Evaluate(
                Pallets, new HeightClass[0], new Post[0], new FloorSleeve[0]);
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.AreEqual(0L, empty.TotalCompleteSets);
            Assert.AreEqual(0L, empty.TotalMissingSets);
            Assert.AreEqual(0, empty.ByHeightClass.Count);
        }
    }
}
