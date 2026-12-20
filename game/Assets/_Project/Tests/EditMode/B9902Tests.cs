using Game.Gameplay;
using NUnit.Framework;
using Ball = Game.Gameplay.FloorballBallHardness.Ball;
using Hall = Game.Gameplay.FloorballBallHardness.Hall;
using Status = Game.Gameplay.FloorballBallHardness.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie floorball tournament data (WORKING_VALUE). Hardness is a
    // dimensionless scenario scale from hall data, not a measured SI unit.
    public sealed class B9902Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Hall[] TypicalHalls() => new[]
        {
            new Hall("H-b", 40, 70, 2L),
            new Hall("H-a", 45, 75, 1L)
        };

        private static Ball[] TypicalBalls() => new[]
        {
            new Ball("P-b3", "H-b", 55, true),
            new Ball("P-bLow", "H-b", 39, true),
            new Ball("P-b1", "H-b", 40, true),
            new Ball("P-bU", "H-b", 50, false),
            new Ball("P-bHigh", "H-b", 71, true),
            new Ball("P-b2", "H-b", 70, true),
            new Ball("P-bBadLow", "H-b", 20, false),
            new Ball("P-aOut", "H-a", 44, true),
            new Ball("P-aSpare", "H-a", 60, true),
            new Ball("P-aMax", "H-a", 75, true)
        };

        [Test]
        public void TypicalScenarioFiltersByHallAndReportsOutOfRangeAndSpare()
        {
            var result = FloorballBallHardness.Evaluate(Pallets, TypicalHalls(), TypicalBalls());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(3L, result.TotalRequired);
            Assert.AreEqual(3L, result.TotalAssigned);
            Assert.AreEqual(2L, result.TotalSpare);
            Assert.AreEqual(0L, result.TotalMissing);
            Assert.AreEqual(4L, result.TotalOutOfRange);
            Assert.AreEqual(1L, result.TotalUnserviceableInRange);
            Assert.AreEqual(2, result.ByHall.Count);

            var hallA = result.ByHall[0];
            Assert.AreEqual("H-a", hallA.HallId);
            Assert.AreEqual(45, hallA.MinHardness);
            Assert.AreEqual(75, hallA.MaxHardness);
            Assert.AreEqual(1L, hallA.RequiredBalls);
            Assert.AreEqual(2L, hallA.InRangeServiceable);
            Assert.AreEqual(1L, hallA.AssignedBalls);
            Assert.AreEqual(1L, hallA.SpareBalls);
            Assert.AreEqual(0L, hallA.MissingBalls);
            Assert.AreEqual(1L, hallA.OutOfRangeBalls);
            Assert.AreEqual(0L, hallA.UnserviceableInRangeBalls);
            CollectionAssert.AreEqual(new[] { "P-aSpare" }, hallA.AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "P-aMax" }, hallA.SpareBallIds);
            Assert.AreEqual(0, hallA.UnserviceableInRangeBallIds.Count);
            CollectionAssert.AreEqual(new[] { "P-aOut" }, hallA.OutOfRangeBallIds);

            var hallB = result.ByHall[1];
            Assert.AreEqual("H-b", hallB.HallId);
            Assert.AreEqual(40, hallB.MinHardness);
            Assert.AreEqual(70, hallB.MaxHardness);
            Assert.AreEqual(2L, hallB.RequiredBalls);
            Assert.AreEqual(3L, hallB.InRangeServiceable);
            Assert.AreEqual(2L, hallB.AssignedBalls);
            Assert.AreEqual(1L, hallB.SpareBalls);
            Assert.AreEqual(0L, hallB.MissingBalls);
            Assert.AreEqual(3L, hallB.OutOfRangeBalls);
            Assert.AreEqual(1L, hallB.UnserviceableInRangeBalls);
            CollectionAssert.AreEqual(new[] { "P-b3", "P-b1" }, hallB.AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "P-b2" }, hallB.SpareBallIds);
            CollectionAssert.AreEqual(new[] { "P-bU" }, hallB.UnserviceableInRangeBallIds);
            CollectionAssert.AreEqual(new[] { "P-bLow", "P-bHigh", "P-bBadLow" }, hallB.OutOfRangeBallIds);

            CollectionAssert.AreEqual(
                new[] { "P-bLow", "P-bHigh", "P-bBadLow", "P-aOut" },
                result.OutOfRangeBallIds);
        }

        [Test]
        public void LowerBoundaryHardnessCoversHallDemand()
        {
            var halls = new[] { new Hall("H-1", 40, 70, 1L) };
            var balls = new[] { new Ball("P-min", "H-1", 40, true) };

            var ok = FloorballBallHardness.Evaluate(Pallets, halls, balls);
            Assert.AreEqual(Status.Complete, ok.State);
            Assert.IsTrue(ok.HasResult);
            Assert.AreEqual(1L, ok.TotalAssigned);
            Assert.AreEqual(0L, ok.TotalMissing);
            Assert.AreEqual(0L, ok.TotalOutOfRange);
            CollectionAssert.AreEqual(new[] { "P-min" }, ok.ByHall[0].AssignedBallIds);
            Assert.AreEqual(0, ok.OutOfRangeBallIds.Count);

            var below = FloorballBallHardness.Evaluate(
                Pallets,
                halls,
                new[] { new Ball("P-below", "H-1", 39, true) });
            Assert.AreEqual(Status.Infeasible, below.State);
            Assert.IsTrue(below.HasResult);
            Assert.AreEqual(0L, below.TotalAssigned);
            Assert.AreEqual(1L, below.TotalMissing);
            CollectionAssert.AreEqual(new[] { "P-below" }, below.OutOfRangeBallIds);
        }

        [Test]
        public void UpperBoundaryPointIntervalAndZeroHardnessWork()
        {
            var pointHalls = new[] { new Hall("H-pt", 55, 55, 1L) };
            var pointBalls = new[]
            {
                new Ball("P-lo", "H-pt", 54, true),
                new Ball("P-eq", "H-pt", 55, true),
                new Ball("P-hi", "H-pt", 56, true)
            };

            var pointResult = FloorballBallHardness.Evaluate(Pallets, pointHalls, pointBalls);
            Assert.AreEqual(Status.Complete, pointResult.State);
            CollectionAssert.AreEqual(new[] { "P-eq" }, pointResult.ByHall[0].AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "P-lo", "P-hi" }, pointResult.OutOfRangeBallIds);

            var flatBall = FloorballBallHardness.Evaluate(
                Pallets,
                new[] { new Hall("H-std", 40, 70, 1L) },
                new[] { new Ball("P-flat", "H-std", 0, true) });
            Assert.AreEqual(Status.Infeasible, flatBall.State);
            CollectionAssert.AreEqual(new[] { "P-flat" }, flatBall.OutOfRangeBallIds);

            var zeroBound = FloorballBallHardness.Evaluate(
                Pallets,
                new[] { new Hall("H-zero", 0, 10, 1L) },
                new[] { new Ball("P-zero", "H-zero", 0, true) });
            Assert.AreEqual(Status.Complete, zeroBound.State);
            CollectionAssert.AreEqual(new[] { "P-zero" }, zeroBound.ByHall[0].AssignedBallIds);
        }

        [Test]
        public void ShortageWithUnserviceableInRangeAndZeroDemand()
        {
            var halls = new[]
            {
                new Hall("H-need", 40, 70, 2L),
                new Hall("H-none", 40, 70, 0L)
            };
            var balls = new[]
            {
                new Ball("P-ok", "H-need", 50, true),
                new Ball("P-bad", "H-need", 50, false),
                new Ball("P-extra", "H-none", 50, true)
            };

            var result = FloorballBallHardness.Evaluate(Pallets, halls, balls);
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(2L, result.TotalRequired);
            Assert.AreEqual(1L, result.TotalAssigned);
            Assert.AreEqual(1L, result.TotalSpare);
            Assert.AreEqual(1L, result.TotalMissing);
            Assert.AreEqual(0L, result.TotalOutOfRange);
            Assert.AreEqual(1L, result.TotalUnserviceableInRange);

            CollectionAssert.AreEqual(new[] { "P-ok" }, result.ByHall[0].AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "P-bad" }, result.ByHall[0].UnserviceableInRangeBallIds);
            Assert.AreEqual(0, result.ByHall[0].OutOfRangeBallIds.Count);
            CollectionAssert.AreEqual(new[] { "P-extra" }, result.ByHall[1].SpareBallIds);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesAndOverflow()
        {
            var halls = TypicalHalls();
            var balls = TypicalBalls();

            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets, null, balls).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets, halls, null).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets,
                    new[] { new Hall(" ", 40, 70, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets,
                    new[] { new Hall(" H-1", 40, 70, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets,
                    new[]
                    {
                        new Hall("H-1", 40, 70, 1L),
                        new Hall("H-1", 40, 70, 1L)
                    },
                    new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets,
                    new[] { new Hall("H-1", -1, 70, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets,
                    new[] { new Hall("H-1", 71, 70, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets,
                    new[] { new Hall("H-1", 40, 70, -1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets, halls,
                    new[] { new Ball("P-1 ", "H-a", 50, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets, halls,
                    new[]
                    {
                        new Ball("P-1", "H-a", 50, true),
                        new Ball("P-1", "H-b", 50, true)
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets, halls,
                    new[] { new Ball("P-1", " H-a", 50, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets, halls,
                    new[] { new Ball("P-1", "H-missing", 50, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                FloorballBallHardness.Evaluate(Pallets, halls,
                    new[] { new Ball("P-1", "H-a", -1, true) }).State);

            var overflow = FloorballBallHardness.Evaluate(
                Pallets,
                new[]
                {
                    new Hall("H-1", 40, 70, long.MaxValue),
                    new Hall("H-2", 40, 70, long.MaxValue)
                },
                new Ball[0]);
            Assert.AreEqual(Status.InvalidData, overflow.State);
            Assert.IsFalse(overflow.HasResult);
            Assert.AreEqual(0, overflow.ByHall.Count);
            Assert.AreEqual(0, overflow.OutOfRangeBallIds.Count);
        }

        [Test]
        public void CargoFitVerdictsGateEvaluation()
        {
            var unknownNull = FloorballBallHardness.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasResult);
            Assert.AreEqual(0, unknownNull.ByHall.Count);

            var unknownBits = FloorballBallHardness.Evaluate(
                (CargoFit.Feature)8, TypicalHalls(), TypicalBalls());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasResult);

            var incompatible = FloorballBallHardness.Evaluate(
                CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.IsFalse(incompatible.HasResult);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatible.MissingFeatures);

            var compatibleExtra = FloorballBallHardness.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration, TypicalHalls(), TypicalBalls());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Complete, compatibleExtra.State);
            Assert.AreEqual(3L, compatibleExtra.TotalAssigned);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var halls = TypicalHalls();
            var balls = TypicalBalls();
            var hallsBefore = (Hall[])halls.Clone();
            var ballsBefore = (Ball[])balls.Clone();

            var first = FloorballBallHardness.Evaluate(Pallets, halls, balls);
            var second = FloorballBallHardness.Evaluate(Pallets, halls, balls);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalRequired, second.TotalRequired);
            Assert.AreEqual(first.TotalAssigned, second.TotalAssigned);
            Assert.AreEqual(first.TotalSpare, second.TotalSpare);
            Assert.AreEqual(first.TotalMissing, second.TotalMissing);
            Assert.AreEqual(first.TotalOutOfRange, second.TotalOutOfRange);
            CollectionAssert.AreEqual(first.OutOfRangeBallIds, second.OutOfRangeBallIds);
            CollectionAssert.AreEqual(first.ByHall[0].AssignedBallIds, second.ByHall[0].AssignedBallIds);
            CollectionAssert.AreEqual(first.ByHall[1].AssignedBallIds, second.ByHall[1].AssignedBallIds);
            CollectionAssert.AreEqual(hallsBefore, halls);
            CollectionAssert.AreEqual(ballsBefore, balls);
        }

        [Test]
        public void EmptyCatalogIsCompleteAndCaseSensitiveIdsStayDistinct()
        {
            var empty = FloorballBallHardness.Evaluate(Pallets, new Hall[0], new Ball[0]);
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.IsTrue(empty.HasResult);
            Assert.AreEqual(0L, empty.TotalRequired);
            Assert.AreEqual(0, empty.ByHall.Count);
            Assert.AreEqual(0, empty.OutOfRangeBallIds.Count);

            var caseSensitive = FloorballBallHardness.Evaluate(
                Pallets,
                new[]
                {
                    new Hall("h-a", 45, 75, 1L),
                    new Hall("H-A", 45, 75, 1L)
                },
                new[]
                {
                    new Ball("P-a", "H-A", 60, true),
                    new Ball("P-B", "H-A", 60, true),
                    new Ball("p-1", "h-a", 60, true)
                });
            Assert.AreEqual(Status.Complete, caseSensitive.State);
            Assert.AreEqual("H-A", caseSensitive.ByHall[0].HallId);
            Assert.AreEqual("h-a", caseSensitive.ByHall[1].HallId);
            CollectionAssert.AreEqual(new[] { "P-a" }, caseSensitive.ByHall[0].AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "P-B" }, caseSensitive.ByHall[0].SpareBallIds);
            CollectionAssert.AreEqual(new[] { "p-1" }, caseSensitive.ByHall[1].AssignedBallIds);
        }
    }
}
