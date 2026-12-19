using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackBay
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoSpace, Placed }

        public readonly struct Block
        {
            public readonly string Id;
            public readonly int StartMm;
            public readonly int EndMm;

            public Block(string id, int startMm, int endMm)
            {
                Id = id;
                StartMm = startMm;
                EndMm = endMm;
            }
        }

        // All intervals are [start, end). Plan covers the rack alone, excluding clearance.
        public static (Status Status, (int StartMm, int EndMm)? Plan) Find(
            int platformMm, int rackMm, int clearanceMm, IReadOnlyList<Block> occupied,
            CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (verdict == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (platformMm <= 0 || rackMm <= 0 || clearanceMm < 0 || occupied == null)
                return (Status.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new Block[occupied.Count];
            for (int i = 0; i < sorted.Length; i++)
            {
                var block = occupied[i];
                if (string.IsNullOrWhiteSpace(block.Id) || !ids.Add(block.Id) ||
                    block.StartMm < 0 || block.StartMm >= block.EndMm || block.EndMm > platformMm)
                    return (Status.InvalidInput, null);
                sorted[i] = block;
            }

            Array.Sort(sorted, (a, b) =>
            {
                int order = a.StartMm.CompareTo(b.StartMm);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            long requiredMm = rackMm + 2L * clearanceMm;
            int cursor = 0;
            foreach (var block in sorted)
            {
                if (block.StartMm - cursor >= requiredMm) break;
                // Keep the furthest occupied end even for nested blocks.
                cursor = Math.Max(cursor, block.EndMm);
            }

            if (platformMm - cursor < requiredMm) return (Status.NoSpace, null);
            int start = checked(cursor + clearanceMm);
            return (Status.Placed, (start, checked(start + rackMm)));
        }
    }
}
