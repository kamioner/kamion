using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandForkliftSlot
    {
        public readonly struct Window
        {
            public readonly long Start, End;
            public Window(long start, long end) => (Start, End) = (start, end);
        }

        public readonly struct Resource
        {
            public readonly string Id;
            public readonly IReadOnlyList<Window> Windows;
            public Resource(string id, IReadOnlyList<Window> windows) => (Id, Windows) = (id, windows);
        }

        public readonly struct Slot
        {
            public readonly string ForkliftId, CrewId;
            public readonly long Start, End, Wait;

            internal Slot(string forklift, string crew, long start, long duration, long arrival)
            {
                ForkliftId = forklift;
                CrewId = crew;
                Start = start;
                End = checked(start + duration);
                Wait = checked(start - arrival);
            }
        }

        public enum Outcome { InvalidData, NoSlot, Found }

        // Times are nonnegative simulation minutes. IDs are unique within each role.
        // A null outcome means the cargo check prevented scheduling.
        public static (CargoFit.Verdict Verdict, Outcome? Status, Slot? Result) Find(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Resource> forklifts, IReadOnlyList<Resource> crews)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (arrival < 0 || duration <= 0 || duration > long.MaxValue - arrival ||
                !TryNormalize(forklifts, out var lifts) || !TryNormalize(crews, out var teams))
                return (verdict, Outcome.InvalidData, null);

            // Ordinal iteration keeps the first pair on ties.
            Slot? best = null;
            foreach (var lift in lifts)
            foreach (var team in teams)
            {
                int i = 0, j = 0;
                while (i < lift.Windows.Count && j < team.Windows.Count)
                {
                    var a = lift.Windows[i];
                    var b = team.Windows[j];
                    long start = Math.Max(arrival, Math.Max(a.Start, b.Start));
                    if (best.HasValue && start >= best.Value.Start)
                        break;

                    // Compare remaining capacity before adding, even near long.MaxValue.
                    if (Math.Min(a.End, b.End) - start >= duration)
                    {
                        best = new Slot(lift.Id, team.Id, start, duration, arrival);
                        if (start == arrival)
                            return (verdict, Outcome.Found, best);
                        break;
                    }
                    if (a.End <= b.End) i++;
                    if (b.End <= a.End) j++;
                }
            }
            return (verdict, best.HasValue ? Outcome.Found : Outcome.NoSlot, best);
        }

        private static bool TryNormalize(IReadOnlyList<Resource> input, out List<Resource> resources)
        {
            resources = new List<Resource>();
            if (input == null) return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var resource in input)
            {
                if (string.IsNullOrWhiteSpace(resource.Id) || !ids.Add(resource.Id) ||
                    resource.Windows == null) return false;

                var sorted = new List<Window>(resource.Windows);
                sorted.Sort((x, y) => x.Start.CompareTo(y.Start));
                var merged = new List<Window>();
                foreach (var window in sorted)
                {
                    if (window.Start < 0 || window.End <= window.Start) return false;
                    int last = merged.Count - 1;
                    if (last < 0 || window.Start > merged[last].End)
                        merged.Add(window);
                    else if (window.End > merged[last].End)
                        merged[last] = new Window(merged[last].Start, window.End);
                }
                if (merged.Count > 0) resources.Add(new Resource(resource.Id, merged));
            }
            resources.Sort((x, y) => StringComparer.Ordinal.Compare(x.Id, y.Id));
            return true;
        }
    }
}
