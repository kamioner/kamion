using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillPowerInterruptions
    {
        // Simulation seconds, [Start, End). Validate only after checking the declaration.
        public readonly struct Period
        {
            public readonly long Start;
            public readonly long End;

            public Period(long start, long end)
            {
                Start = start;
                End = end;
            }

            internal void Validate(string parameter)
            {
                if (Start < 0 || End <= Start)
                    throw new ArgumentOutOfRangeException(parameter);
            }
        }

        public static (CargoFit.Verdict Status, IReadOnlyList<Period> Gaps, long? FirstThresholdAt)
            Evaluate(CargoFit.Feature? declared, Period trip, IReadOnlyList<Period> generator,
                IReadOnlyList<Period> shore, long thresholdSeconds)
        {
            var status = CargoFit.Check(CargoFit.Feature.Refrigeration, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<Period>(), null);

            trip.Validate(nameof(trip));
            if (thresholdSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(thresholdSeconds));

            var power = new List<Period>();
            Collect(generator, nameof(generator));
            Collect(shore, nameof(shore));
            power.Sort((a, b) => a.Start.CompareTo(b.Start));

            var gaps = new List<Period>();
            long? first = null;
            long cursor = trip.Start;
            foreach (var period in power)
            {
                if (period.Start > cursor)
                    AddGap(period.Start);
                cursor = Math.Max(cursor, period.End);
            }
            if (cursor < trip.End)
                AddGap(trip.End);
            return (status, gaps.AsReadOnly(), first);

            void Collect(IReadOnlyList<Period> source, string parameter)
            {
                if (source == null)
                    throw new ArgumentNullException(parameter);
                foreach (var period in source)
                {
                    period.Validate(parameter);
                    if (period.Start < trip.End && period.End > trip.Start)
                        power.Add(new Period(Math.Max(period.Start, trip.Start), Math.Min(period.End, trip.End)));
                }
            }

            void AddGap(long end)
            {
                gaps.Add(new Period(cursor, end));
                // Compare duration first so even a very large threshold cannot overflow.
                if (!first.HasValue && end - cursor >= thresholdSeconds)
                    first = checked(cursor + thresholdSeconds);
            }
        }
    }
}
