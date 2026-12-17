using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // Snapshot for one company's free stock of one empty crate type.
    public static class CrateDeadlineLoad
    {
        public readonly struct Obligation
        {
            public readonly string Id, CompanyId, TypeId;
            public readonly long DueSeconds, OpenUnits;

            public Obligation(string id, string companyId, string typeId, long dueSeconds, long openUnits)
            {
                Id = id;
                CompanyId = companyId;
                TypeId = typeId;
                DueSeconds = dueSeconds;
                OpenUnits = openUnits;
            }
        }

        public readonly struct Allocation
        {
            public readonly Obligation Order;
            public readonly long Assigned, Remaining, Overdue;

            internal Allocation(Obligation order, long assigned, long checkSeconds)
            {
                Order = order;
                Assigned = assigned;
                Remaining = order.OpenUnits - assigned;
                Overdue = order.DueSeconds < checkSeconds ? Remaining : 0;
            }
        }

        // Null totals mean CargoFit blocked calculation. The caller supplies open balances only.
        public static (CargoFit.Verdict Status, IReadOnlyList<Allocation> Rows,
            long? Overdue, long? Free) Calculate(CargoFit.Feature? declared, string companyId,
            string typeId, long freeUnits, long checkSeconds, IReadOnlyList<Obligation> open)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<Allocation>(), null, null);

            if (open == null) throw new ArgumentNullException(nameof(open));
            if (freeUnits < 0) throw new ArgumentOutOfRangeException(nameof(freeUnits));
            if (checkSeconds < 0) throw new ArgumentOutOfRangeException(nameof(checkSeconds));
            if (string.IsNullOrWhiteSpace(companyId) || string.IsNullOrWhiteSpace(typeId))
                throw new ArgumentException("Company and crate type are required.");

            var comparer = StringComparer.Ordinal;
            var ids = new HashSet<string>(comparer);
            var pending = new List<Obligation>();
            foreach (var item in open)
            {
                if (string.IsNullOrWhiteSpace(item.CompanyId) || string.IsNullOrWhiteSpace(item.TypeId) ||
                    string.IsNullOrWhiteSpace(item.Id) || item.DueSeconds < 0 || item.OpenUnits <= 0)
                    throw new ArgumentException("Invalid open obligation.", nameof(open));
                if (!comparer.Equals(item.CompanyId, companyId) || !comparer.Equals(item.TypeId, typeId))
                    continue;
                if (!ids.Add(item.Id))
                    throw new ArgumentException("Duplicate obligation ID in selected group.", nameof(open));
                pending.Add(item);
            }

            pending.Sort((a, b) =>
            {
                int byDeadline = a.DueSeconds.CompareTo(b.DueSeconds);
                return byDeadline != 0 ? byDeadline : comparer.Compare(a.Id, b.Id);
            });

            var rows = new List<Allocation>(pending.Count);
            long overdue = 0;
            foreach (var item in pending)
            {
                var row = new Allocation(item, Math.Min(item.OpenUnits, freeUnits), checkSeconds);
                freeUnits -= row.Assigned;
                overdue = checked(overdue + row.Overdue);
                rows.Add(row);
            }
            return (status, rows.AsReadOnly(), overdue, freeUnits);
        }
    }
}
