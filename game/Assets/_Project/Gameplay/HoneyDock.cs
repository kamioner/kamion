using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyDock
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoWindow, Scheduled }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly int Start, End;

            public Reservation(string id, int start, int end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public readonly struct Result
        {
            public readonly Status Status;
            public readonly int? Start, End;

            internal Result(Status status, int? start = null, int? end = null)
            {
                Status = status;
                Start = start;
                End = end;
            }
        }

        // All intervals are [start, end) in simulation minutes.
        public static Result FindEarliest(CargoFit.Feature? declared, int arrival, int closing,
            int pallets, int setupMinutes, int minutesPerPallet, IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (arrival < 0 || closing < 0 || pallets <= 0 || setupMinutes < 0 ||
                minutesPerPallet <= 0 || reservations == null)
                return new Result(Status.InvalidData);

            long duration = setupMinutes + (long)pallets * minutesPerPallet;
            if (duration > int.MaxValue) return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<Reservation>(reservations.Count);
            foreach (var r in reservations)
            {
                if (string.IsNullOrWhiteSpace(r.Id) || !ids.Add(r.Id) || r.Start < 0 || r.End <= r.Start)
                    return new Result(Status.InvalidData);
                sorted.Add(r);
            }
            sorted.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start) : string.CompareOrdinal(a.Id, b.Id));

            int start = arrival;
            foreach (var r in sorted)
            {
                if (start + duration <= r.Start) break;
                // Keep the furthest occupied end even for nested reservations.
                start = Math.Max(start, r.End);
            }
            long end = start + duration;
            return end <= closing
                ? new Result(Status.Scheduled, start, (int)end)
                : new Result(Status.NoWindow);
        }
    }
}
