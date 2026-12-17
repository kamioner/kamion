using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageTourStack
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Feasible }
        public enum Issue { Overload, Overhang }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long MassKg, CapacityKg;
            public readonly int WidthMm, DepthMm;

            public Crate(string id, long massKg, long capacityKg, int widthMm, int depthMm)
            {
                Id = id;
                MassKg = massKg;
                CapacityKg = capacityKg;
                WidthMm = widthMm;
                DepthMm = depthMm;
            }
        }

        public readonly struct Violation
        {
            public readonly Issue Kind;
            public readonly string SupportId;
            // An overload concerns the entire stack above the support.
            public readonly string OverhangingId;

            internal Violation(Issue kind, string supportId, string overhangingId = null)
            {
                Kind = kind;
                SupportId = supportId;
                OverhangingId = overhangingId;
            }
        }

        public static (Status Status, long TotalKg, IReadOnlyList<Violation> Violations) Check(
            CargoFit.Feature? declared, IReadOnlyList<Crate> bottomToTop)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            var none = Array.Empty<Violation>();
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, 0, none);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, 0, none);
            if (bottomToTop == null || bottomToTop.Count == 0) return (Status.InvalidData, 0, none);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var crate in bottomToTop)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id) ||
                    crate.WidthMm <= 0 || crate.DepthMm <= 0 || crate.CapacityKg < 0 ||
                    crate.MassKg < 0 || crate.MassKg > long.MaxValue - total)
                    return (Status.InvalidData, 0, none);
                total += crate.MassKg;
            }

            var violations = new List<Violation>();
            long above = total;
            for (int i = 0; i < bottomToTop.Count; i++)
            {
                var support = bottomToTop[i];
                above -= support.MassKg;
                if (above > support.CapacityKg)
                    violations.Add(new Violation(Issue.Overload, support.Id));

                if (i + 1 == bottomToTop.Count) break;
                var upper = bottomToTop[i + 1];
                if (upper.WidthMm > support.WidthMm || upper.DepthMm > support.DepthMm)
                    violations.Add(new Violation(Issue.Overhang, support.Id, upper.Id));
            }

            return (violations.Count == 0 ? Status.Feasible : Status.Infeasible, total, violations);
        }
    }
}
