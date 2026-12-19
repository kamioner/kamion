using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaWetReturn
    {
        public readonly struct Item
        {
            public readonly string Id;
            public readonly long DryG, GainG;

            public Item(string id, long dryG, long gainG)
            {
                Id = id;
                DryG = dryG;
                GainG = gainG;
            }
        }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long TareG;
            public readonly IReadOnlyList<Item> Items;

            public Pallet(string id, long tareG, IReadOnlyList<Item> items)
            {
                Id = id;
                TareG = tareG;
                Items = items;
            }
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly IReadOnlyList<Pallet> Pallets;

            public Stop(string id, IReadOnlyList<Pallet> pallets)
            {
                Id = id;
                Pallets = pallets;
            }
        }

        public readonly struct Result
        {
            public readonly long DryTotalG, WetTotalG, ExcessG;
            public readonly string FirstOverloadStopId;
            public bool Feasible => FirstOverloadStopId == null;

            internal Result(long dry, long wet, string firstStop, long excess)
            {
                DryTotalG = dry;
                WetTotalG = wet;
                FirstOverloadStopId = firstStop;
                ExcessG = excess;
            }
        }

        // Totals cover the whole route. Excess is measured after all pickups at the first
        // overloaded stop. Invalid manifests throw even if an earlier stop exceeded capacity.
        public static (CargoFit.Verdict Status, Result? Load) Evaluate(
            CargoFit.Feature? declared, long capacityG, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (capacityG <= 0) throw new ArgumentOutOfRangeException(nameof(capacityG));
            RequireEntries(stops, nameof(stops));

            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            var palletIds = new HashSet<string>(StringComparer.Ordinal);
            var itemIds = new HashSet<string>(StringComparer.Ordinal);
            long dry = 0, wet = 0, excess = 0;
            string firstStop = null;
            checked
            {
                foreach (var stop in stops)
                {
                    Register(stopIds, stop.Id, nameof(Stop));
                    RequireEntries(stop.Pallets, nameof(stop.Pallets));
                    foreach (var pallet in stop.Pallets)
                    {
                        Register(palletIds, pallet.Id, nameof(Pallet));
                        RequireEntries(pallet.Items, nameof(pallet.Items));
                        if (pallet.TareG < 0) throw new ArgumentOutOfRangeException(nameof(pallet.TareG));
                        dry += pallet.TareG;
                        wet += pallet.TareG;
                        foreach (var item in pallet.Items)
                        {
                            Register(itemIds, item.Id, nameof(Item));
                            if (item.DryG <= 0) throw new ArgumentOutOfRangeException(nameof(item.DryG));
                            if (item.GainG < 0) throw new ArgumentOutOfRangeException(nameof(item.GainG));
                            dry += item.DryG;
                            wet += item.DryG + item.GainG;
                        }
                    }
                    if (firstStop == null && wet > capacityG)
                    {
                        firstStop = stop.Id;
                        excess = wet - capacityG;
                    }
                }
            }
            return (fit.Status, new Result(dry, wet, firstStop, excess));
        }

        private static void Register(HashSet<string> ids, string id, string kind)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                throw new ArgumentException("Expected a unique, trimmed ID.", kind);
        }

        private static void RequireEntries<T>(IReadOnlyList<T> entries, string name)
        {
            if (entries == null) throw new ArgumentNullException(name);
            if (entries.Count == 0) throw new ArgumentException("Empty collection.", name);
        }
    }
}
