using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerryHold
    {
        public enum Kind { Create, Confirm, Cancel }
        public enum State { NotCreated, Held, Confirmed, Cancelled, Expired }
        public enum Error { None, MissingData, InvalidRange, InvalidHistory, Overflow }

        public readonly struct Event
        {
            public readonly string Id;
            public readonly long? Minute;
            public readonly Kind Action;

            public Event(string id, long? minute, Kind action)
            {
                Id = id;
                Minute = minute;
                Action = action;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Error Issue;
            public readonly State? Status;
            public readonly long? Deadline;
            public readonly long? RemainingMinutes;

            internal Result(CargoFit.Verdict fit, Error issue = Error.None,
                State? status = null, long? deadline = null, long? remaining = null)
            {
                Fit = fit;
                Issue = issue;
                Status = status;
                Deadline = deadline;
                RemainingMinutes = remaining;
            }
        }

        // Absolute simulation minutes. Only an unconfirmed hold has a countdown.
        public static Result Evaluate(CargoFit.Feature? required, CargoFit.Feature? declared,
            long? now, long? duration, IReadOnlyList<Event> history)
        {
            var fit = CargoFit.Check(required, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return new Result(fit);
            if (now == null || duration == null || history == null)
                return new Result(fit, Error.MissingData);
            if (now < 0 || duration < 0) return new Result(fit, Error.InvalidRange);

            var events = new List<Event>(history);
            events.Sort((a, b) =>
            {
                int order = Nullable.Compare(a.Minute, b.Minute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var state = State.NotCreated;
            long? deadline = null;
            foreach (var e in events)
            {
                if (e.Minute > now) break;
                if (state == State.Held && e.Minute >= deadline) break;
                if (e.Minute == null || string.IsNullOrWhiteSpace(e.Id))
                    return new Result(fit, Error.MissingData);
                if (e.Minute < 0) return new Result(fit, Error.InvalidRange);
                if (!ids.Add(e.Id)) return new Result(fit, Error.InvalidHistory);

                switch (e.Action)
                {
                    case Kind.Create when state == State.NotCreated:
                        if (duration > long.MaxValue - e.Minute.Value)
                            return new Result(fit, Error.Overflow);
                        deadline = e.Minute + duration;
                        state = State.Held;
                        break;
                    case Kind.Confirm when state == State.Held:
                        state = State.Confirmed;
                        break;
                    case Kind.Cancel when state == State.Held || state == State.Confirmed:
                        return new Result(fit, status: State.Cancelled, deadline: deadline);
                    default:
                        return new Result(fit, Error.InvalidHistory);
                }
            }

            if (state == State.Held && now >= deadline) state = State.Expired;
            return new Result(fit, status: state, deadline: deadline,
                remaining: state == State.Held ? deadline - now : null);
        }
    }
}
