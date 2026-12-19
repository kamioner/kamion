using Game.Gameplay;
using NUnit.Framework;
using Ball = Game.Gameplay.VolleyballBallPressure.Ball;
using Hall = Game.Gameplay.VolleyballBallPressure.Hall;
using Status = Game.Gameplay.VolleyballBallPressure.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie volleyball tournament data (WORKING_VALUE). Pressures in Pa.
    public sealed class B9803Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Hall[] TypicalHalls() => new[]
        {
            new Hall("H-b", 29400, 31900, 2L),
            new Hall("H-a", 30000, 32500, 1L)
        };

        private static Ball[] TypicalBalls() => new[]
        {
            new Ball("P-b3", "H-b", 30500, true),
            new Ball("P-bLow", "H-b", 29399, true),
            new Ball("P-b1", "H-b", 29400, true),
            new Ball("P-bU", "H-b", 30000, false),
            new Ball("P-bHigh", "H-b", 31901, true),
            new Ball("P-b2", "H-b", 31900, true),
            new Ball("P-bBadLow", "H-b", 25000, false),
            new Ball("P-aOut", "H-a", 29999, true),
            new Ball("P-aSpare", "H-a", 31000, true),
            new Ball("P-aMax", "H-a", 32500, true)
        };

        [Test]
        public void TypicalScenarioFiltersByHallAndReportsOutOfRangeAndSpare()
        {
            var result = VolleyballBallPressure.Evaluate(Pallets, TypicalHalls(), TypicalBalls());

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
            Assert.AreEqual(30000, hallA.MinPressurePa);
            Assert.AreEqual(32500, hallA.MaxPressurePa);
            Assert.AreEqual(1L, hallA.RequiredBalls);
            Assert.AreEqual(2L, hallA.InRangeServiceable);
            Assert.AreEqual(1L, hallA.AssignedBalls);
            Assert.AreEqual(1L, hallA.SpareBalls);
            Assert.AreEqual(0L, hallA.MissingBalls);
            Assert.AreEqual(1L, hallA.OutOfRangeBalls);
            Assert.AreEqual(0L, hallA.UnserviceableInRangeBalls);
            CollectionAssert.AreEqual(new[] { "P-aMax" }, hallA.AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "P-aSpare" }, hallA.SpareBallIds);
            Assert.AreEqual(0, hallA.UnserviceableInRangeBallIds.Count);
            CollectionAssert.AreEqual(new[] { "P-aOut" }, hallA.OutOfRangeBallIds);

            var hallB = result.ByHall[1];
            Assert.AreEqual("H-b", hallB.HallId);
            Assert.AreEqual(29400, hallB.MinPressurePa);
            Assert.AreEqual(31900, hallB.MaxPressurePa);
            Assert.AreEqual(2L, hallB.RequiredBalls);
            Assert.AreEqual(3L, hallB.InRangeServiceable);
            Assert.AreEqual(2L, hallB.AssignedBalls);
            Assert.AreEqual(1L, hallB.SpareBalls);
            Assert.AreEqual(0L, hallB.MissingBalls);
            Assert.AreEqual(3L, hallB.OutOfRangeBalls);
            Assert.AreEqual(1L, hallB.UnserviceableInRangeBalls);
            CollectionAssert.AreEqual(new[] { "P-b1", "P-b2" }, hallB.AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "P-b3" }, hallB.SpareBallIds);
            CollectionAssert.AreEqual(new[] { "P-bU" }, hallB.UnserviceableInRangeBallIds);
            CollectionAssert.AreEqual(new[] { "P-bBadLow", "P-bHigh", "P-bLow" }, hallB.OutOfRangeBallIds);

            CollectionAssert.AreEqual(
                new[] { "P-aOut", "P-bBadLow", "P-bHigh", "P-bLow" },
                result.OutOfRangeBallIds);
        }

        [Test]
        public void LowerBoundaryPressureCoversHallDemand()
        {
            var halls = new[] { new Hall("H-1", 29400, 31900, 1L) };
            var balls = new[] { new Ball("P-min", "H-1", 29400, true) };

            var ok = VolleyballBallPressure.Evaluate(Pallets, halls, balls);
            Assert.AreEqual(Status.Complete, ok.State);
            Assert.IsTrue(ok.HasResult);
            Assert.AreEqual(1L, ok.TotalAssigned);
            Assert.AreEqual(0L, ok.TotalMissing);
            Assert.AreEqual(0L, ok.TotalOutOfRange);
            CollectionAssert.AreEqual(new[] { "P-min" }, ok.ByHall[0].AssignedBallIds);
            Assert.AreEqual(0, ok.OutOfRangeBallIds.Count);

            var below = VolleyballBallPressure.Evaluate(
                Pallets,
                halls,
                new[] { new Ball("P-below", "H-1", 29399, true) });
            Assert.AreEqual(Status.Shortage, below.State);
            Assert.IsTrue(below.HasResult);
            Assert.AreEqual(0L, below.TotalAssigned);
            Assert.AreEqual(1L, below.TotalMissing);
            CollectionAssert.AreEqual(new[] { "P-below" }, below.OutOfRangeBallIds);
        }

        [Test]
        public void UpperBoundaryPointIntervalAndZeroPressureWork()
        {
            var pointHalls = new[] { new Hall("H-pt", 30500, 30500, 1L) };
            var pointBalls = new[]
            {
                new Ball("P-lo", "H-pt", 30499, true),
                new Ball("P-eq", "H-pt", 30500, true),
                new Ball("P-hi", "H-pt", 30501, true)
            };

            var pointResult = VolleyballBallPressure.Evaluate(Pallets, pointHalls, pointBalls);
            Assert.AreEqual(Status.Complete, pointResult.State);
            CollectionAssert.AreEqual(new[] { "P-eq" }, pointResult.ByHall[0].AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "P-hi", "P-lo" }, pointResult.OutOfRangeBallIds);

            var flatBall = VolleyballBallPressure.Evaluate(
                Pallets,
                new[] { new Hall("H-std", 29400, 31900, 1L) },
                new[] { new Ball("P-flat", "H-std", 0, true) });
            Assert.AreEqual(Status.Shortage, flatBall.State);
            CollectionAssert.AreEqual(new[] { "P-flat" }, flatBall.OutOfRangeBallIds);

            var zeroBound = VolleyballBallPressure.Evaluate(
                Pallets,
                new[] { new Hall("H-zero", 0, 100, 1L) },
                new[] { new Ball("P-zero", "H-zero", 0, true) });
            Assert.AreEqual(Status.Complete, zeroBound.State);
            CollectionAssert.AreEqual(new[] { "P-zero" }, zeroBound.ByHall[0].AssignedBallIds);
        }

        [Test]
        public void ShortageWithUnserviceableInRangeAndZeroDemand()
        {
            var halls = new[]
            {
                new Hall("H-need", 29400, 31900, 2L),
                new Hall("H-none", 29400, 31900, 0L)
            };
            var balls = new[]
            {
                new Ball("P-ok", "H-need", 30000, true),
                new Ball("P-bad", "H-need", 30000, false),
                new Ball("P-extra", "H-none", 30000, true)
            };

            var result = VolleyballBallPressure.Evaluate(Pallets, halls, balls);
            Assert.AreEqual(Status.Shortage, result.State);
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
                VolleyballBallPressure.Evaluate(Pallets, null, balls).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets, halls, null).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets,
                    new[] { new Hall(" ", 29400, 31900, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets,
                    new[] { new Hall(" H-1", 29400, 31900, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets,
                    new[]
                    {
                        new Hall("H-1", 29400, 31900, 1L),
                        new Hall("H-1", 29400, 31900, 1L)
                    },
                    new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets,
                    new[] { new Hall("H-1", -1, 31900, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets,
                    new[] { new Hall("H-1", 32000, 31900, 1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets,
                    new[] { new Hall("H-1", 29400, 31900, -1L) }, new Ball[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets, halls,
                    new[] { new Ball("P-1 ", "H-a", 30000, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets, halls,
                    new[]
                    {
                        new Ball("P-1", "H-a", 30000, true),
                        new Ball("P-1", "H-b", 30000, true)
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets, halls,
                    new[] { new Ball("P-1", " H-a", 30000, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets, halls,
                    new[] { new Ball("P-1", "H-missing", 30000, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballBallPressure.Evaluate(Pallets, halls,
                    new[] { new Ball("P-1", "H-a", -1, true) }).State);

            var overflow = VolleyballBallPressure.Evaluate(
                Pallets,
                new[]
                {
                    new Hall("H-1", 29400, 31900, long.MaxValue),
                    new Hall("H-2", 29400, 31900, long.MaxValue)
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
            var unknownNull = VolleyballBallPressure.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasResult);
            Assert.AreEqual(0, unknownNull.ByHall.Count);

            var unknownBits = VolleyballBallPressure.Evaluate(
                (CargoFit.Feature)8, TypicalHalls(), TypicalBalls());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasResult);

            var incompatible = VolleyballBallPressure.Evaluate(
                CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.IsFalse(incompatible.HasResult);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatible.MissingFeatures);

            var compatibleExtra = VolleyballBallPressure.Evaluate(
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

            var first = VolleyballBallPressure.Evaluate(Pallets, halls, balls);
            var second = VolleyballBallPressure.Evaluate(Pallets, halls, balls);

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
            var empty = VolleyballBallPressure.Evaluate(Pallets, new Hall[0], new Ball[0]);
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.IsTrue(empty.HasResult);
            Assert.AreEqual(0L, empty.TotalRequired);
            Assert.AreEqual(0, empty.ByHall.Count);
            Assert.AreEqual(0, empty.OutOfRangeBallIds.Count);

            var caseSensitive = VolleyballBallPressure.Evaluate(
                Pallets,
                new[]
                {
                    new Hall("h-a", 30000, 31000, 1L),
                    new Hall("H-A", 30000, 31000, 1L)
                },
                new[]
                {
                    new Ball("P-a", "H-A", 30500, true),
                    new Ball("P-B", "H-A", 30500, true),
                    new Ball("p-1", "h-a", 30500, true)
                });
            Assert.AreEqual(Status.Complete, caseSensitive.State);
            Assert.AreEqual("H-A", caseSensitive.ByHall[0].HallId);
            Assert.AreEqual("h-a", caseSensitive.ByHall[1].HallId);
            CollectionAssert.AreEqual(new[] { "P-B" }, caseSensitive.ByHall[0].AssignedBallIds);
            CollectionAssert.AreEqual(new[] { "P-a" }, caseSensitive.ByHall[0].SpareBallIds);
            CollectionAssert.AreEqual(new[] { "p-1" }, caseSensitive.ByHall[1].AssignedBallIds);
        }
    }
}
