using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotteryRunPairs
    {
        public readonly struct Item
        {
            public readonly string Id;
            public readonly string SeriesId;
            public readonly int DiameterMm;

            public Item(string id, string seriesId, int diameterMm)
            {
                Id = id;
                SeriesId = seriesId;
                DiameterMm = diameterMm;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(Item Vessel, Item Lid)> Pairs { get; }
            public IReadOnlyList<Item> UnmatchedVessels { get; }
            public IReadOnlyList<Item> UnmatchedLids { get; }

            internal Result(List<(Item, Item)> pairs, List<Item> vessels, List<Item> lids)
            {
                Pairs = pairs.AsReadOnly();
                UnmatchedVessels = vessels.AsReadOnly();
                UnmatchedLids = lids.AsReadOnly();
            }
        }

        // Invalid input throws. Valid but unmatchable cargo returns all items as leftovers.
        public static (CargoFit.Verdict Status, Result Value) Match(
            CargoFit.Feature? declared, IReadOnlyList<Item> vessels,
            IReadOnlyList<Item> lids, int toleranceMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (toleranceMm < 0) throw new ArgumentOutOfRangeException(nameof(toleranceMm));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var v = SortedCopy(vessels, ids, nameof(vessels));
            var l = SortedCopy(lids, ids, nameof(lids));
            var pairs = new List<(Item, Item)>();
            var spareVessels = new List<Item>();
            var spareLids = new List<Item>();
            int i = 0, j = 0;
            while (i < v.Count && j < l.Count)
            {
                int series = string.CompareOrdinal(v[i].SeriesId, l[j].SeriesId);
                long delta = (long)v[i].DiameterMm - l[j].DiameterMm;
                // Later candidates cannot fit the smaller item once the gap exceeds tolerance.
                if (series < 0 || (series == 0 && delta < -toleranceMm))
                    spareVessels.Add(v[i++]);
                else if (series > 0 || delta > toleranceMm)
                    spareLids.Add(l[j++]);
                else
                    pairs.Add((v[i++], l[j++]));
            }
            while (i < v.Count) spareVessels.Add(v[i++]);
            while (j < l.Count) spareLids.Add(l[j++]);
            return (fit.Status, new Result(pairs, spareVessels, spareLids));
        }

        private static List<Item> SortedCopy(IReadOnlyList<Item> items, HashSet<string> ids, string name)
        {
            if (items == null) throw new ArgumentNullException(name);
            var copy = new List<Item>(items.Count);
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.SeriesId)
                    || item.DiameterMm <= 0 || !ids.Add(item.Id))
                    throw new ArgumentException("Expected unique item ID, series ID and positive diameter.", name);
                copy.Add(item);
            }
            copy.Sort((a, b) =>
            {
                int series = string.CompareOrdinal(a.SeriesId, b.SeriesId);
                if (series != 0) return series;
                int diameter = a.DiameterMm.CompareTo(b.DiameterMm);
                return diameter != 0 ? diameter : string.CompareOrdinal(a.Id, b.Id);
            });
            return copy;
        }
    }
}
