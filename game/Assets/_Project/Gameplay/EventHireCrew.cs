using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9107: finds the first continuous interval of a required length on the
    // continuous integer simulation minute axis with at least minPeople active.
    // Intervals are half-open [StartMinute, EndMinute). Overlapping or adjacent
    // shifts of the same person are merged before counting headcount.
    // A crew handover at a minute boundary without a drop below minPeople preserves continuity.
    public static class EventHireCrew
    {
        public enum Status
        {
            Found,
            NotFound,
            InvalidInput
        }

        public enum ErrorReason
        {
            None,
            NullCrewIds,
            InvalidCrewId,
            DuplicateCrewId,
            NullShifts,
            UnknownPerson,
            InvalidShiftRange,
            InvalidMinPeople,
            InvalidRequiredMinutes
        }

        public readonly struct Shift : IEquatable<Shift>
        {
            public readonly string PersonId;
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Shift(string personId, long startMinute, long endMinute)
            {
                PersonId = personId;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }

            public bool Equals(Shift other)
            {
                return StringComparer.Ordinal.Equals(PersonId, other.PersonId)
                    && StartMinute == other.StartMinute
                    && EndMinute == other.EndMinute;
            }

            public override bool Equals(object obj)
            {
                return obj is Shift other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = PersonId == null ? 0 : StringComparer.Ordinal.GetHashCode(PersonId);
                    hash = (hash * 397) ^ StartMinute.GetHashCode();
                    hash = (hash * 397) ^ EndMinute.GetHashCode();
                    return hash;
                }
            }

            public override string ToString()
            {
                return (PersonId ?? "<null>") + " [" + StartMinute + ", " + EndMinute + ")";
            }
        }

        public readonly struct Window : IEquatable<Window>
        {
            public readonly long StartMinute;
            public readonly long EndMinute;

            public long DurationMinutes => checked(EndMinute - StartMinute);

            public Window(long startMinute, long endMinute)
            {
                StartMinute = startMinute;
                EndMinute = endMinute;
            }

            public bool Equals(Window other)
            {
                return StartMinute == other.StartMinute && EndMinute == other.EndMinute;
            }

            public override bool Equals(object obj)
            {
                return obj is Window other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return (StartMinute.GetHashCode() * 397) ^ EndMinute.GetHashCode();
                }
            }

            public override string ToString()
            {
                return "[" + StartMinute + ", " + EndMinute + ")";
            }
        }

        public readonly struct Segment
        {
            public readonly long StartMinute;
            public readonly long EndMinute;
            public readonly int Headcount;
            public readonly IReadOnlyList<string> PersonIds;

            internal Segment(long startMinute, long endMinute, int headcount, IReadOnlyList<string> personIds)
            {
                StartMinute = startMinute;
                EndMinute = endMinute;
                Headcount = headcount;
                PersonIds = personIds;
            }
        }

        public sealed class Result
        {
            public Status Status { get; }
            public ErrorReason Error { get; }
            public string ErrorMessage { get; }
            public Window? FirstWindow { get; }
            public Window? FirstQualifyingRun { get; }
            public int MinPeople { get; }
            public long RequiredMinutes { get; }
            public IReadOnlyList<Shift> MergedShifts { get; }
            public IReadOnlyList<Segment> Timeline { get; }

            internal Result(
                Status status,
                ErrorReason error,
                string errorMessage,
                Window? firstWindow,
                Window? firstQualifyingRun,
                int minPeople,
                long requiredMinutes,
                IReadOnlyList<Shift> mergedShifts,
                IReadOnlyList<Segment> timeline)
            {
                Status = status;
                Error = error;
                ErrorMessage = errorMessage;
                FirstWindow = firstWindow;
                FirstQualifyingRun = firstQualifyingRun;
                MinPeople = minPeople;
                RequiredMinutes = requiredMinutes;
                MergedShifts = mergedShifts;
                Timeline = timeline;
            }
        }

        private readonly struct TimelineEvent
        {
            public readonly long Minute;
            public readonly int Delta;
            public readonly string PersonId;

            public TimelineEvent(long minute, int delta, string personId)
            {
                Minute = minute;
                Delta = delta;
                PersonId = personId;
            }
        }

        private static readonly IReadOnlyList<Shift> EmptyShifts = Array.Empty<Shift>();
        private static readonly IReadOnlyList<Segment> EmptyTimeline = Array.Empty<Segment>();

        public static Result FindFirstWindow(
            IReadOnlyList<string> crewIds,
            IReadOnlyList<Shift> shifts,
            int minPeople,
            long requiredMinutes)
        {
            if (minPeople <= 0)
                return Invalid(ErrorReason.InvalidMinPeople, "minPeople must be positive.", minPeople, requiredMinutes);

            if (requiredMinutes <= 0)
                return Invalid(ErrorReason.InvalidRequiredMinutes, "requiredMinutes must be positive.", minPeople, requiredMinutes);

            if (crewIds == null)
                return Invalid(ErrorReason.NullCrewIds, "crewIds cannot be null.", minPeople, requiredMinutes);

            var roster = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < crewIds.Count; i++)
            {
                string id = crewIds[i];
                if (!IsValidId(id))
                    return Invalid(ErrorReason.InvalidCrewId, "Crew ID must be nonblank and trimmed.", minPeople, requiredMinutes);

                if (!roster.Add(id))
                    return Invalid(ErrorReason.DuplicateCrewId, "Duplicate crew ID: " + id, minPeople, requiredMinutes);
            }

            if (shifts == null)
                return Invalid(ErrorReason.NullShifts, "shifts cannot be null.", minPeople, requiredMinutes);

            var byPerson = new SortedDictionary<string, List<Shift>>(StringComparer.Ordinal);
            for (int i = 0; i < shifts.Count; i++)
            {
                Shift shift = shifts[i];
                if (!IsValidId(shift.PersonId))
                    return Invalid(ErrorReason.InvalidCrewId, "Shift person ID must be nonblank and trimmed.", minPeople, requiredMinutes);

                if (!roster.Contains(shift.PersonId))
                    return Invalid(ErrorReason.UnknownPerson, "Shift references unknown crew ID: " + shift.PersonId, minPeople, requiredMinutes);

                if (shift.StartMinute < 0 || shift.EndMinute <= shift.StartMinute)
                    return Invalid(ErrorReason.InvalidShiftRange, "Shift range must satisfy 0 <= StartMinute < EndMinute.", minPeople, requiredMinutes);

                List<Shift> personShifts;
                if (!byPerson.TryGetValue(shift.PersonId, out personShifts))
                {
                    personShifts = new List<Shift>();
                    byPerson.Add(shift.PersonId, personShifts);
                }

                personShifts.Add(shift);
            }

            var mergedShifts = new List<Shift>();
            foreach (KeyValuePair<string, List<Shift>> entry in byPerson)
            {
                List<Shift> personShifts = entry.Value;
                personShifts.Sort(CompareShiftsByStartThenEnd);

                long curStart = personShifts[0].StartMinute;
                long curEnd = personShifts[0].EndMinute;
                for (int i = 1; i < personShifts.Count; i++)
                {
                    Shift next = personShifts[i];
                    if (next.StartMinute <= curEnd)
                    {
                        if (next.EndMinute > curEnd)
                            curEnd = next.EndMinute;
                    }
                    else
                    {
                        mergedShifts.Add(new Shift(entry.Key, curStart, curEnd));
                        curStart = next.StartMinute;
                        curEnd = next.EndMinute;
                    }
                }

                mergedShifts.Add(new Shift(entry.Key, curStart, curEnd));
            }

            if (mergedShifts.Count == 0)
            {
                return new Result(
                    Status.NotFound,
                    ErrorReason.None,
                    null,
                    null,
                    null,
                    minPeople,
                    requiredMinutes,
                    EmptyShifts,
                    EmptyTimeline);
            }

            var events = new List<TimelineEvent>(checked(mergedShifts.Count * 2));
            for (int i = 0; i < mergedShifts.Count; i++)
            {
                Shift s = mergedShifts[i];
                events.Add(new TimelineEvent(s.StartMinute, 1, s.PersonId));
                events.Add(new TimelineEvent(s.EndMinute, -1, s.PersonId));
            }

            events.Sort(CompareTimelineEvents);

            var activePeople = new SortedSet<string>(StringComparer.Ordinal);
            var timeline = new List<Segment>();

            bool hasPrev = false;
            long prevMinute = 0;
            bool inRun = false;
            long runStart = 0;
            long runEnd = 0;
            bool found = false;
            Window? firstWindow = null;
            Window? firstQualifyingRun = null;

            int index = 0;
            while (index < events.Count)
            {
                long minute = events[index].Minute;

                if (hasPrev && prevMinute < minute)
                {
                    int headcount = activePeople.Count;
                    if (headcount > 0)
                    {
                        var snapshot = new List<string>(activePeople).AsReadOnly();
                        timeline.Add(new Segment(prevMinute, minute, headcount, snapshot));
                    }

                    if (headcount >= minPeople)
                    {
                        if (!inRun)
                        {
                            inRun = true;
                            runStart = prevMinute;
                        }

                        runEnd = minute;
                    }
                    else if (inRun)
                    {
                        TryRecordQualifyingRun(
                            runStart,
                            runEnd,
                            requiredMinutes,
                            ref found,
                            ref firstWindow,
                            ref firstQualifyingRun);
                        inRun = false;
                    }
                }

                // Apply all arrivals and departures at this exact minute together so
                // a crew handover that preserves headcount >= minPeople does not break the run.
                while (index < events.Count && events[index].Minute == minute)
                {
                    TimelineEvent ev = events[index];
                    if (ev.Delta < 0)
                        activePeople.Remove(ev.PersonId);
                    else
                        activePeople.Add(ev.PersonId);
                    index++;
                }

                prevMinute = minute;
                hasPrev = true;
            }

            if (inRun)
            {
                TryRecordQualifyingRun(
                    runStart,
                    runEnd,
                    requiredMinutes,
                    ref found,
                    ref firstWindow,
                    ref firstQualifyingRun);
            }

            return new Result(
                found ? Status.Found : Status.NotFound,
                ErrorReason.None,
                null,
                firstWindow,
                firstQualifyingRun,
                minPeople,
                requiredMinutes,
                mergedShifts.AsReadOnly(),
                timeline.AsReadOnly());
        }

        private static void TryRecordQualifyingRun(
            long runStart,
            long runEnd,
            long requiredMinutes,
            ref bool found,
            ref Window? firstWindow,
            ref Window? firstQualifyingRun)
        {
            if (found)
                return;

            long runDuration = checked(runEnd - runStart);
            if (runDuration >= requiredMinutes)
            {
                found = true;
                firstQualifyingRun = new Window(runStart, runEnd);
                firstWindow = new Window(runStart, checked(runStart + requiredMinutes));
            }
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static int CompareShiftsByStartThenEnd(Shift a, Shift b)
        {
            int cmp = a.StartMinute.CompareTo(b.StartMinute);
            if (cmp != 0)
                return cmp;
            return a.EndMinute.CompareTo(b.EndMinute);
        }

        private static int CompareTimelineEvents(TimelineEvent a, TimelineEvent b)
        {
            int cmp = a.Minute.CompareTo(b.Minute);
            if (cmp != 0)
                return cmp;
            cmp = a.Delta.CompareTo(b.Delta);
            if (cmp != 0)
                return cmp;
            return StringComparer.Ordinal.Compare(a.PersonId, b.PersonId);
        }

        private static Result Invalid(ErrorReason error, string message, int minPeople, long requiredMinutes)
        {
            return new Result(
                Status.InvalidInput,
                error,
                message,
                null,
                null,
                minPeople,
                requiredMinutes,
                EmptyShifts,
                EmptyTimeline);
        }
    }
}
