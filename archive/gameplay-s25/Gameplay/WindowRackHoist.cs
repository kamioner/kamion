using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackHoist
    {
        public enum Kind { Crew, Hoist, SiteBreak }
        public enum Outcome { CargoBlocked, InvalidData, NoSlot, Scheduled }

        // One crew and one hoist per site. Id identifies a window in this scenario.
        public readonly struct Window
        {
            public readonly string Id;
            public readonly Kind Resource;
            public readonly long Start, End;

            public Window(string id, Kind resource, long start, long end)
            {
                Id = id;
                Resource = resource;
                Start = start;
                End = end;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly (long Start, long End)? Plan;

            internal Result(CargoFit.Verdict verdict, Outcome status, (long, long)? plan = null)
            {
                Verdict = verdict;
                Status = status;
                Plan = plan;
            }
        }

        // Absolute simulation minutes, all intervals half-open.
        public static Result Find(CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Window> windows)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.CargoBlocked);

            if (windows == null || arrival < 0 || duration <= 0 || arrival > long.MaxValue - duration)
                return new Result(verdict, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<(long Time, Window Item, int Delta)>();
            foreach (var w in windows)
            {
                if (string.IsNullOrWhiteSpace(w.Id) || !ids.Add(w.Id) ||
                    w.Start < 0 || w.End <= w.Start ||
                    (w.Resource != Kind.Crew && w.Resource != Kind.Hoist && w.Resource != Kind.SiteBreak))
                    return new Result(verdict, Outcome.InvalidData);

                events.Add((w.Start, w, 1));
                events.Add((w.End, w, -1));
            }

            events.Sort((a, b) =>
            {
                int order = a.Time.CompareTo(b.Time);
                return order != 0 ? order : string.CompareOrdinal(a.Item.Id, b.Item.Id);
            });

            int crew = 0, hoist = 0, breaks = 0;
            long? start = null;
            int i = 0;
            while (i < events.Count)
            {
                long time = events[i].Time;
                // The preceding interval remains available right up to this boundary.
                if (start.HasValue && time - start.Value >= duration)
                    return new Result(verdict, Outcome.Scheduled, (start.Value, start.Value + duration));

                // Apply the entire boundary before deciding whether continuity was lost.
                do
                {
                    var change = events[i++];
                    switch (change.Item.Resource)
                    {
                        case Kind.Crew: crew += change.Delta; break;
                        case Kind.Hoist: hoist += change.Delta; break;
                        case Kind.SiteBreak: breaks += change.Delta; break;
                    }
                } while (i < events.Count && events[i].Time == time);

                if (crew > 0 && hoist > 0 && breaks == 0)
                    start ??= Math.Max(arrival, time);
                else
                    start = null;
            }
            return new Result(verdict, Outcome.NoSlot);
        }
    }
}
