using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CrateHubMatch
    {
        public readonly struct Hub
        {
            public readonly string Id;
            public readonly long ExtraMeters, Limit;
            public readonly IReadOnlyList<(string Owner, string Type)> Accepted;

            public Hub(string id, long extraMeters, long limit,
                IReadOnlyList<(string Owner, string Type)> accepted)
            {
                Id = id;
                ExtraMeters = extraMeters;
                Limit = limit;
                Accepted = accepted;
            }
        }

        public readonly struct Assessment
        {
            public readonly string Id;
            public readonly long ExtraMeters, ExcessPieces;
            public readonly IReadOnlyList<(string Owner, string Type, long Pieces)> Missing;
            public bool Fits => ExcessPieces == 0 && Missing.Count == 0;

            internal Assessment(Hub hub, long total,
                List<(string Owner, string Type, long Pieces)> missing)
            {
                Id = hub.Id;
                ExtraMeters = hub.ExtraMeters;
                ExcessPieces = Math.Max(0L, total - hub.Limit);
                Missing = missing.AsReadOnly();
            }
        }

        static int ComparePair((string Owner, string Type) x, (string Owner, string Type) y)
        {
            int owner = StringComparer.Ordinal.Compare(x.Owner, y.Owner);
            return owner != 0 ? owner : StringComparer.Ordinal.Compare(x.Type, y.Type);
        }

        static void ValidatePair(string owner, string type)
        {
            if (string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(type))
                throw new ArgumentException("Wymagane są ID właściciela i typu skrzynki.");
        }

        // Status dotyczy palet. Compatible z pustym BestId (null) oznacza brak punktu.
        public static (CargoFit.Verdict Status, string BestId, IReadOnlyList<Assessment> Points) Match(
            CargoFit.Feature? declared, IReadOnlyList<(string Owner, string Type, long Pieces)> crates,
            IReadOnlyList<Hub> hubs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, Array.Empty<Assessment>());

            if (crates == null) throw new ArgumentNullException(nameof(crates));
            if (hubs == null) throw new ArgumentNullException(nameof(hubs));
            if (crates.Count == 0) throw new ArgumentException("Pusty zestaw.", nameof(crates));

            var order = Comparer<(string Owner, string Type)>.Create(ComparePair);
            var requiredPairs = new SortedDictionary<(string Owner, string Type), long>(order);
            long total = 0;
            foreach (var crate in crates)
            {
                ValidatePair(crate.Owner, crate.Type);
                if (crate.Pieces <= 0) throw new ArgumentOutOfRangeException(nameof(crates));
                var key = (crate.Owner, crate.Type);
                requiredPairs.TryGetValue(key, out long previous);
                total = checked(total + crate.Pieces);
                requiredPairs[key] = checked(previous + crate.Pieces);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var points = new List<Assessment>();
            foreach (var hub in hubs)
            {
                if (string.IsNullOrWhiteSpace(hub.Id) || !ids.Add(hub.Id))
                    throw new ArgumentException("Brak lub powtórzenie ID punktu.", nameof(hubs));
                if (hub.ExtraMeters < 0 || hub.Limit < 0)
                    throw new ArgumentOutOfRangeException(nameof(hubs));
                if (hub.Accepted == null) throw new ArgumentException("Brak listy par.", nameof(hubs));

                var accepted = new SortedSet<(string Owner, string Type)>(order);
                foreach (var pair in hub.Accepted)
                {
                    ValidatePair(pair.Owner, pair.Type);
                    accepted.Add(pair);
                }

                var missing = new List<(string, string, long)>();
                foreach (var pair in requiredPairs)
                    if (!accepted.Contains(pair.Key))
                        missing.Add((pair.Key.Owner, pair.Key.Type, pair.Value));
                points.Add(new Assessment(hub, total, missing));
            }

            points.Sort((x, y) =>
            {
                int distance = x.ExtraMeters.CompareTo(y.ExtraMeters);
                return distance != 0 ? distance : StringComparer.Ordinal.Compare(x.Id, y.Id);
            });
            return (fit.Status, points.Find(point => point.Fits).Id, points.AsReadOnly());
        }
    }
}
