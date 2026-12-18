using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackNesting
    {
        public readonly struct Series
        {
            public readonly string Id;
            public readonly long FirstMm, IncrementMm;
            public readonly int Limit;

            public Series(string id, long firstMm, long incrementMm, int limit)
            {
                Id = id;
                FirstMm = firstMm;
                IncrementMm = incrementMm;
                Limit = limit;
            }
        }

        public readonly struct Rack
        {
            public readonly string Id, SeriesId;

            public Rack(string id, string seriesId)
            {
                Id = id;
                SeriesId = seriesId;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string SeriesId, int Packages, long LengthMm)> Groups { get; }
            public int Packages { get; }
            public long LengthMm { get; }
            public bool Fits { get; }

            internal Plan(List<(string, int, long)> groups, int packages, long lengthMm, long rowMm)
            {
                Groups = groups.AsReadOnly();
                Packages = packages;
                LengthMm = lengthMm;
                Fits = lengthMm <= rowMm;
            }
        }

        // Invalid scenario data throws ArgumentException; an undersized row yields Fits == false.
        public static (CargoFit.Verdict Status, Plan Plan) Check(CargoFit.Feature? declared,
            IReadOnlyList<Series> series, IReadOnlyList<Rack> returns, long rowMm)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (series == null) throw new ArgumentNullException(nameof(series));
            if (returns == null) throw new ArgumentNullException(nameof(returns));
            if (rowMm < 0) throw new ArgumentOutOfRangeException(nameof(rowMm));

            var definitions = new Dictionary<string, Series>(StringComparer.Ordinal);
            foreach (var s in series)
            {
                if (string.IsNullOrWhiteSpace(s.Id) || definitions.ContainsKey(s.Id))
                    throw new ArgumentException("Missing or duplicate series ID.", nameof(series));
                if (s.FirstMm <= 0 || s.IncrementMm <= 0 || s.IncrementMm > s.FirstMm || s.Limit <= 0)
                    throw new ArgumentOutOfRangeException(nameof(series));
                definitions.Add(s.Id, s);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var rack in returns)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || !ids.Add(rack.Id))
                    throw new ArgumentException("Missing or duplicate rack ID.", nameof(returns));
                if (string.IsNullOrWhiteSpace(rack.SeriesId) || !definitions.ContainsKey(rack.SeriesId))
                    throw new ArgumentException("Unknown rack series.", nameof(returns));
                counts.TryGetValue(rack.SeriesId, out int count);
                counts[rack.SeriesId] = checked(count + 1);
            }

            var groups = new List<(string, int, long)>();
            int packages = 0;
            long totalMm = 0;
            checked
            {
                foreach (var pair in counts)
                {
                    var s = definitions[pair.Key];
                    // Every package starts with one full rack, even the final partial package.
                    int n = 1 + (pair.Value - 1) / s.Limit;
                    long mm = n * s.FirstMm + (pair.Value - n) * s.IncrementMm;
                    groups.Add((s.Id, n, mm));
                    packages += n;
                    totalMm += mm;
                }
            }
            return (status, new Plan(groups, packages, totalMm, rowMm));
        }
    }
}
