using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillExposureSum
    {
        public enum Status { Unknown, Incompatible, Invalid, Incomplete, Overflow, Complete }

        public readonly struct Sample
        {
            public readonly long From, To;
            public readonly int TenthsC;

            public Sample(long from, long to, int tenthsC)
            {
                From = from;
                To = to;
                TenthsC = tenthsC;
            }
        }

        // Simulation seconds [from, to), inclusive band in tenths of °C.
        // Only Complete reports totals, in tenths of °C times seconds.
        public static (Status State, long? Cold, long? Heat) Calculate(
            CargoFit.Feature? declared, long from, long to, int minTenthsC, int maxTenthsC,
            IReadOnlyList<Sample> samples)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Unknown, null, null);

            if (from < 0 || from >= to || minTenthsC > maxTenthsC || samples == null)
                return (Status.Invalid, null, null);

            var segments = new List<Sample>();
            foreach (var sample in samples)
            {
                if (sample.From < 0 || sample.From >= sample.To)
                    return (Status.Invalid, null, null);
                if (sample.From < to && sample.To > from)
                    segments.Add(new Sample(Math.Max(from, sample.From),
                        Math.Min(to, sample.To), sample.TenthsC));
            }
            segments.Sort((a, b) => a.From.CompareTo(b.From));

            // Reject overlaps even after a gap. Validate coverage before doing arithmetic.
            long cursor = from;
            bool gap = false;
            foreach (var segment in segments)
            {
                if (segment.From < cursor)
                    return (Status.Invalid, null, null);
                gap |= segment.From > cursor;
                cursor = segment.To;
            }
            if (gap || cursor != to)
                return (Status.Incomplete, null, null);

            long cold = 0, heat = 0;
            try
            {
                checked
                {
                    foreach (var segment in segments)
                    {
                        long seconds = segment.To - segment.From;
                        long temperature = segment.TenthsC;
                        if (temperature < minTenthsC)
                            cold += (minTenthsC - temperature) * seconds;
                        else if (temperature > maxTenthsC)
                            heat += (temperature - maxTenthsC) * seconds;
                    }
                }
            }
            catch (OverflowException)
            {
                return (Status.Overflow, null, null);
            }
            return (Status.Complete, cold, heat);
        }
    }
}
