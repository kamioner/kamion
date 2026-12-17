using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageTourVariant
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, Infeasible, Selected }

        [Flags]
        public enum Reason { None = 0, Incomplete = 1, Overweight = 2, TooManyPallets = 4 }

        // Mass and pallet slots are totals for the entire indivisible set.
        public readonly struct Variant
        {
            public readonly string Id;
            public readonly bool Complete;
            public readonly int Rating;
            public readonly int MassKg;
            public readonly int PalletSlots;

            public Variant(string id, bool complete, int rating, int massKg, int palletSlots)
            {
                Id = id;
                Complete = complete;
                Rating = rating;
                MassKg = massKg;
                PalletSlots = palletSlots;
            }
        }

        public static (Outcome Status, Variant? Selected, IReadOnlyDictionary<string, Reason> Rejected)
            Choose(CargoFit.Feature? declared, int maxKg, int maxSlots, IReadOnlyList<Variant> variants)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            var rejected = new SortedDictionary<string, Reason>(StringComparer.Ordinal);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, rejected);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, rejected);
            if (variants == null || maxKg < 0 || maxSlots < 0)
                return (Outcome.InvalidData, null, rejected);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var v in variants)
                if (string.IsNullOrWhiteSpace(v.Id) || !ids.Add(v.Id) ||
                    v.Rating < 0 || v.MassKg < 0 || v.PalletSlots < 0)
                    return (Outcome.InvalidData, null, rejected);

            Variant? best = null;
            foreach (var v in variants)
            {
                var reasons = v.Complete ? Reason.None : Reason.Incomplete;
                if (v.MassKg > maxKg) reasons |= Reason.Overweight;
                if (v.PalletSlots > maxSlots) reasons |= Reason.TooManyPallets;
                if (reasons != Reason.None)
                    rejected.Add(v.Id, reasons);
                else if (!best.HasValue || Better(v, best.Value))
                    best = v;
            }

            return (best.HasValue ? Outcome.Selected : Outcome.Infeasible, best, rejected);
        }

        private static bool Better(Variant candidate, Variant current)
        {
            if (candidate.Rating != current.Rating) return candidate.Rating > current.Rating;
            if (candidate.MassKg != current.MassKg) return candidate.MassKg < current.MassKg;
            return string.CompareOrdinal(candidate.Id, current.Id) < 0;
        }
    }
}
