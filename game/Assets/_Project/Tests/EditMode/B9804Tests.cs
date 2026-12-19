using System;
using Game.Gameplay;
using NUnit.Framework;
using AntennaPair = Game.Gameplay.VolleyballAntennaTape.AntennaPair;
using Assignment = Game.Gameplay.VolleyballAntennaTape.Assignment;
using Status = Game.Gameplay.VolleyballAntennaTape.Status;
using TapeColor = Game.Gameplay.VolleyballAntennaTape.TapeColor;
using TapeRoll = Game.Gameplay.VolleyballAntennaTape.TapeRoll;
using UnassignedCourt = Game.Gameplay.VolleyballAntennaTape.UnassignedCourt;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie volleyball tournament tape stock (WORKING_VALUE). Lengths in mm.
    public sealed class B9804Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static TapeColor[] TypicalColors() => new[]
        {
            new TapeColor("red-white"),
            new TapeColor("blue"),
            new TapeColor("green")
        };

        private static AntennaPair[] TypicalPairs() => new[]
        {
            new AntennaPair("K-B", "P-B", "red-white", 1800L),
            new AntennaPair("K-A", "P-A", "red-white", 2200L),
            new AntennaPair("K-C", "P-C", "blue", 1500L),
            new AntennaPair("K-D", "P-D", "green", 2000L)
        };

        private static TapeRoll[] TypicalRolls() => new[]
        {
            new TapeRoll("R-rw-3", "red-white", 3000L, true),
            new TapeRoll("R-rw-1", "red-white", 1800L, true),
            new TapeRoll("R-rw-2", "red-white", 2500L, true),
            new TapeRoll("R-rw-busy", "red-white", 1900L, false),
            new TapeRoll("R-bl-2", "blue", 1600L, true),
            new TapeRoll("R-bl-1", "blue", 1600L, true),
            new TapeRoll("R-bl-short", "blue", 1200L, true),
            new TapeRoll("R-gr-short", "green", 1999L, true)
        };

        [Test]
        public void TypicalTournamentIssuesSmallestSufficientRollsInCourtOrder()
        {
            var result = VolleyballAntennaTape.Evaluate(
                Pallets, TypicalColors(), TypicalPairs(), TypicalRolls());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasAllocation);
            Assert.AreEqual(0, result.MissingFeatures.Count);

            CollectionAssert.AreEqual(
                new[]
                {
                    new Assignment("K-B", "P-B", "R-rw-1", "red-white", 1800L, 1800L),
                    new Assignment("K-A", "P-A", "R-rw-2", "red-white", 2200L, 2500L),
                    new Assignment("K-C", "P-C", "R-bl-1", "blue", 1500L, 1600L)
                },
                result.Assignments);
            Assert.AreEqual(0L, result.Assignments[0].ExcessLengthMm);
            Assert.AreEqual(300L, result.Assignments[1].ExcessLengthMm);
            Assert.AreEqual(100L, result.Assignments[2].ExcessLengthMm);

            CollectionAssert.AreEqual(
                new[] { new UnassignedCourt("K-D", "P-D", "green", 2000L) },
                result.UnassignedCourts);
            CollectionAssert.AreEqual(new[] { "K-D" }, result.UnassignedCourtIds);
            CollectionAssert.AreEqual(
                new[] { "R-bl-2", "R-bl-short", "R-gr-short", "R-rw-3" },
                result.RemainingFreeRollIds);
            CollectionAssert.AreEqual(new[] { "R-rw-busy" }, result.UnavailableRollIds);

            Assert.AreEqual(7500L, result.TotalRequiredLengthMm);
            Assert.AreEqual(13699L, result.TotalAvailableFreeLengthMm);
            Assert.AreEqual(5900L, result.TotalIssuedLengthMm);
            Assert.AreEqual(7799L, result.TotalRemainingFreeLengthMm);
            Assert.AreEqual(400L, result.TotalExcessLengthMm);
            Assert.AreEqual(
                result.TotalAvailableFreeLengthMm,
                result.TotalIssuedLengthMm + result.TotalRemainingFreeLengthMm);
        }

        [Test]
        public void BoundaryExactLengthTakesShorterRollAndKeepsLongerRoll()
        {
            var colors = new[] { new TapeColor("red-white") };
            var rolls = new[]
            {
                new TapeRoll("R-long", "red-white", 2500L, true),
                new TapeRoll("R-exact", "red-white", 1800L, true)
            };

            var single = VolleyballAntennaTape.Evaluate(
                Pallets,
                colors,
                new[] { new AntennaPair("K-1", "P-1", "red-white", 1800L) },
                rolls);

            Assert.AreEqual(Status.Complete, single.State);
            Assert.IsTrue(single.HasAllocation);
            CollectionAssert.AreEqual(
                new[] { new Assignment("K-1", "P-1", "R-exact", "red-white", 1800L, 1800L) },
                single.Assignments);
            Assert.AreEqual(0L, single.Assignments[0].ExcessLengthMm);
            Assert.AreEqual(0, single.UnassignedCourts.Count);
            CollectionAssert.AreEqual(new[] { "R-long" }, single.RemainingFreeRollIds);
            Assert.AreEqual(2500L, single.TotalRemainingFreeLengthMm);

            var twoCourts = VolleyballAntennaTape.Evaluate(
                Pallets,
                colors,
                new[]
                {
                    new AntennaPair("K-1", "P-1", "red-white", 1800L),
                    new AntennaPair("K-2", "P-2", "red-white", 2200L)
                },
                rolls);

            Assert.AreEqual(Status.Complete, twoCourts.State);
            CollectionAssert.AreEqual(
                new[]
                {
                    new Assignment("K-1", "P-1", "R-exact", "red-white", 1800L, 1800L),
                    new Assignment("K-2", "P-2", "R-long", "red-white", 2200L, 2500L)
                },
                twoCourts.Assignments);
            Assert.AreEqual(0, twoCourts.UnassignedCourts.Count);
            Assert.AreEqual(0, twoCourts.RemainingFreeRollIds.Count);
            Assert.AreEqual(300L, twoCourts.TotalExcessLengthMm);
        }

        [Test]
        public void PreservesCourtOrderAndBreaksEqualLengthTiesByOrdinalId()
        {
            var colors = new[] { new TapeColor("red-white") };

            var orderCheck = VolleyballAntennaTape.Evaluate(
                Pallets,
                colors,
                new[]
                {
                    new AntennaPair("K-2", "P-2", "red-white", 1800L),
                    new AntennaPair("K-1", "P-1", "red-white", 1800L)
                },
                new[] { new TapeRoll("R-only", "red-white", 2000L, true) });

            Assert.AreEqual(Status.Shortage, orderCheck.State);
            CollectionAssert.AreEqual(
                new[] { new Assignment("K-2", "P-2", "R-only", "red-white", 1800L, 2000L) },
                orderCheck.Assignments);
            CollectionAssert.AreEqual(new[] { "K-1" }, orderCheck.UnassignedCourtIds);

            var tieCheck = VolleyballAntennaTape.Evaluate(
                Pallets,
                colors,
                new[]
                {
                    new AntennaPair("K-1", "P-1", "red-white", 1800L),
                    new AntennaPair("K-2", "P-2", "red-white", 1800L)
                },
                new[]
                {
                    new TapeRoll("r-1", "red-white", 2000L, true),
                    new TapeRoll("B-1", "red-white", 2000L, true),
                    new TapeRoll("A-1", "red-white", 2000L, true)
                });

            Assert.AreEqual(Status.Complete, tieCheck.State);
            CollectionAssert.AreEqual(
                new[]
                {
                    new Assignment("K-1", "P-1", "A-1", "red-white", 1800L, 2000L),
                    new Assignment("K-2", "P-2", "B-1", "red-white", 1800L, 2000L)
                },
                tieCheck.Assignments);
            CollectionAssert.AreEqual(new[] { "r-1" }, tieCheck.RemainingFreeRollIds);
        }

        [Test]
        public void CompleteAllocationAndEmptyCourtListsAreComplete()
        {
            var colors = new[] { new TapeColor("red-white"), new TapeColor("blue") };
            var pairs = new[]
            {
                new AntennaPair("K-1", "P-1", "red-white", 1800L),
                new AntennaPair("K-2", "P-2", "blue", 1500L)
            };
            var rolls = new[]
            {
                new TapeRoll("R-1", "red-white", 1800L, true),
                new TapeRoll("R-2", "blue", 1700L, true),
                new TapeRoll("R-3", "blue", 2000L, true)
            };

            var complete = VolleyballAntennaTape.Evaluate(Pallets, colors, pairs, rolls);
            Assert.AreEqual(Status.Complete, complete.State);
            Assert.AreEqual(2, complete.Assignments.Count);
            Assert.AreEqual(0, complete.UnassignedCourts.Count);
            CollectionAssert.AreEqual(new[] { "R-3" }, complete.RemainingFreeRollIds);
            Assert.AreEqual(200L, complete.TotalExcessLengthMm);

            var noCourts = VolleyballAntennaTape.Evaluate(Pallets, colors, new AntennaPair[0], rolls);
            Assert.AreEqual(Status.Complete, noCourts.State);
            Assert.IsTrue(noCourts.HasAllocation);
            Assert.AreEqual(0, noCourts.Assignments.Count);
            Assert.AreEqual(0, noCourts.UnassignedCourts.Count);
            CollectionAssert.AreEqual(new[] { "R-1", "R-2", "R-3" }, noCourts.RemainingFreeRollIds);
            Assert.AreEqual(5500L, noCourts.TotalRemainingFreeLengthMm);

            var empty = VolleyballAntennaTape.Evaluate(
                Pallets, new TapeColor[0], new AntennaPair[0], new TapeRoll[0]);
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.IsTrue(empty.HasAllocation);
            Assert.AreEqual(0L, empty.TotalRequiredLengthMm);
            Assert.AreEqual(0L, empty.TotalAvailableFreeLengthMm);
        }

        [Test]
        public void InfeasibilityExcludesWrongColorTooShortAndBusyRolls()
        {
            var colors = new[]
            {
                new TapeColor("red-white"),
                new TapeColor("blue"),
                new TapeColor("yellow")
            };
            var pairs = new[]
            {
                new AntennaPair("K-yellow", "P-1", "yellow", 1500L),
                new AntennaPair("K-short", "P-2", "red-white", 1800L),
                new AntennaPair("K-busy", "P-3", "blue", 1600L)
            };
            var rolls = new[]
            {
                new TapeRoll("R-rw-1799", "red-white", 1799L, true),
                new TapeRoll("R-bl-busy", "blue", 1600L, false)
            };

            var result = VolleyballAntennaTape.Evaluate(Pallets, colors, pairs, rolls);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasAllocation);
            Assert.AreEqual(0, result.Assignments.Count);
            CollectionAssert.AreEqual(
                new[] { "K-yellow", "K-short", "K-busy" },
                result.UnassignedCourtIds);
            CollectionAssert.AreEqual(new[] { "R-rw-1799" }, result.RemainingFreeRollIds);
            CollectionAssert.AreEqual(new[] { "R-bl-busy" }, result.UnavailableRollIds);
            Assert.AreEqual(1799L, result.TotalAvailableFreeLengthMm);
            Assert.AreEqual(0L, result.TotalIssuedLengthMm);
            Assert.AreEqual(1799L, result.TotalRemainingFreeLengthMm);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesAndOverflow()
        {
            var colors = TypicalColors();
            var pairs = TypicalPairs();
            var rolls = TypicalRolls();

            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, null, pairs, rolls).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors, null, rolls).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors, pairs, null).State);

            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets,
                    new[] { new TapeColor(" ") }, new AntennaPair[0], new TapeRoll[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets,
                    new[] { new TapeColor("blue ") }, new AntennaPair[0], new TapeRoll[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets,
                    new[] { new TapeColor("blue"), new TapeColor("blue") },
                    new AntennaPair[0], new TapeRoll[0]).State);

            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors,
                    new[] { new AntennaPair(" K-1", "P-1", "blue", 1500L) }, rolls).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors,
                    new[] { new AntennaPair("K-1", "P-1 ", "blue", 1500L) }, rolls).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors,
                    new[]
                    {
                        new AntennaPair("K-1", "P-1", "blue", 1500L),
                        new AntennaPair("K-1", "P-2", "blue", 1500L)
                    }, rolls).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors,
                    new[]
                    {
                        new AntennaPair("K-1", "P-1", "blue", 1500L),
                        new AntennaPair("K-2", "P-1", "blue", 1500L)
                    }, rolls).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors,
                    new[] { new AntennaPair("K-1", "P-1", "purple", 1500L) }, rolls).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors,
                    new[] { new AntennaPair("K-1", "P-1", "blue", 0L) }, rolls).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors,
                    new[] { new AntennaPair("K-1", "P-1", "blue", -10L) }, rolls).State);

            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors, pairs,
                    new[] { new TapeRoll("R-1 ", "blue", 1600L, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors, pairs,
                    new[]
                    {
                        new TapeRoll("R-1", "blue", 1600L, true),
                        new TapeRoll("R-1", "blue", 1600L, false)
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors, pairs,
                    new[] { new TapeRoll("R-1", "ghost", 1600L, false) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors, pairs,
                    new[] { new TapeRoll("R-1", "blue", 0L, false) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors, pairs,
                    new[] { new TapeRoll("R-1", "blue", -5L, true) }).State);

            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors,
                    new[]
                    {
                        new AntennaPair("K-1", "P-1", "blue", long.MaxValue),
                        new AntennaPair("K-2", "P-2", "blue", 1L)
                    },
                    new TapeRoll[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballAntennaTape.Evaluate(Pallets, colors,
                    new AntennaPair[0],
                    new[]
                    {
                        new TapeRoll("R-1", "blue", long.MaxValue, true),
                        new TapeRoll("R-2", "blue", 1L, true)
                    }).State);

            Assert.IsFalse(VolleyballAntennaTape.Evaluate(Pallets, null, pairs, rolls).HasAllocation);
        }

        [Test]
        public void CargoFitVerdictsGateEvaluation()
        {
            var unknown = VolleyballAntennaTape.Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.HasAllocation);
            Assert.AreEqual(0, unknown.Assignments.Count);
            Assert.AreEqual(0, unknown.MissingFeatures.Count);

            var unknownBits = VolleyballAntennaTape.Evaluate(
                (CargoFit.Feature)8, TypicalColors(), TypicalPairs(), TypicalRolls());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasAllocation);

            var none = VolleyballAntennaTape.Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Verdict);
            Assert.AreEqual(Status.Incompatible, none.State);
            Assert.IsFalse(none.HasAllocation);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);

            var wrongFeature = VolleyballAntennaTape.Evaluate(
                CargoFit.Feature.Refrigeration, TypicalColors(), TypicalPairs(), TypicalRolls());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, wrongFeature.Verdict);
            Assert.AreEqual(Status.Incompatible, wrongFeature.State);
            Assert.IsFalse(wrongFeature.HasAllocation);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, wrongFeature.MissingFeatures);

            var compatibleExtra = VolleyballAntennaTape.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                TypicalColors(), TypicalPairs(), TypicalRolls());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Shortage, compatibleExtra.State);
            Assert.AreEqual(3, compatibleExtra.Assignments.Count);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var colors = TypicalColors();
            var pairs = TypicalPairs();
            var rolls = TypicalRolls();
            var origColors = (TapeColor[])colors.Clone();
            var origPairs = (AntennaPair[])pairs.Clone();
            var origRolls = (TapeRoll[])rolls.Clone();

            var first = VolleyballAntennaTape.Evaluate(Pallets, colors, pairs, rolls);
            var second = VolleyballAntennaTape.Evaluate(Pallets, colors, pairs, rolls);

            var revColors = (TapeColor[])colors.Clone();
            var revRolls = (TapeRoll[])rolls.Clone();
            Array.Reverse(revColors);
            Array.Reverse(revRolls);
            var third = VolleyballAntennaTape.Evaluate(Pallets, revColors, pairs, revRolls);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalIssuedLengthMm, second.TotalIssuedLengthMm);
            CollectionAssert.AreEqual(first.Assignments, second.Assignments);
            CollectionAssert.AreEqual(first.Assignments, third.Assignments);
            CollectionAssert.AreEqual(first.UnassignedCourts, third.UnassignedCourts);
            CollectionAssert.AreEqual(first.UnassignedCourtIds, third.UnassignedCourtIds);
            CollectionAssert.AreEqual(first.RemainingFreeRollIds, third.RemainingFreeRollIds);
            CollectionAssert.AreEqual(first.UnavailableRollIds, third.UnavailableRollIds);
            CollectionAssert.AreEqual(origColors, colors);
            CollectionAssert.AreEqual(origPairs, pairs);
            CollectionAssert.AreEqual(origRolls, rolls);
        }
    }
}
