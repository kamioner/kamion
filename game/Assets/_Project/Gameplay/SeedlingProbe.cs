using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SeedlingProbe
    {
        public readonly struct Sample
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly int PerMille;

            public Sample(string id, long minute, int perMille)
            {
                Id = id;
                Minute = minute;
                PerMille = perMille;
            }
        }

        public readonly struct Durations
        {
            public readonly long BelowMinutes;
            public readonly long MissingMinutes;

            internal Durations(long below, long missing)
            {
                BelowMinutes = below;
                MissingMinutes = missing;
            }
        }

        // Samples belong to [start, pickup]. A reading at pickup contributes no time.
        // Simultaneous events run in ordinal ID order, so the greatest ID remains active.
        public static (CargoFit.Verdict Status, Durations? Result) Evaluate(
            CargoFit.Feature? declared, long start, long pickup, int thresholdPerMille,
            long maxAgeMinutes, IReadOnlyList<Sample> samples)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (start < 0) throw new ArgumentOutOfRangeException(nameof(start));
            if (pickup < start) throw new ArgumentOutOfRangeException(nameof(pickup));
            if (thresholdPerMille < 0 || thresholdPerMille > 1000)
                throw new ArgumentOutOfRangeException(nameof(thresholdPerMille));
            if (maxAgeMinutes <= 0) throw new ArgumentOutOfRangeException(nameof(maxAgeMinutes));
            if (samples == null) throw new ArgumentNullException(nameof(samples));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long below = 0, missing = pickup - start;
            Sample? active = null;
            checked
            {
                void Account(Sample reading, long until)
                {
                    // Clip the duration before adding anything, even near long.MaxValue.
                    long covered = Math.Min(until - reading.Minute, maxAgeMinutes);
                    missing -= covered;
                    if (reading.PerMille < thresholdPerMille) below += covered;
                }

                foreach (var sample in samples)
                {
                    if (string.IsNullOrWhiteSpace(sample.Id) || !ids.Add(sample.Id))
                        throw new ArgumentException("Missing or duplicate sample ID.", nameof(samples));
                    if (sample.PerMille < 0 || sample.PerMille > 1000 ||
                        sample.Minute < start || sample.Minute > pickup)
                        throw new ArgumentOutOfRangeException(nameof(samples));

                    if (active is Sample previous)
                    {
                        if (sample.Minute < previous.Minute)
                            throw new ArgumentException("Samples must be chronological.", nameof(samples));
                        if (sample.Minute == previous.Minute &&
                            string.CompareOrdinal(sample.Id, previous.Id) < 0) continue;
                        Account(previous, sample.Minute);
                    }
                    active = sample;
                }
                if (active is Sample last) Account(last, pickup);
            }
            return (fit.Status, new Durations(below, missing));
        }
    }
}
