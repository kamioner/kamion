using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileRelease
    {
        public readonly struct Release
        {
            public readonly string BatchId;
            public readonly long Minute;

            public Release(string batchId, long minute)
            {
                BatchId = batchId;
                Minute = minute;
            }
        }

        public enum State { NotEvaluated, InvalidData, MissingRelease, Ready }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public State Status { get; }
            public IReadOnlyList<Release> Events { get; }
            public long? PickupMinute => Status == State.Ready ? Events[Events.Count - 1].Minute : (long?)null;

            internal Result(CargoFit.Verdict fit, State status, List<Release> events = null)
            {
                Fit = fit;
                Status = status;
                Events = events == null ? Array.Empty<Release>() : (IReadOnlyList<Release>)events.AsReadOnly();
            }
        }

        // Absolute simulation minutes. An absent release blocks the whole order.
        public static Result Evaluate(CargoFit.Feature? declared, IReadOnlyList<string> ordered,
            IReadOnlyList<Release> releases)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, State.NotEvaluated);

            if (ordered == null || ordered.Count == 0 || releases == null)
                return new Result(fit, State.InvalidData);

            var required = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ordered)
                if (!ValidId(id) || !required.Add(id))
                    return new Result(fit, State.InvalidData);

            var defined = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<Release>();
            foreach (var release in releases)
            {
                if (!ValidId(release.BatchId) || release.Minute < 0 || !defined.Add(release.BatchId))
                    return new Result(fit, State.InvalidData);
                if (required.Contains(release.BatchId))
                    events.Add(release);
            }

            if (events.Count != required.Count)
                return new Result(fit, State.MissingRelease);

            events.Sort((a, b) =>
            {
                int time = a.Minute.CompareTo(b.Minute);
                return time != 0 ? time : string.CompareOrdinal(a.BatchId, b.BatchId);
            });
            return new Result(fit, State.Ready, events);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
