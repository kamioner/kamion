using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class JudoScaleSpan
    {
        public sealed class Result
        {
            public IReadOnlyList<(string CategoryId, string ScaleId)> Pairs { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Result(List<(string, string)> pairs, List<string> missing)
            {
                Pairs = pairs.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // A category requires its maximum mass to lie in the closed scale range.
        // Invalid input throws after the cargo gate. Shortages retain the partial plan.
        public static (CargoFit.Verdict Status, Result Plan) Assign(
            CargoFit.Feature? declared,
            IEnumerable<(string Id, long MaxG)> categories,
            IEnumerable<(string Id, long MinG, long MaxG)> scales)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (categories == null) throw new ArgumentNullException(nameof(categories));
            if (scales == null) throw new ArgumentNullException(nameof(scales));

            var requests = new List<(string Id, long MaxG)>(categories);
            var stock = new List<(string Id, long MinG, long MaxG)>(scales);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var category in requests)
                if (string.IsNullOrWhiteSpace(category.Id) || !ids.Add(category.Id) || category.MaxG <= 0)
                    throw new ArgumentException("Expected unique category IDs and positive masses.", nameof(categories));

            ids.Clear();
            foreach (var scale in stock)
                if (string.IsNullOrWhiteSpace(scale.Id) || !ids.Add(scale.Id) ||
                    scale.MinG < 0 || scale.MaxG < scale.MinG)
                    throw new ArgumentException("Expected unique scale IDs and valid closed ranges.", nameof(scales));

            requests.Sort(CompareLimit);
            stock.Sort((a, b) => a.MinG.CompareTo(b.MinG));
            var available = new SortedSet<(string Id, long MaxG)>(
                Comparer<(string Id, long MaxG)>.Create(CompareLimit));
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var category in requests)
            {
                while (next < stock.Count && stock[next].MinG <= category.MaxG)
                {
                    var scale = stock[next++];
                    available.Add((scale.Id, scale.MaxG));
                }

                // Later categories cannot use a scale already below this maximum.
                while (available.Count > 0 && available.Min.MaxG < category.MaxG)
                    available.Remove(available.Min);

                if (available.Count == 0)
                {
                    missing.Add(category.Id);
                    continue;
                }

                var chosen = available.Min;
                available.Remove(chosen);
                pairs.Add((category.Id, chosen.Id));
            }
            return (status, new Result(pairs, missing));
        }

        static int CompareLimit((string Id, long MaxG) a, (string Id, long MaxG) b)
        {
            int order = a.MaxG.CompareTo(b.MaxG);
            return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
        }
    }
}
