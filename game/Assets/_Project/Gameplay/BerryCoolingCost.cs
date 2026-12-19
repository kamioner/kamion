using System;
using System.Collections.Generic;
using System.Numerics;

namespace Game.Gameplay
{
    public static class BerryCoolingCost
    {
        public readonly struct Mode
        {
            public readonly string Id;
            public readonly long MlPerHour; // Zero denotes a switched-off unit.

            public Mode(string id, long mlPerHour)
            {
                Id = id;
                MlPerHour = mlPerHour;
            }
        }

        public readonly struct Segment
        {
            public readonly string Id, ModeId;
            public readonly long FromMinute, ToMinute;

            public Segment(string id, string modeId, long fromMinute, long toMinute)
            {
                Id = id;
                ModeId = modeId;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        public enum Error { None, InvalidData, Overflow }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly IReadOnlyList<CargoFit.Feature> Missing;
            public readonly Error Failure;
            public readonly long? CostGrosze;

            internal Result((CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing) fit,
                Error failure, long? costGrosze = null)
            {
                Fit = fit.Status;
                Missing = fit.Missing;
                Failure = failure;
                CostGrosze = costGrosze;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Absolute simulation minutes [from, to). Only listed intervals are billed.
        public static Result Calculate(CargoFit.Feature? declared, long groszePerLitre,
            IReadOnlyList<Mode> modes, IReadOnlyList<Segment> segments)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit, Error.None);

            var invalid = new Result(fit, Error.InvalidData);
            if (groszePerLitre <= 0 || modes == null || modes.Count == 0 || segments == null)
                return invalid;

            var rates = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var mode in modes)
            {
                if (!ValidId(mode.Id) || mode.MlPerHour < 0 || rates.ContainsKey(mode.Id))
                    return invalid;
                rates.Add(mode.Id, mode.MlPerHour);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Segment>(segments.Count);
            foreach (var segment in segments)
            {
                if (!ValidId(segment.Id) || !ids.Add(segment.Id) ||
                    !ValidId(segment.ModeId) || !rates.ContainsKey(segment.ModeId) ||
                    segment.FromMinute < 0 || segment.ToMinute <= segment.FromMinute)
                    return invalid;
                ordered.Add(segment);
            }

            ordered.Sort((a, b) => a.FromMinute != b.FromMinute
                ? a.FromMinute.CompareTo(b.FromMinute) : string.CompareOrdinal(a.Id, b.Id));

            long end = 0;
            BigInteger mlTimesMinutesPerHour = 0;
            foreach (var segment in ordered)
            {
                if (segment.FromMinute < end) return invalid;
                long minutes = segment.ToMinute - segment.FromMinute;
                mlTimesMinutesPerHour += (BigInteger)minutes * rates[segment.ModeId];
                end = segment.ToMinute;
            }

            // Keep the numerator exact until the single half-up conversion to grosze.
            const int divisor = 60 * 1000;
            var cost = (mlTimesMinutesPerHour * groszePerLitre + divisor / 2) / divisor;
            if (cost > long.MaxValue) return new Result(fit, Error.Overflow);
            return new Result(fit, Error.None, (long)cost);
        }
    }
}
