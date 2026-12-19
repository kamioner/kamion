using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayReadingRoom
    {
        public enum Outcome { InvalidData, NoSlot, Scheduled }

        public readonly struct Meeting
        {
            public readonly string Id;
            public readonly long Start, End;

            public Meeting(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        // Continuous simulation minutes, half-open intervals. A blocked cargo has no outcome.
        public static (CargoFit.Verdict Fit, Outcome? Status, (long Start, long End)? Slot)
            FindEarliest(CargoFit.Feature? declared, long arrival, long duration,
                long open, long close, IReadOnlyList<Meeting> meetings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (arrival < 0 || duration <= 0 || open < 0 || close <= open || meetings == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Meeting>();
            foreach (var meeting in meetings)
            {
                if (string.IsNullOrWhiteSpace(meeting.Id) || !ids.Add(meeting.Id) ||
                    meeting.Start < 0 || meeting.End <= meeting.Start)
                    return (fit, Outcome.InvalidData, null);

                if (meeting.End > open && meeting.Start < close)
                    ordered.Add(meeting);
            }

            ordered.Sort((a, b) =>
            {
                int time = a.Start.CompareTo(b.Start);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            long start = Math.Max(arrival, open);
            foreach (var meeting in ordered)
            {
                // Compare the gap before adding duration, even near long.MaxValue.
                if (meeting.Start - start >= duration)
                    break;

                // Nested meetings must never move the candidate backwards.
                start = Math.Max(start, meeting.End);
            }

            if (close - start < duration)
                return (fit, Outcome.NoSlot, null);

            return (fit, Outcome.Scheduled, (start, checked(start + duration)));
        }
    }
}
