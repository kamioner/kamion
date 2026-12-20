using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialAccess
    {
        public enum Outcome { InvalidInput, NoSlot, Scheduled }

        public readonly struct Block
        {
            public readonly string Id;
            public readonly long Start, End;

            public Block(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        // Absolute simulation minutes, half-open intervals. Only compatible cargo has an outcome.
        public static (CargoFit.Verdict Fit, Outcome? Status, (long Start, long End)? Slot) Find(
            CargoFit.Feature? declared, long open, long close, long arrival, long duration,
            IReadOnlyList<Block> blocks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (open < 0 || close <= open || arrival < 0 || duration <= 0 || blocks == null)
                return (fit, Outcome.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Block>();
            foreach (var block in blocks)
            {
                if (string.IsNullOrWhiteSpace(block.Id) || !ids.Add(block.Id) ||
                    block.Start < 0 || block.End <= block.Start)
                    return (fit, Outcome.InvalidInput, null);

                if (block.End > open && block.Start < close)
                    ordered.Add(block);
            }
            ordered.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start)
                : string.CompareOrdinal(a.Id, b.Id));

            // Moving only forward merges overlapping blocks. Check capacity before addition.
            long start = Math.Max(open, arrival);
            foreach (var block in ordered)
            {
                if (block.Start - start >= duration)
                    return (fit, Outcome.Scheduled, (start, start + duration));
                start = Math.Max(start, block.End);
            }
            if (close - start < duration)
                return (fit, Outcome.NoSlot, null);
            return (fit, Outcome.Scheduled, (start, start + duration));
        }
    }
}
