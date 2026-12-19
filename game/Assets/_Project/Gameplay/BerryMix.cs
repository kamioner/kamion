using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Exact selection for small offer lists. All amounts are PLN grosze.</summary>
    public static class BerryMix
    {
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly long GrossGrams;
            public readonly int Places;
            public readonly long FreightGrosze;

            public Lot(string id, long grossGrams, int places, long freightGrosze)
            {
                Id = id;
                GrossGrams = grossGrams;
                Places = places;
                FreightGrosze = freightGrosze;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Selected }

        public sealed class Selection
        {
            public IReadOnlyList<string> Ids { get; }
            public long GrossGrams { get; }
            public int Places { get; }
            public long FreightGrosze { get; }

            internal Selection(List<string> ids, long grams, int places, long freight)
            {
                Ids = Array.AsReadOnly(ids.ToArray());
                GrossGrams = grams;
                Places = places;
                FreightGrosze = freight;
            }
        }

        /// <summary>
        /// Limits apply to the cargo including packaging. A trip needs at least one lot.
        /// Zero capacity or no offers is infeasible. Negative limits are invalid.
        /// </summary>
        public static (Status State, IReadOnlyList<CargoFit.Feature> Missing, Selection Plan) Choose(
            CargoFit.Feature? declared, long maxGrossGrams, int maxPlaces, IReadOnlyList<Lot> offers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, fit.Missing, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, fit.Missing, null);
            if (offers == null || maxGrossGrams < 0 || maxPlaces < 0)
                return (Status.InvalidData, fit.Missing, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var lots = new List<Lot>();
            foreach (var lot in offers)
            {
                if (string.IsNullOrWhiteSpace(lot.Id) || lot.Id.Trim() != lot.Id ||
                    !seen.Add(lot.Id) || lot.GrossGrams <= 0 || lot.Places <= 0 || lot.FreightGrosze < 0)
                    return (Status.InvalidData, fit.Missing, null);
                if (lot.GrossGrams <= maxGrossGrams && lot.Places <= maxPlaces)
                    lots.Add(lot);
            }
            if (lots.Count == 0)
                return (Status.Infeasible, fit.Missing, null);

            lots.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            // Decimal holds even int.MaxValue * long.MaxValue. An optimistic
            // bound may exceed long.MaxValue without any feasible sum doing so.
            var remaining = new decimal[lots.Count];
            decimal total = 0;
            for (int i = lots.Count - 1; i >= 0; --i)
                remaining[i] = total += lots[i].FreightGrosze;

            var path = new List<string>();
            Selection best = null;
            bool Search(int index, long grams, int places, long freight)
            {
                // Visit prefixes before their extensions, in ordinal order.
                // Keeping the first equal score and weight resolves the ID tie.
                if (path.Count > 0 && (best == null || freight > best.FreightGrosze ||
                    (freight == best.FreightGrosze && grams < best.GrossGrams)))
                    best = new Selection(path, grams, places, freight);

                for (int i = index; i < lots.Count; ++i)
                {
                    if (best != null && freight + remaining[i] < best.FreightGrosze)
                        break;
                    Lot lot = lots[i];
                    if (lot.GrossGrams > maxGrossGrams - grams || lot.Places > maxPlaces - places)
                        continue;
                    // A feasible sum beyond Int64 makes the optimum unrepresentable.
                    if (lot.FreightGrosze > long.MaxValue - freight)
                        return false;
                    path.Add(lot.Id);
                    if (!Search(i + 1, grams + lot.GrossGrams, places + lot.Places, freight + lot.FreightGrosze))
                        return false;
                    path.RemoveAt(path.Count - 1);
                }
                return true;
            }

            if (!Search(0, 0, 0, 0))
                return (Status.InvalidData, fit.Missing, null);
            return (Status.Selected, fit.Missing, best);
        }
    }
}
