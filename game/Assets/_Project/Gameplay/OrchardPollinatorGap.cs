using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPollinatorGap
    {
        public readonly struct Variety
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> PollinatorIds;

            public Variety(string id, params string[] pollinatorIds)
            {
                Id = id;
                PollinatorIds = pollinatorIds;
            }
        }

        // Each variety lists its permitted donors under the game contract.
        // Null gaps mean CargoFit blocked the check. Invalid plans throw ArgumentException.
        public static (CargoFit.Verdict Status, IReadOnlyList<int> Gaps) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> row,
            IReadOnlyList<Variety> table, int range)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (range < 0) throw new ArgumentOutOfRangeException(nameof(range));
            if (row == null) throw new ArgumentNullException(nameof(row));
            if (table == null) throw new ArgumentNullException(nameof(table));
            if (row.Count == 0) throw new ArgumentException("Empty row.", nameof(row));

            var donors = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var variety in table)
            {
                if (string.IsNullOrWhiteSpace(variety.Id) || variety.PollinatorIds == null ||
                    donors.ContainsKey(variety.Id))
                    throw new ArgumentException("Invalid or duplicate variety.", nameof(table));
                donors.Add(variety.Id, new HashSet<string>(StringComparer.Ordinal));
            }

            foreach (var variety in table)
                foreach (string id in variety.PollinatorIds)
                    if (id == null || !donors.ContainsKey(id) || !donors[variety.Id].Add(id))
                        throw new ArgumentException("Unknown or duplicate donor.", nameof(table));

            foreach (string id in row)
                if (id == null || !donors.ContainsKey(id))
                    throw new ArgumentException("Unknown variety.", nameof(row));

            // Window includes the recipient. A same-variety donor needs a second position.
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var gaps = new List<int>();
            int left = 0, right = 0;
            for (int i = 0; i < row.Count; i++)
            {
                while (left < i - range)
                    counts[row[left++]]--;
                while (right < row.Count && right - i <= range)
                {
                    string id = row[right++];
                    counts.TryGetValue(id, out int count);
                    counts[id] = count + 1;
                }

                bool found = false;
                foreach (string id in donors[row[i]])
                {
                    if (counts.TryGetValue(id, out int count) && count > (id == row[i] ? 1 : 0))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) gaps.Add(i);
            }
            return (fit.Status, gaps.AsReadOnly());
        }
    }
}
