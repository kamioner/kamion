using System;
using Game.Gameplay;
using NUnit.Framework;
using Route = Game.Gameplay.EventHireRoute;
using Stop = Game.Gameplay.EventHireRoute.Stop;
using Leg = Game.Gameplay.EventHireRoute.TravelLeg;

namespace Game.Tests.EditMode
{
    // B-9108: fictional Podlasie event-hire scenarios. All durations/timestamps are WORKING_VALUE
    // integer simulation minutes with half-open delivery windows [od, do).
    public sealed class B9108Tests
    {
        private const string Depot = "MAG-BIALYSTOK";

        private static Leg[] SixLegs(
            string depot, string a, string b,
            long dToA, long aToB, long bToD,
            long dToB, long bToA, long aToD)
        {
            return new[]
            {
                new Leg(depot, a, dToA),
                new Leg(a, b, aToB),
                new Leg(b, depot, bToD),
                new Leg(depot, b, dToB),
                new Leg(b, a, bToA),
                new Leg(a, depot, aToD)
            };
        }

        [Test]
        public void SelectsEarlierReturnInTypicalScenario()
        {
            const string suprasl = "SALA-SUPRASL";
            const string tykocin = "PLAC-TYKOCIN";
            var stops = new[]
            {
                new Stop(suprasl, 540, 760, 45),
                new Stop(tykocin, 600, 780, 30)
            };
            var legs = SixLegs(Depot, suprasl, tykocin, 35, 40, 50, 45, 55, 30);

            Route.Result result = Route.Evaluate(Depot, 480, stops, legs);

            Assert.AreEqual(Route.Status.Planned, result.Outcome);
            Assert.AreEqual(Route.FailureReason.None, result.Reason);
            Assert.IsNull(result.Detail);
            Assert.IsNotNull(result.Plan);
            Assert.AreEqual(Depot, result.Plan.DepotId);
            Assert.AreEqual(480L, result.Plan.DepartureMinute);
            Assert.AreEqual(Route.SelectionReason.EarlierReturn, result.Plan.Reason);
            Assert.AreEqual(2, result.Candidates.Count);

            Route.Candidate chosen = result.Plan.Selected;
            Assert.IsTrue(chosen.IsFeasible);
            Assert.AreEqual(suprasl, chosen.FirstStopId);
            Assert.AreEqual(tykocin, chosen.SecondStopId);
            Assert.AreEqual(125L, chosen.TotalTravelMinutes);
            Assert.AreEqual(25L, chosen.TotalWaitMinutes);
            Assert.AreEqual(75L, chosen.TotalSetupMinutes);
            Assert.AreEqual(50L, chosen.ReturnLegMinutes);
            Assert.AreEqual(705L, chosen.ReturnMinute);
            Assert.IsNull(chosen.FailedStopId);
            Assert.AreEqual(2, chosen.Visits.Count);

            Assert.AreEqual(suprasl, chosen.Visits[0].StopId);
            Assert.AreEqual(515L, chosen.Visits[0].ArrivalMinute);
            Assert.AreEqual(25L, chosen.Visits[0].WaitMinutes);
            Assert.AreEqual(540L, chosen.Visits[0].SetupStartMinute);
            Assert.AreEqual(585L, chosen.Visits[0].SetupEndMinute);
            Assert.AreEqual(Route.OrderOutcome.Feasible, chosen.Visits[0].Outcome);

            Assert.AreEqual(tykocin, chosen.Visits[1].StopId);
            Assert.AreEqual(625L, chosen.Visits[1].ArrivalMinute);
            Assert.AreEqual(0L, chosen.Visits[1].WaitMinutes);
            Assert.AreEqual(625L, chosen.Visits[1].SetupStartMinute);
            Assert.AreEqual(655L, chosen.Visits[1].SetupEndMinute);
            Assert.AreEqual(Route.OrderOutcome.Feasible, chosen.Visits[1].Outcome);

            Route.Candidate alt = result.Plan.Alternative;
            Assert.IsTrue(alt.IsFeasible);
            Assert.AreEqual(tykocin, alt.FirstStopId);
            Assert.AreEqual(suprasl, alt.SecondStopId);
            Assert.AreEqual(130L, alt.TotalTravelMinutes);
            Assert.AreEqual(75L, alt.TotalWaitMinutes);
            Assert.AreEqual(760L, alt.ReturnMinute);
        }

        [Test]
        public void ShorterDriveLosesWhenSecondSetupEndsAfterClose()
        {
            const string choroszcz = "SALA-CHOROSZCZ";
            const string knyszyn = "HALA-KNYSZYN";
            var stops = new[]
            {
                new Stop(choroszcz, 480, 625, 40),
                new Stop(knyszyn, 480, 620, 40)
            };

            // Choroszcz -> Knyszyn has 86 min travel, but Knyszyn setup ends at 621 > 620.
            // Knyszyn -> Choroszcz has 105 min travel, and Choroszcz setup ends at 625 == 625 (allowed).
            var losingLegs = SixLegs(Depot, choroszcz, knyszyn, 30, 31, 25, 35, 30, 40);
            Route.Result res = Route.Evaluate(Depot, 480, stops, losingLegs);

            Assert.AreEqual(Route.Status.Planned, res.Outcome);
            Assert.AreEqual(Route.SelectionReason.OnlyFeasibleOrder, res.Plan.Reason);
            Assert.AreEqual(knyszyn, res.Plan.Selected.FirstStopId);
            Assert.AreEqual(choroszcz, res.Plan.Selected.SecondStopId);
            Assert.AreEqual(105L, res.Plan.Selected.TotalTravelMinutes);
            Assert.AreEqual(665L, res.Plan.Selected.ReturnMinute);
            Assert.AreEqual(625L, res.Plan.Selected.Visits[1].SetupEndMinute);
            Assert.AreEqual(Route.OrderOutcome.Feasible, res.Plan.Selected.Visits[1].Outcome);

            Route.Candidate rejected = res.Plan.Alternative;
            Assert.IsFalse(rejected.IsFeasible);
            Assert.AreEqual(choroszcz, rejected.FirstStopId);
            Assert.AreEqual(knyszyn, rejected.SecondStopId);
            Assert.AreEqual(86L, rejected.TotalTravelMinutes);
            Assert.Less(rejected.TotalTravelMinutes, res.Plan.Selected.TotalTravelMinutes);
            Assert.AreEqual(Route.OrderOutcome.SetupEndsAfterClose, rejected.Outcome);
            Assert.AreEqual(knyszyn, rejected.FailedStopId);
            Assert.IsNull(rejected.ReturnMinute);
            Assert.AreEqual(581L, rejected.Visits[1].SetupStartMinute);
            Assert.AreEqual(621L, rejected.Visits[1].SetupEndMinute);
            Assert.AreEqual(Route.OrderOutcome.SetupEndsAfterClose, rejected.Visits[1].Outcome);

            // Control: one minute faster (30 instead of 31) finishes exactly at 620 and wins.
            var exactLegs = SixLegs(Depot, choroszcz, knyszyn, 30, 30, 25, 35, 30, 40);
            Route.Result exact = Route.Evaluate(Depot, 480, stops, exactLegs);
            Assert.AreEqual(Route.Status.Planned, exact.Outcome);
            Assert.AreEqual(Route.SelectionReason.EarlierReturn, exact.Plan.Reason);
            Assert.AreEqual(choroszcz, exact.Plan.Selected.FirstStopId);
            Assert.AreEqual(620L, exact.Plan.Selected.Visits[1].SetupEndMinute);
            Assert.AreEqual(645L, exact.Plan.Selected.ReturnMinute);
        }

        [Test]
        public void BreaksEqualReturnByLessWaitThenOrdinalId()
        {
            var stopsWait = new[]
            {
                new Stop("A-WYGODA", 520, 700, 30),
                new Stop("B-DOJLIDY", 500, 700, 30)
            };
            // A->B returns at 630 with wait 20 (travel 70); B->A returns at 630 with wait 0 (travel 90).
            var legsWait = SixLegs(Depot, "A-WYGODA", "B-DOJLIDY", 20, 20, 30, 20, 30, 40);
            Route.Result waitRes = Route.Evaluate(Depot, 480, stopsWait, legsWait);

            Assert.AreEqual(Route.Status.Planned, waitRes.Outcome);
            Assert.AreEqual(Route.SelectionReason.LessWait, waitRes.Plan.Reason);
            Assert.AreEqual("B-DOJLIDY", waitRes.Plan.Selected.FirstStopId);
            Assert.AreEqual(630L, waitRes.Plan.Selected.ReturnMinute);
            Assert.AreEqual(0L, waitRes.Plan.Selected.TotalWaitMinutes);
            Assert.AreEqual(630L, waitRes.Plan.Alternative.ReturnMinute);
            Assert.AreEqual(20L, waitRes.Plan.Alternative.TotalWaitMinutes);

            // Equal return (620) and equal wait (0): ordinal puts "B-1" before "a-2" ('B' < 'a').
            var stopsOrd = new[]
            {
                new Stop("a-2", 480, 700, 30),
                new Stop("B-1", 480, 700, 30)
            };
            var legsOrd = SixLegs(Depot, "a-2", "B-1", 20, 30, 30, 20, 30, 30);
            Route.Result ordRes = Route.Evaluate(Depot, 480, stopsOrd, legsOrd);

            Assert.AreEqual(Route.Status.Planned, ordRes.Outcome);
            Assert.AreEqual(Route.SelectionReason.OrdinalId, ordRes.Plan.Reason);
            Assert.AreEqual("B-1", ordRes.Plan.Selected.FirstStopId);
            Assert.AreEqual("a-2", ordRes.Plan.Selected.SecondStopId);
            Assert.AreEqual(620L, ordRes.Plan.Selected.ReturnMinute);
            Assert.AreEqual(0L, ordRes.Plan.Selected.TotalWaitMinutes);
        }

        [Test]
        public void ReportsNoSolutionAcrossHalfOpenCloseAndMidnight()
        {
            const string a = "NAMIOT-WASI";
            const string b = "SCENA-MONKI";
            // Midnight crossing: departure 1400 (23:20), day boundary at 1440.
            var midnightStops = new[]
            {
                new Stop(a, 1420, 1520, 40),
                new Stop(b, 1450, 1560, 30)
            };
            var midnightLegs = SixLegs(Depot, a, b, 25, 30, 20, 60, 35, 25);
            Route.Result midnight = Route.Evaluate(Depot, 1400, midnightStops, midnightLegs);
            Assert.AreEqual(Route.Status.Planned, midnight.Outcome);
            Assert.AreEqual(a, midnight.Plan.Selected.FirstStopId);
            Assert.AreEqual(1425L, midnight.Plan.Selected.Visits[0].ArrivalMinute);
            Assert.AreEqual(1465L, midnight.Plan.Selected.Visits[0].SetupEndMinute);
            Assert.AreEqual(1495L, midnight.Plan.Selected.Visits[1].ArrivalMinute);
            Assert.AreEqual(1525L, midnight.Plan.Selected.Visits[1].SetupEndMinute);
            Assert.AreEqual(1545L, midnight.Plan.Selected.ReturnMinute);

            // Both orders miss: A arrives exactly at close [480, 510), B arrives past close [480, 500).
            var lateStops = new[]
            {
                new Stop(a, 480, 510, 15),
                new Stop(b, 480, 500, 15)
            };
            var lateLegs = SixLegs(Depot, a, b, 30, 10, 10, 25, 10, 10);
            Route.Result none = Route.Evaluate(Depot, 480, lateStops, lateLegs);
            Assert.AreEqual(Route.Status.NoSolution, none.Outcome);
            Assert.AreEqual(Route.FailureReason.BothOrdersMissedWindow, none.Reason);
            Assert.IsNull(none.Plan);
            Assert.AreEqual(2, none.Candidates.Count);
            Assert.AreEqual(Route.OrderOutcome.ArrivedAtOrAfterClose, none.Candidates[0].Outcome);
            Assert.AreEqual(a, none.Candidates[0].FailedStopId);
            Assert.AreEqual(1, none.Candidates[0].Visits.Count);
            Assert.AreEqual(Route.OrderOutcome.ArrivedAtOrAfterClose, none.Candidates[1].Outcome);
            Assert.AreEqual(b, none.Candidates[1].FailedStopId);
            Assert.AreEqual(1, none.Candidates[1].Visits.Count);
        }

        [Test]
        public void RejectsInvalidDataAndReferences()
        {
            var validStops = new[] { new Stop("A", 100, 200, 20), new Stop("B", 100, 200, 20) };
            var validLegs = SixLegs(Depot, "A", "B", 10, 10, 10, 10, 10, 10);

            AssertInvalid(Route.Evaluate(Depot, 0, null, validLegs), Route.FailureReason.MissingInput);
            AssertInvalid(Route.Evaluate(Depot, 0, validStops, null), Route.FailureReason.MissingInput);
            AssertInvalid(Route.Evaluate(" ", 0, validStops, validLegs), Route.FailureReason.InvalidDepot);
            AssertInvalid(Route.Evaluate(" MAG ", 0, validStops, validLegs), Route.FailureReason.InvalidDepot);
            AssertInvalid(Route.Evaluate(Depot, -1, validStops, validLegs), Route.FailureReason.InvalidDeparture);
            AssertInvalid(Route.Evaluate(Depot, 0, new Stop[0], validLegs), Route.FailureReason.InvalidStopCount);
            AssertInvalid(Route.Evaluate(Depot, 0, new[] { validStops[0] }, validLegs), Route.FailureReason.InvalidStopCount);
            AssertInvalid(Route.Evaluate(Depot, 0,
                new[] { validStops[0], validStops[1], new Stop("C", 100, 200, 20) }, validLegs),
                Route.FailureReason.InvalidStopCount);

            AssertInvalid(Route.Evaluate(Depot, 0,
                new[] { new Stop(" A", 100, 200, 20), validStops[1] }, validLegs),
                Route.FailureReason.InvalidStop);
            AssertInvalid(Route.Evaluate(Depot, 0,
                new[] { new Stop("A", -1, 200, 20), validStops[1] }, validLegs),
                Route.FailureReason.InvalidStop);
            AssertInvalid(Route.Evaluate(Depot, 0,
                new[] { new Stop("A", 200, 200, 20), validStops[1] }, validLegs),
                Route.FailureReason.InvalidStop);
            AssertInvalid(Route.Evaluate(Depot, 0,
                new[] { new Stop("A", 210, 200, 20), validStops[1] }, validLegs),
                Route.FailureReason.InvalidStop);
            AssertInvalid(Route.Evaluate(Depot, 0,
                new[] { new Stop("A", 100, 200, 0), validStops[1] }, validLegs),
                Route.FailureReason.InvalidStop);
            AssertInvalid(Route.Evaluate(Depot, 0,
                new[] { new Stop("A", 100, 200, -5), validStops[1] }, validLegs),
                Route.FailureReason.InvalidStop);

            AssertInvalid(Route.Evaluate(Depot, 0,
                new[] { new Stop(Depot, 100, 200, 20), validStops[1] }, validLegs),
                Route.FailureReason.DuplicateId);
            AssertInvalid(Route.Evaluate(Depot, 0,
                new[] { new Stop("A", 100, 200, 20), new Stop("A", 150, 250, 20) }, validLegs),
                Route.FailureReason.DuplicateId);

            // Missing one directional leg (5 of 6).
            var missingLeg = new[] { validLegs[0], validLegs[1], validLegs[2], validLegs[3], validLegs[4] };
            AssertInvalid(Route.Evaluate(Depot, 0, validStops, missingLeg), Route.FailureReason.MissingLeg);

            // Duplicate directional leg.
            var dupLeg = new[] { validLegs[0], validLegs[1], validLegs[2], validLegs[3], validLegs[4], validLegs[5], validLegs[0] };
            AssertInvalid(Route.Evaluate(Depot, 0, validStops, dupLeg), Route.FailureReason.DuplicateLeg);

            // Unknown node reference, self-loop, negative travel time, padded leg ID.
            var unknownLeg = new[] { validLegs[0], validLegs[1], validLegs[2], validLegs[3], validLegs[4], new Leg("X", Depot, 10) };
            AssertInvalid(Route.Evaluate(Depot, 0, validStops, unknownLeg), Route.FailureReason.InvalidLeg);

            var selfLoop = new[] { validLegs[0], validLegs[1], validLegs[2], validLegs[3], validLegs[4], validLegs[5], new Leg("A", "A", 5) };
            AssertInvalid(Route.Evaluate(Depot, 0, validStops, selfLoop), Route.FailureReason.InvalidLeg);

            var negLeg = SixLegs(Depot, "A", "B", 10, -1, 10, 10, 10, 10);
            AssertInvalid(Route.Evaluate(Depot, 0, validStops, negLeg), Route.FailureReason.InvalidLeg);

            var paddedLeg = SixLegs(Depot, "A", "B", 10, 10, 10, 10, 10, 10);
            paddedLeg[0] = new Leg("A ", "B", 10);
            AssertInvalid(Route.Evaluate(Depot, 0, validStops, paddedLeg), Route.FailureReason.InvalidLeg);
        }

        [Test]
        public void RejectsArithmeticOverflowsAsInvalidData()
        {
            var stops = new[] { new Stop("A", 100, 200, 20), new Stop("B", 100, 200, 20) };

            // Total travel overflow.
            var travelOverflow = SixLegs(Depot, "A", "B", long.MaxValue - 5, 10, 10, 10, 10, 10);
            AssertInvalid(Route.Evaluate(Depot, 0, stops, travelOverflow), Route.FailureReason.Overflow);

            // Departure + leg arrival overflow.
            var normalLegs = SixLegs(Depot, "A", "B", 10, 10, 10, 10, 10, 10);
            AssertInvalid(Route.Evaluate(Depot, long.MaxValue - 5, stops, normalLegs), Route.FailureReason.Overflow);

            // Setup end overflow.
            var setupStops = new[] { new Stop("A", 10, 20, long.MaxValue), new Stop("B", 10, 20, 5) };
            AssertInvalid(Route.Evaluate(Depot, 0, setupStops, normalLegs), Route.FailureReason.Overflow);

            // Return minute overflow.
            var nearMaxStops = new[]
            {
                new Stop("A", long.MaxValue - 30, long.MaxValue, 10),
                new Stop("B", long.MaxValue - 15, long.MaxValue, 10)
            };
            var returnOverflowLegs = SixLegs(Depot, "A", "B", 1, 5, 10, 1, 1, 1);
            AssertInvalid(Route.Evaluate(Depot, long.MaxValue - 40, nearMaxStops, returnOverflowLegs),
                Route.FailureReason.Overflow);

            // Second order overflow must still be reported even when first order misses its window.
            var asymmetricStops = new[] { new Stop("A", 0, 5, 2), new Stop("B", 0, 50, 2) };
            var secondOverflowLegs = SixLegs(Depot, "A", "B", 10, 1, 1, long.MaxValue - 1, 1, 1);
            AssertInvalid(Route.Evaluate(Depot, 5, asymmetricStops, secondOverflowLegs),
                Route.FailureReason.Overflow);
        }

        [Test]
        public void IsDeterministicAndDoesNotMutateInputs()
        {
            var stops = new[]
            {
                new Stop("SALA-1", 500, 700, 30),
                new Stop("SALA-2", 520, 720, 40)
            };
            var legs = SixLegs(Depot, "SALA-1", "SALA-2", 25, 20, 35, 30, 25, 40);

            Route.Result first = Route.Evaluate(Depot, 480, stops, legs);
            Route.Result second = Route.Evaluate(Depot, 480, stops, legs);

            Assert.AreEqual(first.Outcome, second.Outcome);
            Assert.AreEqual(first.Plan.Reason, second.Plan.Reason);
            Assert.AreEqual(first.Plan.Selected.FirstStopId, second.Plan.Selected.FirstStopId);
            Assert.AreEqual(first.Plan.Selected.SecondStopId, second.Plan.Selected.SecondStopId);
            Assert.AreEqual(first.Plan.Selected.ReturnMinute, second.Plan.Selected.ReturnMinute);
            Assert.AreEqual(first.Plan.Selected.TotalWaitMinutes, second.Plan.Selected.TotalWaitMinutes);
            Assert.AreEqual(first.Plan.Selected.TotalTravelMinutes, second.Plan.Selected.TotalTravelMinutes);

            // Swapping stop array order and reversing legs selects the exact same plan.
            var swappedStops = new[] { stops[1], stops[0] };
            var reversedLegs = (Leg[])legs.Clone();
            Array.Reverse(reversedLegs);
            Route.Result swapped = Route.Evaluate(Depot, 480, swappedStops, reversedLegs);

            Assert.AreEqual(first.Plan.Selected.FirstStopId, swapped.Plan.Selected.FirstStopId);
            Assert.AreEqual(first.Plan.Selected.SecondStopId, swapped.Plan.Selected.SecondStopId);
            Assert.AreEqual(first.Plan.Selected.ReturnMinute, swapped.Plan.Selected.ReturnMinute);
            Assert.AreEqual(first.Plan.Selected.TotalWaitMinutes, swapped.Plan.Selected.TotalWaitMinutes);
            Assert.AreEqual(first.Plan.Reason, swapped.Plan.Reason);

            // Candidates list keeps caller's input pair order.
            Assert.AreEqual("SALA-1", first.Candidates[0].FirstStopId);
            Assert.AreEqual("SALA-2", swapped.Candidates[0].FirstStopId);

            // Inputs stay untouched.
            Assert.AreEqual("SALA-1", stops[0].Id);
            Assert.AreEqual(500L, stops[0].WindowStartMinute);
            Assert.AreEqual("SALA-2", stops[1].Id);
            Assert.AreEqual(40L, stops[1].SetupMinutes);
            Assert.AreEqual(Depot, legs[0].FromId);
            Assert.AreEqual(25L, legs[0].Minutes);
        }

        private static void AssertInvalid(Route.Result result, Route.FailureReason expectedReason)
        {
            Assert.AreEqual(Route.Status.InvalidData, result.Outcome);
            Assert.AreEqual(expectedReason, result.Reason);
            Assert.IsNull(result.Plan);
            Assert.AreEqual(0, result.Candidates.Count);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.Detail));
        }
    }
}
