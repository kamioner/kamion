using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardWaterDrain
    {
        public enum Flow { Add, Drain }
        public enum State { NotEvaluated, InvalidData, InsufficientWater, Completed }

        public readonly struct WaterEvent
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly Flow Direction;
            public readonly long Grams;

            public WaterEvent(string id, long minute, Flow direction, long grams)
            {
                Id = id;
                Minute = minute;
                Direction = direction;
                Grams = grams;
            }
        }

        public readonly struct Summary
        {
            public readonly long DryGrams, FinalWaterGrams, PeakGrams;
            public readonly long? FirstOverLimitMinute;
            public long FinalGrams => DryGrams + FinalWaterGrams;

            internal Summary(long dry, long water, long peak, long? first)
            {
                DryGrams = dry;
                FinalWaterGrams = water;
                PeakGrams = peak;
                FirstOverLimitMinute = first;
            }
        }

        // Initial gross includes the water reserve. Equal-minute events run in input order.
        public static (CargoFit.Verdict Fit, State Status, Summary? Result) Evaluate(
            CargoFit.Feature? declared, long startMinute, long initialGrossGrams,
            long initialWaterGrams, long limitGrams, IReadOnlyList<WaterEvent> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, State.NotEvaluated, null);

            if (startMinute < 0 || initialWaterGrams < 0 || initialGrossGrams < initialWaterGrams ||
                limitGrams <= 0 || events == null)
                return (fit, State.InvalidData, null);

            // Validate the entire schedule before reporting an infeasible drain.
            var ids = new HashSet<string>(System.StringComparer.Ordinal);
            long previous = startMinute;
            foreach (var e in events)
            {
                if (string.IsNullOrWhiteSpace(e.Id) || !ids.Add(e.Id) || e.Minute < previous ||
                    e.Grams <= 0 || (e.Direction != Flow.Add && e.Direction != Flow.Drain))
                    return (fit, State.InvalidData, null);
                previous = e.Minute;
            }

            long dry = initialGrossGrams - initialWaterGrams;
            long water = initialWaterGrams;
            long peak = initialGrossGrams;
            long? first = peak > limitGrams ? startMinute : (long?)null;
            foreach (var e in events)
            {
                if (e.Direction == Flow.Drain)
                {
                    if (e.Grams > water)
                        return (fit, State.InsufficientWater, null);
                    water -= e.Grams;
                    continue;
                }

                if (e.Grams > long.MaxValue - dry - water)
                    return (fit, State.InvalidData, null);
                water += e.Grams;
                long gross = dry + water;
                if (gross > peak) peak = gross;
                if (!first.HasValue && gross > limitGrams) first = e.Minute;
            }
            return (fit, State.Completed, new Summary(dry, water, peak, first));
        }
    }
}
