using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Dock = Game.Gameplay.MarketDockSlot.Dock;
using Outcome = Game.Gameplay.MarketDockSlot.Outcome;
using Reservation = Game.Gameplay.MarketDockSlot.Reservation;
using Window = Game.Gameplay.MarketDockSlot.Window;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie Christmas-market pallet dock hours and reservations in continuous simulation minutes (WORKING_VALUE).
    public sealed class B10309Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalScenarioSelectsDockWithShortestWait()
        {
            var docks = new[]
            {
                new Dock("RAMPA-RYNEK-2", new[] { new Window(480L, 600L), new Window(630L, 780L) }),
                new Dock("RAMPA-RYNEK-1", new[] { new Window(480L, 720L) }),
                new Dock("RAMPA-BOK-3", new[] { new Window(520L, 720L) })
            };
            var reservations = new[]
            {
                new Reservation("rez-01", "RAMPA-RYNEK-1", new Window(490L, 540L)),
                new Reservation("rez-02", "RAMPA-RYNEK-1", new Window(560L, 620L)),
                new Reservation("rez-03", "RAMPA-RYNEK-2", new Window(480L, 535L)),
                new Reservation("rez-04", "RAMPA-RYNEK-2", new Window(565L, 595L)),
                new Reservation("rez-05", "RAMPA-BOK-3", new Window(520L, 550L))
            };

            // Arrival 500, service 30:
            // RAMPA-RYNEK-1: [500,540) blocked -> [540,560) only 20 min -> next [620,650), wait 120.
            // RAMPA-RYNEK-2: [480,535) blocked -> [535,565) exactly 30 min, wait 35.
            // RAMPA-BOK-3: opens 520, blocked [520,550) -> [550,580), wait 50.
            var result = MarketDockSlot.Find(Pallets, 500L, 30L, docks, reservations);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Assigned, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Chosen);
            Assert.AreEqual("RAMPA-RYNEK-2", result.Chosen.DockId);
            Assert.AreEqual(535L, result.Chosen.StartMinute);
            Assert.AreEqual(565L, result.Chosen.EndMinute);
            Assert.AreEqual(35L, result.Chosen.WaitMinutes);
            Assert.AreEqual(new Window(535L, 565L), result.Chosen.Slot);
        }

        [Test]
        public void BoundaryServiceEndingExactlyAtReservationStartIsAllowed()
        {
            var docks = new[]
            {
                new Dock("RAMPA-ZACHOD", new[] { new Window(480L, 660L) })
            };
            var reservations = new[]
            {
                new Reservation("rez-start", "RAMPA-ZACHOD", new Window(530L, 590L))
            };

            // Service [500, 530) touches reservation [530, 590) with zero gap and zero wait.
            var exactTouch = MarketDockSlot.Find(Pallets, 500L, 30L, docks, reservations);
            Assert.AreEqual(Outcome.Assigned, exactTouch.Status);
            Assert.AreEqual("RAMPA-ZACHOD", exactTouch.Chosen.DockId);
            Assert.AreEqual(500L, exactTouch.Chosen.StartMinute);
            Assert.AreEqual(530L, exactTouch.Chosen.EndMinute);
            Assert.AreEqual(0L, exactTouch.Chosen.WaitMinutes);

            // One minute longer (31 min) no longer fits before 530, so it shifts to [590, 621).
            var oneMinuteLonger = MarketDockSlot.Find(Pallets, 500L, 31L, docks, reservations);
            Assert.AreEqual(Outcome.Assigned, oneMinuteLonger.Status);
            Assert.AreEqual(590L, oneMinuteLonger.Chosen.StartMinute);
            Assert.AreEqual(621L, oneMinuteLonger.Chosen.EndMinute);
            Assert.AreEqual(90L, oneMinuteLonger.Chosen.WaitMinutes);

            // Arrival exactly at reservation end [590, 620) is also permitted with zero wait.
            var afterReservation = MarketDockSlot.Find(Pallets, 590L, 30L, docks, reservations);
            Assert.AreEqual(Outcome.Assigned, afterReservation.Status);
            Assert.AreEqual(590L, afterReservation.Chosen.StartMinute);
            Assert.AreEqual(620L, afterReservation.Chosen.EndMinute);
            Assert.AreEqual(0L, afterReservation.Chosen.WaitMinutes);
        }

        [Test]
        public void OverlappingWindowsAndCrossShiftReservationsAreHandledWithoutOverflow()
        {
            var docks = new[]
            {
                new Dock("RAMPA-MOST", new[]
                {
                    new Window(100L, 160L),
                    new Window(160L, 220L),
                    new Window(260L, 380L)
                })
            };
            var reservations = new[]
            {
                // Spanning across closing time of merged [100, 220) into [260, 380).
                new Reservation("rez-bridge", "RAMPA-MOST", new Window(190L, 290L)),
                // Nested inside rez-bridge in unsorted order.
                new Reservation("rez-nested", "RAMPA-MOST", new Window(200L, 240L)),
                // Ending exactly at arrival 180.
                new Reservation("rez-prev", "RAMPA-MOST", new Window(120L, 180L))
            };

            // Merged operating hours: [100, 220) and [260, 380).
            // At arrival 180 with duration 20: [180, 190) is only 10 min; rez-bridge pushes past 290 -> [290, 310).
            var shifted = MarketDockSlot.Find(Pallets, 180L, 20L, docks, reservations);
            Assert.AreEqual(Outcome.Assigned, shifted.Status);
            Assert.AreEqual(290L, shifted.Chosen.StartMinute);
            Assert.AreEqual(310L, shifted.Chosen.EndMinute);
            Assert.AreEqual(110L, shifted.Chosen.WaitMinutes);

            // Touching merged operating-window seam (160) succeeds cleanly.
            var seam = MarketDockSlot.Find(Pallets, 145L, 30L,
                new[] { new Dock("RAMPA-STYK", new[] { new Window(100L, 160L), new Window(160L, 220L) }) },
                new Reservation[0]);
            Assert.AreEqual(Outcome.Assigned, seam.Status);
            Assert.AreEqual(145L, seam.Chosen.StartMinute);
            Assert.AreEqual(175L, seam.Chosen.EndMinute);
            Assert.AreEqual(0L, seam.Chosen.WaitMinutes);

            // Exact fit ending at long.MaxValue never overflows.
            const long maxStart = long.MaxValue - 25L;
            var nearMax = MarketDockSlot.Find(Pallets, maxStart, 25L,
                new[] { new Dock("RAMPA-MAX", new[] { new Window(0L, long.MaxValue) }) },
                new[] { new Reservation("rez-head", "RAMPA-MAX", new Window(0L, maxStart)) });
            Assert.AreEqual(Outcome.Assigned, nearMax.Status);
            Assert.AreEqual(maxStart, nearMax.Chosen.StartMinute);
            Assert.AreEqual(long.MaxValue, nearMax.Chosen.EndMinute);
            Assert.AreEqual(0L, nearMax.Chosen.WaitMinutes);

            // A reservation leaving less than duration before long.MaxValue returns Infeasible, not overflow.
            var tooLateNearMax = MarketDockSlot.Find(Pallets, 0L, 10L,
                new[] { new Dock("RAMPA-MAX", new[] { new Window(0L, long.MaxValue) }) },
                new[] { new Reservation("rez-tail", "RAMPA-MAX", new Window(0L, long.MaxValue - 9L)) });
            Assert.AreEqual(Outcome.Infeasible, tooLateNearMax.Status);
            Assert.IsNull(tooLateNearMax.Error);
            Assert.IsNull(tooLateNearMax.Chosen);
        }

        [Test]
        public void WaitTimeTiesBreakByOrdinalDockId()
        {
            var docks = new[]
            {
                new Dock("rampa-a", new[] { new Window(600L, 660L) }),
                new Dock("RAMPA-B", new[] { new Window(600L, 660L) }),
                new Dock("RAMPA-A", new[] { new Window(600L, 660L) })
            };
            var result = MarketDockSlot.Find(Pallets, 580L, 30L, docks, new Reservation[0]);

            Assert.AreEqual(Outcome.Assigned, result.Status);
            Assert.AreEqual("RAMPA-A", result.Chosen.DockId);
            Assert.AreEqual(600L, result.Chosen.StartMinute);
            Assert.AreEqual(630L, result.Chosen.EndMinute);
            Assert.AreEqual(20L, result.Chosen.WaitMinutes);

            // Uppercase 'R' (0x52) sorts before lowercase 'r' (0x72) in Ordinal comparison.
            var lowerVsUpper = MarketDockSlot.Find(Pallets, 580L, 30L,
                new[]
                {
                    new Dock("rampa-1", new[] { new Window(600L, 660L) }),
                    new Dock("RAMPA-9", new[] { new Window(600L, 660L) })
                },
                new Reservation[0]);
            Assert.AreEqual(Outcome.Assigned, lowerVsUpper.Status);
            Assert.AreEqual("RAMPA-9", lowerVsUpper.Chosen.DockId);
        }

        [Test]
        public void InfeasibleCasesAreDistinctFromInvalidData()
        {
            var noDocks = MarketDockSlot.Find(Pallets, 100L, 30L, new Dock[0], new Reservation[0]);
            Assert.AreEqual(Outcome.Infeasible, noDocks.Status);
            Assert.IsNull(noDocks.Error);
            Assert.IsNull(noDocks.Chosen);

            var closedDock = MarketDockSlot.Find(Pallets, 100L, 30L,
                new[] { new Dock("RAMPA-ZAMK", new Window[0]) },
                new Reservation[0]);
            Assert.AreEqual(Outcome.Infeasible, closedDock.Status);
            Assert.IsNull(closedDock.Error);
            Assert.IsNull(closedDock.Chosen);

            var gapsTooShort = MarketDockSlot.Find(Pallets, 100L, 30L,
                new[] { new Dock("RAMPA-1", new[] { new Window(100L, 190L) }) },
                new[]
                {
                    new Reservation("r1", "RAMPA-1", new Window(125L, 140L)),
                    new Reservation("r2", "RAMPA-1", new Window(165L, 175L))
                });
            Assert.AreEqual(Outcome.Infeasible, gapsTooShort.Status);
            Assert.IsNull(gapsTooShort.Error);
            Assert.IsNull(gapsTooShort.Chosen);

            var validDock = new[] { new Dock("RAMPA-1", new[] { new Window(100L, 200L) }) };
            var noReservations = new Reservation[0];

            AssertInvalid(MarketDockSlot.Find(Pallets, -1L, 10L, validDock, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 0L, validDock, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, -5L, validDock, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, long.MaxValue - 5L, 6L, validDock, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, null, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, validDock, null));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, new Dock[] { null }, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, new[] { new Dock("", new[] { new Window(0L, 50L) }) }, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, new[] { new Dock(" RAMPA-1", new[] { new Window(0L, 50L) }) }, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, new[] { new Dock("RAMPA\n1", new[] { new Window(0L, 50L) }) }, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L,
                new[]
                {
                    new Dock("RAMPA-1", new[] { new Window(0L, 50L) }),
                    new Dock("RAMPA-1", new[] { new Window(60L, 90L) })
                },
                noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, new[] { new Dock("RAMPA-1", null) }, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, new[] { new Dock("RAMPA-1", new[] { new Window(-1L, 50L) }) }, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, new[] { new Dock("RAMPA-1", new[] { new Window(50L, 50L) }) }, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, new[] { new Dock("RAMPA-1", new[] { new Window(60L, 50L) }) }, noReservations));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, validDock, new Reservation[] { null }));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, validDock, new[] { new Reservation(" ", "RAMPA-1", new Window(100L, 120L)) }));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, validDock, new[] { new Reservation("r1", "RAMPA-1 ", new Window(100L, 120L)) }));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, validDock, new[] { new Reservation("r1", "RAMPA-BRAK", new Window(100L, 120L)) }));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, validDock,
                new[]
                {
                    new Reservation("r1", "RAMPA-1", new Window(100L, 120L)),
                    new Reservation("r1", "RAMPA-1", new Window(130L, 140L))
                }));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, validDock, new[] { new Reservation("r1", "RAMPA-1", new Window(-5L, 10L)) }));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, validDock, new[] { new Reservation("r1", "RAMPA-1", new Window(120L, 120L)) }));
            AssertInvalid(MarketDockSlot.Find(Pallets, 100L, 10L, validDock, new[] { new Reservation("r1", "RAMPA-1", new Window(130L, 120L)) }));
        }

        [Test]
        public void CargoFitGateRunsBeforeValidationForAllThreeVerdicts()
        {
            // Unknown (null declaration or unknown flag) returns FitBlocked without validating bad inputs.
            var unknownNull = MarketDockSlot.Find(null, -10L, 0L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Error);
            Assert.IsNull(unknownNull.Chosen);

            var unknownFlag = MarketDockSlot.Find((CargoFit.Feature)16, -10L, 0L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Chosen);

            // Incompatible returns FitBlocked with missing Pallets feature without validating bad inputs.
            var incompatibleNone = MarketDockSlot.Find(CargoFit.Feature.None, -10L, 0L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.FitStatus);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleNone.MissingFeatures);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            Assert.IsNull(incompatibleNone.Error);
            Assert.IsNull(incompatibleNone.Chosen);

            var incompatibleRefrig = MarketDockSlot.Find(CargoFit.Feature.Refrigeration, -10L, 0L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRefrig.FitStatus);
            CollectionAssert.AreEqual(new[] { Pallets }, incompatibleRefrig.MissingFeatures);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleRefrig.Status);
            Assert.IsNull(incompatibleRefrig.Chosen);

            // Compatible allows superset declarations too.
            var compatible = MarketDockSlot.Find(
                Pallets | CargoFit.Feature.Refrigeration,
                0L,
                15L,
                new[] { new Dock("RAMPA-CHLOD", new[] { new Window(0L, 60L) }) },
                new Reservation[0]);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.FitStatus);
            Assert.AreEqual(0, compatible.MissingFeatures.Count);
            Assert.AreEqual(Outcome.Assigned, compatible.Status);
            Assert.AreEqual("RAMPA-CHLOD", compatible.Chosen.DockId);
            Assert.AreEqual(0L, compatible.Chosen.StartMinute);
            Assert.AreEqual(15L, compatible.Chosen.EndMinute);
            Assert.AreEqual(0L, compatible.Chosen.WaitMinutes);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var hoursA = new List<Window> { new Window(600L, 700L), new Window(480L, 540L) };
            var hoursB = new List<Window> { new Window(480L, 700L) };
            var docks = new List<Dock>
            {
                new Dock("RAMPA-B", hoursB),
                new Dock("RAMPA-A", hoursA)
            };
            var reservations = new List<Reservation>
            {
                new Reservation("r3", "RAMPA-B", new Window(510L, 560L)),
                new Reservation("r1", "RAMPA-A", new Window(480L, 505L)),
                new Reservation("r2", "RAMPA-B", new Window(480L, 505L))
            };

            var first = MarketDockSlot.Find(Pallets, 480L, 35L, docks, reservations);
            var second = MarketDockSlot.Find(Pallets, 480L, 35L, docks, reservations);

            var reversedDocks = new List<Dock> { docks[1], docks[0] };
            var reversedReservations = new List<Reservation> { reservations[2], reservations[1], reservations[0] };
            var permuted = MarketDockSlot.Find(Pallets, 480L, 35L, reversedDocks, reversedReservations);

            Assert.AreEqual(Outcome.Assigned, first.Status);
            Assert.AreEqual("RAMPA-A", first.Chosen.DockId);
            Assert.AreEqual(505L, first.Chosen.StartMinute);
            Assert.AreEqual(540L, first.Chosen.EndMinute);
            Assert.AreEqual(25L, first.Chosen.WaitMinutes);

            Assert.AreEqual(first.Chosen.DockId, second.Chosen.DockId);
            Assert.AreEqual(first.Chosen.Slot, second.Chosen.Slot);
            Assert.AreEqual(first.Chosen.WaitMinutes, second.Chosen.WaitMinutes);

            Assert.AreEqual(first.Chosen.DockId, permuted.Chosen.DockId);
            Assert.AreEqual(first.Chosen.Slot, permuted.Chosen.Slot);
            Assert.AreEqual(first.Chosen.WaitMinutes, permuted.Chosen.WaitMinutes);

            // Input lists keep original order.
            CollectionAssert.AreEqual(new[] { "RAMPA-B", "RAMPA-A" }, new[] { docks[0].Id, docks[1].Id });
            CollectionAssert.AreEqual(new[] { new Window(600L, 700L), new Window(480L, 540L) }, hoursA);
            CollectionAssert.AreEqual(new[] { "r3", "r1", "r2" }, new[] { reservations[0].Id, reservations[1].Id, reservations[2].Id });
        }

        private static void AssertInvalid(MarketDockSlot.Result result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNotNull(result.Error);
            Assert.IsNull(result.Chosen);
        }
    }
}
