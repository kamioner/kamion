using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PressDropOrder
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string RecipientId;

            public Pallet(string id, string recipientId)
            {
                Id = id;
                RecipientId = recipientId;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Pallet> Removed { get; }
            public string BlockedRecipientId { get; }
            public IReadOnlyList<string> BlockerIds { get; }
            public bool Complete => BlockedRecipientId == null;

            internal Result(List<Pallet> removed, string blocked, List<string> blockers)
            {
                Removed = removed.AsReadOnly();
                BlockedRecipientId = blocked;
                BlockerIds = blockers.AsReadOnly();
            }
        }

        // Rows start at the doors. Each recipient has one stop, possibly without cargo.
        // Invalid manifests throw ArgumentException only after the fit check passes.
        public static (CargoFit.Verdict Fit, Result Operation) Plan(
            CargoFit.Feature? declared, IReadOnlyList<string> stops,
            IReadOnlyList<IReadOnlyList<Pallet>> rows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);
            if (stops == null) throw new ArgumentNullException(nameof(stops));
            if (rows == null) throw new ArgumentNullException(nameof(rows));

            // Last position per affected row bounds the search for obstructions.
            var last = new Dictionary<string, Dictionary<int, int>>(StringComparer.Ordinal);
            foreach (string stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop) || last.ContainsKey(stop))
                    throw new ArgumentException("Expected unique recipient IDs.", nameof(stops));
                last.Add(stop, new Dictionary<int, int>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long count = 0;
            for (int r = 0; r < rows.Count; r++)
            {
                var row = rows[r] ?? throw new ArgumentException("Missing row.", nameof(rows));
                count += row.Count;
                if (count > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(rows));
                for (int i = 0; i < row.Count; i++)
                {
                    var pallet = row[i];
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                        throw new ArgumentException("Expected unique pallet IDs.", nameof(rows));
                    if (pallet.RecipientId == null || !last.TryGetValue(pallet.RecipientId, out var positions))
                        throw new ArgumentException("Recipient missing from route.", nameof(rows));
                    positions[r] = i;
                }
            }

            var front = new int[rows.Count];
            var removed = new List<Pallet>();
            var blockers = new List<string>();
            var available = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (string stop in stops)
            {
                void Offer(int r)
                {
                    var row = rows[r];
                    int i = front[r];
                    if (i < row.Count && row[i].RecipientId == stop)
                        available.Add(row[i].Id, r);
                }

                foreach (int r in last[stop].Keys) Offer(r);
                while (available.Count > 0)
                {
                    int r = System.Linq.Enumerable.First(available).Value;
                    var pallet = rows[r][front[r]++];
                    available.Remove(pallet.Id);
                    removed.Add(pallet);
                    Offer(r);
                }

                foreach (var position in last[stop])
                {
                    int r = position.Key;
                    for (int i = front[r]; i < position.Value; i++)
                        if (rows[r][i].RecipientId != stop)
                            blockers.Add(rows[r][i].Id);
                }
                if (blockers.Count > 0)
                {
                    blockers.Sort(StringComparer.Ordinal);
                    return (fit, new Result(removed, stop, blockers));
                }
            }
            return (fit, new Result(removed, null, blockers));
        }
    }
}
