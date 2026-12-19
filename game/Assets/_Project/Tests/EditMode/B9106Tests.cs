using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using Bay = Game.Gameplay.EventHireBay.Bay;
using HireBay = Game.Gameplay.EventHireBay;
using Reservation = Game.Gameplay.EventHireBay.Reservation;
using Window = Game.Gameplay.EventHireBay.Window;

namespace Game.Tests.EditMode
{
    // B-9106: fictional Podlasie event-hire bay scheduling tests.
    // All minute values are WORKING_VALUE on a continuous simulation axis [start, end).
    public sealed class B9106Tests
    {
        [Test]
        public void SchedulesTypicalScenarioAndMergesBusyIntervals()
        {
            var bays = new[]
            {
                new Bay("R-B", new Window(480, 960)),
                new Bay("R-A", new Window(480, 960)),
                new Bay("R-C", new Window(500, 900))
            };

            var reservations = new[]
            {
                new Reservation("RES-1", "R-B", new Window(630, 700)),
                new Reservation("RES-2", "R-B", new Window(480, 510)),
                new Reservation("RES-3", "R-B", new Window(600, 660)),
                new Reservation("RES-4", "R-B", new Window(510, 540)),
                new Reservation("RES-5", "R-A", new Window(520, 580)),
                new Reservation("RES-6", "R-A", new Window(450, 520)),
                new Reservation("RES-7", "R-C", new Window(500, 530)),
                new Reservation("RES-8", "R-C", new Window(560, 600))
            };

            var result = HireBay.FindBestBay(470, 45, bays, reservations);

            Assert.AreEqual(HireBay.Outcome.Scheduled, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsTrue(result.Best.HasValue);

            var best = result.Best.Value;
            Assert.AreEqual("R-B", best.BayId);
            Assert.AreEqual(540L, best.UnloadWindow.StartMinute);
            Assert.AreEqual(585L, best.UnloadWindow.EndMinute);
            Assert.AreEqual(45L, best.UnloadWindow.DurationMinutes);
            Assert.AreEqual(70L, best.WaitMinutes);
            Assert.AreEqual(2, best.MergedBusyIntervals.Count);
            Assert.AreEqual(480L, best.MergedBusyIntervals[0].StartMinute);
            Assert.AreEqual(540L, best.MergedBusyIntervals[0].EndMinute);
            Assert.AreEqual(600L, best.MergedBusyIntervals[1].StartMinute);
            Assert.AreEqual(700L, best.MergedBusyIntervals[1].EndMinute);

            Assert.AreEqual(3, result.Bays.Count);
            Assert.AreEqual("R-A", result.Bays[0].BayId);
            Assert.AreEqual(1, result.Bays[0].MergedBusyIntervals.Count);
            Assert.AreEqual(450L, result.Bays[0].MergedBusyIntervals[0].StartMinute);
            Assert.AreEqual(580L, result.Bays[0].MergedBusyIntervals[0].EndMinute);
            Assert.AreEqual(580L, result.Bays[0].EarliestUnload.Value.StartMinute);
            Assert.AreEqual(625L, result.Bays[0].EarliestUnload.Value.EndMinute);

            Assert.AreEqual("R-B", result.Bays[1].BayId);
            Assert.AreEqual(540L, result.Bays[1].EarliestUnload.Value.StartMinute);

            Assert.AreEqual("R-C", result.Bays[2].BayId);
            Assert.AreEqual(2, result.Bays[2].MergedBusyIntervals.Count);
            Assert.AreEqual(600L, result.Bays[2].EarliestUnload.Value.StartMinute);
            Assert.AreEqual(645L, result.Bays[2].EarliestUnload.Value.EndMinute);
        }

        [Test]
        public void FitsUnloadEndingExactlyAtReservationStart()
        {
            var bays = new[] { new Bay("R-1", new Window(480, 960)) };
            var reservations = new[] { new Reservation("RES-1", "R-1", new Window(540, 600)) };

            var exact = HireBay.FindBestBay(480, 60, bays, reservations);
            Assert.AreEqual(HireBay.Outcome.Scheduled, exact.Status);
            Assert.AreEqual("R-1", exact.Best.Value.BayId);
            Assert.AreEqual(480L, exact.Best.Value.UnloadWindow.StartMinute);
            Assert.AreEqual(540L, exact.Best.Value.UnloadWindow.EndMinute);
            Assert.AreEqual(0L, exact.Best.Value.WaitMinutes);

            var oneMinuteTooLong = HireBay.FindBestBay(480, 61, bays, reservations);
            Assert.AreEqual(HireBay.Outcome.Scheduled, oneMinuteTooLong.Status);
            Assert.AreEqual(600L, oneMinuteTooLong.Best.Value.UnloadWindow.StartMinute);
            Assert.AreEqual(661L, oneMinuteTooLong.Best.Value.UnloadWindow.EndMinute);
            Assert.AreEqual(120L, oneMinuteTooLong.Best.Value.WaitMinutes);

            // Reservation ending at arrival and unload ending at working-hours close both fit.
            var closingRes = new[]
            {
                new Reservation("RES-A", "R-1", new Window(450, 480)),
                new Reservation("RES-B", "R-1", new Window(480, 900))
            };
            var atClose = HireBay.FindBestBay(480, 60, bays, closingRes);
            Assert.AreEqual(HireBay.Outcome.Scheduled, atClose.Status);
            Assert.AreEqual(900L, atClose.Best.Value.UnloadWindow.StartMinute);
            Assert.AreEqual(960L, atClose.Best.Value.UnloadWindow.EndMinute);
        }

        [Test]
        public void BreaksTiesByOrdinalBayId()
        {
            var bays = new[]
            {
                new Bay("r-1", new Window(480, 720)),
                new Bay("R-2", new Window(480, 720)),
                new Bay("R-10", new Window(480, 720)),
                new Bay("R-01", new Window(480, 720))
            };
            var reservations = new[]
            {
                new Reservation("RES-1", "r-1", new Window(480, 500)),
                new Reservation("RES-2", "R-2", new Window(480, 500)),
                new Reservation("RES-3", "R-10", new Window(480, 500)),
                new Reservation("RES-4", "R-01", new Window(480, 500))
            };

            var result = HireBay.FindBestBay(480, 30, bays, reservations);
            Assert.AreEqual(HireBay.Outcome.Scheduled, result.Status);
            Assert.AreEqual("R-01", result.Best.Value.BayId);
            Assert.AreEqual(500L, result.Best.Value.UnloadWindow.StartMinute);
            Assert.AreEqual(530L, result.Best.Value.UnloadWindow.EndMinute);
            Assert.AreEqual("R-01", result.Bays[0].BayId);
            Assert.AreEqual("R-10", result.Bays[1].BayId);
            Assert.AreEqual("R-2", result.Bays[2].BayId);
            Assert.AreEqual("r-1", result.Bays[3].BayId);
        }

        [Test]
        public void ReturnsNoBayAvailableSeparatelyFromInvalidData()
        {
            var empty = HireBay.FindBestBay(480, 30, Array.Empty<Bay>(), Array.Empty<Reservation>());
            Assert.AreEqual(HireBay.Outcome.NoBayAvailable, empty.Status);
            Assert.IsFalse(empty.Best.HasValue);
            Assert.IsNull(empty.Error);
            Assert.AreEqual(0, empty.Bays.Count);

            var bays = new[]
            {
                new Bay("R-1", new Window(480, 600)),
                new Bay("R-2", new Window(480, 600))
            };
            var reservations = new[]
            {
                new Reservation("RES-1", "R-1", new Window(480, 571)),
                new Reservation("RES-2", "R-2", new Window(480, 620))
            };

            var tooShort = HireBay.FindBestBay(480, 30, bays, reservations);
            Assert.AreEqual(HireBay.Outcome.NoBayAvailable, tooShort.Status);
            Assert.IsFalse(tooShort.Best.HasValue);
            Assert.IsNull(tooShort.Error);
            Assert.AreEqual(2, tooShort.Bays.Count);
            Assert.IsFalse(tooShort.Bays[0].EarliestUnload.HasValue);
            Assert.IsFalse(tooShort.Bays[1].EarliestUnload.HasValue);

            var atClosing = HireBay.FindBestBay(600, 1, bays, Array.Empty<Reservation>());
            Assert.AreEqual(HireBay.Outcome.NoBayAvailable, atClosing.Status);

            var afterClosing = HireBay.FindBestBay(650, 1, bays, Array.Empty<Reservation>());
            Assert.AreEqual(HireBay.Outcome.NoBayAvailable, afterClosing.Status);
        }

        [Test]
        public void RejectsInvalidRangesReferencesDuplicatesAndNulls()
        {
            var validBays = new[] { new Bay("R-1", new Window(480, 960)) };
            var validRes = new[] { new Reservation("RES-1", "R-1", new Window(500, 520)) };

            AssertInvalid(HireBay.FindBestBay(-1, 30, validBays, validRes));
            AssertInvalid(HireBay.FindBestBay(480, 0, validBays, validRes));
            AssertInvalid(HireBay.FindBestBay(480, -15, validBays, validRes));
            AssertInvalid(HireBay.FindBestBay(480, 30, null, validRes));
            AssertInvalid(HireBay.FindBestBay(480, 30, validBays, null));

            AssertInvalid(HireBay.FindBestBay(480, 30, new[] { new Bay(null, new Window(480, 600)) }, Array.Empty<Reservation>()));
            AssertInvalid(HireBay.FindBestBay(480, 30, new[] { new Bay("  ", new Window(480, 600)) }, Array.Empty<Reservation>()));
            AssertInvalid(HireBay.FindBestBay(480, 30, new[] { new Bay("R-1", new Window(-1, 600)) }, Array.Empty<Reservation>()));
            AssertInvalid(HireBay.FindBestBay(480, 30, new[] { new Bay("R-1", new Window(600, 600)) }, Array.Empty<Reservation>()));
            AssertInvalid(HireBay.FindBestBay(480, 30, new[] { new Bay("R-1", new Window(601, 600)) }, Array.Empty<Reservation>()));
            AssertInvalid(HireBay.FindBestBay(480, 30, new[] { new Bay("R-1", new Window(480, 600)), new Bay("R-1", new Window(500, 700)) }, Array.Empty<Reservation>()));

            AssertInvalid(HireBay.FindBestBay(480, 30, validBays, new[] { new Reservation(" ", "R-1", new Window(500, 520)) }));
            AssertInvalid(HireBay.FindBestBay(480, 30, validBays, new[] { new Reservation("RES-1", " ", new Window(500, 520)) }));
            AssertInvalid(HireBay.FindBestBay(480, 30, validBays, new[] { new Reservation("RES-1", "R-1", new Window(500, 520)), new Reservation("RES-1", "R-1", new Window(600, 620)) }));
            AssertInvalid(HireBay.FindBestBay(480, 30, validBays, new[] { new Reservation("RES-1", "r-1", new Window(500, 520)) }));
            AssertInvalid(HireBay.FindBestBay(480, 30, Array.Empty<Bay>(), validRes));
            AssertInvalid(HireBay.FindBestBay(480, 30, validBays, new[] { new Reservation("RES-1", "R-1", new Window(-5, 10)) }));
            AssertInvalid(HireBay.FindBestBay(480, 30, validBays, new[] { new Reservation("RES-1", "R-1", new Window(500, 500)) }));
            AssertInvalid(HireBay.FindBestBay(480, 30, validBays, new[] { new Reservation("RES-1", "R-1", new Window(520, 500)) }));

            // Invalid reservation on second bay must fail even when first bay is wide open.
            var twoBays = new[]
            {
                new Bay("R-1", new Window(480, 960)),
                new Bay("R-2", new Window(480, 960))
            };
            AssertInvalid(HireBay.FindBestBay(480, 30, twoBays, new[] { new Reservation("BAD", "R-2", new Window(600, 550)) }));
        }

        [Test]
        public void HandlesLargeMinutesNearLongMaxValueWithoutOverflow()
        {
            var nearMaxBay = new[] { new Bay("R-MAX", new Window(long.MaxValue - 10, long.MaxValue)) };

            var fits = HireBay.FindBestBay(long.MaxValue - 10, 10, nearMaxBay, Array.Empty<Reservation>());
            Assert.AreEqual(HireBay.Outcome.Scheduled, fits.Status);
            Assert.AreEqual(long.MaxValue - 10, fits.Best.Value.UnloadWindow.StartMinute);
            Assert.AreEqual(long.MaxValue, fits.Best.Value.UnloadWindow.EndMinute);
            Assert.AreEqual(0L, fits.Best.Value.WaitMinutes);

            var tooLong = HireBay.FindBestBay(long.MaxValue - 10, 11, nearMaxBay, Array.Empty<Reservation>());
            Assert.AreEqual(HireBay.Outcome.NoBayAvailable, tooLong.Status);

            var fullAxisBay = new[] { new Bay("R-FULL", new Window(0, long.MaxValue)) };
            var hugeUnload = HireBay.FindBestBay(long.MaxValue - 5, long.MaxValue, fullAxisBay, Array.Empty<Reservation>());
            Assert.AreEqual(HireBay.Outcome.NoBayAvailable, hugeUnload.Status);

            var hugeGap = HireBay.FindBestBay(
                0,
                long.MaxValue - 5,
                fullAxisBay,
                new[] { new Reservation("END", "R-FULL", new Window(long.MaxValue - 5, long.MaxValue)) });
            Assert.AreEqual(HireBay.Outcome.Scheduled, hugeGap.Status);
            Assert.AreEqual(0L, hugeGap.Best.Value.UnloadWindow.StartMinute);
            Assert.AreEqual(long.MaxValue - 5, hugeGap.Best.Value.UnloadWindow.EndMinute);

            var arrivalMax = HireBay.FindBestBay(long.MaxValue, 1, fullAxisBay, Array.Empty<Reservation>());
            Assert.AreEqual(HireBay.Outcome.NoBayAvailable, arrivalMax.Status);
        }

        [Test]
        public void IsDeterministicAndDoesNotMutateInputs()
        {
            var baysA = new[]
            {
                new Bay("R-2", new Window(480, 720)),
                new Bay("R-1", new Window(480, 720))
            };
            var resA = new[]
            {
                new Reservation("Z-2", "R-1", new Window(520, 560)),
                new Reservation("Z-1", "R-1", new Window(490, 530)),
                new Reservation("Z-3", "R-2", new Window(500, 550))
            };

            var baysB = new[] { baysA[1], baysA[0] };
            var resB = new[] { resA[2], resA[0], resA[1] };

            var first = HireBay.FindBestBay(480, 40, baysA, resA);
            var second = HireBay.FindBestBay(480, 40, baysA, resA);
            var shuffled = HireBay.FindBestBay(480, 40, baysB, resB);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Best.Value.BayId, second.Best.Value.BayId);
            Assert.AreEqual(first.Best.Value.UnloadWindow.StartMinute, second.Best.Value.UnloadWindow.StartMinute);
            Assert.AreEqual(first.Best.Value.UnloadWindow.EndMinute, second.Best.Value.UnloadWindow.EndMinute);
            Assert.AreEqual(first.Status, shuffled.Status);
            Assert.AreEqual(first.Best.Value.BayId, shuffled.Best.Value.BayId);
            Assert.AreEqual(first.Best.Value.UnloadWindow.StartMinute, shuffled.Best.Value.UnloadWindow.StartMinute);
            Assert.AreEqual(first.Best.Value.UnloadWindow.EndMinute, shuffled.Best.Value.UnloadWindow.EndMinute);
            Assert.AreEqual(first.Best.Value.WaitMinutes, shuffled.Best.Value.WaitMinutes);

            Assert.AreEqual("R-2", baysA[0].Id);
            Assert.AreEqual("R-1", baysA[1].Id);
            Assert.AreEqual("Z-2", resA[0].Id);
            Assert.AreEqual("Z-1", resA[1].Id);
            Assert.AreEqual("Z-3", resA[2].Id);

            Assert.Throws<NotSupportedException>(() => ((IList<HireBay.BayEvaluation>)first.Bays).Clear());
            Assert.Throws<NotSupportedException>(() => ((IList<Window>)first.Best.Value.MergedBusyIntervals).Clear());
        }

        private static void AssertInvalid(HireBay.ScheduleResult result)
        {
            Assert.AreEqual(HireBay.Outcome.InvalidData, result.Status);
            Assert.IsFalse(result.Best.HasValue);
            Assert.AreEqual(0, result.Bays.Count);
            Assert.IsNotNull(result.Error);
        }
    }
}
