using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaPontoonStack
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Packed }

        public readonly struct Segment
        {
            public readonly string Id;
            public readonly string TypeId;
            public readonly int HeightMm;

            public Segment(string id, string typeId, int heightMm)
            {
                Id = id;
                TypeId = typeId;
                HeightMm = heightMm;
            }
        }

        // Zero-based input range [Start, EndExclusive).
        public readonly struct Stack
        {
            public readonly string TypeId;
            public readonly int Start;
            public readonly int EndExclusive;
            public readonly int HeightMm;

            internal Stack(string typeId, int start, int endExclusive, int heightMm)
            {
                TypeId = typeId;
                Start = start;
                EndExclusive = endExclusive;
                HeightMm = heightMm;
            }
        }

        // Only Packed supplies stacks. An empty manifest needs no pallets.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Stack> Stacks) Pack(
            CargoFit.Feature? declared, IReadOnlyList<Segment> segments,
            int palletMm, int spacerMm, int limitMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);
            if (segments == null || palletMm <= 0 || spacerMm < 0 || limitMm <= 0)
                return (fit, Outcome.InvalidData, null);

            // Validate the entire manifest before reporting a capacity failure.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool tooTall = false;
            foreach (var segment in segments)
            {
                if (string.IsNullOrWhiteSpace(segment.Id) || !ids.Add(segment.Id) ||
                    string.IsNullOrWhiteSpace(segment.TypeId) || segment.HeightMm <= 0)
                    return (fit, Outcome.InvalidData, null);
                if (segment.HeightMm > limitMm - palletMm)
                    tooTall = true;
            }
            if (tooTall)
                return (fit, Outcome.Infeasible, null);

            var stacks = new List<Stack>();
            int start = 0;
            while (start < segments.Count)
            {
                var first = segments[start];
                int height = palletMm + first.HeightMm;
                int end = start + 1;
                while (end < segments.Count)
                {
                    var next = segments[end];
                    long candidate = (long)height + spacerMm + next.HeightMm;
                    if (!String.Equals(first.TypeId, next.TypeId, StringComparison.Ordinal) ||
                        candidate > limitMm)
                        break;
                    height = (int)candidate;
                    end++;
                }
                stacks.Add(new Stack(first.TypeId, start, end, height));
                start = end;
            }
            return (fit, Outcome.Packed, stacks.AsReadOnly());
        }
    }
}
