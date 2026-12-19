using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressPressUnload
    {
        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Planned }

        [Flags]
        public enum Reason { None = 0, OverCapacity = 1, TooNarrow = 2, NoWindow = 4 }

        public sealed class Variant
        {
            public string Id;
            public long CapacityG;
            public long PassageMm;
            public long ServiceMinutes;
            public IReadOnlyList<(long From, long To)> Windows;
        }

        public sealed class Result
        {
            public CargoFit.Verdict Cargo { get; internal set; }
            public Outcome Status { get; internal set; }
            public (string Id, long Start, long Finish)? Plan { get; internal set; }
            // Only physically or temporally infeasible variants are rejected.
            public IReadOnlyDictionary<string, Reason> Rejected { get; internal set; }
                = new SortedDictionary<string, Reason>(StringComparer.Ordinal);
        }

        // Loaded width includes the pallet. Minutes run continuously across midnight.
        public static Result Choose(CargoFit.Feature? declared, long pressG, long palletG,
            long loadedWidthMm, long arrival, IReadOnlyList<Variant> variants)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (cargo.Status != CargoFit.Verdict.Compatible)
                return new Result { Cargo = cargo.Status, Status = Outcome.CargoBlocked };

            var invalid = new Result { Cargo = cargo.Status, Status = Outcome.InvalidData };
            if (pressG <= 0 || palletG <= 0 || pressG > long.MaxValue - palletG ||
                loadedWidthMm <= 0 || arrival < 0 || variants == null)
                return invalid;

            long grossG = pressG + palletG;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rejected = new SortedDictionary<string, Reason>(StringComparer.Ordinal);
            (string Id, long Start, long Finish)? best = null;
            foreach (var variant in variants)
            {
                if (variant == null || string.IsNullOrWhiteSpace(variant.Id) ||
                    !ids.Add(variant.Id) || variant.CapacityG <= 0 || variant.PassageMm <= 0 ||
                    variant.ServiceMinutes <= 0 || variant.Windows == null)
                    return invalid;

                var reasons = Reason.None;
                if (grossG > variant.CapacityG) reasons |= Reason.OverCapacity;
                if (loadedWidthMm > variant.PassageMm) reasons |= Reason.TooNarrow;

                long? earliest = null;
                foreach (var window in variant.Windows)
                {
                    if (window.From < 0 || window.To <= window.From) return invalid;
                    long start = Math.Max(arrival, window.From);
                    // Compare remaining time before adding to avoid overflow.
                    if (variant.ServiceMinutes <= window.To - start &&
                        (!earliest.HasValue || start < earliest.Value))
                        earliest = start;
                }

                if (!earliest.HasValue) reasons |= Reason.NoWindow;
                if (reasons != Reason.None)
                {
                    rejected.Add(variant.Id, reasons);
                    continue;
                }

                long finish = earliest.Value + variant.ServiceMinutes;
                if (!best.HasValue || finish < best.Value.Finish ||
                    (finish == best.Value.Finish && string.CompareOrdinal(variant.Id, best.Value.Id) < 0))
                    best = (variant.Id, earliest.Value, finish);
            }

            return new Result
            {
                Cargo = cargo.Status,
                Status = best.HasValue ? Outcome.Planned : Outcome.Infeasible,
                Plan = best,
                Rejected = rejected
            };
        }
    }
}
