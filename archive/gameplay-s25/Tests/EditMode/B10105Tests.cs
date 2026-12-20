using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Outcome = Game.Gameplay.HandballResinPeak.Outcome;
using Reservation = Game.Gameplay.HandballResinPeak.Reservation;
using ResinType = Game.Gameplay.HandballResinPeak.ResinType;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie handball tournament resin-container counts and simulation minutes (WORKING_VALUE).
    public sealed class B10105Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static ResinType[] TypicalTypes() => new[]
        {
            new ResinType("RESIN-C", 8L),
            new ResinType("RESIN-A", 10L),
            new ResinType("RESIN-B", 4L),
            new ResinType("RESIN-D", 2L)
        };

        private static Reservation[] TypicalReservations() => new[]
        {
            new Reservation("r1", "TEAM-1", "RESIN-A", 10L, 30L, 5L),
            new Reservation("r2", "TEAM-2", "RESIN-A", 20L, 50L, 6L),
            new Reservation("r3", "TEAM-1", "RESIN-B", 15L, 25L, 7L),
            new Reservation("r4", "TEAM-3", "RESIN-A", 40L, 60L, 3L),
            new Reservation("r5", "TEAM-2", "RESIN-C", 0L, 20L, 4L),
            new Reservation("r6", "TEAM-3", "RESIN-C", 20L, 35L, 5L)
        };

        [Test]
        public void TypicalScenarioComputesPeakAndExtraToDeliverPerResinType()
        {
            var result = HandballResinPeak.Evaluate(Pallets, TypicalTypes(), TypicalReservations());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);
            Assert.AreEqual(4, result.Output.Types.Count);

            var typeA = result.Output.Types[0];
            Assert.AreEqual("RESIN-A", typeA.TypeId);
            Assert.AreEqual(10L, typeA.HallStock);
            Assert.AreEqual(11L, typeA.Peak);
            Assert.AreEqual(20L, typeA.PeakMinute);
            Assert.AreEqual(1L, typeA.ExtraToDeliver);

            var typeB = result.Output.Types[1];
            Assert.AreEqual("RESIN-B", typeB.TypeId);
            Assert.AreEqual(4L, typeB.HallStock);
            Assert.AreEqual(7L, typeB.Peak);
            Assert.AreEqual(15L, typeB.PeakMinute);
            Assert.AreEqual(3L, typeB.ExtraToDeliver);

            var typeC = result.Output.Types[2];
            Assert.AreEqual("RESIN-C", typeC.TypeId);
            Assert.AreEqual(8L, typeC.HallStock);
            // At minute 20 the return of r5 is booked before the issue of r6: 4 -> 0 -> 5.
            Assert.AreEqual(5L, typeC.Peak);
            Assert.AreEqual(20L, typeC.PeakMinute);
            Assert.AreEqual(0L, typeC.ExtraToDeliver);

            var typeD = result.Output.Types[3];
            Assert.AreEqual("RESIN-D", typeD.TypeId);
            Assert.AreEqual(2L, typeD.HallStock);
            Assert.AreEqual(0L, typeD.Peak);
            Assert.AreEqual(0L, typeD.PeakMinute);
            Assert.AreEqual(0L, typeD.ExtraToDeliver);

            Assert.AreEqual(4L, result.Output.TotalExtraToDeliver);
        }

        [Test]
        public void SameMinuteReturnIsBookedBeforeIssue()
        {
            var types = new[]
            {
                new ResinType("R", 10L),
                new ResinType("R2", 0L)
            };
            var reservations = new[]
            {
                new Reservation("r-early", "TEAM-X", "R", 10L, 20L, 4L),
                new Reservation("r-late", "TEAM-Y", "R", 20L, 30L, 4L),
                new Reservation("q-early", "TEAM-X", "R2", 0L, 10L, 3L),
                new Reservation("q-late", "TEAM-Y", "R2", 10L, 20L, 6L)
            };

            var result = HandballResinPeak.Evaluate(Pallets, types, reservations);

            Assert.AreEqual(Outcome.Evaluated, result.Status);

            var r = result.Output.Types[0];
            Assert.AreEqual("R", r.TypeId);
            // At minute 20 the return lands first: 4 -> 0 -> 4, so the peak stays 4 at minute 10.
            // Booking the issue first would give 8 at minute 20.
            Assert.AreEqual(4L, r.Peak);
            Assert.AreEqual(10L, r.PeakMinute);
            Assert.AreEqual(0L, r.ExtraToDeliver);

            var r2 = result.Output.Types[1];
            Assert.AreEqual("R2", r2.TypeId);
            // At minute 10 the return of q-early lands first: 3 -> 0 -> 6, peak 6 at minute 10.
            // Booking the issue first would give 9 at minute 10.
            Assert.AreEqual(6L, r2.Peak);
            Assert.AreEqual(10L, r2.PeakMinute);
            Assert.AreEqual(6L, r2.ExtraToDeliver);

            Assert.AreEqual(6L, result.Output.TotalExtraToDeliver);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = HandballResinPeak.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = HandballResinPeak.Evaluate((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var none = HandballResinPeak.Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.Output);

            var refrigeration = HandballResinPeak.Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, refrigeration.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, refrigeration.MissingFeatures);
            Assert.IsNull(refrigeration.Output);

            var compatibleExtra = HandballResinPeak.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<ResinType>(),
                Array.Empty<Reservation>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.AreEqual(0, compatibleExtra.Output.Types.Count);
            Assert.AreEqual(0L, compatibleExtra.Output.TotalExtraToDeliver);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndCounts()
        {
            var typesA = new[] { new ResinType("RESIN-A", 10L) };
            var emptyTypes = Array.Empty<ResinType>();
            var emptyReservations = Array.Empty<Reservation>();
            var okReservation = new Reservation("r1", "TEAM-1", "RESIN-A", 10L, 20L, 3L);

            var invalidCases = new List<HandballResinPeak.Result>
            {
                HandballResinPeak.Evaluate(Pallets, null, emptyReservations),
                HandballResinPeak.Evaluate(Pallets, emptyTypes, null),
                HandballResinPeak.Evaluate(Pallets, new[] { new ResinType(null, 1L) }, emptyReservations),
                HandballResinPeak.Evaluate(Pallets, new[] { new ResinType(" ", 1L) }, emptyReservations),
                HandballResinPeak.Evaluate(Pallets, new[] { new ResinType(" RESIN-A", 1L) }, emptyReservations),
                HandballResinPeak.Evaluate(Pallets, new[] { new ResinType("RESIN-A", 1L), new ResinType("RESIN-A", 2L) }, emptyReservations),
                HandballResinPeak.Evaluate(Pallets, new[] { new ResinType("RESIN-A", -1L) }, emptyReservations),
                HandballResinPeak.Evaluate(Pallets, typesA, new[] { new Reservation(null, "TEAM-1", "RESIN-A", 1L, 2L, 1L) }),
                HandballResinPeak.Evaluate(Pallets, typesA, new[] { new Reservation("r1 ", "TEAM-1", "RESIN-A", 1L, 2L, 1L) }),
                HandballResinPeak.Evaluate(Pallets, typesA, new[] { okReservation, okReservation }),
                HandballResinPeak.Evaluate(Pallets, typesA, new[] { new Reservation("r1", null, "RESIN-A", 1L, 2L, 1L) }),
                HandballResinPeak.Evaluate(Pallets, typesA, new[] { new Reservation("r1", "  ", "RESIN-A", 1L, 2L, 1L) }),
                HandballResinPeak.Evaluate(Pallets, typesA, new[] { new Reservation("r1", "TEAM-1", "UNKNOWN", 1L, 2L, 1L) }),
                HandballResinPeak.Evaluate(Pallets, typesA, new[] { new Reservation("r1", "TEAM-1", "RESIN-A", -1L, 2L, 1L) }),
                HandballResinPeak.Evaluate(Pallets, typesA, new[] { new Reservation("r1", "TEAM-1", "RESIN-A", 1L, -2L, 1L) }),
                HandballResinPeak.Evaluate(Pallets, typesA, new[] { new Reservation("r1", "TEAM-1", "RESIN-A", 1L, 2L, 0L) }),
                HandballResinPeak.Evaluate(Pallets, typesA, new[] { new Reservation("r1", "TEAM-1", "RESIN-A", 1L, 2L, -3L) })
            };

            foreach (var invalid in invalidCases)
            {
                Assert.AreEqual(CargoFit.Verdict.Compatible, invalid.FitStatus, invalid.Error);
                Assert.AreEqual(Outcome.InvalidData, invalid.Status, invalid.Error);
                Assert.IsFalse(string.IsNullOrEmpty(invalid.Error));
                Assert.IsNull(invalid.Output);
            }
        }

        [Test]
        public void EmptyReservationWindowIsInfeasibleNotInvalidData()
        {
            var types = new[] { new ResinType("RESIN-A", 10L) };

            var equal = HandballResinPeak.Evaluate(Pallets, types, new[]
            {
                new Reservation("r-eq", "TEAM-1", "RESIN-A", 20L, 20L, 3L)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, equal.FitStatus);
            Assert.AreEqual(Outcome.Infeasible, equal.Status);
            Assert.IsFalse(string.IsNullOrEmpty(equal.Error));
            Assert.IsNull(equal.Output);

            var reversed = HandballResinPeak.Evaluate(Pallets, types, new[]
            {
                new Reservation("r-rev", "TEAM-2", "RESIN-A", 30L, 10L, 1L)
            });
            Assert.AreEqual(Outcome.Infeasible, reversed.Status);
            Assert.IsNull(reversed.Output);

            // Structural validation wins over feasibility when both are present.
            var both = HandballResinPeak.Evaluate(Pallets, types, new[]
            {
                new Reservation("r-both", "TEAM-1", "RESIN-A", 20L, 20L, 0L)
            });
            Assert.AreEqual(Outcome.InvalidData, both.Status);
            Assert.IsNull(both.Output);
        }

        [Test]
        public void HugeCountsSaturateAndRepeatedCallsDoNotMutateInputs()
        {
            var types = new[] { new ResinType("BIG", 0L) };
            var reservations = new[]
            {
                new Reservation("big-1", "TEAM-1", "BIG", 0L, 10L, long.MaxValue),
                new Reservation("big-2", "TEAM-2", "BIG", 5L, 15L, long.MaxValue)
            };
            var originalTypes = (ResinType[])types.Clone();
            var originalReservations = (Reservation[])reservations.Clone();

            var first = HandballResinPeak.Evaluate(Pallets, types, reservations);
            var second = HandballResinPeak.Evaluate(Pallets, types, reservations);

            Assert.AreEqual(Outcome.Evaluated, first.Status);
            var big = first.Output.Types[0];
            Assert.AreEqual(long.MaxValue, big.Peak);
            Assert.AreEqual(0L, big.PeakMinute);
            Assert.AreEqual(long.MaxValue, big.ExtraToDeliver);
            Assert.AreEqual(long.MaxValue, first.Output.TotalExtraToDeliver);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.Types[0].Peak, second.Output.Types[0].Peak);
            Assert.AreEqual(first.Output.Types[0].PeakMinute, second.Output.Types[0].PeakMinute);
            Assert.AreEqual(first.Output.TotalExtraToDeliver, second.Output.TotalExtraToDeliver);
            CollectionAssert.AreEqual(originalTypes, types);
            CollectionAssert.AreEqual(originalReservations, reservations);
        }
    }
}
