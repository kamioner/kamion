using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Heater = Game.Gameplay.MarketHeaterStandSpan.Heater;
using Outcome = Game.Gameplay.MarketHeaterStandSpan.Outcome;
using ShortageReason = Game.Gameplay.MarketHeaterStandSpan.ShortageReason;
using Stand = Game.Gameplay.MarketHeaterStandSpan.Stand;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie Christmas market heater base dimensions (mm) and stand intervals (mm^2) — WORKING_VALUE.
    public sealed class B10305Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalScenarioAssignsAscendingAreaWithLowestUpperLimit()
        {
            // Intentionally unsorted heaters and stands.
            var heaters = new[]
            {
                new Heater("GRZ-L", 600L, 600L), // 360_000 mm^2
                new Heater("GRZ-S", 400L, 300L), // 120_000 mm^2
                new Heater("GRZ-M", 500L, 450L)  // 225_000 mm^2
            };
            var stands = new[]
            {
                new Stand("ST-WIDE", 100_000L, 500_000L),
                new Stand("ST-MID", 200_000L, 300_000L),
                new Stand("ST-SMALL", 100_000L, 180_000L),
                new Stand("ST-EXTRA", 400_000L, 700_000L)
            };

            var result = MarketHeaterStandSpan.Assign(Pallets, heaters, stands);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);

            var output = result.Output;
            Assert.AreEqual(3, output.Pairs.Count);
            Assert.AreEqual(0, output.Shortages.Count);
            Assert.AreEqual(1, output.UnusedStands.Count);

            // 1. GRZ-S (120_000) fits ST-SMALL (max 180_000) and ST-WIDE (max 500_000) -> ST-SMALL.
            var p0 = output.Pairs[0];
            Assert.AreEqual(0, p0.SequenceIndex);
            Assert.AreEqual("GRZ-S", p0.HeaterId);
            Assert.AreEqual(400L, p0.BaseWidthMm);
            Assert.AreEqual(300L, p0.BaseDepthMm);
            Assert.AreEqual(120_000L, p0.BaseAreaMm2);
            Assert.AreEqual("ST-SMALL", p0.StandId);
            Assert.AreEqual(100_000L, p0.StandMinAreaMm2);
            Assert.AreEqual(180_000L, p0.StandMaxAreaMm2);

            // 2. GRZ-M (225_000) fits ST-MID (max 300_000) and ST-WIDE (max 500_000) -> ST-MID.
            var p1 = output.Pairs[1];
            Assert.AreEqual(1, p1.SequenceIndex);
            Assert.AreEqual("GRZ-M", p1.HeaterId);
            Assert.AreEqual(500L, p1.BaseWidthMm);
            Assert.AreEqual(450L, p1.BaseDepthMm);
            Assert.AreEqual(225_000L, p1.BaseAreaMm2);
            Assert.AreEqual("ST-MID", p1.StandId);
            Assert.AreEqual(200_000L, p1.StandMinAreaMm2);
            Assert.AreEqual(300_000L, p1.StandMaxAreaMm2);

            // 3. GRZ-L (360_000) fits only ST-WIDE (max 500_000) -> ST-WIDE.
            var p2 = output.Pairs[2];
            Assert.AreEqual(2, p2.SequenceIndex);
            Assert.AreEqual("GRZ-L", p2.HeaterId);
            Assert.AreEqual(600L, p2.BaseWidthMm);
            Assert.AreEqual(600L, p2.BaseDepthMm);
            Assert.AreEqual(360_000L, p2.BaseAreaMm2);
            Assert.AreEqual("ST-WIDE", p2.StandId);
            Assert.AreEqual(100_000L, p2.StandMinAreaMm2);
            Assert.AreEqual(500_000L, p2.StandMaxAreaMm2);

            Assert.AreEqual("ST-EXTRA", output.UnusedStands[0].StandId);
            Assert.AreEqual(400_000L, output.UnusedStands[0].MinAreaMm2);
            Assert.AreEqual(700_000L, output.UnusedStands[0].MaxAreaMm2);

            Assert.AreEqual(705_000L, output.TotalHeaterAreaMm2);
            Assert.AreEqual(705_000L, output.TotalAssignedAreaMm2);
            Assert.AreEqual(0L, output.TotalShortageAreaMm2);
        }

        [Test]
        public void BoundaryLargerHeaterRequiresSoleUniversalStand()
        {
            // S-A is the ONLY universal stand, intentionally given an earlier ordinal ID
            // and lower MinAreaMm2 than S-B so naive ID-order or lowest-min assignment fails.
            var heaters = new[]
            {
                new Heater("H-LARGE", 700L, 700L), // 490_000 mm^2 -> needs S-A
                new Heater("H-SMALL", 400L, 400L)  // 160_000 mm^2 -> must take S-B
            };
            var stands = new[]
            {
                new Stand("S-A", 100_000L, 600_000L), // universal
                new Stand("S-B", 150_000L, 250_000L)  // narrow (fits only H-SMALL)
            };

            var result = MarketHeaterStandSpan.Assign(Pallets, heaters, stands);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.IsNull(result.Error);
            Assert.AreEqual(2, result.Output.Pairs.Count);
            Assert.AreEqual(0, result.Output.Shortages.Count);
            Assert.AreEqual(0, result.Output.UnusedStands.Count);

            Assert.AreEqual(0, result.Output.Pairs[0].SequenceIndex);
            Assert.AreEqual("H-SMALL", result.Output.Pairs[0].HeaterId);
            Assert.AreEqual("S-B", result.Output.Pairs[0].StandId);

            Assert.AreEqual(1, result.Output.Pairs[1].SequenceIndex);
            Assert.AreEqual("H-LARGE", result.Output.Pairs[1].HeaterId);
            Assert.AreEqual("S-A", result.Output.Pairs[1].StandId);

            Assert.AreEqual(650_000L, result.Output.TotalHeaterAreaMm2);
            Assert.AreEqual(650_000L, result.Output.TotalAssignedAreaMm2);
            Assert.AreEqual(0L, result.Output.TotalShortageAreaMm2);
        }

        [Test]
        public void InfeasibleReportsNoMatchingStandAndAllMatchingStandsOccupied()
        {
            var heaters = new[]
            {
                new Heater("H-TINY", 100L, 100L),    //  10_000 mm^2 -> NoMatchingStand
                new Heater("H-FIT1", 400L, 400L),    // 160_000 mm^2 -> S-SMALL
                new Heater("H-LARGE1", 700L, 700L),  // 490_000 mm^2 -> S-UNIV
                new Heater("H-LARGE2", 710L, 700L)   // 497_000 mm^2 -> AllMatchingStandsOccupied
            };
            var stands = new[]
            {
                new Stand("S-UNIV", 100_000L, 600_000L),
                new Stand("S-SMALL", 150_000L, 250_000L),
                new Stand("S-HUGE", 900_000L, 1_200_000L)
            };

            var result = MarketHeaterStandSpan.Assign(Pallets, heaters, stands);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Error);

            var output = result.Output;
            Assert.AreEqual(2, output.Pairs.Count);
            Assert.AreEqual(2, output.Shortages.Count);
            Assert.AreEqual(1, output.UnusedStands.Count);

            var s0 = output.Shortages[0];
            Assert.AreEqual(0, s0.SequenceIndex);
            Assert.AreEqual("H-TINY", s0.HeaterId);
            Assert.AreEqual(10_000L, s0.BaseAreaMm2);
            Assert.AreEqual(ShortageReason.NoMatchingStand, s0.Reason);
            Assert.AreEqual(0, s0.TotalMatchingStandCount);
            Assert.AreEqual(0, s0.OccupiedMatchingStandCount);

            Assert.AreEqual(1, output.Pairs[0].SequenceIndex);
            Assert.AreEqual("H-FIT1", output.Pairs[0].HeaterId);
            Assert.AreEqual("S-SMALL", output.Pairs[0].StandId);

            Assert.AreEqual(2, output.Pairs[1].SequenceIndex);
            Assert.AreEqual("H-LARGE1", output.Pairs[1].HeaterId);
            Assert.AreEqual("S-UNIV", output.Pairs[1].StandId);

            var s1 = output.Shortages[1];
            Assert.AreEqual(3, s1.SequenceIndex);
            Assert.AreEqual("H-LARGE2", s1.HeaterId);
            Assert.AreEqual(497_000L, s1.BaseAreaMm2);
            Assert.AreEqual(ShortageReason.AllMatchingStandsOccupied, s1.Reason);
            Assert.AreEqual(1, s1.TotalMatchingStandCount);
            Assert.AreEqual(1, s1.OccupiedMatchingStandCount);

            Assert.AreEqual("S-HUGE", output.UnusedStands[0].StandId);
            Assert.AreEqual(1_157_000L, output.TotalHeaterAreaMm2);
            Assert.AreEqual(650_000L, output.TotalAssignedAreaMm2);
            Assert.AreEqual(507_000L, output.TotalShortageAreaMm2);
        }

        [Test]
        public void ClosedIntervalEndpointsAndSingletonIntervalMatchExactly()
        {
            var heaters = new[]
            {
                new Heater("H-LOW-OUT", 99L, 1L),   //    99 mm^2 -> outside [100, 200]
                new Heater("H-LOW-IN", 100L, 1L),   //   100 mm^2 -> exact lower edge
                new Heater("H-EXACT", 150L, 1L),    //   150 mm^2 -> singleton [150, 150]
                new Heater("H-HIGH-IN", 200L, 1L),  //   200 mm^2 -> exact upper edge
                new Heater("H-HIGH-OUT", 201L, 1L), //   201 mm^2 -> outside [100, 200]
                new Heater("H-ZERO-MIN", 50L, 1L)   //    50 mm^2 -> matches [0, 80]
            };
            var stands = new[]
            {
                new Stand("S-ZERO", 0L, 80L),
                new Stand("S-LOW", 100L, 200L),
                new Stand("S-SINGLE", 150L, 150L),
                new Stand("S-HIGH", 100L, 200L)
            };

            var result = MarketHeaterStandSpan.Assign(Pallets, heaters, stands);

            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(4, result.Output.Pairs.Count);
            Assert.AreEqual(2, result.Output.Shortages.Count);
            Assert.AreEqual(0, result.Output.UnusedStands.Count);

            Assert.AreEqual("H-ZERO-MIN", result.Output.Pairs[0].HeaterId);
            Assert.AreEqual("S-ZERO", result.Output.Pairs[0].StandId);

            Assert.AreEqual("H-LOW-OUT", result.Output.Shortages[0].HeaterId);
            Assert.AreEqual(ShortageReason.NoMatchingStand, result.Output.Shortages[0].Reason);

            // H-LOW-IN (100): tie between S-LOW and S-HIGH (both max 200) -> S-HIGH (ordinal).
            Assert.AreEqual("H-LOW-IN", result.Output.Pairs[1].HeaterId);
            Assert.AreEqual("S-HIGH", result.Output.Pairs[1].StandId);

            // H-EXACT (150): S-SINGLE has lower upper limit (150 < 200) -> S-SINGLE.
            Assert.AreEqual("H-EXACT", result.Output.Pairs[2].HeaterId);
            Assert.AreEqual("S-SINGLE", result.Output.Pairs[2].StandId);

            // H-HIGH-IN (200): S-LOW is still free and matches upper bound 200 -> S-LOW.
            Assert.AreEqual("H-HIGH-IN", result.Output.Pairs[3].HeaterId);
            Assert.AreEqual("S-LOW", result.Output.Pairs[3].StandId);

            Assert.AreEqual("H-HIGH-OUT", result.Output.Shortages[1].HeaterId);
            Assert.AreEqual(ShortageReason.NoMatchingStand, result.Output.Shortages[1].Reason);
        }

        [Test]
        public void TiesAreBrokenByOrdinalIdForHeatersAndStands()
        {
            var heaters = new[]
            {
                new Heater("h-b", 400L, 400L),
                new Heater("h-A", 400L, 400L),
                new Heater("h-a", 400L, 400L)
            };
            var stands = new[]
            {
                new Stand("S-b", 100_000L, 300_000L),
                new Stand("S-A", 150_000L, 300_000L),
                new Stand("S-a", 120_000L, 300_000L)
            };

            var result = MarketHeaterStandSpan.Assign(Pallets, heaters, stands);

            Assert.AreEqual(Outcome.Complete, result.Status);
            // Ordinal order: "h-A" < "h-a" < "h-b" and "S-A" < "S-a" < "S-b".
            Assert.AreEqual("h-A", result.Output.Pairs[0].HeaterId);
            Assert.AreEqual("S-A", result.Output.Pairs[0].StandId);
            Assert.AreEqual("h-a", result.Output.Pairs[1].HeaterId);
            Assert.AreEqual("S-a", result.Output.Pairs[1].StandId);
            Assert.AreEqual("h-b", result.Output.Pairs[2].HeaterId);
            Assert.AreEqual("S-b", result.Output.Pairs[2].StandId);
        }

        [Test]
        public void CargoFitChecksRunBeforeInputValidation()
        {
            var unknownNull = MarketHeaterStandSpan.Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Error);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = MarketHeaterStandSpan.Assign((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatibleNone = MarketHeaterStandSpan.Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleNone.MissingFeatures);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleBulk = MarketHeaterStandSpan.Assign(CargoFit.Feature.LooseBulk, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleBulk.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleBulk.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatibleBulk.MissingFeatures);
            Assert.IsNull(incompatibleBulk.Output);

            var compatibleExtra = MarketHeaterStandSpan.Assign(
                Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<Heater>(),
                Array.Empty<Stand>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.FitStatus);
            Assert.AreEqual(Outcome.Complete, compatibleExtra.Status);
            Assert.IsNotNull(compatibleExtra.Output);
            Assert.AreEqual(0, compatibleExtra.Output.Pairs.Count);
            Assert.AreEqual(0, compatibleExtra.Output.Shortages.Count);
            Assert.AreEqual(0, compatibleExtra.Output.UnusedStands.Count);
            Assert.AreEqual(0L, compatibleExtra.Output.TotalHeaterAreaMm2);
        }

        [Test]
        public void RejectsInvalidIdsRangesAndOverflows()
        {
            var okHeaters = new[] { new Heater("H-1", 400L, 400L) };
            var okStands = new[] { new Stand("S-1", 100_000L, 200_000L) };

            var invalidCases = new List<MarketHeaterStandSpan.Result>
            {
                MarketHeaterStandSpan.Assign(Pallets, null, okStands),
                MarketHeaterStandSpan.Assign(Pallets, okHeaters, null),
                // Invalid stand IDs and duplicates
                MarketHeaterStandSpan.Assign(Pallets, okHeaters, new[] { new Stand(null, 1L, 10L) }),
                MarketHeaterStandSpan.Assign(Pallets, okHeaters, new[] { new Stand("   ", 1L, 10L) }),
                MarketHeaterStandSpan.Assign(Pallets, okHeaters, new[] { new Stand(" S-1", 1L, 10L) }),
                MarketHeaterStandSpan.Assign(Pallets, okHeaters, new[] { new Stand("S-1 ", 1L, 10L) }),
                MarketHeaterStandSpan.Assign(Pallets, okHeaters, new[] { okStands[0], okStands[0] }),
                // Invalid stand ranges
                MarketHeaterStandSpan.Assign(Pallets, okHeaters, new[] { new Stand("S-1", -1L, 100L) }),
                MarketHeaterStandSpan.Assign(Pallets, okHeaters, new[] { new Stand("S-1", 0L, 0L) }),
                MarketHeaterStandSpan.Assign(Pallets, okHeaters, new[] { new Stand("S-1", -5L, -1L) }),
                MarketHeaterStandSpan.Assign(Pallets, okHeaters, new[] { new Stand("S-1", 200L, 100L) }),
                // Invalid heater IDs and duplicates
                MarketHeaterStandSpan.Assign(Pallets, new[] { new Heater(null, 10L, 10L) }, okStands),
                MarketHeaterStandSpan.Assign(Pallets, new[] { new Heater("", 10L, 10L) }, okStands),
                MarketHeaterStandSpan.Assign(Pallets, new[] { new Heater(" H-1", 10L, 10L) }, okStands),
                MarketHeaterStandSpan.Assign(Pallets, new[] { new Heater("H-1 ", 10L, 10L) }, okStands),
                MarketHeaterStandSpan.Assign(Pallets, new[] { okHeaters[0], okHeaters[0] }, okStands),
                // Invalid heater dimensions
                MarketHeaterStandSpan.Assign(Pallets, new[] { new Heater("H-1", 0L, 10L) }, okStands),
                MarketHeaterStandSpan.Assign(Pallets, new[] { new Heater("H-1", 10L, 0L) }, okStands),
                MarketHeaterStandSpan.Assign(Pallets, new[] { new Heater("H-1", -10L, 10L) }, okStands),
                MarketHeaterStandSpan.Assign(Pallets, new[] { new Heater("H-1", 10L, -10L) }, okStands),
                // Multiplication overflow (width * depth > Int64.MaxValue)
                MarketHeaterStandSpan.Assign(Pallets, new[] { new Heater("H-OVF", long.MaxValue, 2L) }, okStands),
                // Sum overflow (each heater fits in Int64, sum exceeds Int64.MaxValue)
                MarketHeaterStandSpan.Assign(
                    Pallets,
                    new[]
                    {
                        new Heater("H-A", 3_000_000_000L, 3_000_000_000L),
                        new Heater("H-B", 3_000_000_000L, 3_000_000_000L)
                    },
                    okStands)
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
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var heaters = new[]
            {
                new Heater("H-3", 700L, 700L),
                new Heater("H-1", 400L, 400L),
                new Heater("H-2", 800L, 800L)
            };
            var stands = new[]
            {
                new Stand("S-2", 150_000L, 250_000L),
                new Stand("S-1", 100_000L, 600_000L),
                new Stand("S-3", 10_000L, 20_000L)
            };

            var heatersSnapshot = (Heater[])heaters.Clone();
            var standsSnapshot = (Stand[])stands.Clone();

            var first = MarketHeaterStandSpan.Assign(Pallets, heaters, stands);
            var second = MarketHeaterStandSpan.Assign(Pallets, heaters, stands);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(Outcome.Infeasible, first.Status);
            Assert.AreEqual(first.Output.Pairs.Count, second.Output.Pairs.Count);
            Assert.AreEqual(first.Output.Shortages.Count, second.Output.Shortages.Count);
            Assert.AreEqual(first.Output.UnusedStands.Count, second.Output.UnusedStands.Count);
            Assert.AreEqual(first.Output.TotalHeaterAreaMm2, second.Output.TotalHeaterAreaMm2);
            Assert.AreEqual(first.Output.TotalAssignedAreaMm2, second.Output.TotalAssignedAreaMm2);
            Assert.AreEqual(first.Output.TotalShortageAreaMm2, second.Output.TotalShortageAreaMm2);

            for (int i = 0; i < first.Output.Pairs.Count; i++)
            {
                Assert.AreEqual(first.Output.Pairs[i].HeaterId, second.Output.Pairs[i].HeaterId);
                Assert.AreEqual(first.Output.Pairs[i].StandId, second.Output.Pairs[i].StandId);
                Assert.AreEqual(first.Output.Pairs[i].BaseAreaMm2, second.Output.Pairs[i].BaseAreaMm2);
            }

            for (int i = 0; i < first.Output.Shortages.Count; i++)
            {
                Assert.AreEqual(first.Output.Shortages[i].HeaterId, second.Output.Shortages[i].HeaterId);
                Assert.AreEqual(first.Output.Shortages[i].Reason, second.Output.Shortages[i].Reason);
            }

            for (int i = 0; i < first.Output.UnusedStands.Count; i++)
            {
                Assert.AreEqual(first.Output.UnusedStands[i].StandId, second.Output.UnusedStands[i].StandId);
            }

            CollectionAssert.AreEqual(heatersSnapshot, heaters);
            CollectionAssert.AreEqual(standsSnapshot, stands);
        }
    }
}
