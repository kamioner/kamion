using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletScreen
    {
        public readonly struct Grain
        {
            public readonly string Id;
            public readonly long SizeUm;
            public readonly long MassG;

            public Grain(string id, long sizeUm, long massG)
            {
                Id = id;
                SizeUm = sizeUm;
                MassG = massG;
            }
        }

        public readonly struct Fractions
        {
            public readonly long UndersizeG;
            public readonly long AcceptedG;
            public readonly long OversizeG;
            public long TotalG => checked(UndersizeG + AcceptedG + OversizeG);

            internal Fractions(long undersizeG, long acceptedG, long oversizeG)
            {
                UndersizeG = undersizeG;
                AcceptedG = acceptedG;
                OversizeG = oversizeG;
            }
        }

        /// <summary>Both size limits are inclusive. An empty batch yields zero masses.</summary>
        public static (CargoFit.Verdict Status, Fractions? Result) Screen(
            CargoFit.Feature? declared, long minUm, long maxUm, IReadOnlyList<Grain> grains)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (minUm < 0) throw new ArgumentOutOfRangeException(nameof(minUm));
            if (maxUm < minUm) throw new ArgumentOutOfRangeException(nameof(maxUm));
            if (grains == null) throw new ArgumentNullException(nameof(grains));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long under = 0, accepted = 0, over = 0;
            checked
            {
                foreach (var grain in grains)
                {
                    if (string.IsNullOrWhiteSpace(grain.Id) || !ids.Add(grain.Id))
                        throw new ArgumentException("Expected unique, nonblank grain IDs.", nameof(grains));
                    if (grain.SizeUm <= 0 || grain.MassG <= 0)
                        throw new ArgumentOutOfRangeException(nameof(grains), "Size and mass must be positive.");

                    if (grain.SizeUm < minUm) under += grain.MassG;
                    else if (grain.SizeUm > maxUm) over += grain.MassG;
                    else accepted += grain.MassG;
                }
            }

            var result = new Fractions(under, accepted, over);
            _ = result.TotalG; // Separate fractions may fit even when their sum overflows.
            return (fit.Status, result);
        }
    }
}
