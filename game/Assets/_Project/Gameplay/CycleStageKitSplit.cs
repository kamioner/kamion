using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageKitSplit
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Planned }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long MassG;

            public Crate(string id, long massG)
            {
                Id = id;
                MassG = massG;
            }
        }

        // Cut is the first index loaded into the second vehicle.
        public static (CargoFit.Verdict Fit, Outcome Status, (int Cut, long FirstG, long SecondG)? Plan)
            Solve(IReadOnlyList<Crate> crates, long firstLimitG, long secondLimitG, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);
            if (crates == null || firstLimitG < 0 || secondLimitG < 0)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id) ||
                    crate.MassG <= 0 || crate.MassG > long.MaxValue - total)
                    return (fit, Outcome.InvalidData, null);
                total += crate.MassG;
            }

            (int Cut, long FirstG, long SecondG)? best = null;
            long bestGap = long.MaxValue;
            long first = 0;
            for (int cut = 1; cut < crates.Count; cut++)
            {
                first += crates[cut - 1].MassG;
                if (first > firstLimitG) break;
                long second = total - first;
                if (second > secondLimitG) continue;

                // Strict improvement preserves the earliest cut on ties.
                long gap = Math.Abs(first - second);
                if (gap < bestGap)
                {
                    bestGap = gap;
                    best = (cut, first, second);
                }
            }
            return (fit, best.HasValue ? Outcome.Planned : Outcome.Infeasible, best);
        }
    }
}
