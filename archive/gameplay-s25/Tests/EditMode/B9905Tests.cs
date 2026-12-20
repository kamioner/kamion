using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Hall = Game.Gameplay.FloorballHelmetPeak.Hall;
using Outcome = Game.Gameplay.FloorballHelmetPeak.Outcome;
using Reservation = Game.Gameplay.FloorballHelmetPeak.Reservation;
using StockLine = Game.Gameplay.FloorballHelmetPeak.StockLine;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie floorball tournament helmet counts and simulation minutes (WORKING_VALUE).
    public sealed class B9905Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Hall HallA() => new Hall("HALA-A", new[]
        {
            new StockLine("S", 10L),
            new StockLine("M", 8L),
            new StockLine("L", 4L)
        });

        private static Hall HallB() => new Hall("HALA-B", new[]
        {
            new StockLine("M", 6L),
            new StockLine("L", 6L)
        });

        private static Reservation[] TypicalReservations() => new[]
        {
            new Reservation("g1", "HALA-A", "M", 10L, 30L, 5L),
            new Reservation("g2", "HALA-A", "M", 20L, 50L, 6L),
            new Reservation("g3", "HALA-A", "S", 15L, 25L, 12L),
            new Reservation("g4", "HALA-A", "L", 40L, 60L, 3L),
            new Reservation("g5", "HALA-B", "M", 5L, 45L, 4L),
            new Reservation("g6", "HALA-B", "L", 0L, 20L, 7L),
            new Reservation("g7", "HALA-B", "L", 20L, 35L, 2L)
        };

        [Test]
        public void TypicalScenarioComputesPeakAndExtraSparePerHallAndSize()
        {
            var result = FloorballHelmetPeak.Evaluate(Pallets,
                new[] { HallB(), HallA() }, TypicalReservations());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);

            Assert.AreEqual(2, result.Output.Halls.Count);

            var hallA = result.Output.Halls[0];
            Assert.AreEqual("HALA-A", hallA.HallId);
            Assert.AreEqual(3, hallA.Sizes.Count);

            Assert.AreEqual("L", hallA.Sizes[0].SizeId);
            Assert.AreEqual(4L, hallA.Sizes[0].Stock);
            Assert.AreEqual(3L, hallA.Sizes[0].Peak);
            Assert.AreEqual(40L, hallA.Sizes[0].PeakMinute);
            Assert.AreEqual(0L, hallA.Sizes[0].ExtraSpare);

            Assert.AreEqual("M", hallA.Sizes[1].SizeId);
            Assert.AreEqual(8L, hallA.Sizes[1].Stock);
            Assert.AreEqual(11L, hallA.Sizes[1].Peak);
            Assert.AreEqual(20L, hallA.Sizes[1].PeakMinute);
            Assert.AreEqual(3L, hallA.Sizes[1].ExtraSpare);

            Assert.AreEqual("S", hallA.Sizes[2].SizeId);
            Assert.AreEqual(10L, hallA.Sizes[2].Stock);
            Assert.AreEqual(12L, hallA.Sizes[2].Peak);
            Assert.AreEqual(15L, hallA.Sizes[2].PeakMinute);
            Assert.AreEqual(2L, hallA.Sizes[2].ExtraSpare);

            var hallB = result.Output.Halls[1];
            Assert.AreEqual("HALA-B", hallB.HallId);
            Assert.AreEqual(2, hallB.Sizes.Count);

            Assert.AreEqual("L", hallB.Sizes[0].SizeId);
            Assert.AreEqual(6L, hallB.Sizes[0].Stock);
            Assert.AreEqual(7L, hallB.Sizes[0].Peak);
            Assert.AreEqual(0L, hallB.Sizes[0].PeakMinute);
            Assert.AreEqual(1L, hallB.Sizes[0].ExtraSpare);

            Assert.AreEqual("M", hallB.Sizes[1].SizeId);
            Assert.AreEqual(6L, hallB.Sizes[1].Stock);
            Assert.AreEqual(4L, hallB.Sizes[1].Peak);
            Assert.AreEqual(5L, hallB.Sizes[1].PeakMinute);
            Assert.AreEqual(0L, hallB.Sizes[1].ExtraSpare);

            Assert.AreEqual(6L, result.Output.TotalExtraSpare);
        }

        [Test]
        public void SameMinuteReturnIsBookedBeforeIssue()
        {
            var halls = new[] { new Hall("H", new[] { new StockLine("M", 5L) }) };
            var reservations = new[]
            {
                new Reservation("r-out", "H", "M", 10L, 20L, 4L),
                new Reservation("r-in", "H", "M", 20L, 30L, 4L)
            };

            var result = FloorballHelmetPeak.Evaluate(Pallets, halls, reservations);

            Assert.AreEqual(Outcome.Evaluated, result.Status);
            var size = result.Output.Halls[0].Sizes[0];
            // At minute 20 the return lands first: 4 -> 0 -> 4, so the peak stays 4 at minute 10.
            // Booking the issue first would give 8 at minute 20.
            Assert.AreEqual(4L, size.Peak);
            Assert.AreEqual(10L, size.PeakMinute);
            Assert.AreEqual(0L, size.ExtraSpare);
            Assert.AreEqual(0L, result.Output.TotalExtraSpare);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = FloorballHelmetPeak.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = FloorballHelmetPeak.Evaluate((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var none = FloorballHelmetPeak.Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.Output);

            var refrigeration = FloorballHelmetPeak.Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, refrigeration.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, refrigeration.MissingFeatures);
            Assert.IsNull(refrigeration.Output);

            var compatibleExtra = FloorballHelmetPeak.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<Hall>(),
                Array.Empty<Reservation>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.AreEqual(0, compatibleExtra.Output.Halls.Count);
            Assert.AreEqual(0L, compatibleExtra.Output.TotalExtraSpare);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndCounts()
        {
            var hallA = HallA();
            var emptyHalls = Array.Empty<Hall>();
            var emptyReservations = Array.Empty<Reservation>();
            var okReservation = new Reservation("g1", "HALA-A", "M", 10L, 20L, 3L);

            var invalidCases = new List<FloorballHelmetPeak.Result>
            {
                FloorballHelmetPeak.Evaluate(Pallets, null, emptyReservations),
                FloorballHelmetPeak.Evaluate(Pallets, emptyHalls, null),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { new Hall(null, new[] { new StockLine("M", 1L) }) }, emptyReservations),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { new Hall(" ", new[] { new StockLine("M", 1L) }) }, emptyReservations),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { new Hall(" HALA-A", new[] { new StockLine("M", 1L) }) }, emptyReservations),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { hallA, HallA() }, emptyReservations),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { new Hall("HALA-A", null) }, emptyReservations),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { new Hall("HALA-A", Array.Empty<StockLine>()) }, emptyReservations),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { new Hall("HALA-A", new[] { new StockLine("M ", 1L) }) }, emptyReservations),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { new Hall("HALA-A", new[] { new StockLine("M", 1L), new StockLine("M", 2L) }) }, emptyReservations),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { new Hall("HALA-A", new[] { new StockLine("M", -1L) }) }, emptyReservations),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { hallA }, new[] { new Reservation(null, "HALA-A", "M", 1L, 2L, 1L) }),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { hallA }, new[] { new Reservation("g1 ", "HALA-A", "M", 1L, 2L, 1L) }),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { hallA }, new[] { okReservation, okReservation }),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { hallA }, new[] { new Reservation("g1", "UNKNOWN", "M", 1L, 2L, 1L) }),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { hallA }, new[] { new Reservation("g1", "HALA-A", "XL", 1L, 2L, 1L) }),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { hallA }, new[] { new Reservation("g1", "HALA-A", "M", -1L, 2L, 1L) }),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { hallA }, new[] { new Reservation("g1", "HALA-A", "M", 1L, -2L, 1L) }),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { hallA }, new[] { new Reservation("g1", "HALA-A", "M", 1L, 2L, 0L) }),
                FloorballHelmetPeak.Evaluate(Pallets, new[] { hallA }, new[] { new Reservation("g1", "HALA-A", "M", 1L, 2L, -3L) })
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
        public void EmptyRentalWindowIsInfeasibleNotInvalidData()
        {
            var halls = new[] { HallA() };

            var equal = FloorballHelmetPeak.Evaluate(Pallets, halls, new[]
            {
                new Reservation("g-eq", "HALA-A", "M", 20L, 20L, 3L)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, equal.FitStatus);
            Assert.AreEqual(Outcome.Infeasible, equal.Status);
            Assert.IsFalse(string.IsNullOrEmpty(equal.Error));
            Assert.IsNull(equal.Output);

            var reversed = FloorballHelmetPeak.Evaluate(Pallets, halls, new[]
            {
                new Reservation("g-rev", "HALA-A", "S", 30L, 10L, 1L)
            });
            Assert.AreEqual(Outcome.Infeasible, reversed.Status);
            Assert.IsNull(reversed.Output);

            // Structural validation wins over feasibility when both are present.
            var both = FloorballHelmetPeak.Evaluate(Pallets, halls, new[]
            {
                new Reservation("g-both", "HALA-A", "M", 20L, 20L, 0L)
            });
            Assert.AreEqual(Outcome.InvalidData, both.Status);
            Assert.IsNull(both.Output);
        }

        [Test]
        public void HugeCountsSaturateAndRepeatedCallsDoNotMutateInputs()
        {
            var halls = new[] { new Hall("H", new[] { new StockLine("M", 0L) }) };
            var reservations = new[]
            {
                new Reservation("big-1", "H", "M", 0L, 10L, long.MaxValue),
                new Reservation("big-2", "H", "M", 5L, 15L, long.MaxValue)
            };
            var originalHalls = (Hall[])halls.Clone();
            var originalReservations = (Reservation[])reservations.Clone();

            var first = FloorballHelmetPeak.Evaluate(Pallets, halls, reservations);
            var second = FloorballHelmetPeak.Evaluate(Pallets, halls, reservations);

            Assert.AreEqual(Outcome.Evaluated, first.Status);
            var size = first.Output.Halls[0].Sizes[0];
            Assert.AreEqual(long.MaxValue, size.Peak);
            Assert.AreEqual(0L, size.PeakMinute);
            Assert.AreEqual(long.MaxValue, size.ExtraSpare);
            Assert.AreEqual(long.MaxValue, first.Output.TotalExtraSpare);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.Halls[0].Sizes[0].Peak, second.Output.Halls[0].Sizes[0].Peak);
            Assert.AreEqual(first.Output.TotalExtraSpare, second.Output.TotalExtraSpare);
            CollectionAssert.AreEqual(originalHalls, halls);
            CollectionAssert.AreEqual(originalReservations, reservations);
        }
    }
}
