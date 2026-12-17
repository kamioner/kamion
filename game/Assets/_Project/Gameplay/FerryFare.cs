using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerryFare
    {
        public readonly struct Band
        {
            public readonly int? MaxLengthMm;
            public readonly long? BaseGrosze;

            public Band(int? maxLengthMm, long? baseGrosze)
            {
                MaxLengthMm = maxLengthMm;
                BaseGrosze = baseGrosze;
            }
        }

        public enum Status { Unknown, Incompatible, Invalid, OutsideTariff, Overflow, Quoted }

        // Driver count includes the first driver covered by the base fare.
        public static (Status State, int? MaxLengthMm, long? TotalGrosze) Quote(
            CargoFit.Feature? required, CargoFit.Feature? declared,
            int? lengthMm, int? driverCount, IReadOnlyList<Band> bands, long? extraDriverGrosze)
        {
            var fit = CargoFit.Check(required, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Incompatible, null, null);

            if (lengthMm == null || driverCount == null || bands == null ||
                bands.Count == 0 || extraDriverGrosze == null)
                return (Status.Unknown, null, null);
            if (lengthMm <= 0 || driverCount <= 0 || extraDriverGrosze < 0)
                return (Status.Invalid, null, null);

            // Validate the entire schedule, even after finding the first inclusive limit.
            Band? selected = null;
            int previous = 0;
            foreach (var band in bands)
            {
                if (band.MaxLengthMm == null || band.BaseGrosze == null)
                    return (Status.Unknown, null, null);
                if (band.MaxLengthMm <= previous || band.BaseGrosze < 0)
                    return (Status.Invalid, null, null);
                previous = band.MaxLengthMm.Value;
                if (selected == null && lengthMm <= previous)
                    selected = band;
            }

            if (selected == null)
                return (Status.OutsideTariff, null, null);

            var match = selected.Value;
            try
            {
                long total = checked(match.BaseGrosze.Value +
                    (driverCount.Value - 1) * extraDriverGrosze.Value);
                return (Status.Quoted, match.MaxLengthMm, total);
            }
            catch (OverflowException)
            {
                return (Status.Overflow, match.MaxLengthMm, null);
            }
        }
    }
}
