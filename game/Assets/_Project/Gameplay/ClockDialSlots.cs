using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialSlots
    {
        public readonly struct Dial
        {
            public readonly string Id;
            public readonly int ThicknessMm;

            public Dial(string id, int thicknessMm)
            {
                Id = id;
                ThicknessMm = thicknessMm;
            }
        }

        // A compatible rack can still be too shallow for the two mandatory end guards.
        // Otherwise PrefixCount selects the first N input dials, even when N is zero.
        public static (CargoFit.Verdict Status, (int PrefixCount, int FreeDepthMm)? Load) Fit(
            CargoFit.Feature? declared, int depthMm, int endGuardMm, int spacerMm,
            IReadOnlyList<Dial> dials)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (depthMm <= 0) throw new ArgumentOutOfRangeException(nameof(depthMm));
            if (endGuardMm < 0) throw new ArgumentOutOfRangeException(nameof(endGuardMm));
            if (spacerMm < 0) throw new ArgumentOutOfRangeException(nameof(spacerMm));
            if (dials == null) throw new ArgumentNullException(nameof(dials));

            long free = depthMm - 2L * endGuardMm;
            int count = 0;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < dials.Count; i++)
            {
                Dial dial = dials[i];
                if (string.IsNullOrWhiteSpace(dial.Id) || !ids.Add(dial.Id))
                    throw new ArgumentException("Dial IDs must be nonblank and unique.", nameof(dials));
                if (dial.ThicknessMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(dials), "Dial thickness must be positive.");

                // After a refusal validate the suffix without considering it for loading.
                if (i != count) continue;
                long required = (long)dial.ThicknessMm + (i == 0 ? 0 : spacerMm);
                if (required > free) continue;
                free -= required;
                count++;
            }

            if (free < 0) return (status, null);
            return (status, (count, (int)free));
        }
    }
}
