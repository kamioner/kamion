using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyRecorder
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSamples, Continuous, Gap }

        // Simulation minutes from one epoch. Samples belong to [departure, arrival).
        // One reading per minute: identical repeats are harmless, conflicts invalidate the trip.
        public static (Outcome Status, (long From, long To)? FirstGap) Check(
            CargoFit.Feature? declared, long departure, long arrival, long tolerance,
            IReadOnlyList<(long Minute, int TenthsC)> samples)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Outcome.Incompatible, null);

            if (departure < 0 || arrival <= departure || tolerance < 0 || samples == null)
                return (Outcome.InvalidInput, null);

            var readings = new SortedDictionary<long, int>();
            foreach (var sample in samples)
            {
                if (sample.Minute < departure || sample.Minute >= arrival ||
                    (readings.TryGetValue(sample.Minute, out int value) && value != sample.TenthsC))
                    return (Outcome.InvalidInput, null);

                readings[sample.Minute] = sample.TenthsC;
            }

            // Ordered nonnegative endpoints keep every difference within Int64.
            long previous = departure;
            foreach (long minute in readings.Keys)
            {
                if (minute - previous > tolerance) return (Outcome.Gap, (previous, minute));
                previous = minute;
            }

            if (arrival - previous > tolerance) return (Outcome.Gap, (previous, arrival));
            return (readings.Count == 0 ? Outcome.NoSamples : Outcome.Continuous, null);
        }
    }
}
