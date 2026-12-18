using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightStack
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Packed }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long MassG, HeightMm;

            public Crate(string id, long massG, long heightMm)
            {
                Id = id;
                MassG = massG;
                HeightMm = heightMm;
            }
        }

        // Half-open range in the original manifest. Both totals include the base.
        public readonly struct Pallet
        {
            public readonly int Start, EndExclusive;
            public readonly long GrossMassG, HeightMm;

            internal Pallet(int start, int endExclusive, long grossMassG, long heightMm)
            {
                Start = start;
                EndExclusive = endExclusive;
                GrossMassG = grossMassG;
                HeightMm = heightMm;
            }
        }

        public static (Status Outcome, IReadOnlyList<Pallet> Pallets) Pack(
            CargoFit.Feature? declared, IReadOnlyList<Crate> crates,
            long maxMassG, long maxHeightMm, long tareG, long baseHeightMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown, Array.Empty<Pallet>());

            if (crates == null || crates.Count == 0 || maxMassG <= 0 || maxHeightMm <= 0 ||
                tareG < 0 || baseHeightMm < 0)
                return (Status.InvalidData, Array.Empty<Pallet>());

            // Validate the entire manifest before reporting an impossible shipment.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool oversized = false;
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id) ||
                    crate.MassG <= 0 || crate.HeightMm <= 0)
                    return (Status.InvalidData, Array.Empty<Pallet>());

                if (crate.MassG > maxMassG - tareG || crate.HeightMm > maxHeightMm - baseHeightMm)
                    oversized = true;
            }
            if (oversized)
                return (Status.NoSolution, Array.Empty<Pallet>());

            var pallets = new List<Pallet>();
            int start = 0;
            long mass = tareG, height = baseHeightMm;
            for (int i = 0; i < crates.Count; i++)
            {
                var crate = crates[i];
                // Compare remaining capacity before adding, even at long.MaxValue.
                if (crate.MassG > maxMassG - mass || crate.HeightMm > maxHeightMm - height)
                {
                    pallets.Add(new Pallet(start, i, mass, height));
                    start = i;
                    mass = tareG;
                    height = baseHeightMm;
                }
                mass += crate.MassG;
                height += crate.HeightMm;
            }
            pallets.Add(new Pallet(start, crates.Count, mass, height));
            return (Status.Packed, pallets.AsReadOnly());
        }
    }
}
