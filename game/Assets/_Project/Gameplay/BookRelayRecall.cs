using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayRecall
    {
        public readonly struct Volume
        {
            public readonly string VolumeId;
            public readonly string TitleId;
            public readonly string CrateId;

            public Volume(string volumeId, string titleId, string crateId)
            {
                VolumeId = volumeId;
                TitleId = titleId;
                CrateId = crateId;
            }
        }

        public readonly struct HeldCrate
        {
            public readonly string CrateId;
            public readonly int Recalled;
            public readonly int Remaining;

            internal HeldCrate(string crateId, int recalled, int remaining)
            {
                CrateId = crateId;
                Recalled = recalled;
                Remaining = remaining;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<HeldCrate> Crates { get; }
            public int TotalRemaining { get; }

            internal Result(List<HeldCrate> crates, int totalRemaining)
            {
                Crates = crates.AsReadOnly();
                TotalRemaining = totalRemaining;
            }
        }

        // One row per physical volume. An empty result is a successful search with no hits.
        public static (CargoFit.Verdict Status, Result Result) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Volume> index, IReadOnlyList<string> recalledTitleIds)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (index == null) throw new ArgumentNullException(nameof(index));
            if (recalledTitleIds == null) throw new ArgumentNullException(nameof(recalledTitleIds));

            var titles = new HashSet<string>(StringComparer.Ordinal);
            foreach (string title in recalledTitleIds)
            {
                if (!ValidId(title) || !titles.Add(title))
                    throw new ArgumentException("Invalid or duplicate title ID.", nameof(recalledTitleIds));
            }

            var volumes = new HashSet<string>(StringComparer.Ordinal);
            var counts = new Dictionary<string, (int Hits, int Others)>(StringComparer.Ordinal);
            foreach (var volume in index)
            {
                if (!ValidId(volume.VolumeId) || !ValidId(volume.TitleId) || !ValidId(volume.CrateId)
                    || !volumes.Add(volume.VolumeId))
                    throw new ArgumentException("Invalid ID or duplicate volume.", nameof(index));

                counts.TryGetValue(volume.CrateId, out var count);
                checked
                {
                    if (titles.Contains(volume.TitleId)) count.Hits++;
                    else count.Others++;
                }
                counts[volume.CrateId] = count;
            }

            var held = new List<HeldCrate>();
            int remaining = 0;
            foreach (var pair in counts)
            {
                if (pair.Value.Hits == 0) continue;
                held.Add(new HeldCrate(pair.Key, pair.Value.Hits, pair.Value.Others));
                remaining = checked(remaining + pair.Value.Others);
            }
            held.Sort((a, b) => string.CompareOrdinal(a.CrateId, b.CrateId));
            return (status, new Result(held, remaining));
        }

        private static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id != id.Trim()) return false;
            foreach (char c in id)
                if (char.IsControl(c)) return false;
            return true;
        }
    }
}
