using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GrainHatches
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Partial, Complete }

        public readonly struct Hatch
        {
            public readonly long LimitKg;
            public readonly long LoadedKg;
            public readonly string Variety;
            public readonly bool Sealed;

            public Hatch(long limitKg, long loadedKg = 0, string variety = null, bool sealedHatch = false)
            {
                LimitKg = limitKg;
                LoadedKg = loadedKg;
                Variety = variety;
                Sealed = sealedHatch;
            }
        }

        // AddedKg follows input order. RemainingKg is null when no calculation was made.
        public static (Outcome Status, IReadOnlyList<long> AddedKg, long? RemainingKg) Split(
            CargoFit.Feature? declared, string variety, long orderKg, IReadOnlyList<Hatch> hatches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, Array.Empty<long>(), null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, Array.Empty<long>(), null);
            if (hatches == null || orderKg <= 0 || string.IsNullOrWhiteSpace(variety))
                return (Outcome.InvalidInput, Array.Empty<long>(), null);

            var added = new long[hatches.Count];
            long remaining = orderKg;
            // Validate even sealed hatches and those after the order is filled.
            for (int i = 0; i < added.Length; i++)
            {
                Hatch hatch = hatches[i];
                if (hatch.LimitKg <= 0 || hatch.LoadedKg < 0 || hatch.LoadedKg > hatch.LimitKg ||
                    (hatch.LoadedKg > 0 && string.IsNullOrWhiteSpace(hatch.Variety)))
                    return (Outcome.InvalidInput, Array.Empty<long>(), null);

                if (hatch.Sealed || (hatch.LoadedKg > 0 &&
                    !string.Equals(hatch.Variety, variety, StringComparison.Ordinal)))
                    continue;

                // Avoid summing capacities, which could exceed long.MaxValue.
                added[i] = Math.Min(remaining, checked(hatch.LimitKg - hatch.LoadedKg));
                remaining = checked(remaining - added[i]);
            }

            var status = remaining == 0 ? Outcome.Complete :
                remaining == orderKg ? Outcome.NoSolution : Outcome.Partial;
            return (status, added, remaining);
        }
    }
}
