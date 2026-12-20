using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Crew = Game.Gameplay.EventHireCrew;
using Error = Game.Gameplay.EventHireCrew.ErrorReason;
using Shift = Game.Gameplay.EventHireCrew.Shift;
using Status = Game.Gameplay.EventHireCrew.Status;
using Window = Game.Gameplay.EventHireCrew.Window;

namespace Game.Tests.EditMode
{
    // B-9107: fictional Podlasie event crew schedules (WORKING_VALUE, integer simulation minutes).
    public sealed class B9107Tests
    {
        [Test]
        public void TypicalScheduleMergesSamePersonAndFindsFirstWindow()
        {
            var crew = new[] { "M-01", "M-02", "M-03", "M-04" };
            var shifts = new[]
            {
                new Shift("M-01", 480, 520),
                new Shift("M-01", 500, 540), // overlaps M-01 -> single [480, 540)
                new Shift("M-02", 480, 505),
                new Shift("M-02", 505, 515), // adjacent M-02 -> single [480, 515)
                new Shift("M-03", 510, 590),
                new Shift("M-04", 550, 620)
            };

            Crew.Result result = Crew.FindFirstWindow(crew, shifts, 2, 45);

            Assert.AreEqual(Status.Found, result.Status);
            Assert.AreEqual(Error.None, result.Error);
            Assert.IsNull(result.ErrorMessage);
            Assert.AreEqual(new Window(480, 525), result.FirstWindow.Value);
            Assert.AreEqual(45L, result.FirstWindow.Value.DurationMinutes);
            Assert.AreEqual(new Window(480, 540), result.FirstQualifyingRun.Value);
            Assert.AreEqual(60L, result.FirstQualifyingRun.Value.DurationMinutes);
            Assert.AreEqual(2, result.MinPeople);
            Assert.AreEqual(45L, result.RequiredMinutes);

            Assert.AreEqual(4, result.MergedShifts.Count);
            Assert.AreEqual(new Shift("M-01", 480, 540), result.MergedShifts[0]);
            Assert.AreEqual(new Shift("M-02", 480, 515), result.MergedShifts[1]);
            Assert.AreEqual(new Shift("M-03", 510, 590), result.MergedShifts[2]);
            Assert.AreEqual(new Shift("M-04", 550, 620), result.MergedShifts[3]);

            Assert.AreEqual(6, result.Timeline.Count);
            Assert.AreEqual(480L, result.Timeline[0].StartMinute);
            Assert.AreEqual(510L, result.Timeline[0].EndMinute);
            Assert.AreEqual(2, result.Timeline[0].Headcount);
            Assert.AreEqual(new[] { "M-01", "M-02" }, result.Timeline[0].PersonIds.ToArray());
            Assert.AreEqual(3, result.Timeline[1].Headcount);
            Assert.AreEqual(new[] { "M-01", "M-02", "M-03" }, result.Timeline[1].PersonIds.ToArray());
            Assert.AreEqual(1, result.Timeline[3].Headcount);
            Assert.AreEqual(540L, result.Timeline[3].StartMinute);
            Assert.AreEqual(550L, result.Timeline[3].EndMinute);
        }

        [Test]
        public void BoundaryCrewHandoverPreservesContinuity()
        {
            // Partial swap at minute 30: headcount stays 2 -> continuous [0, 60).
            var partialSwap = Crew.FindFirstWindow(
                new[] { "M-01", "M-02", "M-03" },
                new[]
                {
                    new Shift("M-01", 0, 30),
                    new Shift("M-02", 0, 60),
                    new Shift("M-03", 30, 60)
                },
                2,
                60);

            Assert.AreEqual(Status.Found, partialSwap.Status);
            Assert.AreEqual(new Window(0, 60), partialSwap.FirstWindow.Value);
            Assert.AreEqual(new Window(0, 60), partialSwap.FirstQualifyingRun.Value);
            Assert.AreEqual(2, partialSwap.Timeline.Count);
            Assert.AreEqual(new[] { "M-01", "M-02" }, partialSwap.Timeline[0].PersonIds.ToArray());
            Assert.AreEqual(new[] { "M-02", "M-03" }, partialSwap.Timeline[1].PersonIds.ToArray());

            // Complete turnover at minute 30: headcount stays 2 -> continuous [0, 60).
            var fullTurnover = Crew.FindFirstWindow(
                new[] { "M-01", "M-02", "M-03", "M-04" },
                new[]
                {
                    new Shift("M-01", 0, 30),
                    new Shift("M-02", 0, 30),
                    new Shift("M-03", 30, 60),
                    new Shift("M-04", 30, 60)
                },
                2,
                60);

            Assert.AreEqual(Status.Found, fullTurnover.Status);
            Assert.AreEqual(new Window(0, 60), fullTurnover.FirstWindow.Value);

            // One-minute dip below minPeople breaks continuity.
            var oneMinuteDip = Crew.FindFirstWindow(
                new[] { "M-01", "M-02", "M-03" },
                new[]
                {
                    new Shift("M-01", 0, 29),
                    new Shift("M-02", 0, 60),
                    new Shift("M-03", 30, 60)
                },
                2,
                60);

            Assert.AreEqual(Status.NotFound, oneMinuteDip.Status);
            Assert.AreEqual(Error.None, oneMinuteDip.Error);
            Assert.IsNull(oneMinuteDip.FirstWindow);
            Assert.IsNull(oneMinuteDip.FirstQualifyingRun);

            // Swap while staying above minimum headcount preserves continuity.
            var aboveMinSwap = Crew.FindFirstWindow(
                new[] { "M-01", "M-02", "M-03", "M-04" },
                new[]
                {
                    new Shift("M-01", 0, 25),
                    new Shift("M-02", 0, 50),
                    new Shift("M-03", 0, 50),
                    new Shift("M-04", 25, 50)
                },
                2,
                50);

            Assert.AreEqual(Status.Found, aboveMinSwap.Status);
            Assert.AreEqual(new Window(0, 50), aboveMinSwap.FirstWindow.Value);
        }

        [Test]
        public void DuplicateAndOverlappingShiftsDoNotInflateHeadcount()
        {
            var crew = new[] { "M-01" };
            var shifts = new[]
            {
                new Shift("M-01", 0, 60),
                new Shift("M-01", 0, 60),
                new Shift("M-01", 10, 40),
                new Shift("M-01", 30, 90),
                new Shift("M-01", 90, 120)
            };

            var twoPeople = Crew.FindFirstWindow(crew, shifts, 2, 10);
            Assert.AreEqual(Status.NotFound, twoPeople.Status);
            Assert.AreEqual(Error.None, twoPeople.Error);
            Assert.IsNull(twoPeople.FirstWindow);
            Assert.AreEqual(1, twoPeople.MergedShifts.Count);
            Assert.AreEqual(new Shift("M-01", 0, 120), twoPeople.MergedShifts[0]);

            var onePerson = Crew.FindFirstWindow(crew, shifts, 1, 120);
            Assert.AreEqual(Status.Found, onePerson.Status);
            Assert.AreEqual(new Window(0, 120), onePerson.FirstWindow.Value);
        }

        [Test]
        public void SelectsFirstQualifyingRunAndHandlesValidNotFoundCases()
        {
            var crew = new[] { "M-01", "M-02" };
            var shifts = new[]
            {
                new Shift("M-01", 0, 29),
                new Shift("M-02", 0, 29),
                new Shift("M-01", 40, 85),
                new Shift("M-02", 40, 85),
                new Shift("M-01", 100, 200),
                new Shift("M-02", 100, 200)
            };

            var found = Crew.FindFirstWindow(crew, shifts, 2, 30);
            Assert.AreEqual(Status.Found, found.Status);
            Assert.AreEqual(new Window(40, 70), found.FirstWindow.Value);
            Assert.AreEqual(new Window(40, 85), found.FirstQualifyingRun.Value);

            var emptyCrew = Crew.FindFirstWindow(Array.Empty<string>(), Array.Empty<Shift>(), 1, 1);
            Assert.AreEqual(Status.NotFound, emptyCrew.Status);
            Assert.AreEqual(Error.None, emptyCrew.Error);
            Assert.IsNull(emptyCrew.FirstWindow);

            var emptyShifts = Crew.FindFirstWindow(crew, Array.Empty<Shift>(), 1, 10);
            Assert.AreEqual(Status.NotFound, emptyShifts.Status);
            Assert.AreEqual(Error.None, emptyShifts.Error);

            var rosterTooSmall = Crew.FindFirstWindow(crew, shifts, 3, 10);
            Assert.AreEqual(Status.NotFound, rosterTooSmall.Status);
            Assert.AreEqual(Error.None, rosterTooSmall.Error);
        }

        [Test]
        public void RejectsInvalidDataDistinctFromNotFound()
        {
            var crew = new[] { "M-01" };
            var shifts = new[] { new Shift("M-01", 0, 60) };

            AssertInvalid(Error.InvalidMinPeople, Crew.FindFirstWindow(crew, shifts, 0, 10));
            AssertInvalid(Error.InvalidMinPeople, Crew.FindFirstWindow(crew, shifts, -1, 10));
            AssertInvalid(Error.InvalidRequiredMinutes, Crew.FindFirstWindow(crew, shifts, 1, 0));
            AssertInvalid(Error.InvalidRequiredMinutes, Crew.FindFirstWindow(crew, shifts, 1, -5));
            AssertInvalid(Error.NullCrewIds, Crew.FindFirstWindow(null, shifts, 1, 10));
            AssertInvalid(Error.InvalidCrewId, Crew.FindFirstWindow(new[] { (string)null }, Array.Empty<Shift>(), 1, 10));
            AssertInvalid(Error.InvalidCrewId, Crew.FindFirstWindow(new[] { "   " }, Array.Empty<Shift>(), 1, 10));
            AssertInvalid(Error.InvalidCrewId, Crew.FindFirstWindow(new[] { " M-01" }, Array.Empty<Shift>(), 1, 10));
            AssertInvalid(Error.DuplicateCrewId, Crew.FindFirstWindow(new[] { "M-01", "M-01" }, Array.Empty<Shift>(), 1, 10));
            AssertInvalid(Error.NullShifts, Crew.FindFirstWindow(crew, null, 1, 10));
            AssertInvalid(Error.InvalidCrewId, Crew.FindFirstWindow(crew, new[] { new Shift(null, 0, 10) }, 1, 10));
            AssertInvalid(Error.InvalidCrewId, Crew.FindFirstWindow(crew, new[] { new Shift("M-01 ", 0, 10) }, 1, 10));
            AssertInvalid(Error.UnknownPerson, Crew.FindFirstWindow(crew, new[] { new Shift("M-99", 0, 10) }, 1, 10));
            AssertInvalid(Error.UnknownPerson, Crew.FindFirstWindow(crew, new[] { new Shift("m-01", 0, 10) }, 1, 10));
            AssertInvalid(Error.InvalidShiftRange, Crew.FindFirstWindow(crew, new[] { new Shift("M-01", -1, 10) }, 1, 10));
            AssertInvalid(Error.InvalidShiftRange, Crew.FindFirstWindow(crew, new[] { new Shift("M-01", long.MinValue, 10) }, 1, 10));
            AssertInvalid(Error.InvalidShiftRange, Crew.FindFirstWindow(crew, new[] { new Shift("M-01", 10, 10) }, 1, 10));
            AssertInvalid(Error.InvalidShiftRange, Crew.FindFirstWindow(crew, new[] { new Shift("M-01", 20, 10) }, 1, 10));
        }

        [Test]
        public void HandlesLargeMinutesWithoutOverflow()
        {
            var fullRange = Crew.FindFirstWindow(
                new[] { "M-01", "M-02" },
                new[]
                {
                    new Shift("M-01", 0, long.MaxValue),
                    new Shift("M-02", 0, long.MaxValue)
                },
                2,
                long.MaxValue);

            Assert.AreEqual(Status.Found, fullRange.Status);
            Assert.AreEqual(new Window(0, long.MaxValue), fullRange.FirstWindow.Value);
            Assert.AreEqual(long.MaxValue, fullRange.FirstWindow.Value.DurationMinutes);

            var tooShortForMax = Crew.FindFirstWindow(
                new[] { "M-01", "M-02" },
                new[]
                {
                    new Shift("M-01", 100, long.MaxValue),
                    new Shift("M-02", 100, long.MaxValue)
                },
                2,
                long.MaxValue);

            Assert.AreEqual(Status.NotFound, tooShortForMax.Status);
            Assert.AreEqual(Error.None, tooShortForMax.Error);

            long nearMax = long.MaxValue - 60;
            long mid = long.MaxValue - 30;
            var handoverNearMax = Crew.FindFirstWindow(
                new[] { "M-01", "M-02", "M-03" },
                new[]
                {
                    new Shift("M-01", nearMax, mid),
                    new Shift("M-02", nearMax, long.MaxValue),
                    new Shift("M-03", mid, long.MaxValue)
                },
                2,
                60);

            Assert.AreEqual(Status.Found, handoverNearMax.Status);
            Assert.AreEqual(new Window(nearMax, long.MaxValue), handoverNearMax.FirstWindow.Value);
        }

        [Test]
        public void DeterministicAcrossInputPermutationsAndPreservesInputs()
        {
            var crewA = new[] { "B-2", "a-1", "A-1" };
            var shiftsA = new[]
            {
                new Shift("B-2", 10, 40),
                new Shift("a-1", 10, 40),
                new Shift("A-1", 10, 25),
                new Shift("A-1", 25, 40)
            };
            var crewB = new[] { "A-1", "B-2", "a-1" };
            var shiftsB = new[]
            {
                new Shift("A-1", 25, 40),
                new Shift("a-1", 10, 40),
                new Shift("B-2", 10, 40),
                new Shift("A-1", 10, 25)
            };
            var crewSnapshot = (string[])crewA.Clone();
            var shiftsSnapshot = (Shift[])shiftsA.Clone();

            var first = Crew.FindFirstWindow(crewA, shiftsA, 3, 30);
            var second = Crew.FindFirstWindow(crewB, shiftsB, 3, 30);

            Assert.AreEqual(Status.Found, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.FirstWindow, second.FirstWindow);
            Assert.AreEqual(first.FirstQualifyingRun, second.FirstQualifyingRun);
            Assert.IsTrue(first.MergedShifts.SequenceEqual(second.MergedShifts));
            Assert.AreEqual(1, first.Timeline.Count);
            Assert.AreEqual(1, second.Timeline.Count);
            Assert.AreEqual(new[] { "A-1", "B-2", "a-1" }, first.Timeline[0].PersonIds.ToArray());
            Assert.AreEqual(first.Timeline[0].PersonIds.ToArray(), second.Timeline[0].PersonIds.ToArray());
            Assert.AreEqual(crewSnapshot, crewA);
            Assert.AreEqual(shiftsSnapshot, shiftsA);
        }

        private static void AssertInvalid(Error expected, Crew.Result result)
        {
            Assert.AreEqual(Status.InvalidInput, result.Status);
            Assert.AreEqual(expected, result.Error);
            Assert.IsFalse(string.IsNullOrEmpty(result.ErrorMessage));
            Assert.IsNull(result.FirstWindow);
            Assert.IsNull(result.FirstQualifyingRun);
            Assert.AreEqual(0, result.MergedShifts.Count);
            Assert.AreEqual(0, result.Timeline.Count);
        }
    }
}
