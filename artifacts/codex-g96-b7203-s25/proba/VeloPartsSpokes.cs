using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsSpokes
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Ready }

        public readonly struct Side
        {
            public readonly int LengthMm;
            public readonly long Count;

            public Side(int lengthMm, long count)
            {
                LengthMm = lengthMm;
                Count = count;
            }
        }

        public readonly struct Wheel
        {
            public readonly string Id, BranchId;
            public readonly Side Left, Right;

            public Wheel(string id, string branchId, Side left, Side right)
            {
                Id = id;
                BranchId = branchId;
                Left = left;
                Right = right;
            }
        }

        public readonly struct Line
        {
            public readonly string BranchId;
            public readonly int LengthMm;
            public readonly long Required, Packs, Spare;

            internal Line(string branchId, int lengthMm, long required, long size)
            {
                BranchId = branchId;
                LengthMm = lengthMm;
                Required = required;
                // Avoid both required + size - 1 and packs * size near Int64.MaxValue.
                long remainder = required % size;
                Packs = required / size + (remainder == 0 ? 0 : 1);
                Spare = remainder == 0 ? 0 : size - remainder;
            }
        }

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        public static (CargoFit.Verdict Verdict, Outcome Status, IReadOnlyList<Line> Lines) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Wheel> wheels,
            IReadOnlyList<(int LengthMm, long Size)> packs)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Blocked, null);
            if (wheels == null || packs == null)
                return (verdict, Outcome.InvalidData, null);

            var sizes = new Dictionary<int, long>();
            foreach (var pack in packs)
            {
                if (pack.LengthMm <= 0 || pack.Size <= 0 || sizes.ContainsKey(pack.LengthMm))
                    return (verdict, Outcome.InvalidData, null);
                sizes.Add(pack.LengthMm, pack.Size);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var branches = new SortedDictionary<string, SortedDictionary<int, long>>(StringComparer.Ordinal);
            foreach (var wheel in wheels)
            {
                if (!ValidId(wheel.Id) || !ValidId(wheel.BranchId) || !ids.Add(wheel.Id))
                    return (verdict, Outcome.InvalidData, null);
                if (!branches.TryGetValue(wheel.BranchId, out var demand))
                {
                    demand = new SortedDictionary<int, long>();
                    branches.Add(wheel.BranchId, demand);
                }
                if (!Accumulate(demand, wheel.Left) || !Accumulate(demand, wheel.Right))
                    return (verdict, Outcome.InvalidData, null);
            }

            var lines = new List<Line>();
            foreach (var branch in branches)
            foreach (var item in branch.Value)
            {
                if (!sizes.TryGetValue(item.Key, out long size))
                    return (verdict, Outcome.Infeasible, null);
                lines.Add(new Line(branch.Key, item.Key, item.Value, size));
            }
            return (verdict, Outcome.Ready, lines.AsReadOnly());
        }

        static bool Accumulate(SortedDictionary<int, long> demand, Side side)
        {
            if (side.LengthMm <= 0 || side.Count <= 0) return false;
            demand.TryGetValue(side.LengthMm, out long count);
            if (side.Count > long.MaxValue - count) return false;
            demand[side.LengthMm] = count + side.Count;
            return true;
        }
    }
}
