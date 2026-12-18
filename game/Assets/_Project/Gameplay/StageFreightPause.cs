using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightPause
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoSolution, Completed }

        public readonly struct Pause
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;

            public Pause(string id, long fromMinute, long toMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly long? EndMinute;
            public readonly long? IdleMinutes;

            internal Result(Outcome status, long? end = null, long? idle = null)
            {
                Status = status;
                EndMinute = end;
                IdleMinutes = idle;
            }
        }

        // Each definition closes the ramp for [FromMinute, ToMinute).
        public static Result Calculate(CargoFit.Feature? declared, long startMinute,
            long workMinutes, IReadOnlyList<Pause> pauses)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Outcome.Incompatible : Outcome.Unknown);

            if (startMinute < 0 || workMinutes <= 0 || pauses == null)
                return new Result(Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Pause>(pauses.Count);
            foreach (var pause in pauses)
            {
                if (string.IsNullOrWhiteSpace(pause.Id) || !ids.Add(pause.Id) ||
                    pause.FromMinute < 0 || pause.ToMinute <= pause.FromMinute)
                    return new Result(Outcome.InvalidData);
                ordered.Add(pause);
            }
            ordered.Sort((a, b) =>
            {
                int time = a.FromMinute.CompareTo(b.FromMinute);
                return time != 0 ? time : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });

            long cursor = startMinute;
            long remaining = workMinutes;
            foreach (var pause in ordered)
            {
                if (pause.ToMinute <= cursor) continue;
                // Cursor already includes any overlap with earlier closures.
                long available = Math.Max(0L, pause.FromMinute - cursor);
                if (remaining <= available) break;
                remaining -= available;
                cursor = pause.ToMinute;
            }

            // No representable finish on the simulation timeline.
            if (remaining > long.MaxValue - cursor)
                return new Result(Outcome.NoSolution);

            long end = cursor + remaining;
            return new Result(Outcome.Completed, end, end - startMinute - workMinutes);
        }
    }
}
