using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueShock
    {
        public readonly struct Sample
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly int Reading;

            public Sample(string id, long minute, int reading)
            {
                Id = id;
                Minute = minute;
                Reading = reading;
            }
        }

        public readonly struct Episode
        {
            public readonly Sample First;
            public readonly Sample Last;
            public readonly int Maximum;

            internal Episode(Sample first, Sample last, int maximum)
            {
                First = first;
                Last = last;
                Maximum = maximum;
            }
        }

        // Null episodes mean the cargo gate stopped the operation. An empty list is a valid log.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Episode> Episodes) Analyze(
            CargoFit.Feature? declared, IReadOnlyList<Sample> samples, int threshold, long maxGapMinutes)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (samples == null) throw new ArgumentNullException(nameof(samples));
            if (threshold < 0) throw new ArgumentOutOfRangeException(nameof(threshold));
            if (maxGapMinutes < 0) throw new ArgumentOutOfRangeException(nameof(maxGapMinutes));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var episodes = new List<Episode>();
            Sample previous = default;
            bool active = false;
            for (int i = 0; i < samples.Count; i++)
            {
                Sample current = samples[i];
                if (string.IsNullOrWhiteSpace(current.Id) || !ids.Add(current.Id))
                    throw new ArgumentException("Sample IDs must be nonblank and unique.", nameof(samples));
                if (current.Minute < 0 || (i > 0 && current.Minute <= previous.Minute))
                    throw new ArgumentException("Minutes must be nonnegative and strictly increasing.", nameof(samples));
                if (current.Reading < 0)
                    throw new ArgumentException("Negative shock magnitude.", nameof(samples));

                bool above = current.Reading > threshold;
                if (above)
                {
                    // Ordered nonnegative times make subtraction safe even at long.MaxValue.
                    if (active && current.Minute - previous.Minute <= maxGapMinutes)
                    {
                        int index = episodes.Count - 1;
                        Episode last = episodes[index];
                        episodes[index] = new Episode(last.First, current, Math.Max(last.Maximum, current.Reading));
                    }
                    else
                        episodes.Add(new Episode(current, current, current.Reading));
                }
                active = above;
                previous = current;
            }
            return (verdict, episodes.AsReadOnly());
        }
    }
}
