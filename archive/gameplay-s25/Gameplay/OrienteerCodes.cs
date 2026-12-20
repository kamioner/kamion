using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerCodes
    {
        public enum Kind { Missing, Extra, Replacement }

        // A null code denotes the absent side of a missing or extra plate.
        public readonly struct Difference
        {
            public readonly string PointId;
            public readonly string Expected;
            public readonly string Actual;
            public Kind Type => Expected == null ? Kind.Extra :
                Actual == null ? Kind.Missing : Kind.Replacement;

            internal Difference(string pointId, string expected, string actual)
            {
                PointId = pointId;
                Expected = expected;
                Actual = actual;
            }
        }

        // Null means the cargo gate blocked comparison. An empty list means a match.
        public static (CargoFit.Verdict Status, IReadOnlyList<Difference> Differences) Check(
            CargoFit.Feature? declared,
            IReadOnlyList<(string PointId, string Code)> plan,
            IReadOnlyList<(string PointId, string Code)> packed)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            var expected = Index(plan, nameof(plan));
            var actual = Index(packed, nameof(packed));
            var ids = new SortedSet<string>(expected.Keys, StringComparer.Ordinal);
            ids.UnionWith(actual.Keys);

            var differences = new List<Difference>();
            foreach (string id in ids)
            {
                expected.TryGetValue(id, out string wanted);
                actual.TryGetValue(id, out string found);
                if (wanted != found)
                    differences.Add(new Difference(id, wanted, found));
            }
            return (fit.Status, differences.AsReadOnly());
        }

        private static Dictionary<string, string> Index(
            IReadOnlyList<(string PointId, string Code)> plates, string parameter)
        {
            if (plates == null) throw new ArgumentNullException(parameter);
            var codes = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var plate in plates)
            {
                if (string.IsNullOrWhiteSpace(plate.PointId) || string.IsNullOrWhiteSpace(plate.Code))
                    throw new ArgumentException("Point ID and code are required.", parameter);
                if (!codes.TryAdd(plate.PointId, plate.Code))
                    throw new ArgumentException("Duplicate point ID: " + plate.PointId, parameter);
            }
            return codes;
        }
    }
}
