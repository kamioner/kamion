using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunRepair
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Success }

        // Mass in grams. DamagedMinute is the continuous simulation minute when waiting began.
        public readonly struct Copy
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly bool Reserved;
            public readonly long DamagedMinute;

            public Copy(string id, long massG, bool reserved, long damagedMinute)
            {
                Id = id;
                MassG = massG;
                Reserved = reserved;
                DamagedMinute = damagedMinute;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<string> ShippedIds { get; }
            public IReadOnlyList<string> SkippedIds { get; }
            public long ShippedMassG { get; }
            public long RemainingMassG { get; }
            public long ServiceStartMinute { get; }
            public long ServiceEndMinute { get; }

            internal Result(List<string> shipped, List<string> skipped, long shippedMassG,
                long remainingMassG, long serviceStartMinute, long serviceEndMinute)
            {
                ShippedIds = shipped.AsReadOnly();
                SkippedIds = skipped.AsReadOnly();
                ShippedMassG = shippedMassG;
                RemainingMassG = remainingMassG;
                ServiceStartMinute = serviceStartMinute;
                ServiceEndMinute = serviceEndMinute;
            }
        }

        // CargoFit.Feature.Pallets is checked before any input validation.
        // Unknown or Incompatible returns the verdict without a plan.
        // Invalid identifiers, ranges and overflows yield InvalidData.
        // A dispatch that cannot finish inside [windowFrom, windowTo) yields Infeasible.
        // Service ending exactly at windowTo is allowed. Input lists are never mutated.
        // Rank: reserved first, then longest wait (earliest DamagedMinute), then ID ordinal.
        // Copies heavier than the remaining mass limit are skipped; a later lighter copy may still ship.
        public static (CargoFit.Verdict Fit, Outcome Status, Result Plan) Select(
            CargoFit.Feature? declared, long nowMinute, long windowFrom, long windowTo,
            long serviceMinutes, long massLimitG, IReadOnlyList<Copy> damaged)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            if (nowMinute < 0 || windowFrom < 0 || windowTo <= windowFrom ||
                serviceMinutes < 0 || massLimitG < 0 || damaged == null)
                return Invalid(fit);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ranked = new Copy[damaged.Count];
            for (int i = 0; i < damaged.Count; i++)
            {
                Copy copy = damaged[i];
                if (!ValidId(copy.Id) || !ids.Add(copy.Id) || copy.MassG <= 0 ||
                    copy.DamagedMinute < 0 || copy.DamagedMinute > nowMinute)
                    return Invalid(fit);
                ranked[i] = copy;
            }

            if (!TryServiceWindow(nowMinute, windowFrom, windowTo, serviceMinutes,
                    out long serviceStart, out long serviceEnd))
                return (fit, Outcome.Infeasible, null);

            Array.Sort(ranked, ComparePriority);

            var shipped = new List<string>();
            var skipped = new List<string>();
            long remaining = massLimitG;
            long shippedMass = 0;
            for (int i = 0; i < ranked.Length; i++)
            {
                Copy copy = ranked[i];
                // Compare remaining capacity before subtracting, even at long.MaxValue.
                if (copy.MassG > remaining)
                {
                    skipped.Add(copy.Id);
                    continue;
                }

                shipped.Add(copy.Id);
                remaining -= copy.MassG;
                shippedMass += copy.MassG;
            }

            return (fit, Outcome.Success, new Result(shipped, skipped, shippedMass, remaining,
                serviceStart, serviceEnd));
        }

        private static (CargoFit.Verdict Fit, Outcome Status, Result Plan) Invalid(CargoFit.Verdict fit) =>
            (fit, Outcome.InvalidData, null);

        private static int ComparePriority(Copy a, Copy b)
        {
            if (a.Reserved != b.Reserved)
                return a.Reserved ? -1 : 1;
            int wait = a.DamagedMinute.CompareTo(b.DamagedMinute);
            return wait != 0 ? wait : string.CompareOrdinal(a.Id, b.Id);
        }

        private static bool TryServiceWindow(long nowMinute, long windowFrom, long windowTo,
            long serviceMinutes, out long serviceStart, out long serviceEnd)
        {
            serviceStart = 0;
            serviceEnd = 0;
            if (nowMinute >= windowTo)
                return false;
            serviceStart = nowMinute < windowFrom ? windowFrom : nowMinute;
            if (serviceStart >= windowTo)
                return false;
            if (serviceMinutes > windowTo - serviceStart)
                return false;
            serviceEnd = serviceStart + serviceMinutes;
            return true;
        }

        private static bool ValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                return false;
            for (int i = 0; i < id.Length; i++)
                if (char.IsControl(id[i]))
                    return false;
            return true;
        }
    }
}
