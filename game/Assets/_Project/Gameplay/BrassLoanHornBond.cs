using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassLoanHornBond
    {
        public enum Status { Settled, CargoBlocked, InvalidData, Infeasible }

        public readonly struct Loan
        {
            public readonly string Id;
            public readonly long BondGrosz;

            public Loan(string id, long bondGrosz)
            {
                Id = id;
                BondGrosz = bondGrosz;
            }
        }

        public readonly struct Return
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly long RepairGrosz;

            public Return(string id, long minute, long repairGrosz)
            {
                Id = id;
                Minute = minute;
                RepairGrosz = repairGrosz;
            }
        }

        // Manifest obejmuje wyłącznie wydane instrumenty. Bez zwrotu cała kaucja zostaje.
        public static (CargoFit.Verdict Fit, Status State, (long ReleasedGrosz, long RetainedGrosz)? Amounts)
            Settle(CargoFit.Feature? declared, IReadOnlyList<Loan> manifest,
                IReadOnlyList<Return> returns, long settlementMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoBlocked, null);
            if (manifest == null || returns == null || settlementMinute < 0)
                return (fit, Status.InvalidData, null);

            var bonds = new Dictionary<string, long?>(StringComparer.Ordinal);
            long total = 0;
            foreach (var loan in manifest)
            {
                if (string.IsNullOrWhiteSpace(loan.Id) || loan.BondGrosz < 0 ||
                    loan.BondGrosz > long.MaxValue - total || bonds.ContainsKey(loan.Id))
                    return (fit, Status.InvalidData, null);

                bonds.Add(loan.Id, loan.BondGrosz);
                total += loan.BondGrosz;
            }

            long released = 0;
            long retained = total;
            foreach (var item in returns)
            {
                if (item.Minute > settlementMinute)
                    continue;
                if (item.Minute < 0 || item.RepairGrosz < 0 || string.IsNullOrWhiteSpace(item.Id))
                    return (fit, Status.InvalidData, null);

                if (!bonds.TryGetValue(item.Id, out long? remaining))
                    return (fit, Status.InvalidData, null);
                if (!remaining.HasValue)
                    return (fit, Status.Infeasible, null);

                long bond = remaining.Value;
                bonds[item.Id] = null; // Zwrot już zaksięgowany, nawet przy zerowej kaucji.

                long refund = bond - Math.Min(bond, item.RepairGrosz);
                released += refund;
                retained -= refund;
            }

            return (fit, Status.Settled, (released, retained));
        }
    }
}
