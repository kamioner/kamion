using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryCrateLoan
    {
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly int Required;
            public readonly int Returned;

            public Stop(string id, int required, int returned)
            {
                Id = id;
                Required = required;
                Returned = returned;
            }
        }

        public enum Outcome { InvalidData, Infeasible, Feasible }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly int? MinimumStart;
            public readonly int? PeakAfterReturns;

            internal Result(Outcome status, int? minimumStart = null, int? peakAfterReturns = null)
            {
                Status = status;
                MinimumStart = minimumStart;
                PeakAfterReturns = peakAfterReturns;
            }
        }

        public static (CargoFit.Verdict Fit, Result? Operation) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Stop> stops, int limit)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            var invalid = new Result(Outcome.InvalidData);
            if (stops == null || limit < 0)
                return (fit.Status, invalid);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            // Saldo względem startu z zerem. Iloczyn Count i maksymalnej wymiany mieści się w long.
            long balance = 0;
            long start = 0;
            long peakDelta = long.MinValue;
            for (int i = 0; i < stops.Count; i++)
            {
                Stop stop = stops[i];
                if (string.IsNullOrWhiteSpace(stop.Id) || !ids.Add(stop.Id) ||
                    stop.Required < 0 || stop.Returned < 0)
                    return (fit.Status, invalid);

                balance -= stop.Required;
                start = Math.Max(start, -balance);
                balance += stop.Returned;
                peakDelta = Math.Max(peakDelta, balance);
            }

            // Późniejszy niedobór podnosi również stan na wcześniejszych postojach.
            long peak = stops.Count == 0 ? 0 : start + peakDelta;
            if (start > int.MaxValue || peak > int.MaxValue)
                return (fit.Status, invalid);

            var status = start > limit || peak > limit ? Outcome.Infeasible : Outcome.Feasible;
            return (fit.Status, new Result(status, (int)start, (int)peak));
        }
    }
}
