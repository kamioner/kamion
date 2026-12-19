using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9106: fictional Podlasie event-hire bay scheduler.
    // All time values are continuous whole simulation minutes with half-open windows [StartMinute, EndMinute).
    // No external dependencies beyond the standard library.
    public static class EventHireBay
    {
        public enum Outcome
        {
            InvalidData,
            NoBayAvailable,
            Scheduled
        }

        public readonly struct Window
        {
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Window(long startMinute, long endMinute)
            {
                StartMinute = startMinute;
                EndMinute = endMinute;
            }

            public long DurationMinutes => EndMinute - StartMinute;

            internal bool IsValid => StartMinute >= 0 && EndMinute > StartMinute;
        }

        public readonly struct Bay
        {
            public readonly string Id;
            public readonly Window WorkingHours;

            public Bay(string id, Window workingHours)
            {
                Id = id;
                WorkingHours = workingHours;
            }
        }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly string BayId;
            public readonly Window Window;

            public Reservation(string id, string bayId, Window window)
            {
                Id = id;
                BayId = bayId;
                Window = window;
            }
        }

        public readonly struct Allocation
        {
            public readonly string BayId;
            public readonly Window UnloadWindow;
            public readonly long WaitMinutes;
            public readonly IReadOnlyList<Window> MergedBusyIntervals;

            internal Allocation(
                string bayId,
                Window unloadWindow,
                long waitMinutes,
                IReadOnlyList<Window> mergedBusyIntervals)
            {
                BayId = bayId;
                UnloadWindow = unloadWindow;
                WaitMinutes = waitMinutes;
                MergedBusyIntervals = mergedBusyIntervals;
            }
        }

        public sealed class BayEvaluation
        {
            public readonly string BayId;
            public readonly Window WorkingHours;
            public readonly IReadOnlyList<Window> MergedBusyIntervals;
            public readonly Window? EarliestUnload;

            internal BayEvaluation(
                string bayId,
                Window workingHours,
                IReadOnlyList<Window> mergedBusyIntervals,
                Window? earliestUnload)
            {
                BayId = bayId;
                WorkingHours = workingHours;
                MergedBusyIntervals = mergedBusyIntervals;
                EarliestUnload = earliestUnload;
            }
        }

        public sealed class ScheduleResult
        {
            public readonly Outcome Status;
            public readonly Allocation? Best;
            public readonly IReadOnlyList<BayEvaluation> Bays;
            public readonly string Error;

            internal ScheduleResult(
                Outcome status,
                Allocation? best,
                IReadOnlyList<BayEvaluation> bays,
                string error)
            {
                Status = status;
                Best = best;
                Bays = bays;
                Error = error;
            }
        }

        private static readonly IReadOnlyList<BayEvaluation> EmptyBays =
            Array.AsReadOnly(Array.Empty<BayEvaluation>());

        private static readonly IReadOnlyList<Window> EmptyWindows =
            Array.AsReadOnly(Array.Empty<Window>());

        // Merges occupied intervals per bay, finds the earliest full unload window inside working hours
        // at or after arrivalMinute, and returns the best bay (ties broken by ordinal BayId).
        // Input collections are never mutated.
        public static ScheduleResult FindBestBay(
            long arrivalMinute,
            long unloadMinutes,
            IReadOnlyList<Bay> bays,
            IReadOnlyList<Reservation> reservations)
        {
            if (arrivalMinute < 0)
                return Invalid("arrival_negative");

            if (unloadMinutes <= 0)
                return Invalid("unload_non_positive");

            if (bays == null)
                return Invalid("bays_null");

            if (reservations == null)
                return Invalid("reservations_null");

            var bayMap = new SortedDictionary<string, Window>(StringComparer.Ordinal);
            var rawBusy = new Dictionary<string, List<Window>>(StringComparer.Ordinal);

            for (int i = 0; i < bays.Count; i++)
            {
                var bay = bays[i];
                if (string.IsNullOrWhiteSpace(bay.Id))
                    return Invalid("bay_id_blank");

                if (!bay.WorkingHours.IsValid)
                    return Invalid("bay_working_hours_invalid");

                if (bayMap.ContainsKey(bay.Id))
                    return Invalid("bay_id_duplicate");

                bayMap.Add(bay.Id, bay.WorkingHours);
                rawBusy.Add(bay.Id, new List<Window>());
            }

            var seenReservations = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < reservations.Count; i++)
            {
                var res = reservations[i];
                if (string.IsNullOrWhiteSpace(res.Id))
                    return Invalid("reservation_id_blank");

                if (!seenReservations.Add(res.Id))
                    return Invalid("reservation_id_duplicate");

                if (string.IsNullOrWhiteSpace(res.BayId))
                    return Invalid("reservation_bay_id_blank");

                if (!rawBusy.TryGetValue(res.BayId, out var list))
                    return Invalid("reservation_unknown_bay");

                if (!res.Window.IsValid)
                    return Invalid("reservation_window_invalid");

                list.Add(res.Window);
            }

            var evaluations = new List<BayEvaluation>(bayMap.Count);
            Allocation? best = null;

            foreach (var entry in bayMap)
            {
                string bayId = entry.Key;
                Window workingHours = entry.Value;
                var merged = MergeIntervals(rawBusy[bayId]);
                Window? slot = FindEarliestSlot(workingHours, arrivalMinute, unloadMinutes, merged);

                evaluations.Add(new BayEvaluation(bayId, workingHours, merged, slot));

                if (!slot.HasValue)
                    continue;

                var candidate = slot.Value;
                if (!best.HasValue || candidate.StartMinute < best.Value.UnloadWindow.StartMinute)
                {
                    // Guaranteed safe: candidate.StartMinute >= arrivalMinute >= 0.
                    long wait = candidate.StartMinute - arrivalMinute;
                    best = new Allocation(bayId, candidate, wait, merged);
                }
                // bayMap iterates in ordinal BayId order, so equal StartMinute keeps the smaller ordinal ID.
            }

            if (!best.HasValue)
                return new ScheduleResult(Outcome.NoBayAvailable, null, evaluations.AsReadOnly(), null);

            return new ScheduleResult(Outcome.Scheduled, best, evaluations.AsReadOnly(), null);
        }

        private static ScheduleResult Invalid(string error)
        {
            return new ScheduleResult(Outcome.InvalidData, null, EmptyBays, error);
        }

        private static IReadOnlyList<Window> MergeIntervals(List<Window> intervals)
        {
            if (intervals.Count == 0)
                return EmptyWindows;

            intervals.Sort((a, b) =>
            {
                int cmp = a.StartMinute.CompareTo(b.StartMinute);
                return cmp != 0 ? cmp : a.EndMinute.CompareTo(b.EndMinute);
            });

            var merged = new List<Window>(intervals.Count);
            long currentStart = intervals[0].StartMinute;
            long currentEnd = intervals[0].EndMinute;

            for (int i = 1; i < intervals.Count; i++)
            {
                var next = intervals[i];
                if (next.StartMinute <= currentEnd)
                {
                    if (next.EndMinute > currentEnd)
                        currentEnd = next.EndMinute;
                }
                else
                {
                    merged.Add(new Window(currentStart, currentEnd));
                    currentStart = next.StartMinute;
                    currentEnd = next.EndMinute;
                }
            }

            merged.Add(new Window(currentStart, currentEnd));
            return merged.AsReadOnly();
        }

        private static Window? FindEarliestSlot(
            Window workingHours,
            long arrivalMinute,
            long unloadMinutes,
            IReadOnlyList<Window> mergedBusy)
        {
            long workingStart = workingHours.StartMinute;
            long workingEnd = workingHours.EndMinute;
            long cursor = arrivalMinute > workingStart ? arrivalMinute : workingStart;

            if (cursor >= workingEnd)
                return null;

            for (int i = 0; i < mergedBusy.Count; i++)
            {
                var busy = mergedBusy[i];
                if (busy.EndMinute <= cursor)
                    continue;

                if (busy.StartMinute >= workingEnd)
                    break;

                if (busy.StartMinute > cursor)
                {
                    // Both operands are >= 0 and busy.StartMinute < workingEnd, so subtraction and addition cannot overflow.
                    if (busy.StartMinute - cursor >= unloadMinutes)
                        return new Window(cursor, cursor + unloadMinutes);
                }

                if (busy.EndMinute >= workingEnd)
                    return null;

                if (busy.EndMinute > cursor)
                    cursor = busy.EndMinute;
            }

            // Guaranteed safe: 0 <= cursor < workingEnd <= long.MaxValue.
            if (workingEnd - cursor >= unloadMinutes)
                return new Window(cursor, cursor + unloadMinutes);

            return null;
        }
    }
}
