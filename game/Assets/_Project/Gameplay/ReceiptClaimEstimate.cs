using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Read-only estimate for one pallet delivery. All amounts are PLN grosz.</summary>
    public static class ReceiptClaimEstimate
    {
        public readonly struct Line
        {
            public readonly string Id;
            public readonly long DisputedUnits;
            public readonly long UnitValueGr;
            public readonly long LimitGr;

            public Line(string id, long disputedUnits, long unitValueGr, long limitGr)
            {
                Id = id;
                DisputedUnits = disputedUnits;
                UnitValueGr = unitValueGr;
                LimitGr = limitGr;
            }
        }

        public sealed class Estimate
        {
            public IReadOnlyList<(string Id, long BeforeGr, long CappedGr)> Lines { get; }
            public long BeforeGr { get; }
            public long AfterLineLimitsGr { get; }
            public long AfterGr { get; }

            internal Estimate(List<(string, long, long)> lines, long before, long subtotal, long sharedLimit)
            {
                Lines = lines.AsReadOnly();
                BeforeGr = before;
                AfterLineLimitsGr = subtotal;
                AfterGr = Math.Min(subtotal, sharedLimit);
            }
        }

        // Each ID represents a disjoint set of units. Only Compatible has an estimate.
        public static (CargoFit.Verdict Status, Estimate Amounts) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Line> lines, long sharedLimitGr)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (lines == null) throw new ArgumentNullException(nameof(lines));
            if (sharedLimitGr < 0) throw new ArgumentOutOfRangeException(nameof(sharedLimitGr));

            var ordered = new SortedDictionary<string, Line>(StringComparer.Ordinal);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.Id) || ordered.ContainsKey(line.Id))
                    throw new ArgumentException("Expected a nonblank, unique line ID.", nameof(lines));
                if (line.DisputedUnits < 0 || line.UnitValueGr < 0 || line.LimitGr < 0)
                    throw new ArgumentOutOfRangeException(nameof(lines));
                ordered.Add(line.Id, line);
            }

            var details = new List<(string, long, long)>(ordered.Count);
            long before = 0, subtotal = 0;
            checked
            {
                foreach (var line in ordered.Values)
                {
                    long raw = line.DisputedUnits * line.UnitValueGr;
                    long capped = Math.Min(raw, line.LimitGr);
                    before += raw;
                    subtotal += capped;
                    details.Add((line.Id, raw, capped));
                }
            }
            return (status, new Estimate(details, before, subtotal, sharedLimitGr));
        }
    }
}
