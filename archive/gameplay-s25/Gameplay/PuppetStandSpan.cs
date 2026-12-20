using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class PuppetStandSpan
    {
        public sealed class Plan
        {
            public IReadOnlyList<(string ScreenId, string StandId)> Pairs { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Plan(List<(string, string)> pairs, List<string> missing)
            {
                Pairs = pairs.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        // Invalid data throws after the cargo gate. Shortages belong to a valid plan.
        public static (CargoFit.Verdict Status, Plan Result) Assign(
            CargoFit.Feature? declared,
            IEnumerable<(string Id, int WidthMm)> screens,
            IEnumerable<(string Id, int MinMm, int MaxMm)> stands)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (screens == null) throw new ArgumentNullException(nameof(screens));
            if (stands == null) throw new ArgumentNullException(nameof(stands));

            var panels = screens.ToArray();
            var stock = stands.ToArray();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var panel in panels)
                if (string.IsNullOrWhiteSpace(panel.Id) || !ids.Add(panel.Id) || panel.WidthMm <= 0)
                    throw new ArgumentException("Invalid screen ID or width.", nameof(screens));
            ids.Clear();
            foreach (var stand in stock)
                if (string.IsNullOrWhiteSpace(stand.Id) || !ids.Add(stand.Id) ||
                    stand.MinMm <= 0 || stand.MaxMm < stand.MinMm)
                    throw new ArgumentException("Invalid stand ID or span.", nameof(stands));

            Array.Sort(stock, (a, b) => a.MinMm.CompareTo(b.MinMm));
            var available = new SortedSet<(int MaxMm, string Id)>(
                Comparer<(int MaxMm, string Id)>.Create((a, b) =>
                    a.MaxMm != b.MaxMm ? a.MaxMm.CompareTo(b.MaxMm) : string.CompareOrdinal(a.Id, b.Id)));
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var panel in panels.OrderBy(p => p.WidthMm).ThenBy(p => p.Id, StringComparer.Ordinal))
            {
                while (next < stock.Length && stock[next].MinMm <= panel.WidthMm)
                {
                    var stand = stock[next++];
                    available.Add((stand.MaxMm, stand.Id));
                }
                // Wider panels cannot use expired stands. Equality still fits.
                while (available.Count > 0 && available.Min.MaxMm < panel.WidthMm)
                    available.Remove(available.Min);

                if (available.Count == 0)
                {
                    missing.Add(panel.Id);
                    continue;
                }
                var best = available.Min;
                available.Remove(best);
                pairs.Add((panel.Id, best.Id));
            }
            return (status, new Plan(pairs, missing));
        }
    }
}
