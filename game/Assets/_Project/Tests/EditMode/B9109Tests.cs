using Game.Gameplay;
using NUnit.Framework;
using Deadline = Game.Gameplay.EventHireDeadline;
using Shift = Game.Gameplay.EventHireDeadline.CrewWindow;
using Stop = Game.Gameplay.EventHireDeadline.Stop;

namespace Game.Tests.EditMode
{
    // B-9109: fictional Podlasie event-hire scenario data, all minutes WORKING_VALUE.
    public sealed class B9109Tests
    {
        [Test]
        public void CalculatesTypicalRouteBackwardExactly()
        {
            var stops = new[]
            {
                new Stop("S-1", "C-A", travelMinutes: 30, setupMinutes: 40),
                new Stop("S-2", "C-B", travelMinutes: 25, setupMinutes: 35),
                new Stop("S-3", "C-C", travelMinutes: 20, setupMinutes: 60)
            };
            var shifts = new[]
            {
                new Shift("W-1", "C-A", 360, 600),
                new Shift("W-2", "C-B", 400, 600),
                new Shift("W-3", "C-C", 450, 600),
                new Shift("W-UNUSED", "C-D", 300, 400)
            };

            // Backward from 600:
            // S-3: [540, 600) -> depart S-2 by 520
            // S-2: [485, 520) -> depart S-1 by 460
            // S-1: [420, 460) -> depart warehouse by 390
            Deadline.Evaluation eval = Deadline.Calculate(
                earliestDepartureMinute: 360,
                eventOpenMinute: 600,
                stops: stops,
                crewWindows: shifts);

            Assert.AreEqual(Deadline.Outcome.Feasible, eval.Status);
            Assert.AreEqual(Deadline.InfeasibleReason.None, eval.FailureReason);
            Assert.IsNull(eval.BlockingStopId);
            Assert.IsNotNull(eval.Result);

            Deadline.Schedule s = eval.Result;
            Assert.AreEqual(390L, s.LatestDepartureMinute);
            Assert.AreEqual(30L, s.DepartureSlackMinutes);
            Assert.AreEqual(600L, s.FinalFinishMinute);
            Assert.AreEqual(600L, s.EventOpenMinute);
            Assert.AreEqual(75L, s.TotalTravelMinutes);
            Assert.AreEqual(135L, s.TotalSetupMinutes);
            Assert.AreEqual(0L, s.TotalSlackAfterSetupMinutes);
            Assert.AreEqual("S-3", s.LimitingStopId);
            Assert.AreEqual(Deadline.LimitReason.EventOpening, s.LimitingReason);
            Assert.AreEqual(3, s.Stops.Count);

            Assert.AreEqual("S-1", s.Stops[0].StopId);
            Assert.AreEqual(420L, s.Stops[0].LatestArrivalMinute);
            Assert.AreEqual(420L, s.Stops[0].SetupStartMinute);
            Assert.AreEqual(460L, s.Stops[0].SetupEndMinute);
            Assert.AreEqual(0L, s.Stops[0].SlackAfterSetupMinutes);
            Assert.IsFalse(s.Stops[0].LimitedByCrewWindow);

            Assert.AreEqual("S-2", s.Stops[1].StopId);
            Assert.AreEqual(485L, s.Stops[1].SetupStartMinute);
            Assert.AreEqual(520L, s.Stops[1].SetupEndMinute);
            Assert.AreEqual(0L, s.Stops[1].SlackAfterSetupMinutes);
            Assert.IsFalse(s.Stops[1].LimitedByCrewWindow);

            Assert.AreEqual("S-3", s.Stops[2].StopId);
            Assert.AreEqual(540L, s.Stops[2].SetupStartMinute);
            Assert.AreEqual(600L, s.Stops[2].SetupEndMinute);
            Assert.AreEqual(0L, s.Stops[2].SlackAfterSetupMinutes);
            Assert.IsFalse(s.Stops[2].LimitedByCrewWindow);
        }

        [Test]
        public void EarlierShiftEndOnFirstStopForcesEarlierDeparture()
        {
            var stops = new[]
            {
                new Stop("S-1", "C-A", travelMinutes: 30, setupMinutes: 40),
                new Stop("S-2", "C-B", travelMinutes: 20, setupMinutes: 60)
            };

            var baselineShifts = new[]
            {
                new Shift("W-1", "C-A", 420, 600),
                new Shift("W-2", "C-B", 480, 600)
            };
            var shortenedFirstShift = new[]
            {
                new Shift("W-1", "C-A", 420, 500),
                new Shift("W-2", "C-B", 480, 600)
            };

            Deadline.Evaluation baseline = Deadline.Calculate(0, 600, stops, baselineShifts);
            Deadline.Evaluation shortened = Deadline.Calculate(0, 600, stops, shortenedFirstShift);

            Assert.AreEqual(Deadline.Outcome.Feasible, baseline.Status);
            Assert.AreEqual(450L, baseline.Result.LatestDepartureMinute);
            Assert.AreEqual("S-2", baseline.Result.LimitingStopId);
            Assert.AreEqual(Deadline.LimitReason.EventOpening, baseline.Result.LimitingReason);
            Assert.AreEqual(0L, baseline.Result.Stops[0].SlackAfterSetupMinutes);
            Assert.IsFalse(baseline.Result.Stops[0].LimitedByCrewWindow);

            // Shortening S-1 crew end from >=520 to 500 forces departure 20 min earlier (450 -> 430).
            Assert.AreEqual(Deadline.Outcome.Feasible, shortened.Status);
            Assert.AreEqual(430L, shortened.Result.LatestDepartureMinute);
            Assert.AreEqual(20L, baseline.Result.LatestDepartureMinute - shortened.Result.LatestDepartureMinute);
            Assert.AreEqual("S-1", shortened.Result.LimitingStopId);
            Assert.AreEqual(Deadline.LimitReason.CrewWindow, shortened.Result.LimitingReason);
            Assert.AreEqual(460L, shortened.Result.Stops[0].SetupStartMinute);
            Assert.AreEqual(500L, shortened.Result.Stops[0].SetupEndMinute);
            Assert.AreEqual(20L, shortened.Result.Stops[0].SlackAfterSetupMinutes);
            Assert.IsTrue(shortened.Result.Stops[0].LimitedByCrewWindow);
            Assert.AreEqual(540L, shortened.Result.Stops[1].SetupStartMinute);
            Assert.AreEqual(600L, shortened.Result.Stops[1].SetupEndMinute);
            Assert.AreEqual(20L, shortened.Result.TotalSlackAfterSetupMinutes);

            // Departure at 431 is still feasible with baseline shifts, but infeasible after shortening.
            Assert.AreEqual(Deadline.Outcome.Feasible, Deadline.Calculate(431, 600, stops, baselineShifts).Status);
            Deadline.Evaluation missed = Deadline.Calculate(431, 600, stops, shortenedFirstShift);
            Assert.AreEqual(Deadline.Outcome.Infeasible, missed.Status);
            Assert.AreEqual(Deadline.InfeasibleReason.DepartureBeforeEarliest, missed.FailureReason);
            Assert.AreEqual("S-1", missed.BlockingStopId);
            Assert.IsNull(missed.Result);
        }

        [Test]
        public void MergesAdjacentShiftsButRespectsOneMinuteGap()
        {
            var stops = new[]
            {
                new Stop("S-1", "C-A", travelMinutes: 15, setupMinutes: 90)
            };

            var touching = new[]
            {
                new Shift("W-B", "C-A", 540, 600),
                new Shift("W-A", "C-A", 480, 540)
            };
            Deadline.Evaluation mergedOk = Deadline.Calculate(0, 600, stops, touching);
            Assert.AreEqual(Deadline.Outcome.Feasible, mergedOk.Status);
            Assert.AreEqual(495L, mergedOk.Result.LatestDepartureMinute);
            Assert.AreEqual(510L, mergedOk.Result.Stops[0].SetupStartMinute);
            Assert.AreEqual(600L, mergedOk.Result.Stops[0].SetupEndMinute);
            Assert.AreEqual(480L, mergedOk.Result.Stops[0].WindowStartMinute);
            Assert.AreEqual(600L, mergedOk.Result.Stops[0].WindowEndMinute);

            var gapped = new[]
            {
                new Shift("W-A", "C-A", 480, 539),
                new Shift("W-B", "C-A", 540, 600)
            };
            Deadline.Evaluation gapBlocked = Deadline.Calculate(0, 600, stops, gapped);
            Assert.AreEqual(Deadline.Outcome.Infeasible, gapBlocked.Status);
            Assert.AreEqual(Deadline.InfeasibleReason.NoMatchingCrewWindow, gapBlocked.FailureReason);
            Assert.AreEqual("S-1", gapBlocked.BlockingStopId);
            Assert.IsNull(gapBlocked.Result);
        }

        [Test]
        public void DistinguishesInfeasibleFromInvalidData()
        {
            var validStop = new[] { new Stop("S-1", "C-A", 30, 60) };
            var validShift = new[] { new Shift("W-1", "C-A", 100, 300) };

            // Infeasible cases (valid input, no valid schedule).
            Deadline.Evaluation tooShort = Deadline.Calculate(0, 300, validStop, new[] { new Shift("W-1", "C-A", 100, 159) });
            Assert.AreEqual(Deadline.Outcome.Infeasible, tooShort.Status);
            Assert.AreEqual(Deadline.InfeasibleReason.NoMatchingCrewWindow, tooShort.FailureReason);
            Assert.AreEqual("S-1", tooShort.BlockingStopId);
            Assert.IsNull(tooShort.Result);

            Deadline.Evaluation openBeforeEarliest = Deadline.Calculate(250, 200, validStop, validShift);
            Assert.AreEqual(Deadline.Outcome.Infeasible, openBeforeEarliest.Status);
            Assert.AreEqual(Deadline.InfeasibleReason.DepartureBeforeEarliest, openBeforeEarliest.FailureReason);
            Assert.IsNull(openBeforeEarliest.Result);

            Deadline.Evaluation negativePrevOnLaterStop = Deadline.Calculate(
                0,
                300,
                new[]
                {
                    new Stop("S-1", "C-A", 10, 10),
                    new Stop("S-2", "C-B", 200, 60)
                },
                new[]
                {
                    new Shift("W-1", "C-A", 0, 300),
                    new Shift("W-2", "C-B", 0, 200)
                });
            Assert.AreEqual(Deadline.Outcome.Infeasible, negativePrevOnLaterStop.Status);
            Assert.AreEqual(Deadline.InfeasibleReason.DepartureBeforeEarliest, negativePrevOnLaterStop.FailureReason);
            Assert.AreEqual("S-2", negativePrevOnLaterStop.BlockingStopId);

            // Invalid data cases.
            AssertInvalid(Deadline.Calculate(-1, 300, validStop, validShift));
            AssertInvalid(Deadline.Calculate(0, -1, validStop, validShift));
            AssertInvalid(Deadline.Calculate(0, 300, null, validShift));
            AssertInvalid(Deadline.Calculate(0, 300, new Stop[0], validShift));
            AssertInvalid(Deadline.Calculate(0, 300, validStop, null));
            AssertInvalid(Deadline.Calculate(0, 300, validStop, new Shift[0]));

            AssertInvalid(Deadline.Calculate(0, 300, new[] { new Stop(" ", "C-A", 0, 10) }, validShift));
            AssertInvalid(Deadline.Calculate(0, 300, new[] { new Stop("S-1 ", "C-A", 0, 10) }, validShift));
            AssertInvalid(Deadline.Calculate(0, 300, new[] { new Stop("S-1", " ", 0, 10) }, validShift));
            AssertInvalid(Deadline.Calculate(0, 300, new[] { new Stop("S-1", "UNKNOWN", 0, 10) }, validShift));
            AssertInvalid(Deadline.Calculate(0, 300, new[] { new Stop("S-1", "C-A", -1, 10) }, validShift));
            AssertInvalid(Deadline.Calculate(0, 300, new[] { new Stop("S-1", "C-A", 10, -1) }, validShift));
            AssertInvalid(Deadline.Calculate(0, 300,
                new[] { new Stop("S-1", "C-A", 10, 10), new Stop("S-1", "C-A", 5, 5) }, validShift));

            AssertInvalid(Deadline.Calculate(0, 300, validStop, new[] { new Shift(" ", "C-A", 0, 100) }));
            AssertInvalid(Deadline.Calculate(0, 300, validStop, new[] { new Shift("W-1", " C-A", 0, 100) }));
            AssertInvalid(Deadline.Calculate(0, 300, validStop, new[] { new Shift("W-1", "C-A", -1, 100) }));
            AssertInvalid(Deadline.Calculate(0, 300, validStop, new[] { new Shift("W-1", "C-A", 100, 100) }));
            AssertInvalid(Deadline.Calculate(0, 300, validStop, new[] { new Shift("W-1", "C-A", 150, 100) }));
            AssertInvalid(Deadline.Calculate(0, 300, validStop,
                new[] { new Shift("W-1", "C-A", 0, 100), new Shift("W-1", "C-A", 100, 200) }));

            // Unused crew window must still pass validation.
            AssertInvalid(Deadline.Calculate(0, 300, validStop,
                new[] { new Shift("W-1", "C-A", 100, 300), new Shift("W-BAD", "C-X", 50, 50) }));

            // Overflow guards on summed durations.
            AssertInvalid(Deadline.Calculate(0, long.MaxValue,
                new[] { new Stop("S-1", "C-A", long.MaxValue, 0), new Stop("S-2", "C-A", 1, 0) },
                new[] { new Shift("W-1", "C-A", 0, long.MaxValue) }));
            AssertInvalid(Deadline.Calculate(0, long.MaxValue,
                new[] { new Stop("S-1", "C-A", long.MaxValue - 5, 10) },
                new[] { new Shift("W-1", "C-A", 0, long.MaxValue) }));
        }

        [Test]
        public void IsDeterministicAndDoesNotMutateInputs()
        {
            var stops = new[]
            {
                new Stop("Z-2", "C-B", 20, 30),
                new Stop("A-1", "C-A", 15, 25)
            };
            var shiftsOrderOne = new[]
            {
                new Shift("W-2", "C-A", 500, 600),
                new Shift("W-1", "C-B", 300, 500),
                new Shift("W-3", "C-B", 450, 560)
            };
            var shiftsOrderTwo = new[]
            {
                new Shift("W-3", "C-B", 450, 560),
                new Shift("W-2", "C-A", 500, 600),
                new Shift("W-1", "C-B", 300, 500)
            };

            Deadline.Evaluation first = Deadline.Calculate(0, 600, stops, shiftsOrderOne);
            Deadline.Evaluation second = Deadline.Calculate(0, 600, stops, shiftsOrderTwo);

            Assert.AreEqual(Deadline.Outcome.Feasible, first.Status);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Result.LatestDepartureMinute, second.Result.LatestDepartureMinute);
            Assert.AreEqual(first.Result.LimitingStopId, second.Result.LimitingStopId);
            Assert.AreEqual(first.Result.LimitingReason, second.Result.LimitingReason);
            Assert.AreEqual(first.Result.Stops.Count, second.Result.Stops.Count);
            for (int i = 0; i < first.Result.Stops.Count; i++)
            {
                Assert.AreEqual(first.Result.Stops[i].StopId, second.Result.Stops[i].StopId);
                Assert.AreEqual(first.Result.Stops[i].SetupStartMinute, second.Result.Stops[i].SetupStartMinute);
                Assert.AreEqual(first.Result.Stops[i].SetupEndMinute, second.Result.Stops[i].SetupEndMinute);
                Assert.AreEqual(first.Result.Stops[i].WindowStartMinute, second.Result.Stops[i].WindowStartMinute);
                Assert.AreEqual(first.Result.Stops[i].WindowEndMinute, second.Result.Stops[i].WindowEndMinute);
            }

            // Input order preserved in plan and caller arrays remain unchanged.
            Assert.AreEqual("Z-2", first.Result.Stops[0].StopId);
            Assert.AreEqual("A-1", first.Result.Stops[1].StopId);
            Assert.AreEqual("Z-2", stops[0].Id);
            Assert.AreEqual("A-1", stops[1].Id);
            Assert.AreEqual("W-2", shiftsOrderOne[0].Id);
            Assert.AreEqual("W-1", shiftsOrderOne[1].Id);
            Assert.AreEqual("W-3", shiftsOrderOne[2].Id);
        }

        [Test]
        public void HandlesZeroDurationAndLargeMinutesWithoutOverflow()
        {
            Deadline.Evaluation exactZero = Deadline.Calculate(
                earliestDepartureMinute: 0,
                eventOpenMinute: 100,
                stops: new[] { new Stop("S-0", "C-A", 0, 0) },
                crewWindows: new[] { new Shift("W-0", "C-A", 50, 100) });

            Assert.AreEqual(Deadline.Outcome.Feasible, exactZero.Status);
            Assert.AreEqual(100L, exactZero.Result.LatestDepartureMinute);
            Assert.AreEqual(100L, exactZero.Result.DepartureSlackMinutes);
            Assert.AreEqual(100L, exactZero.Result.Stops[0].SetupStartMinute);
            Assert.AreEqual(100L, exactZero.Result.Stops[0].SetupEndMinute);

            long nearMax = long.MaxValue - 10;
            Deadline.Evaluation large = Deadline.Calculate(
                earliestDepartureMinute: 0,
                eventOpenMinute: long.MaxValue,
                stops: new[] { new Stop("S-MAX", "C-A", nearMax, 10) },
                crewWindows: new[] { new Shift("W-MAX", "C-A", 0, long.MaxValue) });

            Assert.AreEqual(Deadline.Outcome.Feasible, large.Status);
            Assert.AreEqual(0L, large.Result.LatestDepartureMinute);
            Assert.AreEqual(0L, large.Result.DepartureSlackMinutes);
            Assert.AreEqual(nearMax, large.Result.Stops[0].SetupStartMinute);
            Assert.AreEqual(long.MaxValue, large.Result.Stops[0].SetupEndMinute);
        }

        private static void AssertInvalid(Deadline.Evaluation eval)
        {
            Assert.AreEqual(Deadline.Outcome.InvalidData, eval.Status);
            Assert.AreEqual(Deadline.InfeasibleReason.None, eval.FailureReason);
            Assert.IsNull(eval.BlockingStopId);
            Assert.IsNull(eval.Result);
        }
    }
}
