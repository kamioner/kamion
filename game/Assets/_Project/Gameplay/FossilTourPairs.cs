using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourPairs
    {
        public readonly struct Pair
        {
            public readonly string SlabId;
            public readonly string ImpressionId;

            public Pair(string slabId, string impressionId)
            {
                SlabId = slabId;
                ImpressionId = impressionId;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Pair> Complete { get; }
            public IReadOnlyList<(string PresentId, string MissingId)> Singles { get; }

            internal Report(List<Pair> complete, List<(string, string)> singles)
            {
                Complete = complete.AsReadOnly();
                Singles = singles.AsReadOnly();
            }
        }

        // Invalid data throws ArgumentException. A blocked course has no report.
        // Each pair appears at the first manifest occurrence of either half.
        public static (CargoFit.Verdict Status, Report Result) Check(
            IReadOnlyList<Pair> catalog, IReadOnlyList<string> manifest, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));

            var byId = new Dictionary<string, Pair>(StringComparer.Ordinal);
            foreach (var pair in catalog)
            {
                if (string.IsNullOrWhiteSpace(pair.SlabId) ||
                    string.IsNullOrWhiteSpace(pair.ImpressionId) ||
                    !byId.TryAdd(pair.SlabId, pair) || !byId.TryAdd(pair.ImpressionId, pair))
                    throw new ArgumentException("Expected unique, nonblank half IDs.", nameof(catalog));
            }

            var remaining = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in manifest)
            {
                if (string.IsNullOrWhiteSpace(id) || !byId.ContainsKey(id) || !remaining.Add(id))
                    throw new ArgumentException("Expected unique catalog IDs.", nameof(manifest));
            }

            var complete = new List<Pair>();
            var singles = new List<(string, string)>();
            foreach (var id in manifest)
            {
                if (!remaining.Remove(id)) continue;
                var pair = byId[id];
                string other = id == pair.SlabId ? pair.ImpressionId : pair.SlabId;
                if (remaining.Remove(other)) complete.Add(pair);
                else singles.Add((id, other));
            }
            return (fit.Status, new Report(complete, singles));
        }
    }
}
