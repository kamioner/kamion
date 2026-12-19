using System;

namespace Game.Gameplay
{
    // B-9101 EventHireSets — komplety stołów (wynajem wyposażenia na imprezy):
    // ile pełnych zestawów mieści się w zapasach blatów i nóg według receptury,
    // oraz reszty obu części. Jednostki: sztuki.
    public static class EventHireSets
    {
        // Receptura jednego pełnego zestawu (blaty + nogi), sztuki.
        public readonly struct Recipe
        {
            public readonly long TopsPerSet;
            public readonly long LegsPerSet;

            public Recipe(long topsPerSet, long legsPerSet)
            {
                TopsPerSet = topsPerSet;
                LegsPerSet = legsPerSet;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Complete }

        public sealed class Result
        {
            public Status State { get; }
            public long Sets { get; }
            public long TopsLeft { get; }
            public long LegsLeft { get; }

            internal Result(Status state, long sets, long topsLeft, long legsLeft)
            {
                State = state;
                Sets = sets;
                TopsLeft = topsLeft;
                LegsLeft = legsLeft;
            }
        }

        // declared — zadeklarowane możliwości dostawy; tylko odczyt przez
        // CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i
        // Incompatible zwracany jest sam werdykt bez wyniku (Result == null).
        // Wejście nie jest modyfikowane. Przy poprawnych danych (receptura > 0,
        // zapasy >= 0) dzielenie i odejmowanie nie przepełniają long:
        // sets * część <= zapas, więc iloczyn nie wyjdzie poza zakres.
        public static (CargoFit.Verdict Fit, Result Result) Calculate(
            CargoFit.Feature? declared, Recipe recipe, long topsStock, long legsStock)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (recipe.TopsPerSet <= 0 || recipe.LegsPerSet <= 0 ||
                topsStock < 0 || legsStock < 0)
                return (CargoFit.Verdict.Compatible, new Result(Status.InvalidData, 0, 0, 0));

            // Granica: brak jednej nogi zmniejsza wynik o zestaw nawet przy
            // nadmiarze blatów — minimum po obu częściach.
            long sets = Math.Min(topsStock / recipe.TopsPerSet, legsStock / recipe.LegsPerSet);
            long topsLeft = topsStock - sets * recipe.TopsPerSet;
            long legsLeft = legsStock - sets * recipe.LegsPerSet;
            return (CargoFit.Verdict.Compatible,
                new Result(sets == 0 ? Status.NoSolution : Status.Complete, sets, topsLeft, legsLeft));
        }
    }
}
