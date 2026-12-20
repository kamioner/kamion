using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessSheets
    {
        public readonly struct Language
        {
            public readonly string Id;
            public readonly long Stock, SheetsPerReam, SheetsPerPlayer;

            public Language(string id, long stock, long sheetsPerReam, long sheetsPerPlayer)
            {
                Id = id;
                Stock = stock;
                SheetsPerReam = sheetsPerReam;
                SheetsPerPlayer = sheetsPerPlayer;
            }
        }

        public readonly struct Round
        {
            public readonly string Id;
            public readonly IReadOnlyList<(string LanguageId, long Players)> Active;

            public Round(string id, IReadOnlyList<(string LanguageId, long Players)> active)
            {
                Id = id;
                Active = active;
            }
        }

        public readonly struct Order
        {
            public readonly string LanguageId;
            public readonly long Required, Shortage, Reams;

            internal Order(Language language, long required)
            {
                LanguageId = language.Id;
                Required = required;
                Shortage = Math.Max(0L, required - language.Stock);
                // Avoid adding the pack size to a potentially maximal shortage.
                Reams = Shortage == 0 ? 0 : 1 + (Shortage - 1) / language.SheetsPerReam;
            }
        }

        // A missing language in a round means zero active players for that language.
        public static (CargoFit.Verdict Status, IReadOnlyList<Order> Orders) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Language> languages, IReadOnlyList<Round> rounds)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (languages == null) throw new ArgumentNullException(nameof(languages));
            if (rounds == null) throw new ArgumentNullException(nameof(rounds));

            var totals = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var language in languages)
            {
                if (string.IsNullOrWhiteSpace(language.Id) || totals.ContainsKey(language.Id))
                    throw new ArgumentException("Missing or repeated language ID.", nameof(languages));
                if (language.Stock < 0 || language.SheetsPerReam <= 0 || language.SheetsPerPlayer <= 0)
                    throw new ArgumentOutOfRangeException(nameof(languages));
                totals.Add(language.Id, 0);
            }

            var roundIds = new HashSet<string>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var round in rounds)
            {
                if (string.IsNullOrWhiteSpace(round.Id) || !roundIds.Add(round.Id) || round.Active == null)
                    throw new ArgumentException("Invalid or repeated round.", nameof(rounds));

                seen.Clear();
                foreach (var (id, players) in round.Active)
                {
                    if (string.IsNullOrWhiteSpace(id) || !totals.ContainsKey(id) || !seen.Add(id))
                        throw new ArgumentException("Invalid or repeated language in round.", nameof(rounds));
                    if (players < 0) throw new ArgumentOutOfRangeException(nameof(rounds));
                    totals[id] = checked(totals[id] + players);
                }
            }

            var orders = new List<Order>(languages.Count);
            foreach (var language in languages)
                orders.Add(new Order(language, checked(totals[language.Id] * language.SheetsPerPlayer)));
            orders.Sort((a, b) => string.CompareOrdinal(a.LanguageId, b.LanguageId));
            return (fit.Status, orders.AsReadOnly());
        }
    }
}
