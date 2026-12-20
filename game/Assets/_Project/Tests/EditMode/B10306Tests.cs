using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Outcome = Game.Gameplay.MarketMugPeak.Outcome;
using Reservation = Game.Gameplay.MarketMugPeak.Reservation;
using Stall = Game.Gameplay.MarketMugPeak.Stall;
using StockLine = Game.Gameplay.MarketMugPeak.StockLine;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie Christmas market mulled wine thermal mug counts and simulation minutes (WORKING_VALUE).
    public sealed class B10306Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Stall StallA() => new Stall("STOISKO-A", new[]
        {
            new StockLine("400ML", 20L),
            new StockLine("200ML", 15L),
            new StockLine("300ML", 25L)
        });

        private static Stall StallB() => new Stall("STOISKO-B", new[]
        {
            new StockLine("300ML", 18L),
            new StockLine("200ML", 10L)
        });

        private static Reservation[] TypicalReservations() => new[]
        {
            new Reservation("r1", "STOISKO-A", "300ML", 10L, 40L, 16L),
            new Reservation("r2", "STOISKO-A", "300ML", 25L, 55L, 14L),
            new Reservation("r3", "STOISKO-A", "200ML", 15L, 35L, 18L),
            new Reservation("r4", "STOISKO-B", "300ML", 5L, 30L, 20L),
            new Reservation("r5", "STOISKO-B", "300ML", 30L, 60L, 12L),
            new Reservation("r6", "STOISKO-B", "200ML", 12L, 28L, 7L)
        };

        [Test]
        public void TypicalScenarioComputesPeakAndExtraSparePerStallAndSize()
        {
            var result = MarketMugPeak.Evaluate(Pallets,
                new[] { StallB(), StallA() }, TypicalReservations());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);
            Assert.AreEqual(2, result.Output.Stalls.Count);

            var stallA = result.Output.Stalls[0];
            Assert.AreEqual("STOISKO-A", stallA.StallId);
            Assert.AreEqual(3, stallA.Sizes.Count);

            Assert.AreEqual("200ML", stallA.Sizes[0].SizeId);
            Assert.AreEqual(15L, stallA.Sizes[0].Stock);
            Assert.AreEqual(18L, stallA.Sizes[0].Peak);
            Assert.AreEqual(15L, stallA.Sizes[0].PeakMinute);
            Assert.AreEqual(3L, stallA.Sizes[0].ExtraSpare);

            Assert.AreEqual("300ML", stallA.Sizes[1].SizeId);
            Assert.AreEqual(25L, stallA.Sizes[1].Stock);
            Assert.AreEqual(30L, stallA.Sizes[1].Peak);
            Assert.AreEqual(25L, stallA.Sizes[1].PeakMinute);
            Assert.AreEqual(5L, stallA.Sizes[1].ExtraSpare);

            // Size with no reservations stays in the report with Peak = 0 and ExtraSpare = 0.
            Assert.AreEqual("400ML", stallA.Sizes[2].SizeId);
            Assert.AreEqual(20L, stallA.Sizes[2].Stock);
            Assert.AreEqual(0L, stallA.Sizes[2].Peak);
            Assert.AreEqual(0L, stallA.Sizes[2].PeakMinute);
            Assert.AreEqual(0L, stallA.Sizes[2].ExtraSpare);

            var stallB = result.Output.Stalls[1];
            Assert.AreEqual("STOISKO-B", stallB.StallId);
            Assert.AreEqual(2, stallB.Sizes.Count);

            Assert.AreEqual("200ML", stallB.Sizes[0].SizeId);
            Assert.AreEqual(10L, stallB.Sizes[0].Stock);
            Assert.AreEqual(7L, stallB.Sizes[0].Peak);
            Assert.AreEqual(12L, stallB.Sizes[0].PeakMinute);
            Assert.AreEqual(0L, stallB.Sizes[0].ExtraSpare);

            Assert.AreEqual("300ML", stallB.Sizes[1].SizeId);
            Assert.AreEqual(18L, stallB.Sizes[1].Stock);
            Assert.AreEqual(20L, stallB.Sizes[1].Peak);
            Assert.AreEqual(5L, stallB.Sizes[1].PeakMinute);
            Assert.AreEqual(2L, stallB.Sizes[1].ExtraSpare);

            Assert.AreEqual(10L, result.Output.TotalExtraSpare);
        }

        [Test]
        public void SameMinuteReturnIsBookedBeforeIssue()
        {
            var handoffStalls = new[] { new Stall("S1", new[] { new StockLine("300ML", 4L) }) };
            var handoffReservations = new[]
            {
                new Reservation("out", "S1", "300ML", 10L, 20L, 4L),
                new Reservation("in", "S1", "300ML", 20L, 30L, 4L)
            };

            var handoff = MarketMugPeak.Evaluate(Pallets, handoffStalls, handoffReservations);
            Assert.AreEqual(Outcome.Evaluated, handoff.Status);
            var handoffSize = handoff.Output.Stalls[0].Sizes[0];
            // At minute 20: return lands first (4 -> 0), then issue (0 -> 4).
            // Booking issue first would yield peak 8 at minute 20 and ExtraSpare 4.
            Assert.AreEqual(4L, handoffSize.Peak);
            Assert.AreEqual(10L, handoffSize.PeakMinute);
            Assert.AreEqual(0L, handoffSize.ExtraSpare);
            Assert.AreEqual(0L, handoff.Output.TotalExtraSpare);

            var overlapStalls = new[] { new Stall("S2", new[] { new StockLine("300ML", 6L) }) };
            var overlapReservations = new[]
            {
                new Reservation("a", "S2", "300ML", 10L, 20L, 4L),
                new Reservation("b", "S2", "300ML", 15L, 25L, 2L),
                new Reservation("c", "S2", "300ML", 20L, 30L, 5L)
            };

            var overlap = MarketMugPeak.Evaluate(Pallets, overlapStalls, overlapReservations);
            Assert.AreEqual(Outcome.Evaluated, overlap.Status);
            var overlapSize = overlap.Output.Stalls[0].Sizes[0];
            // At minute 20: return of 'a' drops 6 -> 2, issue of 'c' raises 2 -> 7 (not 11).
            Assert.AreEqual(7L, overlapSize.Peak);
            Assert.AreEqual(20L, overlapSize.PeakMinute);
            Assert.AreEqual(1L, overlapSize.ExtraSpare);
            Assert.AreEqual(1L, overlap.Output.TotalExtraSpare);

            // Return-first ordering also avoids false overflow at the handoff boundary.
            var maxHandoff = MarketMugPeak.Evaluate(Pallets,
                new[] { new Stall("S3", new[] { new StockLine("300ML", 0L) }) },
                new[]
                {
                    new Reservation("max-1", "S3", "300ML", 0L, 10L, long.MaxValue),
                    new Reservation("max-2", "S3", "300ML", 10L, 20L, 1L)
                });
            Assert.AreEqual(Outcome.Evaluated, maxHandoff.Status);
            Assert.AreEqual(long.MaxValue, maxHandoff.Output.Stalls[0].Sizes[0].Peak);
            Assert.AreEqual(0L, maxHandoff.Output.Stalls[0].Sizes[0].PeakMinute);
            Assert.AreEqual(long.MaxValue, maxHandoff.Output.TotalExtraSpare);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = MarketMugPeak.Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Error);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = MarketMugPeak.Evaluate((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.AreEqual(0, unknownFlag.MissingFeatures.Count);
            Assert.IsNull(unknownFlag.Output);

            var none = MarketMugPeak.Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.Output);

            var refrigeration = MarketMugPeak.Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, refrigeration.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, refrigeration.MissingFeatures);
            Assert.IsNull(refrigeration.Output);

            var looseBulk = MarketMugPeak.Evaluate(CargoFit.Feature.LooseBulk, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, looseBulk.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, looseBulk.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, looseBulk.MissingFeatures);
            Assert.IsNull(looseBulk.Output);

            var compatibleExtra = MarketMugPeak.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<Stall>(),
                Array.Empty<Reservation>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.FitStatus);
            Assert.AreEqual(Outcome.Evaluated, compatibleExtra.Status);
            Assert.AreEqual(0, compatibleExtra.MissingFeatures.Count);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.AreEqual(0, compatibleExtra.Output.Stalls.Count);
            Assert.AreEqual(0L, compatibleExtra.Output.TotalExtraSpare);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesAndCounts()
        {
            var stallA = StallA();
            var emptyStalls = Array.Empty<Stall>();
            var emptyReservations = Array.Empty<Reservation>();
            var okReservation = new Reservation("r1", "STOISKO-A", "300ML", 10L, 20L, 5L);

            var invalidCases = new List<MarketMugPeak.Result>
            {
                MarketMugPeak.Evaluate(Pallets, null, emptyReservations),
                MarketMugPeak.Evaluate(Pallets, emptyStalls, null),
                MarketMugPeak.Evaluate(Pallets, new[] { new Stall(null, new[] { new StockLine("300ML", 1L) }) }, emptyReservations),
                MarketMugPeak.Evaluate(Pallets, new[] { new Stall(" ", new[] { new StockLine("300ML", 1L) }) }, emptyReservations),
                MarketMugPeak.Evaluate(Pallets, new[] { new Stall(" STOISKO-A", new[] { new StockLine("300ML", 1L) }) }, emptyReservations),
                MarketMugPeak.Evaluate(Pallets, new[] { stallA, StallA() }, emptyReservations),
                MarketMugPeak.Evaluate(Pallets, new[] { new Stall("STOISKO-A", null) }, emptyReservations),
                MarketMugPeak.Evaluate(Pallets, new[] { new Stall("STOISKO-A", Array.Empty<StockLine>()) }, emptyReservations),
                MarketMugPeak.Evaluate(Pallets, new[] { new Stall("STOISKO-A", new[] { new StockLine("300ML ", 1L) }) }, emptyReservations),
                MarketMugPeak.Evaluate(Pallets, new[] { new Stall("STOISKO-A", new[] { new StockLine("300ML", 1L), new StockLine("300ML", 2L) }) }, emptyReservations),
                MarketMugPeak.Evaluate(Pallets, new[] { new Stall("STOISKO-A", new[] { new StockLine("300ML", -1L) }) }, emptyReservations),
                MarketMugPeak.Evaluate(Pallets, new[] { stallA }, new[] { new Reservation(null, "STOISKO-A", "300ML", 1L, 2L, 1L) }),
                MarketMugPeak.Evaluate(Pallets, new[] { stallA }, new[] { new Reservation("r1 ", "STOISKO-A", "300ML", 1L, 2L, 1L) }),
                MarketMugPeak.Evaluate(Pallets, new[] { stallA }, new[] { okReservation, okReservation }),
                MarketMugPeak.Evaluate(Pallets, new[] { stallA }, new[] { new Reservation("r1", "BRAK", "300ML", 1L, 2L, 1L) }),
                MarketMugPeak.Evaluate(Pallets, new[] { stallA }, new[] { new Reservation("r1", "STOISKO-A", "500ML", 1L, 2L, 1L) }),
                MarketMugPeak.Evaluate(Pallets, new[] { stallA }, new[] { new Reservation("r1", "STOISKO-A", "300ML", -1L, 2L, 1L) }),
                MarketMugPeak.Evaluate(Pallets, new[] { stallA }, new[] { new Reservation("r1", "STOISKO-A", "300ML", 1L, -2L, 1L) }),
                MarketMugPeak.Evaluate(Pallets, new[] { stallA }, new[] { new Reservation("r1", "STOISKO-A", "300ML", 1L, 2L, 0L) }),
                MarketMugPeak.Evaluate(Pallets, new[] { stallA }, new[] { new Reservation("r1", "STOISKO-A", "300ML", 1L, 2L, -3L) })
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
            var stalls = new[] { StallA() };

            var equal = MarketMugPeak.Evaluate(Pallets, stalls, new[]
            {
                new Reservation("r-eq", "STOISKO-A", "300ML", 20L, 20L, 3L)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, equal.FitStatus);
            Assert.AreEqual(Outcome.Infeasible, equal.Status);
            Assert.IsFalse(string.IsNullOrEmpty(equal.Error));
            Assert.IsNull(equal.Output);

            var reversed = MarketMugPeak.Evaluate(Pallets, stalls, new[]
            {
                new Reservation("r-rev", "STOISKO-A", "200ML", 30L, 10L, 1L)
            });
            Assert.AreEqual(Outcome.Infeasible, reversed.Status);
            Assert.IsFalse(string.IsNullOrEmpty(reversed.Error));
            Assert.IsNull(reversed.Output);

            // Structural validation runs before feasibility when both fail.
            var both = MarketMugPeak.Evaluate(Pallets, stalls, new[]
            {
                new Reservation("r-both", "STOISKO-A", "300ML", 20L, 20L, 0L)
            });
            Assert.AreEqual(Outcome.InvalidData, both.Status);
            Assert.IsNull(both.Output);
        }

        [Test]
        public void ArithmeticOverflowReturnsInvalidData()
        {
            var concurrentOverflow = MarketMugPeak.Evaluate(Pallets,
                new[] { new Stall("S1", new[] { new StockLine("300ML", 0L) }) },
                new[]
                {
                    new Reservation("o1", "S1", "300ML", 0L, 20L, long.MaxValue),
                    new Reservation("o2", "S1", "300ML", 10L, 15L, 1L)
                });
            Assert.AreEqual(CargoFit.Verdict.Compatible, concurrentOverflow.FitStatus);
            Assert.AreEqual(Outcome.InvalidData, concurrentOverflow.Status);
            Assert.IsFalse(string.IsNullOrEmpty(concurrentOverflow.Error));
            Assert.IsNull(concurrentOverflow.Output);

            var totalExtraOverflow = MarketMugPeak.Evaluate(Pallets,
                new[]
                {
                    new Stall("S1", new[] { new StockLine("300ML", 0L) }),
                    new Stall("S2", new[] { new StockLine("300ML", 0L) })
                },
                new[]
                {
                    new Reservation("t1", "S1", "300ML", 0L, 10L, long.MaxValue),
                    new Reservation("t2", "S2", "300ML", 0L, 10L, 1L)
                });
            Assert.AreEqual(CargoFit.Verdict.Compatible, totalExtraOverflow.FitStatus);
            Assert.AreEqual(Outcome.InvalidData, totalExtraOverflow.Status);
            Assert.IsFalse(string.IsNullOrEmpty(totalExtraOverflow.Error));
            Assert.IsNull(totalExtraOverflow.Output);
        }

        [Test]
        public void TieBreakingKeepsEarliestPeakAndRepeatedCallsDoNotMutateInputs()
        {
            var stalls = new[] { StallB(), StallA() };
            var reservations = TypicalReservations();
            var originalStalls = (Stall[])stalls.Clone();
            var originalReservations = (Reservation[])reservations.Clone();

            var first = MarketMugPeak.Evaluate(Pallets, stalls, reservations);
            var second = MarketMugPeak.Evaluate(Pallets, stalls, reservations);

            Assert.AreEqual(Outcome.Evaluated, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.TotalExtraSpare, second.Output.TotalExtraSpare);
            Assert.AreEqual(first.Output.Stalls.Count, second.Output.Stalls.Count);
            for (int i = 0; i < first.Output.Stalls.Count; i++)
            {
                Assert.AreEqual(first.Output.Stalls[i].StallId, second.Output.Stalls[i].StallId);
                Assert.AreEqual(first.Output.Stalls[i].Sizes.Count, second.Output.Stalls[i].Sizes.Count);
                for (int j = 0; j < first.Output.Stalls[i].Sizes.Count; j++)
                {
                    var a = first.Output.Stalls[i].Sizes[j];
                    var b = second.Output.Stalls[i].Sizes[j];
                    Assert.AreEqual(a.SizeId, b.SizeId);
                    Assert.AreEqual(a.Stock, b.Stock);
                    Assert.AreEqual(a.Peak, b.Peak);
                    Assert.AreEqual(a.PeakMinute, b.PeakMinute);
                    Assert.AreEqual(a.ExtraSpare, b.ExtraSpare);
                }
            }

            CollectionAssert.AreEqual(originalStalls, stalls);
            CollectionAssert.AreEqual(originalReservations, reservations);

            // Equal peaks at minutes 10 and 30 report the earliest minute (10).
            var tie = MarketMugPeak.Evaluate(Pallets,
                new[] { new Stall("T1", new[] { new StockLine("200ML", 3L) }) },
                new[]
                {
                    new Reservation("e1", "T1", "200ML", 10L, 20L, 5L),
                    new Reservation("e2", "T1", "200ML", 30L, 40L, 5L)
                });
            Assert.AreEqual(Outcome.Evaluated, tie.Status);
            Assert.AreEqual(5L, tie.Output.Stalls[0].Sizes[0].Peak);
            Assert.AreEqual(10L, tie.Output.Stalls[0].Sizes[0].PeakMinute);
            Assert.AreEqual(2L, tie.Output.Stalls[0].Sizes[0].ExtraSpare);
        }
    }
}
