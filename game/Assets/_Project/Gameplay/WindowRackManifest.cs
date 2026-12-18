using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackManifest
    {
        public enum Opening { Left, Right }

        public readonly struct Window
        {
            public readonly string SiteId;
            public readonly int WidthMm, HeightMm;
            public readonly Opening Side;

            public Window(string siteId, int widthMm, int heightMm, Opening side)
            {
                SiteId = siteId;
                WidthMm = widthMm;
                HeightMm = heightMm;
                Side = side;
            }
        }

        // Line IDs are unique within each input, but do not participate in matching.
        public readonly struct Line
        {
            public readonly string Id;
            public readonly Window Spec;
            public readonly long Quantity;

            public Line(string id, Window spec, long quantity)
            {
                Id = id;
                Spec = spec;
                Quantity = quantity;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(Window Spec, long Quantity)> Missing { get; }
            public IReadOnlyList<(Window Spec, long Quantity)> Surplus { get; }
            public bool IsComplete => Missing.Count == 0 && Surplus.Count == 0;

            internal Plan(List<(Window, long)> missing, List<(Window, long)> surplus)
            {
                Missing = missing.AsReadOnly();
                Surplus = surplus.AsReadOnly();
            }
        }

        // Invalid data throws ArgumentException or OverflowException only after the fit gate.
        public static (CargoFit.Verdict Status, Plan Plan) Compare(CargoFit.Feature? declared,
            IReadOnlyList<Line> ordered, IReadOnlyList<Line> scanned)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            var totals = new SortedDictionary<Window, (long Ordered, long Scanned)>(
                Comparer<Window>.Create(CompareWindows));
            Accumulate(ordered, nameof(ordered), true);
            Accumulate(scanned, nameof(scanned), false);

            var missing = new List<(Window, long)>();
            var surplus = new List<(Window, long)>();
            foreach (var pair in totals)
            {
                // Both totals are non-negative, so the difference never reaches long.MinValue.
                long delta = pair.Value.Ordered - pair.Value.Scanned;
                if (delta > 0) missing.Add((pair.Key, delta));
                if (delta < 0) surplus.Add((pair.Key, -delta));
            }
            return (status, new Plan(missing, surplus));

            void Accumulate(IReadOnlyList<Line> lines, string parameter, bool isOrder)
            {
                if (lines == null) throw new ArgumentNullException(parameter);
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var line in lines)
                {
                    var spec = line.Spec;
                    if (string.IsNullOrWhiteSpace(line.Id) || !ids.Add(line.Id))
                        throw new ArgumentException("Missing or duplicate line ID.", parameter);
                    if (string.IsNullOrWhiteSpace(spec.SiteId))
                        throw new ArgumentException("Missing site ID.", parameter);
                    if (spec.WidthMm <= 0 || spec.HeightMm <= 0 || line.Quantity <= 0 ||
                        (spec.Side != Opening.Left && spec.Side != Opening.Right))
                        throw new ArgumentOutOfRangeException(parameter, line.Id);

                    totals.TryGetValue(spec, out var count);
                    checked
                    {
                        if (isOrder) count.Ordered += line.Quantity;
                        else count.Scanned += line.Quantity;
                    }
                    totals[spec] = count;
                }
            }
        }

        static int CompareWindows(Window x, Window y)
        {
            int order = string.CompareOrdinal(x.SiteId, y.SiteId);
            if (order == 0) order = x.WidthMm.CompareTo(y.WidthMm);
            if (order == 0) order = x.HeightMm.CompareTo(y.HeightMm);
            return order != 0 ? order : x.Side.CompareTo(y.Side);
        }
    }
}
