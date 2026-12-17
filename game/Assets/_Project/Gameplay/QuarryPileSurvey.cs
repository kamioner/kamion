using System;
using System.Collections.Generic;
using System.Numerics;

namespace Game.Gameplay
{
    public static class QuarryPileSurvey
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoMeasurement, Success }

        public readonly struct Sector
        {
            public readonly string Id;
            public readonly int Xcm, Zcm, LengthCm, WidthCm, MeanHeightCm;

            public Sector(string id, int xCm, int zCm, int lengthCm, int widthCm, int meanHeightCm)
            {
                Id = id;
                Xcm = xCm;
                Zcm = zCm;
                LengthCm = lengthCm;
                WidthCm = widthCm;
                MeanHeightCm = meanHeightCm;
            }

            // Half-open footprints allow shared edges. Widen before adding offsets.
            internal bool Overlaps(Sector other) =>
                Xcm < (long)other.Xcm + other.LengthCm && other.Xcm < (long)Xcm + LengthCm &&
                Zcm < (long)other.Zcm + other.WidthCm && other.Zcm < (long)Zcm + WidthCm;
        }

        // Deviation = measured minus recorded. Quantities are available only on success.
        public static (Outcome Status, long? VolumeCm3, long? MassKg, long? DeviationKg) Measure(
            CargoFit.Feature? declared, IReadOnlyList<Sector> sectors, long densityKgPerM3, long recordedKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null, null);

            if (sectors == null || densityKgPerM3 <= 0 || recordedKg < 0)
                return (Outcome.InvalidInput, null, null, null);
            if (sectors.Count == 0)
                return (Outcome.NoMeasurement, null, null, null);

            long volume = 0;
            try
            {
                for (int i = 0; i < sectors.Count; i++)
                {
                    Sector s = sectors[i];
                    if (string.IsNullOrWhiteSpace(s.Id) || s.LengthCm <= 0 ||
                        s.WidthCm <= 0 || s.MeanHeightCm <= 0)
                        return (Outcome.InvalidInput, null, null, null);

                    for (int j = 0; j < i; j++)
                    {
                        Sector previous = sectors[j];
                        if (StringComparer.Ordinal.Equals(s.Id, previous.Id) || s.Overlaps(previous))
                            return (Outcome.InvalidInput, null, null, null);
                    }

                    volume = checked(volume + (long)s.LengthCm * s.WidthCm * s.MeanHeightCm);
                }

                // The product can exceed Int64 even when the final mass fits.
                const int cm3PerM3 = 1_000_000;
                long kg = (long)((BigInteger)volume * densityKgPerM3 / cm3PerM3);
                return (Outcome.Success, volume, kg, kg - recordedKg);
            }
            catch (OverflowException)
            {
                return (Outcome.InvalidInput, null, null, null);
            }
        }
    }
}
