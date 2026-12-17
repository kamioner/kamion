using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerryDeck
    {
        public readonly struct Measurements
        {
            public readonly long? HeightMm, WidthMm, MassKg;

            public Measurements(long? heightMm, long? widthMm, long? massKg)
            {
                if (heightMm < 0) throw new ArgumentOutOfRangeException(nameof(heightMm));
                if (widthMm < 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
                if (massKg < 0) throw new ArgumentOutOfRangeException(nameof(massKg));
                HeightMm = heightMm;
                WidthMm = widthMm;
                MassKg = massKg;
            }
        }

        public readonly struct Deck
        {
            public readonly string Id;
            public readonly Measurements Limits;

            public Deck(string id, Measurements limits)
            {
                Id = id;
                Limits = limits;
            }
        }

        public enum Fit { Unknown, Fits, Exceeded }

        public readonly struct Assessment
        {
            public readonly string Id;
            // Null means the comparison is unavailable. Zero includes exact equality.
            public readonly Measurements Excess;

            public Fit Status
            {
                get
                {
                    if (Excess.HeightMm > 0 || Excess.WidthMm > 0 || Excess.MassKg > 0)
                        return Fit.Exceeded;
                    if (Excess.HeightMm == null || Excess.WidthMm == null || Excess.MassKg == null)
                        return Fit.Unknown;
                    return Fit.Fits;
                }
            }

            internal Assessment(Deck deck, Measurements vehicle)
            {
                Id = deck.Id;
                Excess = new Measurements(
                    Over(vehicle.HeightMm, deck.Limits.HeightMm),
                    Over(vehicle.WidthMm, deck.Limits.WidthMm),
                    Over(vehicle.MassKg, deck.Limits.MassKg));
            }

            // Only subtract ordered, nonnegative operands, even at long.MaxValue.
            private static long? Over(long? value, long? limit)
            {
                if (!value.HasValue || !limit.HasValue) return null;
                return value > limit ? checked(value.Value - limit.Value) : 0L;
            }
        }

        public static (CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing,
            IReadOnlyList<Assessment> Decks) Check(CargoFit.Feature? required,
            CargoFit.Feature? declared, Measurements vehicle, IEnumerable<Deck> decks)
        {
            var cargo = CargoFit.Check(required, declared);
            if (cargo.Status != CargoFit.Verdict.Compatible)
                return (cargo.Status, cargo.Missing, Array.Empty<Assessment>());

            if (decks == null) throw new ArgumentNullException(nameof(decks));
            var results = new List<Assessment>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var deck in decks)
            {
                if (string.IsNullOrWhiteSpace(deck.Id) || !ids.Add(deck.Id))
                    throw new ArgumentException(nameof(decks));
                results.Add(new Assessment(deck, vehicle));
            }
            results.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (cargo.Status, cargo.Missing, results.AsReadOnly());
        }
    }
}
