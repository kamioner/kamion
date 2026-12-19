using System;

namespace Game.Gameplay
{
    public static class CinemaThrow
    {
        public readonly struct DistanceRange
        {
            public long MinMm { get; }
            public long MaxMm { get; }

            internal DistanceRange(long minMm, long maxMm)
            {
                MinMm = minMm;
                MaxMm = maxMm;
            }
        }

        // Both limits are inclusive. Compatible with no range means no whole mm fits.
        public static (CargoFit.Verdict Status, DistanceRange? Range) Calculate(
            CargoFit.Feature? declared, int imageWidthMm, int minRatioThousandths,
            int maxRatioThousandths, long siteMinMm, long siteMaxMm)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (imageWidthMm <= 0)
                throw new ArgumentOutOfRangeException(nameof(imageWidthMm));
            if (minRatioThousandths <= 0)
                throw new ArgumentOutOfRangeException(nameof(minRatioThousandths));
            if (maxRatioThousandths < minRatioThousandths)
                throw new ArgumentOutOfRangeException(nameof(maxRatioThousandths));
            if (siteMinMm < 0)
                throw new ArgumentOutOfRangeException(nameof(siteMinMm));
            if (siteMaxMm < siteMinMm)
                throw new ArgumentOutOfRangeException(nameof(siteMaxMm));

            // Even int.MaxValue squared plus 999 fits in Int64.
            const long scale = 1000;
            long min = Math.Max(siteMinMm, ((long)imageWidthMm * minRatioThousandths + scale - 1) / scale);
            long max = Math.Min(siteMaxMm, (long)imageWidthMm * maxRatioThousandths / scale);
            if (min > max)
                return (status, null);

            return (status, new DistanceRange(min, max));
        }
    }
}
