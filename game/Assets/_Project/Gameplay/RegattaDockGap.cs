using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaDockGap
    {
        public enum Status { CargoRejected, InvalidData, NoWindow, Scheduled }

        public readonly struct Block
        {
            public readonly string Id;
            public readonly long Start;
            public readonly long End;

            public Block(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        // All times are absolute simulation minutes. Blocks and unloading use [start, end).
        public static (CargoFit.Verdict Fit, Status State, (long Start, long End, long Wait)? Window)
            Find(CargoFit.Feature? declared, long arrival, long closing, long duration,
                IReadOnlyList<Block> blocks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoRejected, null);

            if (arrival < 0 || closing < 0 || duration <= 0 || blocks == null)
                return (fit, Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Block>(blocks.Count);
            foreach (var block in blocks)
            {
                if (string.IsNullOrWhiteSpace(block.Id) || !ids.Add(block.Id) ||
                    block.Start < 0 || block.End <= block.Start)
                    return (fit, Status.InvalidData, null);

                if (block.End > arrival && block.Start < closing)
                    ordered.Add(block);
            }

            ordered.Sort((a, b) =>
            {
                int time = a.Start.CompareTo(b.Start);
                return time != 0 ? time : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });

            long start = arrival;
            foreach (var block in ordered)
            {
                if (block.Start - start >= duration) break;
                // Keep the furthest end across overlapping or nested blocks.
                start = Math.Max(start, block.End);
            }

            // Compare remaining time before adding duration to avoid overflow.
            if (closing - start < duration)
                return (fit, Status.NoWindow, null);

            return (fit, Status.Scheduled, (start, start + duration, start - arrival));
        }
    }
}
