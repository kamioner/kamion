using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerryDischarge
    {
        public readonly struct Rig
        {
            public readonly string Id;
            public readonly int? Order;
            public readonly long? DurationMinutes;

            public Rig(string id, int? order, long? durationMinutes)
            {
                Id = id;
                Order = order;
                DurationMinutes = durationMinutes;
            }
        }

        public enum Status { Unknown, Incompatible, MissingData, InvalidData, NotFound, Overflow, Scheduled }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? StartMinute;
            public readonly long? EndMinute;

            internal Result(Status state, long? start = null, long? end = null)
            {
                State = state;
                StartMinute = start;
                EndMinute = end;
            }
        }

        // Simulation minutes from one epoch. The lane is occupied for [start, end).
        public static Result Calculate(long? dockingMinute, long? rampOpenMinute,
            IReadOnlyList<Rig> lane, string targetId, CargoFit.Feature? required, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(required, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Unknown);

            if (!dockingMinute.HasValue || !rampOpenMinute.HasValue || lane == null ||
                string.IsNullOrWhiteSpace(targetId))
                return new Result(Status.MissingData);
            if (dockingMinute < 0 || rampOpenMinute < 0) return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Rig target = default;
            foreach (var rig in lane)
            {
                if (string.IsNullOrWhiteSpace(rig.Id) || !rig.Order.HasValue || !rig.DurationMinutes.HasValue)
                    return new Result(Status.MissingData);
                if (rig.Order < 0 || rig.DurationMinutes < 0 || !ids.Add(rig.Id))
                    return new Result(Status.InvalidData);
                if (rig.Id == targetId) target = rig;
            }
            if (target.Id == null) return new Result(Status.NotFound);

            // Only predecessors consume time before the target, regardless of input order.
            long start = Math.Max(dockingMinute.Value, rampOpenMinute.Value);
            checked
            {
                try
                {
                    foreach (var rig in lane)
                        if (rig.Order < target.Order ||
                            (rig.Order == target.Order && string.CompareOrdinal(rig.Id, target.Id) < 0))
                            start += rig.DurationMinutes.Value;

                    return new Result(Status.Scheduled, start, start + target.DurationMinutes.Value);
                }
                catch (OverflowException)
                {
                    return new Result(Status.Overflow);
                }
            }
        }
    }
}
