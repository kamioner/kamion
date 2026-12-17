using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamSensorPair
    {
        public enum Outcome { Skipped, InvalidInput, NoSolution, Success }

        // Minutes share an epoch. NoSolution retains all unmatched minutes.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<long> AlarmMinutes,
            IReadOnlyList<long> UnpairedMinutes) Compare(CargoFit.Feature? declared,
            IReadOnlyList<(long Minute, int CentiCelsius)> first,
            IReadOnlyList<(long Minute, int CentiCelsius)> second, long toleranceCentiCelsius)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.Skipped, Array.Empty<long>(), Array.Empty<long>());

            if (toleranceCentiCelsius < 0 || !TryIndex(first, out var left) ||
                !TryIndex(second, out var right))
                return (fit.Status, Outcome.InvalidInput, Array.Empty<long>(), Array.Empty<long>());

            var alarms = new List<long>();
            var unpaired = new List<long>();
            bool hasPair = false;
            foreach (var reading in left)
            {
                if (!right.TryGetValue(reading.Key, out int temperature))
                {
                    unpaired.Add(reading.Key);
                    continue;
                }

                hasPair = true;
                if (Math.Abs((long)reading.Value - temperature) > toleranceCentiCelsius)
                    alarms.Add(reading.Key);
            }

            foreach (long minute in right.Keys)
                if (!left.ContainsKey(minute)) unpaired.Add(minute);

            alarms.Sort();
            unpaired.Sort();
            return (fit.Status, hasPair ? Outcome.Success : Outcome.NoSolution,
                alarms.AsReadOnly(), unpaired.AsReadOnly());
        }

        private static bool TryIndex(IReadOnlyList<(long Minute, int CentiCelsius)> series,
            out Dictionary<long, int> index)
        {
            index = new Dictionary<long, int>();
            if (series == null) return false;
            foreach (var reading in series)
                if (reading.Minute < 0 || !index.TryAdd(reading.Minute, reading.CentiCelsius))
                    return false;
            return true;
        }
    }
}
