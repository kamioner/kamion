using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneQuietWindow
    {
        public readonly struct Block
        {
            public readonly string Id;
            public readonly long From, To;

            public Block(string id, long from, long to)
            {
                Id = id;
                From = from;
                To = to;
            }
        }

        public enum Outcome { InvalidData, NoSpace, Found }

        // Times are absolute simulation minutes. A rejected cargo has no operation.
        public static (CargoFit.Verdict Verdict, Outcome? Status, long? Start, long? Wait) Find(
            CargoFit.Feature? declared, long arrival, long closing, long service,
            IReadOnlyList<Block> blocks)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null, null);

            if (arrival < 0 || closing < 0 || service <= 0 || blocks == null)
                return (verdict, Outcome.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Block>(blocks.Count);
            foreach (var block in blocks)
            {
                if (string.IsNullOrWhiteSpace(block.Id) || !ids.Add(block.Id) ||
                    block.From < 0 || block.To <= block.From)
                    return (verdict, Outcome.InvalidData, null, null);
                ordered.Add(block);
            }

            ordered.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From)
                : string.CompareOrdinal(a.Id, b.Id));

            // Subtract nonnegative endpoints so start + service cannot overflow.
            long start = arrival;
            foreach (var block in ordered)
            {
                if (block.From >= closing || block.From - start >= service)
                    break;
                start = Math.Max(start, block.To);
            }

            if (closing - start < service)
                return (verdict, Outcome.NoSpace, null, null);

            return (verdict, Outcome.Found, start, start - arrival);
        }
    }
}
