using System;
using Game.Gameplay;
using NUnit.Framework;
using Dock = Game.Gameplay.HandballDockWindow.Dock;
using Reservation = Game.Gameplay.HandballDockWindow.Reservation;
using Status = Game.Gameplay.HandballDockWindow.Status;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie handball tournament dock schedule (WORKING_VALUE).
    // Continuous integer simulation minutes, half-open intervals [from, to).
    public sealed class B10109Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalScenarioPicksEarliestGapAndResolvesOrdinalTie()
        {
            var docks = new[]
            {
                new Dock("H-2", 420, 900),   // 07:00 - 15:00
                new Dock("H-10", 450, 900),  // 07:30 - 15:00 (sorts before "H-2" by ordinal)
                new Dock("H-a", 420, 900)    // sorts after "H-2" by ordinal
            };
            var reservations = new[]
            {
                // H-2: earlier booking [400, 460), then nested overlap [460, 520) and [470, 500) -> free at 520
                new Reservation("R-1", "H-2", 400, 460),
                new Reservation("R-2", "H-2", 460, 520),
                new Reservation("R-3", "H-2", 470, 500),
                // H-10: busy [480, 520) -> free at 520 (ties with H-2, wins by ordinal "H-10" < "H-2")
                new Reservation("R-4", "H-10", 480, 520),
                // H-a: busy [480, 520) -> free at 520 (loses to "H-10" and "H-2" by ordinal)
                new Reservation("R-5", "H-a", 480, 520),
                // Booking after close on H-10 does not block [520, 555)
                new Reservation("R-6", "H-10", 920, 960)
            };

            var result = HandballDockWindow.Find(Pallets, arrivalMinute: 480, serviceMinutes: 35, docks, reservations);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Scheduled, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.IsTrue(result.Best.HasValue);
            Assert.AreEqual("H-10", result.Best.Value.DockId);
            Assert.AreEqual(520L, result.Best.Value.StartMinute);
            Assert.AreEqual(555L, result.Best.Value.EndMinute);
            Assert.AreEqual(40L, result.Best.Value.WaitMinutes);

            // When H-10 has an extra booking until 530, H-2 wins at 520 (beats H-a by ordinal).
            var reservationsNoH10Tie = new[]
            {
                new Reservation("R-1", "H-2", 400, 460),
                new Reservation("R-2", "H-2", 460, 520),
                new Reservation("R-3", "H-2", 470, 500),
                new Reservation("R-4", "H-10", 480, 530),
                new Reservation("R-5", "H-a", 480, 520)
            };
            var second = HandballDockWindow.Find(Pallets, 480, 35, docks, reservationsNoH10Tie);
            Assert.AreEqual(Status.Scheduled, second.State);
            Assert.AreEqual("H-2", second.Best.Value.DockId);
            Assert.AreEqual(520L, second.Best.Value.StartMinute);
            Assert.AreEqual(555L, second.Best.Value.EndMinute);
            Assert.AreEqual(40L, second.Best.Value.WaitMinutes);
        }

        [Test]
        public void BoundaryServiceEndsExactlyAtReservationStart()
        {
            var docks = new[] { new Dock("H-1", 480, 660) };
            var reservations = new[]
            {
                // [525, 570) leaves exact 45-minute gap [480, 525)
                new Reservation("R-exact", "H-1", 525, 570)
            };

            // Arrival 480, service 45 -> finishes at 525, touching reservation start (allowed).
            var exact = HandballDockWindow.Find(Pallets, 480, 45, docks, reservations);
            Assert.AreEqual(CargoFit.Verdict.Compatible, exact.Verdict);
            Assert.AreEqual(Status.Scheduled, exact.State);
            Assert.IsTrue(exact.HasResult);
            Assert.AreEqual("H-1", exact.Best.Value.DockId);
            Assert.AreEqual(480L, exact.Best.Value.StartMinute);
            Assert.AreEqual(525L, exact.Best.Value.EndMinute);
            Assert.AreEqual(0L, exact.Best.Value.WaitMinutes);

            // Arrival 481 (1 min later) cannot finish before 525 -> shifts after reservation to [570, 615).
            var lateByOne = HandballDockWindow.Find(Pallets, 481, 45, docks, reservations);
            Assert.AreEqual(Status.Scheduled, lateByOne.State);
            Assert.IsTrue(lateByOne.HasResult);
            Assert.AreEqual(570L, lateByOne.Best.Value.StartMinute);
            Assert.AreEqual(615L, lateByOne.Best.Value.EndMinute);
            Assert.AreEqual(89L, lateByOne.Best.Value.WaitMinutes);

            // Arrival before dock opening waits until OpenMinute and ends exactly at reservation start.
            var early = HandballDockWindow.Find(Pallets, 460, 45, docks, reservations);
            Assert.AreEqual(Status.Scheduled, early.State);
            Assert.AreEqual(480L, early.Best.Value.StartMinute);
            Assert.AreEqual(525L, early.Best.Value.EndMinute);
            Assert.AreEqual(20L, early.Best.Value.WaitMinutes);

            // Service ending exactly at CloseMinute is also allowed.
            var atClose = HandballDockWindow.Find(Pallets, 615, 45, docks, reservations);
            Assert.AreEqual(Status.Scheduled, atClose.State);
            Assert.AreEqual(615L, atClose.Best.Value.StartMinute);
            Assert.AreEqual(660L, atClose.Best.Value.EndMinute);
            Assert.AreEqual(0L, atClose.Best.Value.WaitMinutes);

            // Reservation starting exactly at OpenMinute forces waiting until its end.
            var opensBusy = HandballDockWindow.Find(
                Pallets, 480, 30, docks, new[] { new Reservation("R-open", "H-1", 480, 510) });
            Assert.AreEqual(Status.Scheduled, opensBusy.State);
            Assert.AreEqual(510L, opensBusy.Best.Value.StartMinute);
            Assert.AreEqual(540L, opensBusy.Best.Value.EndMinute);
            Assert.AreEqual(30L, opensBusy.Best.Value.WaitMinutes);
        }

        [Test]
        public void InfeasibleWhenNoGapFitsOrDockListEmpty()
        {
            var docks = new[] { new Dock("H-1", 480, 600) };

            // Every gap is 29 minutes for a 30-minute service.
            var tightReservations = new[]
            {
                new Reservation("R-1", "H-1", 509, 540),
                new Reservation("R-2", "H-1", 569, 571)
            };
            var noGap = HandballDockWindow.Find(Pallets, 480, 30, docks, tightReservations);
            Assert.AreEqual(CargoFit.Verdict.Compatible, noGap.Verdict);
            Assert.AreEqual(Status.Infeasible, noGap.State);
            Assert.IsFalse(noGap.HasResult);
            Assert.IsFalse(noGap.Best.HasValue);

            // Arrival leaves 29 minutes before close.
            var tooLate = HandballDockWindow.Find(Pallets, 571, 30, docks, Array.Empty<Reservation>());
            Assert.AreEqual(Status.Infeasible, tooLate.State);
            Assert.IsFalse(tooLate.HasResult);

            // Full shift covered by a single reservation.
            var fullBooked = HandballDockWindow.Find(
                Pallets, 480, 1, docks, new[] { new Reservation("R-full", "H-1", 470, 610) });
            Assert.AreEqual(Status.Infeasible, fullBooked.State);
            Assert.IsFalse(fullBooked.HasResult);

            // Empty dock list is valid data representing refusal (no available dock).
            var noDocks = HandballDockWindow.Find(Pallets, 480, 30, Array.Empty<Dock>(), Array.Empty<Reservation>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, noDocks.Verdict);
            Assert.AreEqual(Status.Infeasible, noDocks.State);
            Assert.IsFalse(noDocks.HasResult);
        }

        [Test]
        public void InvalidDataRejectsBadIdsReferencesRangesAndOverflow()
        {
            var validDocks = new[] { new Dock("H-1", 480, 600) };
            var emptyBookings = Array.Empty<Reservation>();

            // Null collections
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, null, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, null));

            // Invalid arrival / service / overflow
            AssertInvalid(HandballDockWindow.Find(Pallets, -1, 30, validDocks, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 0, validDocks, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, -10, validDocks, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, long.MaxValue - 5, 6, validDocks, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, long.MaxValue, 1, validDocks, emptyBookings));

            // Invalid dock IDs, duplicates, and ranges
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, new[] { new Dock(null, 480, 600) }, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, new[] { new Dock("", 480, 600) }, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, new[] { new Dock("  ", 480, 600) }, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, new[] { new Dock(" H-1", 480, 600) }, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, new[] { new Dock("H-1 ", 480, 600) }, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, new[] { new Dock("H-1", -1, 600) }, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, new[] { new Dock("H-1", 600, 600) }, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, new[] { new Dock("H-1", 610, 600) }, emptyBookings));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, new[] { new Dock("H-1", 480, 600), new Dock("H-1", 500, 700) }, emptyBookings));

            // Invalid reservation IDs, duplicates, references (ordinal case-sensitive), and ranges
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, new[] { new Reservation(null, "H-1", 490, 500) }));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, new[] { new Reservation(" ", "H-1", 490, 500) }));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, new[] { new Reservation("R-1 ", "H-1", 490, 500) }));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, new[] { new Reservation("R-1", "H-1", 490, 500), new Reservation("R-1", "H-1", 510, 520) }));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, new[] { new Reservation("R-1", "H-9", 490, 500) }));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, new[] { new Reservation("R-1", "h-1", 490, 500) }));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, new[] { new Reservation("R-1", " H-1", 490, 500) }));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, new[] { new Reservation("R-1", "H-1", -1, 500) }));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, new[] { new Reservation("R-1", "H-1", 500, 500) }));
            AssertInvalid(HandballDockWindow.Find(Pallets, 480, 30, validDocks, new[] { new Reservation("R-1", "H-1", 510, 500) }));
        }

        [Test]
        public void CargoFitVerdictsGateBeforeValidation()
        {
            // Unknown (null and unknown flag bit) short-circuits even with invalid arguments.
            var unknownNull = HandballDockWindow.Find(null, -10, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.IsFalse(unknownNull.State.HasValue);
            Assert.IsFalse(unknownNull.Best.HasValue);
            Assert.IsFalse(unknownNull.HasResult);

            var unknownBit = HandballDockWindow.Find((CargoFit.Feature)8, -10, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Verdict);
            Assert.IsFalse(unknownBit.State.HasValue);
            Assert.IsFalse(unknownBit.Best.HasValue);
            Assert.IsFalse(unknownBit.HasResult);

            // Incompatible (None, Refrigeration, LooseBulk) short-circuits even with invalid arguments.
            foreach (var badFeature in new[] { CargoFit.Feature.None, CargoFit.Feature.Refrigeration, CargoFit.Feature.LooseBulk })
            {
                var incompatible = HandballDockWindow.Find(badFeature, -5, -1, null, null);
                Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
                Assert.IsFalse(incompatible.State.HasValue);
                Assert.IsFalse(incompatible.Best.HasValue);
                Assert.IsFalse(incompatible.HasResult);
            }

            // Compatible (exact Pallets and superset Pallets | Refrigeration) proceeds normally.
            var docks = new[] { new Dock("H-1", 480, 600) };
            var exactCompatible = HandballDockWindow.Find(Pallets, 480, 20, docks, Array.Empty<Reservation>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, exactCompatible.Verdict);
            Assert.AreEqual(Status.Scheduled, exactCompatible.State);
            Assert.IsTrue(exactCompatible.HasResult);
            Assert.AreEqual(500L, exactCompatible.Best.Value.EndMinute);

            var supersetCompatible = HandballDockWindow.Find(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                480, 20, docks, Array.Empty<Reservation>());
            Assert.AreEqual(exactCompatible, supersetCompatible);
        }

        [Test]
        public void ExtremeValuesNearLongMaxStayOverflowFree()
        {
            long open = long.MaxValue - 100;
            long close = long.MaxValue;
            var docks = new[] { new Dock("H-max", open, close) };
            var reservations = new[]
            {
                new Reservation("R-tail", "H-max", long.MaxValue - 70, long.MaxValue)
            };

            // Ends exactly at reservation start near long.MaxValue.
            var fitsBefore = HandballDockWindow.Find(Pallets, open, 30, docks, reservations);
            Assert.AreEqual(Status.Scheduled, fitsBefore.State);
            Assert.IsTrue(fitsBefore.HasResult);
            Assert.AreEqual(open, fitsBefore.Best.Value.StartMinute);
            Assert.AreEqual(long.MaxValue - 70, fitsBefore.Best.Value.EndMinute);
            Assert.AreEqual(0L, fitsBefore.Best.Value.WaitMinutes);

            // Ends exactly at long.MaxValue when unreserved.
            var fitsAtMax = HandballDockWindow.Find(Pallets, long.MaxValue - 30, 30, docks, Array.Empty<Reservation>());
            Assert.AreEqual(Status.Scheduled, fitsAtMax.State);
            Assert.AreEqual(long.MaxValue - 30, fitsAtMax.Best.Value.StartMinute);
            Assert.AreEqual(long.MaxValue, fitsAtMax.Best.Value.EndMinute);
            Assert.AreEqual(0L, fitsAtMax.Best.Value.WaitMinutes);

            // Too short before long.MaxValue is infeasible (not InvalidData / overflow).
            var tooShort = HandballDockWindow.Find(Pallets, long.MaxValue - 29, 29, docks, reservations);
            Assert.AreEqual(Status.Infeasible, tooShort.State);
            Assert.IsFalse(tooShort.HasResult);
        }

        [Test]
        public void RepeatabilityAndInputImmutability()
        {
            var docks = new[]
            {
                new Dock("H-b", 480, 720),
                new Dock("H-a", 480, 720),
                new Dock("H-c", 500, 720)
            };
            var reservations = new[]
            {
                new Reservation("R-3", "H-a", 480, 510),
                new Reservation("R-1", "H-b", 480, 510),
                new Reservation("R-2", "H-b", 480, 540),
                new Reservation("R-4", "H-a", 500, 520)
            };

            var docksReversed = new[] { docks[2], docks[1], docks[0] };
            var reservationsReversed = new[] { reservations[3], reservations[2], reservations[1], reservations[0] };

            var first = HandballDockWindow.Find(Pallets, 480, 30, docks, reservations);
            var second = HandballDockWindow.Find(Pallets, 480, 30, docks, reservations);
            var reordered = HandballDockWindow.Find(Pallets, 480, 30, docksReversed, reservationsReversed);

            Assert.AreEqual(Status.Scheduled, first.State);
            Assert.AreEqual("H-c", first.Best.Value.DockId);
            Assert.AreEqual(500L, first.Best.Value.StartMinute);
            Assert.AreEqual(530L, first.Best.Value.EndMinute);
            Assert.AreEqual(20L, first.Best.Value.WaitMinutes);
            Assert.AreEqual(first, second);
            Assert.AreEqual(first, reordered);

            // Confirm input arrays were not reordered or mutated.
            Assert.AreEqual("H-b", docks[0].Id);
            Assert.AreEqual("H-a", docks[1].Id);
            Assert.AreEqual("H-c", docks[2].Id);
            Assert.AreEqual("R-3", reservations[0].Id);
            Assert.AreEqual("R-1", reservations[1].Id);
            Assert.AreEqual("R-2", reservations[2].Id);
            Assert.AreEqual("R-4", reservations[3].Id);
        }

        private static void AssertInvalid(HandballDockWindow.Result result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsFalse(result.Best.HasValue);
            Assert.IsFalse(result.HasResult);
        }
    }
}
