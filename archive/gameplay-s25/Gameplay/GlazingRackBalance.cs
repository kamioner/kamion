using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackBalance
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoSolution, Balanced }

        public readonly struct Package
        {
            public readonly string Id;
            public readonly long MassG;

            public Package(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        public readonly struct Plan
        {
            // Left takes [0, Cut), right takes [Cut, Count) in input order.
            public readonly int Cut;
            public readonly long LeftG;
            public readonly long RightG;
            public long DifferenceG => Math.Abs(LeftG - RightG);

            internal Plan(int cut, long leftG, long rightG)
            {
                Cut = cut;
                LeftG = leftG;
                RightG = rightG;
            }
        }

        public static (Status Status, Plan? Plan) Find(IReadOnlyList<Package> packages,
            long leftLimitG, long rightLimitG, CargoFit.Feature? declared)
        {
            if (packages == null || packages.Count == 0 || leftLimitG <= 0 || rightLimitG <= 0)
                return (Status.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var package in packages)
            {
                if (string.IsNullOrWhiteSpace(package.Id) || !ids.Add(package.Id) ||
                    package.MassG <= 0 || package.MassG > long.MaxValue - total)
                    return (Status.InvalidInput, null);
                total += package.MassG;
            }

            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            Plan? best = null;
            long left = 0;
            for (int cut = 1; cut < packages.Count; cut++)
            {
                left += packages[cut - 1].MassG;
                if (left > leftLimitG) break;
                long right = total - left;
                if (right > rightLimitG) continue;

                var candidate = new Plan(cut, left, right);
                // Strict improvement preserves the earliest cut on ties.
                if (!best.HasValue || candidate.DifferenceG < best.Value.DifferenceG)
                    best = candidate;
            }
            return (best.HasValue ? Status.Balanced : Status.NoSolution, best);
        }
    }
}
