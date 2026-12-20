using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9109: backward calculation of the latest warehouse departure for a fixed stop list
    // so that every setup finishes within its crew's [Start, End) shift windows and the final
    // setup completes at or before event opening. Pure C# with no dependencies on other cards.
    // All times and durations are integer simulation minutes (>= 0).
    public static class EventHireDeadline
    {
        public enum Outcome
        {
            InvalidData,
            Infeasible,
            Feasible
        }

        public enum InfeasibleReason
        {
            None,
            NoMatchingCrewWindow,
            DepartureBeforeEarliest
        }

        public enum LimitReason
        {
            EventOpening,
            CrewWindow
        }

        public readonly struct CrewWindow
        {
            public readonly string Id;
            public readonly string CrewId;
            public readonly long StartMinute;
            public readonly long EndMinute;

            // Half-open interval [StartMinute, EndMinute).
            public CrewWindow(string id, string crewId, long startMinute, long endMinute)
            {
                Id = id;
                CrewId = crewId;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly string CrewId;
            public readonly long TravelMinutes;
            public readonly long SetupMinutes;

            // TravelMinutes starts at the warehouse for stop 0, otherwise at the previous stop.
            public Stop(string id, string crewId, long travelMinutes, long setupMinutes)
            {
                Id = id;
                CrewId = crewId;
                TravelMinutes = travelMinutes;
                SetupMinutes = setupMinutes;
            }
        }

        public readonly struct StopPlan
        {
            public readonly string StopId;
            public readonly string CrewId;
            public readonly long LatestArrivalMinute;
            public readonly long SetupStartMinute;
            public readonly long SetupEndMinute;
            public readonly long WindowStartMinute;
            public readonly long WindowEndMinute;
            public readonly long SlackAfterSetupMinutes;
            public readonly bool LimitedByCrewWindow;

            internal StopPlan(
                string stopId,
                string crewId,
                long setupStartMinute,
                long setupEndMinute,
                long windowStartMinute,
                long windowEndMinute,
                long slackAfterSetupMinutes,
                bool limitedByCrewWindow)
            {
                StopId = stopId;
                CrewId = crewId;
                LatestArrivalMinute = setupStartMinute;
                SetupStartMinute = setupStartMinute;
                SetupEndMinute = setupEndMinute;
                WindowStartMinute = windowStartMinute;
                WindowEndMinute = windowEndMinute;
                SlackAfterSetupMinutes = slackAfterSetupMinutes;
                LimitedByCrewWindow = limitedByCrewWindow;
            }
        }

        public sealed class Schedule
        {
            public readonly long LatestDepartureMinute;
            public readonly long DepartureSlackMinutes;
            public readonly long FinalFinishMinute;
            public readonly long EventOpenMinute;
            public readonly long TotalTravelMinutes;
            public readonly long TotalSetupMinutes;
            public readonly long TotalSlackAfterSetupMinutes;
            public readonly string LimitingStopId;
            public readonly LimitReason LimitingReason;
            public readonly IReadOnlyList<StopPlan> Stops;

            internal Schedule(
                long latestDepartureMinute,
                long departureSlackMinutes,
                long finalFinishMinute,
                long eventOpenMinute,
                long totalTravelMinutes,
                long totalSetupMinutes,
                long totalSlackAfterSetupMinutes,
                string limitingStopId,
                LimitReason limitingReason,
                StopPlan[] stops)
            {
                LatestDepartureMinute = latestDepartureMinute;
                DepartureSlackMinutes = departureSlackMinutes;
                FinalFinishMinute = finalFinishMinute;
                EventOpenMinute = eventOpenMinute;
                TotalTravelMinutes = totalTravelMinutes;
                TotalSetupMinutes = totalSetupMinutes;
                TotalSlackAfterSetupMinutes = totalSlackAfterSetupMinutes;
                LimitingStopId = limitingStopId;
                LimitingReason = limitingReason;
                Stops = Array.AsReadOnly(stops);
            }
        }

        public sealed class Evaluation
        {
            public readonly Outcome Status;
            public readonly InfeasibleReason FailureReason;
            public readonly string BlockingStopId;
            public readonly Schedule Result;

            internal Evaluation(
                Outcome status,
                InfeasibleReason failureReason,
                string blockingStopId,
                Schedule result)
            {
                Status = status;
                FailureReason = failureReason;
                BlockingStopId = blockingStopId;
                Result = result;
            }
        }

        private readonly struct Interval
        {
            public readonly long Start;
            public readonly long End;

            public Interval(long start, long end)
            {
                Start = start;
                End = end;
            }
        }

        public static Evaluation Calculate(
            long earliestDepartureMinute,
            long eventOpenMinute,
            IReadOnlyList<Stop> stops,
            IReadOnlyList<CrewWindow> crewWindows)
        {
            if (earliestDepartureMinute < 0 || eventOpenMinute < 0 ||
                stops == null || stops.Count == 0 ||
                crewWindows == null || crewWindows.Count == 0)
            {
                return Invalid();
            }

            // Validate and group crew shift windows without mutating caller inputs.
            var windowIds = new HashSet<string>(StringComparer.Ordinal);
            var rawByCrew = new Dictionary<string, List<CrewWindow>>(StringComparer.Ordinal);
            for (int i = 0; i < crewWindows.Count; i++)
            {
                CrewWindow w = crewWindows[i];
                if (!IsValidId(w.Id) || !IsValidId(w.CrewId) ||
                    !windowIds.Add(w.Id) ||
                    w.StartMinute < 0 || w.EndMinute <= w.StartMinute)
                {
                    return Invalid();
                }

                if (!rawByCrew.TryGetValue(w.CrewId, out List<CrewWindow> list))
                {
                    list = new List<CrewWindow>();
                    rawByCrew.Add(w.CrewId, list);
                }

                list.Add(w);
            }

            // Validate stop definitions, references, duplicates, and duration sum overflow.
            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            long totalTravel = 0;
            long totalSetup = 0;
            try
            {
                for (int i = 0; i < stops.Count; i++)
                {
                    Stop s = stops[i];
                    if (!IsValidId(s.Id) || !IsValidId(s.CrewId) ||
                        !stopIds.Add(s.Id) ||
                        !rawByCrew.ContainsKey(s.CrewId) ||
                        s.TravelMinutes < 0 || s.SetupMinutes < 0)
                    {
                        return Invalid();
                    }

                    totalTravel = checked(totalTravel + s.TravelMinutes);
                    totalSetup = checked(totalSetup + s.SetupMinutes);
                }

                _ = checked(totalTravel + totalSetup);
            }
            catch (OverflowException)
            {
                return Invalid();
            }

            // Merge touching or overlapping windows per crew in deterministic ordinal tie order.
            var mergedByCrew = new Dictionary<string, List<Interval>>(rawByCrew.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, List<CrewWindow>> pair in rawByCrew)
            {
                List<CrewWindow> list = pair.Value;
                list.Sort(CompareWindows);

                var merged = new List<Interval>(list.Count);
                long currentStart = list[0].StartMinute;
                long currentEnd = list[0].EndMinute;
                for (int i = 1; i < list.Count; i++)
                {
                    CrewWindow next = list[i];
                    if (next.StartMinute <= currentEnd)
                    {
                        if (next.EndMinute > currentEnd)
                        {
                            currentEnd = next.EndMinute;
                        }
                    }
                    else
                    {
                        merged.Add(new Interval(currentStart, currentEnd));
                        currentStart = next.StartMinute;
                        currentEnd = next.EndMinute;
                    }
                }

                merged.Add(new Interval(currentStart, currentEnd));
                mergedByCrew.Add(pair.Key, merged);
            }

            // Backward pass preserving the input stop order in the output plan.
            var plan = new StopPlan[stops.Count];
            long limit = eventOpenMinute;
            long totalSlack = 0;
            string limitingStopId = stops[stops.Count - 1].Id;
            LimitReason limitingReason = LimitReason.EventOpening;
            long latestDeparture = 0;

            try
            {
                for (int i = stops.Count - 1; i >= 0; i--)
                {
                    Stop stop = stops[i];
                    List<Interval> windows = mergedByCrew[stop.CrewId];

                    int chosenIndex = -1;
                    long setupStart = 0;
                    long setupEnd = 0;
                    for (int w = windows.Count - 1; w >= 0; w--)
                    {
                        Interval iv = windows[w];
                        long effectiveEnd = iv.End < limit ? iv.End : limit;
                        if (effectiveEnd < iv.Start)
                        {
                            continue;
                        }

                        if (effectiveEnd - iv.Start >= stop.SetupMinutes)
                        {
                            chosenIndex = w;
                            setupEnd = effectiveEnd;
                            setupStart = effectiveEnd - stop.SetupMinutes;
                            break;
                        }
                    }

                    if (chosenIndex < 0)
                    {
                        return Infeasible(InfeasibleReason.NoMatchingCrewWindow, stop.Id);
                    }

                    Interval chosen = windows[chosenIndex];
                    long slackAfter = limit - setupEnd;
                    bool limitedByWindow = chosen.End < limit;
                    if (limitedByWindow)
                    {
                        limitingStopId = stop.Id;
                        limitingReason = LimitReason.CrewWindow;
                    }

                    totalSlack = checked(totalSlack + slackAfter);
                    plan[i] = new StopPlan(
                        stop.Id,
                        stop.CrewId,
                        setupStart,
                        setupEnd,
                        chosen.Start,
                        chosen.End,
                        slackAfter,
                        limitedByWindow);

                    if (setupStart < stop.TravelMinutes)
                    {
                        return Infeasible(InfeasibleReason.DepartureBeforeEarliest, stop.Id);
                    }

                    long prevLatest = setupStart - stop.TravelMinutes;
                    if (i == 0)
                    {
                        latestDeparture = prevLatest;
                    }
                    else
                    {
                        limit = prevLatest;
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid();
            }

            if (latestDeparture < earliestDepartureMinute)
            {
                return Infeasible(InfeasibleReason.DepartureBeforeEarliest, stops[0].Id);
            }

            long departureSlack = latestDeparture - earliestDepartureMinute;
            long finalFinish = plan[plan.Length - 1].SetupEndMinute;
            var schedule = new Schedule(
                latestDeparture,
                departureSlack,
                finalFinish,
                eventOpenMinute,
                totalTravel,
                totalSetup,
                totalSlack,
                limitingStopId,
                limitingReason,
                plan);
            return new Evaluation(Outcome.Feasible, InfeasibleReason.None, null, schedule);
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && id.Trim() == id;
        }

        private static int CompareWindows(CrewWindow a, CrewWindow b)
        {
            int cmp = a.StartMinute.CompareTo(b.StartMinute);
            if (cmp != 0)
            {
                return cmp;
            }

            cmp = a.EndMinute.CompareTo(b.EndMinute);
            if (cmp != 0)
            {
                return cmp;
            }

            return string.CompareOrdinal(a.Id, b.Id);
        }

        private static Evaluation Invalid()
        {
            return new Evaluation(Outcome.InvalidData, InfeasibleReason.None, null, null);
        }

        private static Evaluation Infeasible(InfeasibleReason reason, string blockingStopId)
        {
            return new Evaluation(Outcome.Infeasible, reason, blockingStopId, null);
        }
    }
}
