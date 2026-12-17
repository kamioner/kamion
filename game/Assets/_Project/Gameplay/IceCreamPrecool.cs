using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamPrecool
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Ready }

        // Minutes since the common epoch. A repeated minute invalidates the entire log.
        public static (Status Status, long? ReadyMinute) Find(
            CargoFit.Feature? declared,
            IReadOnlyList<(long Minute, int CelsiusHundredths)> readings,
            int thresholdHundredths, int requiredMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null);

            if (readings == null || requiredMinutes <= 0)
                return (Status.InvalidInput, null);

            var ordered = new SortedDictionary<long, int>();
            foreach (var reading in readings)
            {
                if (reading.Minute < 0 || ordered.ContainsKey(reading.Minute))
                    return (Status.InvalidInput, null);
                ordered.Add(reading.Minute, reading.CelsiusHundredths);
            }

            long previous = 0;
            int consecutive = 0;
            foreach (var reading in ordered)
            {
                if (reading.Key - previous != 1 || reading.Value > thresholdHundredths)
                    consecutive = 0;
                if (reading.Value <= thresholdHundredths && ++consecutive == requiredMinutes)
                    return (Status.Ready, reading.Key);
                previous = reading.Key;
            }

            return (Status.NoSolution, null);
        }
    }
}
