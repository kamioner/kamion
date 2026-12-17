using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CrateSwapSlip
    {
        public enum Status { Unknown, Incompatible, InvalidInput, MissingRatio, Overflow, Complete, Mismatch }

        public readonly struct Line
        {
            public string TypeId { get; }
            public int Required { get; }
            public int Returned { get; }
            public int Shortage => Math.Max(0, Required - Returned);
            public int Surplus => Math.Max(0, Returned - Required);

            internal Line(string typeId, int required, int returned)
            {
                TypeId = typeId;
                Required = required;
                Returned = returned;
            }
        }

        // Ratio = empty crates per full crates. Only issued types require a ratio.
        public static (Status State, IReadOnlyList<Line> Lines) Check(
            CargoFit.Feature? declared,
            IReadOnlyList<(string TypeId, int Count)> issued,
            IReadOnlyList<(string TypeId, int Count)> returned,
            IReadOnlyList<(string TypeId, int Empty, int Full)> ratios)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown,
                    Array.Empty<Line>());

            if (issued == null || returned == null || ratios == null)
                return (Status.InvalidInput, Array.Empty<Line>());

            var rates = new Dictionary<string, (int Empty, int Full)>(StringComparer.Ordinal);
            foreach (var rate in ratios)
            {
                if (string.IsNullOrWhiteSpace(rate.TypeId) || rate.Empty <= 0 || rate.Full <= 0 ||
                    !rates.TryAdd(rate.TypeId, (rate.Empty, rate.Full)))
                    return (Status.InvalidInput, Array.Empty<Line>());
            }

            // A list has at most int.MaxValue rows, so even their sum fits in long.
            var totals = new SortedDictionary<string, (long Full, long Empty)>(StringComparer.Ordinal);
            bool AddRows(IReadOnlyList<(string TypeId, int Count)> rows, bool isReturn)
            {
                foreach (var row in rows)
                {
                    if (string.IsNullOrWhiteSpace(row.TypeId) || row.Count < 0) return false;
                    if (row.Count == 0) continue;
                    totals.TryGetValue(row.TypeId, out var sum);
                    if (isReturn) sum.Empty += row.Count;
                    else sum.Full += row.Count;
                    totals[row.TypeId] = sum;
                }
                return true;
            }

            if (!AddRows(issued, false) || !AddRows(returned, true))
                return (Status.InvalidInput, Array.Empty<Line>());

            var lines = new List<Line>(totals.Count);
            var state = Status.Complete;
            foreach (var pair in totals)
            {
                var (full, empty) = pair.Value;
                if (full > int.MaxValue || empty > int.MaxValue)
                    return (Status.Overflow, Array.Empty<Line>());

                long required = 0;
                if (full > 0)
                {
                    if (!rates.TryGetValue(pair.Key, out var rate))
                        return (Status.MissingRatio, Array.Empty<Line>());
                    required = (full * rate.Empty + rate.Full - 1) / rate.Full;
                    if (required > int.MaxValue)
                        return (Status.Overflow, Array.Empty<Line>());
                }

                if (required != empty) state = Status.Mismatch;
                lines.Add(new Line(pair.Key, (int)required, (int)empty));
            }
            return (state, lines.AsReadOnly());
        }
    }
}
