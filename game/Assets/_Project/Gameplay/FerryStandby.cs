using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerryStandby
    {
        public readonly struct Entry
        {
            public readonly string Id;
            public readonly long? AppliedMinute;
            public readonly long? LengthMm;

            public Entry(string id, long? appliedMinute, long? lengthMm)
            {
                Id = id;
                AppliedMinute = appliedMinute;
                LengthMm = lengthMm;
            }
        }

        public enum State { NotEvaluated, MissingData, InvalidData, Allocated }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public State Status { get; }
            public IReadOnlyList<string> AcceptedIds { get; }
            public long? RemainingMm { get; }

            internal Result(CargoFit.Verdict fit, State status,
                IReadOnlyList<string> acceptedIds = null, long? remainingMm = null)
            {
                Fit = fit;
                Status = status;
                AcceptedIds = acceptedIds;
                RemainingMm = remainingMm;
            }
        }

        // Registration window [fromMinute, untilMinute) uses the simulation epoch.
        public static Result Allocate(CargoFit.Feature? required, CargoFit.Feature? declared,
            long? freeMm, long? fromMinute, long? untilMinute, IReadOnlyList<Entry> entries)
        {
            var fit = CargoFit.Check(required, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, State.NotEvaluated);

            if (freeMm == null || fromMinute == null || untilMinute == null || entries == null)
                return new Result(fit, State.MissingData);
            if (freeMm < 0 || fromMinute < 0 || untilMinute <= fromMinute)
                return new Result(fit, State.InvalidData);

            var queue = new List<Entry>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (entry.AppliedMinute == null)
                    return new Result(fit, State.MissingData);
                if (entry.AppliedMinute < 0)
                    return new Result(fit, State.InvalidData);
                if (entry.AppliedMinute < fromMinute || entry.AppliedMinute >= untilMinute)
                    continue;
                if (entry.Id == null || entry.LengthMm == null)
                    return new Result(fit, State.MissingData);
                if (string.IsNullOrWhiteSpace(entry.Id) || !ids.Add(entry.Id) || entry.LengthMm <= 0)
                    return new Result(fit, State.InvalidData);
                queue.Add(entry);
            }

            queue.Sort((a, b) =>
            {
                int order = a.AppliedMinute.Value.CompareTo(b.AppliedMinute.Value);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            var accepted = new List<string>();
            long remaining = freeMm.Value;
            foreach (var entry in queue)
            {
                long length = entry.LengthMm.Value;
                if (length > remaining)
                    break;
                remaining = checked(remaining - length);
                accepted.Add(entry.Id);
            }
            return new Result(fit, State.Allocated, accepted.AsReadOnly(), remaining);
        }
    }
}
