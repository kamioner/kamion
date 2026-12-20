using Game.Gameplay;
using NUnit.Framework;
using Ball = Game.Gameplay.HandballBallSize.Ball;
using Category = Game.Gameplay.HandballBallSize.AgeCategory;
using Status = Game.Gameplay.HandballBallSize.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie handball tournament data (WORKING_VALUE). Circumferences in mm.
    public sealed class B10102Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Category[] TypicalCategories() => new[]
        {
            new Category("U14", 540, 560, 2L),
            new Category("U12", 500, 520, 2L),
            new Category("U16", 580, 600, 1L)
        };

        private static Ball[] TypicalBalls() => new[]
        {
            new Ball("B-u12-spare", "U12", 515, true),
            new Ball("B-u14-high", "U14", 561, true),
            new Ball("B-u12-low", "U12", 499, true),
            new Ball("B-u14-a", "U14", 550, true),
            new Ball("B-u12-dmg", "U12", 510, false),
            new Ball("B-u16-b", "U16", 579, true),
            new Ball("B-u12-b", "U12", 520, true),
            new Ball("B-u14-dmg", "U14", 545, false),
            new Ball("B-u12-a", "U12", 500, true),
            new Ball("B-u14-b", "U14", 560, true),
            new Ball("B-u16-a", "U16", 600, true)
        };

        [Test]
        public void TypicalScenarioFiltersByCategoryAndReportsRejected()
        {
            var result = HandballBallSize.Evaluate(Pallets, TypicalCategories(), TypicalBalls());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(5L, result.TotalRequired);
            Assert.AreEqual(5L, result.TotalAssigned);
            Assert.AreEqual(1L, result.TotalSpare);
            Assert.AreEqual(0L, result.TotalMissing);
            Assert.AreEqual(3L, result.TotalOutOfRange);
            Assert.AreEqual(2L, result.TotalDamagedInRange);
            Assert.AreEqual(5L, result.TotalRejected);
            Assert.AreEqual(3, result.ByCategory.Count);
            CollectionAssert.AreEqual(
                new[] { "B-u12-dmg", "B-u12-low", "B-u14-dmg", "B-u14-high", "B-u16-b" },
                result.RejectedBallIds);

            var u12 = result.ByCategory[0];
            Assert.AreEqual("U12", u12.CategoryId);
            Assert.AreEqual(500L, u12.MinCircumferenceMm);
            Assert.AreEqual(520L, u12.MaxCircumferenceMm);
            Assert.AreEqual(2L, u12.RequiredBalls);
            Assert.AreEqual(3L, u12.InRangeServiceable);
            Assert.AreEqual(2L, u12.AssignedBalls);
            Assert.AreEqual(1L, u12.SpareBalls);
            Assert.AreEqual(0L, u12.MissingBalls);
            Assert.AreEqual(1L, u12.OutOfRangeBalls);
            Assert.AreEqual(1L, u12.DamagedInRangeBalls);
            CollectionAssert.AreEqual(new[] { "B-u12-a", "B-u12-b" }, u12.AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "B-u12-spare" }, u12.SpareBallIds);
            CollectionAssert.AreEqual(new[] { "B-u12-dmg" }, u12.DamagedInRangeBallIds);
            CollectionAssert.AreEqual(new[] { "B-u12-low" }, u12.OutOfRangeBallIds);
            CollectionAssert.AreEqual(new[] { "B-u12-dmg", "B-u12-low" }, u12.RejectedBallIds);

            var u14 = result.ByCategory[1];
            Assert.AreEqual("U14", u14.CategoryId);
            Assert.AreEqual(2L, u14.AssignedBalls);
            Assert.AreEqual(0L, u14.SpareBalls);
            CollectionAssert.AreEqual(new[] { "B-u14-a", "B-u14-b" }, u14.AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "B-u14-dmg" }, u14.DamagedInRangeBallIds);
            CollectionAssert.AreEqual(new[] { "B-u14-high" }, u14.OutOfRangeBallIds);
            CollectionAssert.AreEqual(new[] { "B-u14-dmg", "B-u14-high" }, u14.RejectedBallIds);

            var u16 = result.ByCategory[2];
            Assert.AreEqual("U16", u16.CategoryId);
            Assert.AreEqual(1L, u16.AssignedBalls);
            CollectionAssert.AreEqual(new[] { "B-u16-a" }, u16.AssignedBallIds);
            Assert.AreEqual(0, u16.DamagedInRangeBallIds.Count);
            CollectionAssert.AreEqual(new[] { "B-u16-b" }, u16.OutOfRangeBallIds);
            CollectionAssert.AreEqual(new[] { "B-u16-b" }, u16.RejectedBallIds);
        }

        [Test]
        public void UpperBoundaryCircumferenceCoversDemand()
        {
            var result = HandballBallSize.Evaluate(
                Pallets,
                new[] { new Category("U16", 580, 600, 1L) },
                new[]
                {
                    new Ball("B-below", "U16", 579, true),
                    new Ball("B-max", "U16", 600, true),
                    new Ball("B-above", "U16", 601, true)
                });

            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(1L, result.TotalAssigned);
            Assert.AreEqual(0L, result.TotalMissing);
            CollectionAssert.AreEqual(new[] { "B-max" }, result.ByCategory[0].AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "B-above", "B-below" }, result.RejectedBallIds);

            var lower = HandballBallSize.Evaluate(
                Pallets,
                new[] { new Category("U12", 500, 520, 1L) },
                new[] { new Ball("B-min", "U12", 500, true) });
            Assert.AreEqual(Status.Complete, lower.State);
            CollectionAssert.AreEqual(new[] { "B-min" }, lower.ByCategory[0].AssignedBallIds);

            var point = HandballBallSize.Evaluate(
                Pallets,
                new[] { new Category("U14", 550, 550, 1L) },
                new[]
                {
                    new Ball("P-lo", "U14", 549, true),
                    new Ball("P-eq", "U14", 550, true),
                    new Ball("P-hi", "U14", 551, true)
                });
            Assert.AreEqual(Status.Complete, point.State);
            CollectionAssert.AreEqual(new[] { "P-eq" }, point.ByCategory[0].AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "P-hi", "P-lo" }, point.RejectedBallIds);
        }

        [Test]
        public void ShortageWhenServiceableInRangeDoNotCoverDemand()
        {
            var result = HandballBallSize.Evaluate(
                Pallets,
                new[] { new Category("U16", 580, 600, 3L) },
                new[]
                {
                    new Ball("B-ok1", "U16", 590, true),
                    new Ball("B-ok2", "U16", 600, true),
                    new Ball("B-dmg", "U16", 595, false),
                    new Ball("B-out", "U16", 601, true)
                });

            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(3L, result.TotalRequired);
            Assert.AreEqual(2L, result.TotalAssigned);
            Assert.AreEqual(1L, result.TotalMissing);
            Assert.AreEqual(1L, result.TotalOutOfRange);
            Assert.AreEqual(1L, result.TotalDamagedInRange);
            Assert.AreEqual(2L, result.TotalRejected);
            CollectionAssert.AreEqual(new[] { "B-ok1", "B-ok2" }, result.ByCategory[0].AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "B-dmg" }, result.ByCategory[0].DamagedInRangeBallIds);
            CollectionAssert.AreEqual(new[] { "B-out" }, result.ByCategory[0].OutOfRangeBallIds);
        }

        [Test]
        public void CargoFitVerdictsAreReturnedWithoutResult()
        {
            var unknownNull = HandballBallSize.Evaluate(null, TypicalCategories(), TypicalBalls());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasResult);
            Assert.AreEqual(0, unknownNull.ByCategory.Count);
            Assert.AreEqual(0L, unknownNull.TotalAssigned);
            Assert.AreEqual(0, unknownNull.RejectedBallIds.Count);

            var unknownBits = HandballBallSize.Evaluate(
                (CargoFit.Feature)8, TypicalCategories(), TypicalBalls());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasResult);

            var incompatible = HandballBallSize.Evaluate(
                CargoFit.Feature.None, TypicalCategories(), TypicalBalls());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.IsFalse(incompatible.HasResult);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatible.MissingFeatures);

            var compatibleExtra = HandballBallSize.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration, TypicalCategories(), TypicalBalls());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Complete, compatibleExtra.State);
            Assert.AreEqual(5L, compatibleExtra.TotalAssigned);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesAndOverflow()
        {
            var categories = TypicalCategories();
            var balls = TypicalBalls();

            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets, null, balls).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets, categories, null).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets,
                    new[] { new Category(" ", 500, 520, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets,
                    new[] { new Category(" U12", 500, 520, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets,
                    new[]
                    {
                        new Category("U12", 500, 520, 1L),
                        new Category("U12", 500, 520, 1L)
                    },
                    new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets,
                    new[] { new Category("U12", 520, 500, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets,
                    new[] { new Category("U12", -1, 520, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets,
                    new[] { new Category("U12", 500, 520, -1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets, categories,
                    new[] { new Ball("B-x", "U99", 510, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets, categories,
                    new[] { new Ball("B-x", "U12", -5, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets, categories,
                    new[]
                    {
                        new Ball("B-dup", "U12", 510, true),
                        new Ball("B-dup", "U12", 511, true)
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                HandballBallSize.Evaluate(Pallets, categories,
                    new[] { new Ball("B-y", "U12", 510, true), new Ball(" ", "U12", 510, true) }).State);

            var overflow = HandballBallSize.Evaluate(
                Pallets,
                new[]
                {
                    new Category("U12", 500, 520, long.MaxValue),
                    new Category("U14", 540, 560, long.MaxValue)
                },
                new Ball[0]);
            Assert.AreEqual(Status.InvalidData, overflow.State);
            Assert.IsFalse(overflow.HasResult);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var categories = TypicalCategories();
            var balls = TypicalBalls();
            var categoriesBefore = (Category[])categories.Clone();
            var ballsBefore = (Ball[])balls.Clone();

            var first = HandballBallSize.Evaluate(Pallets, categories, balls);
            var second = HandballBallSize.Evaluate(Pallets, categories, balls);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalRequired, second.TotalRequired);
            Assert.AreEqual(first.TotalAssigned, second.TotalAssigned);
            Assert.AreEqual(first.TotalSpare, second.TotalSpare);
            Assert.AreEqual(first.TotalMissing, second.TotalMissing);
            Assert.AreEqual(first.TotalOutOfRange, second.TotalOutOfRange);
            Assert.AreEqual(first.TotalDamagedInRange, second.TotalDamagedInRange);
            Assert.AreEqual(first.TotalRejected, second.TotalRejected);
            CollectionAssert.AreEqual(first.RejectedBallIds, second.RejectedBallIds);
            for (int i = 0; i < first.ByCategory.Count; i++)
            {
                CollectionAssert.AreEqual(
                    first.ByCategory[i].AssignedBallIds, second.ByCategory[i].AssignedBallIds);
                CollectionAssert.AreEqual(
                    first.ByCategory[i].RejectedBallIds, second.ByCategory[i].RejectedBallIds);
            }
            CollectionAssert.AreEqual(categoriesBefore, categories);
            CollectionAssert.AreEqual(ballsBefore, balls);
        }
    }
}
