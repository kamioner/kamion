using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryPrecool
    {
        public readonly struct Measurement
        {
            public readonly string Id;
            public readonly long FromMinute, ToMinute;
            public readonly int TenthsC;

            public Measurement(string id, long fromMinute, long toMinute, int tenthsC)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                TenthsC = tenthsC;
            }
        }

        public enum Outcome { Unknown, Incompatible, InvalidData, Infeasible, Ready }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<CargoFit.Feature> Missing { get; }
            public long? ReadyMinute { get; }

            internal Result(Outcome status, IReadOnlyList<CargoFit.Feature> missing, long? minute = null)
            {
                Status = status;
                Missing = missing;
                ReadyMinute = minute;
            }
        }

        // Absolute simulation minutes, [from, to). An empty history proves no cooling.
        public static Result Evaluate(CargoFit.Feature? declared, int minTenthsC, int maxTenthsC,
            long requiredMinutes, IReadOnlyList<Measurement> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return new Result(Outcome.Unknown, fit.Missing);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Outcome.Incompatible, fit.Missing);

            if (history == null || requiredMinutes <= 0 || minTenthsC > maxTenthsC)
                return new Result(Outcome.InvalidData, fit.Missing);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<Measurement>(history.Count);
            foreach (var m in history)
            {
                if (string.IsNullOrWhiteSpace(m.Id) || !ids.Add(m.Id) ||
                    m.FromMinute < 0 || m.ToMinute <= m.FromMinute)
                    return new Result(Outcome.InvalidData, fit.Missing);
                sorted.Add(m);
            }
            sorted.Sort((a, b) =>
            {
                int order = a.FromMinute.CompareTo(b.FromMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            long previousEnd = 0;
            long? start = null;
            long? ready = null;
            foreach (var m in sorted)
            {
                // Even an overlap after the first success invalidates the history.
                if (m.FromMinute < previousEnd)
                    return new Result(Outcome.InvalidData, fit.Missing);
                if (m.FromMinute > previousEnd)
                    start = null;
                previousEnd = m.ToMinute;

                if (m.TenthsC < minTenthsC || m.TenthsC > maxTenthsC)
                {
                    start = null;
                    continue;
                }

                start ??= m.FromMinute;
                // Nonnegative endpoints bound the difference and the sum by ToMinute.
                if (!ready.HasValue && m.ToMinute - start.Value >= requiredMinutes)
                    ready = checked(start.Value + requiredMinutes);
            }
            return new Result(ready.HasValue ? Outcome.Ready : Outcome.Infeasible, fit.Missing, ready);
        }
    }
}
