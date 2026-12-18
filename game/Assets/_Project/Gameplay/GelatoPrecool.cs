using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoPrecool
    {
        public enum Outcome { Skipped, InvalidData, Infeasible, Ready }

        public readonly struct Measurement
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;
            public readonly int TemperatureTenthsC;

            public Measurement(string id, long fromMinute, long toMinute, int temperatureTenthsC)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                TemperatureTenthsC = temperatureTenthsC;
            }
        }

        // Measurements cover [FromMinute, ToMinute) on a nonnegative simulation clock.
        public static (CargoFit.Verdict Fit, Outcome Status, long? ReadyMinute) Evaluate(
            CargoFit.Feature? declared, int minTenthsC, int maxTenthsC,
            long requiredMinutes, IReadOnlyList<Measurement> measurements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Skipped, null);
            if (measurements == null || minTenthsC > maxTenthsC || requiredMinutes <= 0)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long previousEnd = 0;
            long? runStart = null;
            long? ready = null;
            for (int i = 0; i < measurements.Count; ++i)
            {
                var m = measurements[i];
                if (string.IsNullOrWhiteSpace(m.Id) || !ids.Add(m.Id) ||
                    m.FromMinute < previousEnd || m.ToMinute <= m.FromMinute)
                    return (fit, Outcome.InvalidData, null);

                // Keep validating the tail even after finding the first qualifying run.
                if (!ready.HasValue)
                {
                    if (m.TemperatureTenthsC < minTenthsC || m.TemperatureTenthsC > maxTenthsC)
                        runStart = null;
                    else
                    {
                        if (!runStart.HasValue || m.FromMinute != previousEnd)
                            runStart = m.FromMinute;

                        // The difference is nonnegative and bounds the sum by ToMinute.
                        if (m.ToMinute - runStart.Value >= requiredMinutes)
                            ready = runStart.Value + requiredMinutes;
                    }
                }
                previousEnd = m.ToMinute;
            }

            return (fit, ready.HasValue ? Outcome.Ready : Outcome.Infeasible, ready);
        }
    }
}
