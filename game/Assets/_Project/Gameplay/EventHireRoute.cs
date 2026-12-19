using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9108: compares both visit orders for two event-hire deliveries from one depot.
    // Units: continuous integer simulation minutes with half-open delivery windows [od, do).
    // Setup ending exactly at WindowEndMinute fits; ending after WindowEndMinute fails.
    // Winning rule among feasible orders: earlier ReturnMinute, then smaller TotalWaitMinutes,
    // then lexicographically smaller first stop ID (StringComparer.Ordinal).
    public static class EventHireRoute
    {
        public enum Status
        {
            Planned,
            NoSolution,
            InvalidData
        }

        public enum FailureReason
        {
            None,
            MissingInput,
            InvalidDepot,
            InvalidDeparture,
            InvalidStopCount,
            InvalidStop,
            DuplicateId,
            InvalidLeg,
            DuplicateLeg,
            MissingLeg,
            Overflow,
            BothOrdersMissedWindow
        }

        public enum OrderOutcome
        {
            Feasible,
            ArrivedAtOrAfterClose,
            SetupEndsAfterClose
        }

        public enum SelectionReason
        {
            OnlyFeasibleOrder,
            EarlierReturn,
            LessWait,
            OrdinalId
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long WindowStartMinute;
            public readonly long WindowEndMinute;
            public readonly long SetupMinutes;

            public Stop(string id, long windowStartMinute, long windowEndMinute, long setupMinutes)
            {
                Id = id;
                WindowStartMinute = windowStartMinute;
                WindowEndMinute = windowEndMinute;
                SetupMinutes = setupMinutes;
            }
        }

        public readonly struct TravelLeg
        {
            public readonly string FromId;
            public readonly string ToId;
            public readonly long Minutes;

            public TravelLeg(string fromId, string toId, long minutes)
            {
                FromId = fromId;
                ToId = toId;
                Minutes = minutes;
            }
        }

        public readonly struct Visit
        {
            public readonly string StopId;
            public readonly long LegMinutes;
            public readonly long ArrivalMinute;
            public readonly long WaitMinutes;
            public readonly long? SetupStartMinute;
            public readonly long? SetupEndMinute;
            public readonly OrderOutcome Outcome;

            internal Visit(string stopId, long legMinutes, long arrivalMinute, long waitMinutes,
                long? setupStartMinute, long? setupEndMinute, OrderOutcome outcome)
            {
                StopId = stopId;
                LegMinutes = legMinutes;
                ArrivalMinute = arrivalMinute;
                WaitMinutes = waitMinutes;
                SetupStartMinute = setupStartMinute;
                SetupEndMinute = setupEndMinute;
                Outcome = outcome;
            }
        }

        public sealed class Candidate
        {
            public string FirstStopId { get; }
            public string SecondStopId { get; }
            public bool IsFeasible { get; }
            public OrderOutcome Outcome { get; }
            public string FailedStopId { get; }
            public IReadOnlyList<Visit> Visits { get; }
            public long TotalTravelMinutes { get; }
            public long TotalWaitMinutes { get; }
            public long TotalSetupMinutes { get; }
            public long ReturnLegMinutes { get; }
            public long? ReturnMinute { get; }

            internal Candidate(string firstStopId, string secondStopId, bool isFeasible,
                OrderOutcome outcome, string failedStopId, List<Visit> visits,
                long totalTravelMinutes, long totalWaitMinutes, long totalSetupMinutes,
                long returnLegMinutes, long? returnMinute)
            {
                FirstStopId = firstStopId;
                SecondStopId = secondStopId;
                IsFeasible = isFeasible;
                Outcome = outcome;
                FailedStopId = failedStopId;
                Visits = visits.AsReadOnly();
                TotalTravelMinutes = totalTravelMinutes;
                TotalWaitMinutes = totalWaitMinutes;
                TotalSetupMinutes = totalSetupMinutes;
                ReturnLegMinutes = returnLegMinutes;
                ReturnMinute = returnMinute;
            }
        }

        public sealed class Plan
        {
            public string DepotId { get; }
            public long DepartureMinute { get; }
            public Candidate Selected { get; }
            public Candidate Alternative { get; }
            public SelectionReason Reason { get; }
            public IReadOnlyList<Candidate> Candidates { get; }

            internal Plan(string depotId, long departureMinute, Candidate selected,
                Candidate alternative, SelectionReason reason, List<Candidate> candidates)
            {
                DepotId = depotId;
                DepartureMinute = departureMinute;
                Selected = selected;
                Alternative = alternative;
                Reason = reason;
                Candidates = candidates.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public Status Outcome { get; }
            public FailureReason Reason { get; }
            public string Detail { get; }
            public Plan Plan { get; }
            public IReadOnlyList<Candidate> Candidates { get; }

            internal Result(Status outcome, FailureReason reason, string detail,
                Plan plan, IReadOnlyList<Candidate> candidates)
            {
                Outcome = outcome;
                Reason = reason;
                Detail = detail;
                Plan = plan;
                Candidates = candidates;
            }
        }

        private readonly struct LegKey : IEquatable<LegKey>
        {
            public readonly string FromId;
            public readonly string ToId;

            public LegKey(string fromId, string toId)
            {
                FromId = fromId;
                ToId = toId;
            }

            public bool Equals(LegKey other) =>
                string.Equals(FromId, other.FromId, StringComparison.Ordinal) &&
                string.Equals(ToId, other.ToId, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is LegKey other && Equals(other);

            public override int GetHashCode()
            {
                int h1 = StringComparer.Ordinal.GetHashCode(FromId ?? string.Empty);
                int h2 = StringComparer.Ordinal.GetHashCode(ToId ?? string.Empty);
                return unchecked((h1 * 397) ^ h2);
            }
        }

        // Pure evaluation: inputs are never mutated, and validation errors return InvalidData
        // rather than NoSolution. Candidates always preserve input pair order:
        // [stops[0]->stops[1], stops[1]->stops[0]].
        public static Result Evaluate(
            string depotId,
            long departureMinute,
            IReadOnlyList<Stop> stops,
            IReadOnlyList<TravelLeg> legs)
        {
            if (stops == null || legs == null)
                return Invalid(FailureReason.MissingInput, "Stops and legs collections must not be null.");

            if (!IsValidId(depotId))
                return Invalid(FailureReason.InvalidDepot, "Depot ID must be nonblank and trimmed.");

            if (departureMinute < 0)
                return Invalid(FailureReason.InvalidDeparture, "Departure minute must be nonnegative.");

            if (stops.Count != 2)
                return Invalid(FailureReason.InvalidStopCount, "Exactly two delivery stops are required.");

            Stop s0 = stops[0];
            Stop s1 = stops[1];

            if (!ValidateStop(s0, out string stopError) || !ValidateStop(s1, out stopError))
                return Invalid(FailureReason.InvalidStop, stopError);

            if (string.Equals(s0.Id, depotId, StringComparison.Ordinal) ||
                string.Equals(s1.Id, depotId, StringComparison.Ordinal))
                return Invalid(FailureReason.DuplicateId, "Delivery stop ID must differ from depot ID.");

            if (string.Equals(s0.Id, s1.Id, StringComparison.Ordinal))
                return Invalid(FailureReason.DuplicateId, "Delivery stop IDs must be unique.");

            var nodes = new HashSet<string>(StringComparer.Ordinal) { depotId, s0.Id, s1.Id };
            var legMap = new Dictionary<LegKey, long>(6);

            foreach (TravelLeg leg in legs)
            {
                if (!IsValidId(leg.FromId) || !IsValidId(leg.ToId))
                    return Invalid(FailureReason.InvalidLeg, "Leg endpoint IDs must be nonblank and trimmed.");

                if (string.Equals(leg.FromId, leg.ToId, StringComparison.Ordinal))
                    return Invalid(FailureReason.InvalidLeg, "Self-loop travel legs are not allowed.");

                if (leg.Minutes < 0)
                    return Invalid(FailureReason.InvalidLeg, "Travel leg minutes must be nonnegative.");

                if (!nodes.Contains(leg.FromId) || !nodes.Contains(leg.ToId))
                    return Invalid(FailureReason.InvalidLeg, "Travel leg references an unknown location ID.");

                var key = new LegKey(leg.FromId, leg.ToId);
                if (legMap.ContainsKey(key))
                    return Invalid(FailureReason.DuplicateLeg, "Duplicate directional travel leg definition.");

                legMap.Add(key, leg.Minutes);
            }

            if (!TryGetLeg(legMap, depotId, s0.Id, out long dTo0) ||
                !TryGetLeg(legMap, s0.Id, s1.Id, out long leg0To1) ||
                !TryGetLeg(legMap, s1.Id, depotId, out long leg1ToD) ||
                !TryGetLeg(legMap, depotId, s1.Id, out long dTo1) ||
                !TryGetLeg(legMap, s1.Id, s0.Id, out long leg1To0) ||
                !TryGetLeg(legMap, s0.Id, depotId, out long leg0ToD))
            {
                return Invalid(FailureReason.MissingLeg, "All six directional travel legs are required.");
            }

            // Evaluate both orders completely so overflow detection is independent of stop order.
            if (!EvaluateOrder(departureMinute, s0, s1, dTo0, leg0To1, leg1ToD, out Candidate firstOrder, out string overflowError))
                return Invalid(FailureReason.Overflow, overflowError);

            if (!EvaluateOrder(departureMinute, s1, s0, dTo1, leg1To0, leg0ToD, out Candidate secondOrder, out overflowError))
                return Invalid(FailureReason.Overflow, overflowError);

            var candidates = new List<Candidate>(2) { firstOrder, secondOrder };

            if (!firstOrder.IsFeasible && !secondOrder.IsFeasible)
            {
                return new Result(
                    Status.NoSolution,
                    FailureReason.BothOrdersMissedWindow,
                    "Neither visit order completes both setups within their windows.",
                    null,
                    candidates.AsReadOnly());
            }

            Candidate selected;
            Candidate alternative;
            SelectionReason selectionReason;

            if (firstOrder.IsFeasible && !secondOrder.IsFeasible)
            {
                selected = firstOrder;
                alternative = secondOrder;
                selectionReason = SelectionReason.OnlyFeasibleOrder;
            }
            else if (!firstOrder.IsFeasible && secondOrder.IsFeasible)
            {
                selected = secondOrder;
                alternative = firstOrder;
                selectionReason = SelectionReason.OnlyFeasibleOrder;
            }
            else
            {
                long r1 = firstOrder.ReturnMinute.Value;
                long r2 = secondOrder.ReturnMinute.Value;
                if (r1 != r2)
                {
                    bool pickFirst = r1 < r2;
                    selected = pickFirst ? firstOrder : secondOrder;
                    alternative = pickFirst ? secondOrder : firstOrder;
                    selectionReason = SelectionReason.EarlierReturn;
                }
                else if (firstOrder.TotalWaitMinutes != secondOrder.TotalWaitMinutes)
                {
                    bool pickFirst = firstOrder.TotalWaitMinutes < secondOrder.TotalWaitMinutes;
                    selected = pickFirst ? firstOrder : secondOrder;
                    alternative = pickFirst ? secondOrder : firstOrder;
                    selectionReason = SelectionReason.LessWait;
                }
                else
                {
                    int cmp = string.CompareOrdinal(firstOrder.FirstStopId, secondOrder.FirstStopId);
                    bool pickFirst = cmp <= 0;
                    selected = pickFirst ? firstOrder : secondOrder;
                    alternative = pickFirst ? secondOrder : firstOrder;
                    selectionReason = SelectionReason.OrdinalId;
                }
            }

            var plan = new Plan(depotId, departureMinute, selected, alternative, selectionReason, candidates);
            return new Result(Status.Planned, FailureReason.None, null, plan, plan.Candidates);
        }

        private static bool EvaluateOrder(
            long departureMinute,
            Stop first,
            Stop second,
            long legToFirst,
            long legFirstToSecond,
            long legSecondToDepot,
            out Candidate candidate,
            out string overflowError)
        {
            candidate = null;
            overflowError = null;

            if (!TryAdd(legToFirst, legFirstToSecond, out long travel12) ||
                !TryAdd(travel12, legSecondToDepot, out long totalTravel))
            {
                overflowError = "Arithmetic overflow while summing total travel minutes.";
                return false;
            }

            var visits = new List<Visit>(2);

            if (!SimulateVisit(departureMinute, first, legToFirst, out Visit firstVisit, out overflowError))
                return false;

            visits.Add(firstVisit);

            if (firstVisit.Outcome != OrderOutcome.Feasible)
            {
                candidate = new Candidate(
                    first.Id,
                    second.Id,
                    false,
                    firstVisit.Outcome,
                    first.Id,
                    visits,
                    totalTravel,
                    firstVisit.WaitMinutes,
                    0,
                    legSecondToDepot,
                    null);
                return true;
            }

            long firstEnd = firstVisit.SetupEndMinute.Value;
            if (!SimulateVisit(firstEnd, second, legFirstToSecond, out Visit secondVisit, out overflowError))
                return false;

            visits.Add(secondVisit);

            if (!TryAdd(firstVisit.WaitMinutes, secondVisit.WaitMinutes, out long totalWait))
            {
                overflowError = "Arithmetic overflow while summing total wait minutes.";
                return false;
            }

            if (secondVisit.Outcome != OrderOutcome.Feasible)
            {
                candidate = new Candidate(
                    first.Id,
                    second.Id,
                    false,
                    secondVisit.Outcome,
                    second.Id,
                    visits,
                    totalTravel,
                    totalWait,
                    first.SetupMinutes,
                    legSecondToDepot,
                    null);
                return true;
            }

            if (!TryAdd(first.SetupMinutes, second.SetupMinutes, out long totalSetup))
            {
                overflowError = "Arithmetic overflow while summing total setup minutes.";
                return false;
            }

            long secondEnd = secondVisit.SetupEndMinute.Value;
            if (!TryAdd(secondEnd, legSecondToDepot, out long returnMinute))
            {
                overflowError = "Arithmetic overflow while computing depot return minute.";
                return false;
            }

            candidate = new Candidate(
                first.Id,
                second.Id,
                true,
                OrderOutcome.Feasible,
                null,
                visits,
                totalTravel,
                totalWait,
                totalSetup,
                legSecondToDepot,
                returnMinute);
            return true;
        }

        private static bool SimulateVisit(
            long previousDepartureMinute,
            Stop stop,
            long legMinutes,
            out Visit visit,
            out string overflowError)
        {
            visit = default;
            overflowError = null;

            if (!TryAdd(previousDepartureMinute, legMinutes, out long arrival))
            {
                overflowError = "Arithmetic overflow while computing arrival minute at " + stop.Id + ".";
                return false;
            }

            if (arrival >= stop.WindowEndMinute)
            {
                visit = new Visit(stop.Id, legMinutes, arrival, 0, null, null, OrderOutcome.ArrivedAtOrAfterClose);
                return true;
            }

            long wait = arrival < stop.WindowStartMinute ? stop.WindowStartMinute - arrival : 0;
            long setupStart = arrival < stop.WindowStartMinute ? stop.WindowStartMinute : arrival;

            if (!TryAdd(setupStart, stop.SetupMinutes, out long setupEnd))
            {
                overflowError = "Arithmetic overflow while computing setup end minute at " + stop.Id + ".";
                return false;
            }

            OrderOutcome outcome = setupEnd > stop.WindowEndMinute
                ? OrderOutcome.SetupEndsAfterClose
                : OrderOutcome.Feasible;

            visit = new Visit(stop.Id, legMinutes, arrival, wait, setupStart, setupEnd, outcome);
            return true;
        }

        private static bool ValidateStop(Stop stop, out string error)
        {
            if (!IsValidId(stop.Id))
            {
                error = "Stop ID must be nonblank and trimmed.";
                return false;
            }

            if (stop.WindowStartMinute < 0)
            {
                error = "Stop window start minute must be nonnegative.";
                return false;
            }

            if (stop.WindowEndMinute <= stop.WindowStartMinute)
            {
                error = "Stop window end minute must be greater than window start minute.";
                return false;
            }

            if (stop.SetupMinutes <= 0)
            {
                error = "Stop setup minutes must be positive.";
                return false;
            }

            error = null;
            return true;
        }

        private static bool TryGetLeg(Dictionary<LegKey, long> legMap, string fromId, string toId, out long minutes) =>
            legMap.TryGetValue(new LegKey(fromId, toId), out minutes);

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static bool TryAdd(long a, long b, out long sum)
        {
            if (b > long.MaxValue - a)
            {
                sum = 0;
                return false;
            }

            sum = a + b;
            return true;
        }

        private static Result Invalid(FailureReason reason, string detail) =>
            new Result(Status.InvalidData, reason, detail, null, Array.Empty<Candidate>());
    }
}
