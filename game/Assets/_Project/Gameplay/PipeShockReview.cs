using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeShockReview
    {
        public readonly struct Rule
        {
            public readonly string Id;
            public readonly int ThresholdG, RequiredSamples;
            public readonly long MaxGapMinutes;

            public Rule(string id, int thresholdG, int requiredSamples, long maxGapMinutes)
            {
                Id = id;
                ThresholdG = thresholdG;
                RequiredSamples = requiredSamples;
                MaxGapMinutes = maxGapMinutes;
            }
        }

        public readonly struct Sample
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly int ShockG;

            public Sample(string id, long minute, int shockG)
            {
                Id = id;
                Minute = minute;
                ShockG = shockG;
            }
        }

        public readonly struct Reading
        {
            public readonly int PeakG, SeriesCount, LongestSeries;
            public readonly long? FirstReachedMinute;

            internal Reading(int peak, int count, int longest, long? first)
            {
                PeakG = peak;
                SeriesCount = count;
                LongestSeries = longest;
                FirstReachedMinute = first;
            }
        }

        private sealed class Recorder
        {
            private readonly Rule rule;
            private long last;
            private int length, count, longest, peak;
            private long? first;
            private bool seen;

            public Recorder(Rule rule) => this.rule = rule;

            public void Add(Sample sample)
            {
                seen = true;
                peak = Math.Max(peak, sample.ShockG);
                if (sample.Minute - last > rule.MaxGapMinutes)
                    length = 0;
                last = sample.Minute;
                if (sample.ShockG <= rule.ThresholdG)
                {
                    length = 0;
                    return;
                }

                // Both counters are bounded by the input list's int Count.
                if (length == 0) count++;
                length++;
                longest = Math.Max(longest, length);
                if (length == rule.RequiredSamples && !first.HasValue)
                    first = sample.Minute;
            }

            public Reading? Result => seen ? new Reading(peak, count, longest, first) : (Reading?)null;
        }

        // Invalid data throws only after pallet compatibility is confirmed.
        // Null report = blocked transport. Null reading = no samples in [from, to).
        public static (CargoFit.Verdict Fit, IReadOnlyDictionary<string, Reading?> Report) Review(
            CargoFit.Feature? declared, long from, long to,
            IReadOnlyList<Rule> rules, IReadOnlyList<Sample> samples)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            if (from < 0 || to <= from) throw new ArgumentOutOfRangeException(nameof(from));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (rules.Count == 0) throw new ArgumentException("No crates.", nameof(rules));

            var recorders = new Dictionary<string, Recorder>(StringComparer.Ordinal);
            foreach (var rule in rules)
            {
                if (string.IsNullOrWhiteSpace(rule.Id) || rule.ThresholdG < 0 ||
                    rule.RequiredSamples <= 0 || rule.MaxGapMinutes < 0)
                    throw new ArgumentException("Invalid crate rule.", nameof(rules));
                recorders.Add(rule.Id, new Recorder(rule));
            }

            long previous = 0;
            for (int i = 0; i < samples.Count; i++)
            {
                var sample = samples[i];
                if (sample.Minute < previous || sample.ShockG < 0 || sample.Id == null ||
                    !recorders.TryGetValue(sample.Id, out var recorder))
                    throw new ArgumentException($"Invalid sample at index {i}.", nameof(samples));

                previous = sample.Minute;
                if (sample.Minute >= from && sample.Minute < to)
                    recorder.Add(sample);
            }

            var report = new SortedDictionary<string, Reading?>(StringComparer.Ordinal);
            foreach (var pair in recorders)
                report.Add(pair.Key, pair.Value.Result);
            return (fit, report);
        }
    }
}
