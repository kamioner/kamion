using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class IceCreamCrateSwap
    {
        public enum Outcome { NotEvaluated, InvalidInput, NoSolution, Success }

        // Visits are in route order. New shops start at zero. Issue before collecting.
        // Only Success publishes balances and a return count.
        public static (CargoFit.Verdict Fit, Outcome Status, long Returned,
            IReadOnlyDictionary<string, long> Balances, string FailedVisitId) Evaluate(
            CargoFit.Feature? declared, IReadOnlyDictionary<string, long> opening,
            IReadOnlyList<(string Id, string ShopId, long Issued, long Collected)> visits)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.NotEvaluated, 0, null, null);

            var invalid = (fit.Status, Outcome.InvalidInput, 0L,
                (IReadOnlyDictionary<string, long>)null, (string)null);
            if (opening == null || visits == null) return invalid;

            var balances = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var shop in opening)
            {
                if (string.IsNullOrWhiteSpace(shop.Key) || shop.Value < 0 ||
                    !balances.TryAdd(shop.Key, shop.Value)) return invalid;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long returned = 0;
            foreach (var visit in visits)
            {
                if (string.IsNullOrWhiteSpace(visit.Id) || !ids.Add(visit.Id) ||
                    string.IsNullOrWhiteSpace(visit.ShopId) ||
                    visit.Issued < 0 || visit.Collected < 0) return invalid;

                balances.TryGetValue(visit.ShopId, out long previous);
                if (visit.Issued > long.MaxValue - previous) return invalid;
                long available = previous + visit.Issued;
                if (visit.Collected > available)
                    return (fit.Status, Outcome.NoSolution, 0, null, visit.Id);

                if (visit.Collected > long.MaxValue - returned) return invalid;
                returned += visit.Collected;
                balances[visit.ShopId] = available - visit.Collected;
            }

            return (fit.Status, Outcome.Success, returned,
                new ReadOnlyDictionary<string, long>(balances), null);
        }
    }
}
