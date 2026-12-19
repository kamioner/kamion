using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialCases
    {
        public readonly struct Load
        {
            public readonly string PalletId;
            public readonly long GrossG;
            public readonly long ExcessG;

            internal Load(string id, long grossG, long limitG)
            {
                PalletId = id;
                GrossG = grossG;
                ExcessG = Math.Max(0L, grossG - limitG);
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Load> Pallets { get; }
            public long GrossG { get; }
            public long ExcessG { get; }
            public bool Feasible { get; }

            internal Report(List<Load> loads, long total, long limit)
            {
                Pallets = loads.AsReadOnly();
                GrossG = total;
                ExcessG = Math.Max(0L, total - limit);
                Feasible = ExcessG == 0 && !loads.Exists(load => load.ExcessG > 0);
            }
        }

        // Each row assigns one unique item. Empty pallets still contribute their tare.
        // Invalid manifests throw ArgumentException, unrepresentable totals OverflowException.
        public static (CargoFit.Verdict Status, Report Result) Check(
            CargoFit.Feature? declared, long tripLimitG,
            IReadOnlyList<(string Id, long TareG, long LimitG)> pallets,
            IReadOnlyList<(string Id, long EmptyG, string PalletId)> cases,
            IReadOnlyList<(string Id, long MassG, string CaseId)> mechanisms)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (tripLimitG <= 0) throw new ArgumentOutOfRangeException(nameof(tripLimitG));
            if (pallets == null || pallets.Count == 0) throw new ArgumentException(nameof(pallets));
            if (cases == null || cases.Count == 0) throw new ArgumentException(nameof(cases));
            if (mechanisms == null || mechanisms.Count == 0) throw new ArgumentException(nameof(mechanisms));

            var gross = new SortedDictionary<string, long>(StringComparer.Ordinal);
            var limits = new Dictionary<string, long>(StringComparer.Ordinal);
            var destinations = new Dictionary<string, string>(StringComparer.Ordinal);
            var items = new HashSet<string>(StringComparer.Ordinal);

            foreach (var pallet in pallets)
            {
                if (InvalidId(pallet.Id) || pallet.TareG < 0 || pallet.LimitG <= 0)
                    throw new ArgumentException(nameof(pallets));
                gross.Add(pallet.Id, pallet.TareG);
                limits.Add(pallet.Id, pallet.LimitG);
            }

            checked
            {
                foreach (var box in cases)
                {
                    if (InvalidId(box.Id) || box.EmptyG <= 0 || InvalidId(box.PalletId) ||
                        !gross.ContainsKey(box.PalletId))
                        throw new ArgumentException(nameof(cases));
                    destinations.Add(box.Id, box.PalletId);
                    gross[box.PalletId] += box.EmptyG;
                }

                foreach (var item in mechanisms)
                {
                    if (InvalidId(item.Id) || !items.Add(item.Id) || item.MassG <= 0 ||
                        InvalidId(item.CaseId) || !destinations.TryGetValue(item.CaseId, out var id))
                        throw new ArgumentException(nameof(mechanisms));
                    gross[id] += item.MassG;
                }

                long total = 0;
                var loads = new List<Load>(gross.Count);
                foreach (var entry in gross)
                {
                    total += entry.Value;
                    loads.Add(new Load(entry.Key, entry.Value, limits[entry.Key]));
                }
                return (status, new Report(loads, total, tripLimitG));
            }
        }

        private static bool InvalidId(string id) => string.IsNullOrWhiteSpace(id) || id != id.Trim();
    }
}
