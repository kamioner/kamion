using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageTourCrates
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Success }

        public readonly struct Group
        {
            public readonly string Id;
            public readonly long Quantity, UnitKg, ItemLimit, GrossKg, TareKg;

            public Group(string id, long quantity, long unitKg, long itemLimit, long grossKg, long tareKg)
            {
                Id = id;
                Quantity = quantity;
                UnitKg = unitKg;
                ItemLimit = itemLimit;
                GrossKg = grossKg;
                TareKg = tareKg;
            }
        }

        public readonly struct Packing
        {
            public readonly string Id;
            public readonly long Capacity, Crates, LastLoad;

            internal Packing(Group group, long capacity)
            {
                Id = group.Id;
                Capacity = capacity;
                // Count crates preceding the last item without adding capacity to quantity.
                Crates = group.Quantity == 0 ? 0 : (group.Quantity - 1) / capacity + 1;
                LastLoad = group.Quantity == 0 ? 0 : (group.Quantity - 1) % capacity + 1;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long TotalCrates;
            public readonly IReadOnlyList<Packing> Groups;

            internal Result(Status state, long total = 0, Packing[] groups = null)
            {
                State = state;
                TotalCrates = total;
                Groups = groups ?? Array.Empty<Packing>();
            }
        }

        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Group> groups)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (groups == null) return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in groups)
            {
                if (string.IsNullOrWhiteSpace(group.Id) || !ids.Add(group.Id) ||
                    group.Quantity < 0 || group.UnitKg <= 0 || group.ItemLimit < 0 ||
                    group.GrossKg < 0 || group.TareKg < 0)
                    return new Result(Status.InvalidData);
            }

            var packing = new Packing[groups.Count];
            long total = 0;
            for (int i = 0; i < groups.Count; i++)
            {
                var group = groups[i];
                long payload = Math.Max(0, group.GrossKg - group.TareKg);
                long capacity = Math.Min(group.ItemLimit, payload / group.UnitKg);
                if (capacity == 0 && group.Quantity > 0) return new Result(Status.Infeasible);

                packing[i] = new Packing(group, capacity);
                if (packing[i].Crates > long.MaxValue - total) return new Result(Status.InvalidData);
                total += packing[i].Crates;
            }

            Array.Sort(packing, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            return new Result(Status.Success, total, packing);
        }
    }
}
