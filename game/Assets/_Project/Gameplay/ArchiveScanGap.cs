using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveScanGap
    {
        public readonly struct Gap
        {
            public readonly string CrateId;
            public readonly int PrefixLength;
            // Null means the corresponding sequence has ended.
            public readonly string Expected;
            public readonly string Actual;

            internal Gap(string id, int prefix, string expected, string actual)
            {
                CrateId = id;
                PrefixLength = prefix;
                Expected = expected;
                Actual = actual;
            }
        }

        // Scan order is authoritative. Repeated points are separate visits.
        public static (CargoFit.Verdict Status, IReadOnlyList<Gap> Gaps) Compare(
            CargoFit.Feature? declared,
            IReadOnlyList<(string CrateId, IReadOnlyList<string> Points)> plans,
            IReadOnlyList<(string CrateId, string Point)> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (plans == null) throw new ArgumentNullException(nameof(plans));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var routes = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            var results = new Dictionary<string, Gap>(StringComparer.Ordinal);
            foreach (var (id, points) in plans)
            {
                ValidateId(id, nameof(plans));
                if (points == null) throw new ArgumentException("Missing route.", nameof(plans));
                foreach (var point in points) ValidateId(point, nameof(plans));
                routes.Add(id, points);
                results.Add(id, new Gap(id, 0, points.Count == 0 ? null : points[0], null));
            }

            foreach (var (id, point) in scans)
            {
                ValidateId(id, nameof(scans));
                ValidateId(point, nameof(scans));
                if (!results.TryGetValue(id, out var gap))
                    throw new ArgumentException("Unplanned crate.", nameof(scans));
                // Keep validating later scans after the first discrepancy.
                if (gap.Actual != null) continue;
                if (point != gap.Expected)
                {
                    results[id] = new Gap(id, gap.PrefixLength, gap.Expected, point);
                    continue;
                }

                var route = routes[id];
                int next = checked(gap.PrefixLength + 1);
                results[id] = new Gap(id, next, next < route.Count ? route[next] : null, null);
            }

            var ordered = new List<Gap>(results.Values);
            ordered.Sort((a, b) => string.CompareOrdinal(a.CrateId, b.CrateId));
            return (status, ordered.AsReadOnly());
        }

        static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank, trimmed ID.", parameter);
        }
    }
}
