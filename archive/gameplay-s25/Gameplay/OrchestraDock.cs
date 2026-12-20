using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraDock
    {
        public readonly struct Ramp
        {
            public readonly string Id;
            public readonly long Open, Close;

            public Ramp(string id, long open, long close)
            {
                Id = id;
                Open = open;
                Close = close;
            }
        }

        // All intervals use [Start, End) in absolute simulation minutes.
        public readonly struct Slot
        {
            public readonly string RampId;
            public readonly long Start, End;

            public Slot(string rampId, long start, long end)
            {
                RampId = rampId;
                Start = start;
                End = end;
            }
        }

        public static (CargoFit.Verdict Status, Slot? Plan) FindEarliest(
            CargoFit.Feature? declared, long arrival, long duration,
            IReadOnlyList<Ramp> ramps, IReadOnlyList<Slot> occupied)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (arrival < 0) throw new ArgumentOutOfRangeException(nameof(arrival));
            if (duration <= 0) throw new ArgumentOutOfRangeException(nameof(duration));
            if (ramps == null) throw new ArgumentNullException(nameof(ramps));
            if (occupied == null) throw new ArgumentNullException(nameof(occupied));

            var busy = new Dictionary<string, List<Slot>>(StringComparer.Ordinal);
            foreach (var ramp in ramps)
            {
                if (string.IsNullOrWhiteSpace(ramp.Id) || busy.ContainsKey(ramp.Id))
                    throw new ArgumentException("Expected a unique ramp ID.", nameof(ramps));
                if (ramp.Open < 0 || ramp.Close <= ramp.Open)
                    throw new ArgumentOutOfRangeException(nameof(ramps));
                busy.Add(ramp.Id, new List<Slot>());
            }

            foreach (var block in occupied)
            {
                if (block.RampId == null || !busy.TryGetValue(block.RampId, out var blocks))
                    throw new ArgumentException("Unknown ramp ID.", nameof(occupied));
                if (block.Start < 0 || block.End <= block.Start)
                    throw new ArgumentOutOfRangeException(nameof(occupied));
                blocks.Add(block);
            }

            Slot? best = null;
            foreach (var ramp in ramps)
            {
                var blocks = busy[ramp.Id];
                blocks.Sort((a, b) => a.Start.CompareTo(b.Start));
                long start = Math.Max(arrival, ramp.Open);
                // Merge as we scan. Nested blocks never move the candidate backwards.
                foreach (var block in blocks)
                {
                    if (block.Start - start >= duration) break;
                    start = Math.Max(start, block.End);
                }

                // Check remaining space before adding, even at long.MaxValue.
                if (ramp.Close - start < duration) continue;
                if (!best.HasValue || start < best.Value.Start ||
                    (start == best.Value.Start && string.CompareOrdinal(ramp.Id, best.Value.RampId) < 0))
                    best = new Slot(ramp.Id, start, checked(start + duration));
            }
            return (status, best);
        }
    }
}
