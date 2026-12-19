using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunSeries
    {
        public readonly struct Copy
        {
            public readonly string Id;
            public readonly string SeriesId;
            public readonly int Volume;

            public Copy(string id, string seriesId, int volume)
            {
                Id = id;
                SeriesId = seriesId;
                Volume = volume;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Copy> Selected { get; }
            public IReadOnlyList<int> Missing { get; }
            public IReadOnlyList<Copy> Surplus { get; }
            public bool Complete => Missing.Count == 0;

            internal Result(List<Copy> selected, List<int> missing, List<Copy> surplus)
            {
                Selected = selected.AsReadOnly();
                Missing = missing.AsReadOnly();
                Surplus = surplus.AsReadOnly();
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Invalid orders throw. A valid shortage returns a partial result in volume order.
        // Every unused copy (including other series) is surplus, ordered by ordinal ID.
        public static (CargoFit.Verdict Verdict, Result Allocation) Select(
            CargoFit.Feature? declared, string seriesId, IReadOnlyList<int> requiredVolumes,
            IReadOnlyList<Copy> manifest)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (!ValidId(seriesId))
                throw new ArgumentException("Invalid series ID.", nameof(seriesId));
            if (requiredVolumes == null) throw new ArgumentNullException(nameof(requiredVolumes));
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (requiredVolumes.Count == 0)
                throw new ArgumentException("At least one volume is required.", nameof(requiredVolumes));

            var volumes = new SortedSet<int>();
            foreach (int volume in requiredVolumes)
                if (volume <= 0 || !volumes.Add(volume))
                    throw new ArgumentException("Expected distinct positive volumes.", nameof(requiredVolumes));

            var copies = new SortedDictionary<string, Copy>(StringComparer.Ordinal);
            foreach (Copy copy in manifest)
            {
                if (!ValidId(copy.Id) || !ValidId(copy.SeriesId) || copy.Volume <= 0 ||
                    copies.ContainsKey(copy.Id))
                    throw new ArgumentException("Invalid copy or duplicate ID.", nameof(manifest));
                copies.Add(copy.Id, copy);
            }

            var chosen = new Dictionary<int, Copy>();
            var surplus = new List<Copy>();
            foreach (Copy copy in copies.Values)
            {
                if (copy.SeriesId == seriesId && volumes.Contains(copy.Volume) &&
                    !chosen.ContainsKey(copy.Volume))
                    chosen.Add(copy.Volume, copy);
                else
                    surplus.Add(copy);
            }

            var selected = new List<Copy>();
            var missing = new List<int>();
            foreach (int volume in volumes)
            {
                if (chosen.TryGetValue(volume, out Copy copy))
                    selected.Add(copy);
                else
                    missing.Add(volume);
            }
            return (verdict, new Result(selected, missing, surplus));
        }
    }
}
