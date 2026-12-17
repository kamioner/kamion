using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillSetpointGrid
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoOption, Selected }

        // All temperatures are tenths of a degree Celsius. Delta = selected - current.
        public static (Status Outcome, int? Setpoint, long? Delta) Choose(
            CargoFit.Feature? declared, int min, int max, int current, IReadOnlyList<int> settings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Unknown, null, null);
            if (settings == null || min > max)
                return (Status.InvalidInput, null, null);

            int? best = null;
            long distance = long.MaxValue;
            for (int i = 0; i < settings.Count; i++)
            {
                int candidate = settings[i];
                if (candidate < min || candidate > max)
                    continue;

                long gap = Math.Abs((long)candidate - current);
                if (gap < distance || (gap == distance && candidate < best))
                {
                    best = candidate;
                    distance = gap;
                }
            }

            if (!best.HasValue)
                return (Status.NoOption, null, null);
            return (Status.Selected, best.Value, (long)best.Value - current);
        }
    }
}
