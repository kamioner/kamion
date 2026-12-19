using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetGate
    {
        public enum Status { CargoRejected, InvalidInput, NoSlot, Scheduled }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly long Start, End;

            public Reservation(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public readonly struct Slot
        {
            public readonly long Start, End, WaitMinutes;

            internal Slot(long start, long end, long waitMinutes)
            {
                Start = start;
                End = end;
                WaitMinutes = waitMinutes;
            }
        }

        // All times are continuous simulation minutes. Intervals are half-open.
        public static (CargoFit.Verdict Fit, Status State, Slot? Service) Find(
            CargoFit.Feature? declared, long open, long close, long arrival,
            long duration, IReadOnlyList<Reservation> busy)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoRejected, null);
            if (open < 0 || close <= open || arrival < 0 || duration <= 0 || busy == null)
                return (fit, Status.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Reservation>();
            foreach (var r in busy)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) ||
                    r.Start < 0 || r.End <= r.Start)
                    return (fit, Status.InvalidInput, null);
                if (r.Start < close && r.End > open)
                    ordered.Add(r);
            }
            ordered.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start) : string.CompareOrdinal(a.Id, b.Id));

            long start = Math.Max(open, arrival);
            foreach (var r in ordered)
            {
                // Merge touching and overlapping periods into the same moving boundary.
                if (r.Start - start >= duration) break;
                start = Math.Max(start, r.End);
            }

            // Compare remaining time before adding, even at long.MaxValue.
            if (close - start < duration)
                return (fit, Status.NoSlot, null);
            return (fit, Status.Scheduled, new Slot(start, start + duration, start - arrival));
        }
    }
}
