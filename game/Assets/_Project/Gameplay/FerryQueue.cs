using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerryQueue
    {
        public enum Status { Unknown, Incompatible, NoOpenGate, Invalid, Overflow, Scheduled }

        public readonly struct Gate
        {
            public readonly string Id;
            public readonly bool? Open;
            public readonly long? FreeAt;

            public Gate(string id, bool? open, long? freeAt)
            {
                Id = id;
                Open = open;
                FreeAt = freeAt;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string GateId;
            public readonly long? StartMinute;
            public readonly long? WaitMinutes;

            internal Result(Status state, string gateId = null, long? start = null, long? wait = null)
            {
                State = state;
                GateId = gateId;
                StartMinute = start;
                WaitMinutes = wait;
            }
        }

        // Snapshot at now. Each FIFO entry is a service duration in simulation minutes.
        // An open gate serving [start, end) is available again exactly at end.
        public static Result Estimate(CargoFit.Feature? required, CargoFit.Feature? declared,
            long? now, IReadOnlyList<Gate> gates, IReadOnlyList<long?> minutesAhead)
        {
            var fit = CargoFit.Check(required, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible ||
                !now.HasValue || gates == null || minutesAhead == null)
                return new Result(Status.Unknown);
            if (now < 0) return new Result(Status.Invalid);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var available = new SortedSet<(long Minute, string Id)>(
                Comparer<(long Minute, string Id)>.Create((a, b) =>
                {
                    int order = a.Minute.CompareTo(b.Minute);
                    return order != 0 ? order : StringComparer.Ordinal.Compare(a.Id, b.Id);
                }));

            foreach (var gate in gates)
            {
                if (string.IsNullOrWhiteSpace(gate.Id) || !ids.Add(gate.Id) || gate.FreeAt < 0)
                    return new Result(Status.Invalid);
                if (gate.Open == false) continue;
                if (!gate.Open.HasValue || !gate.FreeAt.HasValue)
                    return new Result(Status.Unknown);
                available.Add((Math.Max(now.Value, gate.FreeAt.Value), gate.Id));
            }

            if (available.Count == 0) return new Result(Status.NoOpenGate);
            foreach (var duration in minutesAhead)
            {
                if (!duration.HasValue) return new Result(Status.Unknown);
                if (duration < 0) return new Result(Status.Invalid);
                var next = available.Min;
                if (duration.Value > long.MaxValue - next.Minute)
                    return new Result(Status.Overflow);
                available.Remove(next);
                available.Add((next.Minute + duration.Value, next.Id));
            }

            var player = available.Min;
            return new Result(Status.Scheduled, player.Id, player.Minute, player.Minute - now.Value);
        }
    }
}
