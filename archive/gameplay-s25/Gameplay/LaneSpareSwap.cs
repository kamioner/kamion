using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneSpareSwap
    {
        public readonly struct Part
        {
            public readonly string Code;
            public readonly int Revision;

            public Part(string code, int revision)
            {
                Code = code;
                Revision = revision;
            }
        }

        public sealed class Result
        {
            public readonly IReadOnlyList<(string ReportId, string Serial)> Issued;
            public readonly IReadOnlyList<string> Open;

            internal Result(List<(string, string)> issued, List<string> open)
            {
                Issued = issued.AsReadOnly();
                Open = open.AsReadOnly();
            }
        }

        // One batch of free stock and reports. Replaying an ID requires identical preferences.
        // Invalid definitions throw ArgumentException. A shortage leaves the report open.
        public static (CargoFit.Verdict Status, Result Outcome) Allocate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Serial, Part Type)> stock,
            IReadOnlyList<(string Id, IReadOnlyList<Part> Allowed)> reports)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (reports == null) throw new ArgumentNullException(nameof(reports));

            var serials = new HashSet<string>(StringComparer.Ordinal);
            var free = new Dictionary<Part, SortedSet<string>>();
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.Serial) || !serials.Add(item.Serial))
                    throw new ArgumentException("Missing or repeated serial.", nameof(stock));
                Validate(item.Type);
                if (!free.TryGetValue(item.Type, out var pool))
                    free.Add(item.Type, pool = new SortedSet<string>(StringComparer.Ordinal));
                pool.Add(item.Serial);
            }

            var seen = new Dictionary<string, IReadOnlyList<Part>>(StringComparer.Ordinal);
            var issued = new List<(string, string)>();
            var open = new List<string>();
            foreach (var report in reports)
            {
                var allowed = report.Allowed;
                if (string.IsNullOrWhiteSpace(report.Id) || allowed == null)
                    throw new ArgumentException("Missing report ID or options.", nameof(reports));

                if (seen.TryGetValue(report.Id, out var previous))
                {
                    if (!System.Linq.Enumerable.SequenceEqual(previous, allowed))
                        throw new ArgumentException("Conflicting report definitions.", nameof(reports));
                    continue;
                }
                seen.Add(report.Id, allowed);

                var unique = new HashSet<Part>();
                string selected = null;
                foreach (var type in allowed)
                {
                    Validate(type);
                    if (!unique.Add(type))
                        throw new ArgumentException("Repeated replacement.", nameof(reports));
                    if (selected != null || !free.TryGetValue(type, out var pool) || pool.Count == 0)
                        continue;

                    selected = pool.Min;
                    pool.Remove(selected);
                }

                if (selected == null) open.Add(report.Id);
                else issued.Add((report.Id, selected));
            }
            return (fit.Status, new Result(issued, open));
        }

        private static void Validate(Part type)
        {
            if (string.IsNullOrWhiteSpace(type.Code) || type.Revision < 0)
                throw new ArgumentException("A code and nonnegative revision are required.");
        }
    }
}
