using System;
using Game.Gameplay;
using NUnit.Framework;
using Outcome = Game.Gameplay.LibraryRunSlot.Outcome;
using W = Game.Gameplay.LibraryRunSlot.Window;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE).
    public sealed class B8606Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalSlotSkipsBusyAndReportsWait()
        {
            var opening = new[]
            {
                new W("filia-popoludnie", 780, 1020),
                new W("filia-rano", 480, 720)
            };
            var busy = new[]
            {
                new W("przerwa-magazynowa", 580, 620),
                new W("rozladunek-prasy", 500, 560)
            };

            var result = LibraryRunSlot.Find(Pallets, 500, 45, opening, busy);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Cargo);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.IsTrue(result.Booking.HasValue);
            Assert.AreEqual("filia-rano", result.Booking.Value.WindowId);
            Assert.AreEqual(620L, result.Booking.Value.StartMinute);
            Assert.AreEqual(665L, result.Booking.Value.EndMinute);
            Assert.AreEqual(120L, result.Booking.Value.WaitMinutes);
            Assert.IsNull(result.Reason);
        }

        [Test]
        public void BoundaryUnloadEndsAtBusyBlockStart()
        {
            var opening = new[] { new W("filia-rano", 480, 720) };
            var busy = new[] { new W("rezerwacja-2", 545, 600) };

            var result = LibraryRunSlot.Find(Pallets, 500, 45, opening, busy);

            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.IsTrue(result.Booking.HasValue);
            Assert.AreEqual("filia-rano", result.Booking.Value.WindowId);
            Assert.AreEqual(500L, result.Booking.Value.StartMinute);
            Assert.AreEqual(545L, result.Booking.Value.EndMinute);
            Assert.AreEqual(0L, result.Booking.Value.WaitMinutes);
        }

        [Test]
        public void BoundaryUnloadEndsAtWindowCloseAfterWaitingForOpening()
        {
            var opening = new[] { new W("filia-rano", 480, 525) };

            var result = LibraryRunSlot.Find(Pallets, 450, 45, opening, Array.Empty<W>());

            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.IsTrue(result.Booking.HasValue);
            Assert.AreEqual(480L, result.Booking.Value.StartMinute);
            Assert.AreEqual(525L, result.Booking.Value.EndMinute);
            Assert.AreEqual(30L, result.Booking.Value.WaitMinutes);
        }

        [Test]
        public void AdjacentAndOverlappingWindowsUseOrdinalTieBreak()
        {
            var adjacent = new[]
            {
                new W("rano-b", 510, 560),
                new W("rano-a", 480, 510)
            };

            var spanResult = LibraryRunSlot.Find(Pallets, 490, 40, adjacent, Array.Empty<W>());
            Assert.AreEqual(Outcome.Scheduled, spanResult.Status);
            Assert.AreEqual("rano-a", spanResult.Booking.Value.WindowId);
            Assert.AreEqual(490L, spanResult.Booking.Value.StartMinute);
            Assert.AreEqual(530L, spanResult.Booking.Value.EndMinute);
            Assert.AreEqual(0L, spanResult.Booking.Value.WaitMinutes);

            var overlapping = new[]
            {
                new W("filia-z", 480, 600),
                new W("filia-a", 480, 600)
            };

            var tieResult = LibraryRunSlot.Find(Pallets, 480, 30, overlapping, Array.Empty<W>());
            Assert.AreEqual(Outcome.Scheduled, tieResult.Status);
            Assert.AreEqual("filia-a", tieResult.Booking.Value.WindowId);
            Assert.AreEqual(480L, tieResult.Booking.Value.StartMinute);
            Assert.AreEqual(510L, tieResult.Booking.Value.EndMinute);
        }

        [Test]
        public void BusyBlocksMergingAndSpanningBreakAdvanceToNextWindow()
        {
            var opening = new[]
            {
                new W("rano", 480, 720),
                new W("popoludnie", 780, 1020)
            };
            var busy = new[]
            {
                new W("remont-rampy", 500, 840),
                new W("dostawa-czasopism", 820, 860)
            };

            var result = LibraryRunSlot.Find(Pallets, 480, 30, opening, busy);

            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual("popoludnie", result.Booking.Value.WindowId);
            Assert.AreEqual(860L, result.Booking.Value.StartMinute);
            Assert.AreEqual(890L, result.Booking.Value.EndMinute);
            Assert.AreEqual(380L, result.Booking.Value.WaitMinutes);
        }

        [Test]
        public void ReturnsNoSlotWhenEmptyOrGapTooShort()
        {
            var empty = LibraryRunSlot.Find(Pallets, 480, 30, Array.Empty<W>(), Array.Empty<W>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Cargo);
            Assert.AreEqual(Outcome.NoSlot, empty.Status);
            Assert.IsFalse(empty.Booking.HasValue);

            var shortGap = LibraryRunSlot.Find(
                Pallets,
                500,
                45,
                new[] { new W("rano", 480, 720) },
                new[] { new W("blok", 544, 720) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, shortGap.Cargo);
            Assert.AreEqual(Outcome.NoSlot, shortGap.Status);
            Assert.IsFalse(shortGap.Booking.HasValue);
        }

        [Test]
        public void CargoFitGatePrecedesValidation()
        {
            var unknownNull = LibraryRunSlot.Find(null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Cargo);
            Assert.AreEqual(0, unknownNull.Missing.Count);
            Assert.IsNull(unknownNull.Status);
            Assert.IsFalse(unknownNull.Booking.HasValue);

            var unknownFlag = LibraryRunSlot.Find((CargoFit.Feature)64, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Cargo);
            Assert.IsNull(unknownFlag.Status);
            Assert.IsFalse(unknownFlag.Booking.HasValue);

            var incompatible = LibraryRunSlot.Find(CargoFit.Feature.None, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Cargo);
            Assert.AreEqual(1, incompatible.Missing.Count);
            Assert.AreEqual(Pallets, incompatible.Missing[0]);
            Assert.IsNull(incompatible.Status);
            Assert.IsFalse(incompatible.Booking.HasValue);

            var extraFeature = LibraryRunSlot.Find(
                Pallets | CargoFit.Feature.Refrigeration,
                480,
                20,
                new[] { new W("rano", 480, 520) },
                Array.Empty<W>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, extraFeature.Cargo);
            Assert.AreEqual(Outcome.Scheduled, extraFeature.Status);
        }

        [Test]
        public void RejectsInvalidDataSeparatelyFromNoSlot()
        {
            var validOpen = new[] { new W("rano", 480, 720) };
            var emptyBusy = Array.Empty<W>();

            AssertInvalid(LibraryRunSlot.Find(Pallets, -1, 30, validOpen, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 0, validOpen, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, -10, validOpen, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, long.MaxValue - 5, 10, validOpen, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 30, null, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 30, validOpen, null));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 30, new[] { new W("", 480, 600) }, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 30, new[] { new W(" rano", 480, 600) }, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 30, new[] { new W("ra\tno", 480, 600) }, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 30, new[] { new W("rano", 480, 600), new W("rano", 600, 720) }, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 30, validOpen, new[] { new W("rano", 500, 520) }));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 30, new[] { new W("rano", -1, 600) }, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 30, new[] { new W("rano", 600, 600) }, emptyBusy));
            AssertInvalid(LibraryRunSlot.Find(Pallets, 480, 30, validOpen, new[] { new W("blok", 550, 540) }));
        }

        [Test]
        public void HandlesMaxInt64BoundariesWithoutOverflow()
        {
            var open = new[] { new W("ciagle", 0, long.MaxValue) };
            var busy = new[] { new W("koniec", long.MaxValue - 10, long.MaxValue) };

            var fits = LibraryRunSlot.Find(Pallets, long.MaxValue - 20, 10, open, busy);
            Assert.AreEqual(Outcome.Scheduled, fits.Status);
            Assert.AreEqual(long.MaxValue - 20, fits.Booking.Value.StartMinute);
            Assert.AreEqual(long.MaxValue - 10, fits.Booking.Value.EndMinute);
            Assert.AreEqual(0L, fits.Booking.Value.WaitMinutes);

            var noFit = LibraryRunSlot.Find(Pallets, long.MaxValue - 15, 10, open, busy);
            Assert.AreEqual(Outcome.NoSlot, noFit.Status);
            Assert.IsFalse(noFit.Booking.HasValue);
        }

        [Test]
        public void RepeatCallsAreDeterministicAndDoNotMutateInputs()
        {
            var open = new[] { new W("popoludnie", 780, 1020), new W("rano", 480, 720) };
            var busy = new[] { new W("b2", 580, 620), new W("b1", 500, 560) };
            var openCopy = (W[])open.Clone();
            var busyCopy = (W[])busy.Clone();

            var first = LibraryRunSlot.Find(Pallets, 500, 45, open, busy);
            var second = LibraryRunSlot.Find(Pallets, 500, 45, open, busy);

            Assert.AreEqual(first.Cargo, second.Cargo);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Booking, second.Booking);
            Assert.AreEqual(openCopy, open);
            Assert.AreEqual(busyCopy, busy);
        }

        private static void AssertInvalid(LibraryRunSlot.Result result)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Cargo);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsFalse(result.Booking.HasValue);
            Assert.IsFalse(string.IsNullOrEmpty(result.Reason));
        }
    }
}
