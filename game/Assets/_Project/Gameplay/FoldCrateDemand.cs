using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateDemand
    {
        public readonly struct Stock
        {
            public readonly string BranchId, TypeId;
            public readonly long Empty, Reserve, Confirmed;

            public Stock(string branchId, string typeId, long empty, long reserve, long confirmed)
            {
                BranchId = branchId;
                TypeId = typeId;
                Empty = empty;
                Reserve = reserve;
                Confirmed = confirmed;
            }
        }

        public readonly struct Balance
        {
            public readonly string BranchId, TypeId;
            public readonly long Surplus, Shortage;

            internal Balance(Stock stock)
            {
                BranchId = stock.BranchId;
                TypeId = stock.TypeId;
                // Odejmowanie po kolei pozwala uniknąć przepełnienia sumy zobowiązań.
                long net = checked(stock.Empty - stock.Reserve - stock.Confirmed);
                Surplus = Math.Max(0L, net);
                Shortage = net < 0 ? checked(-net) : 0;
            }
        }

        // Brak zgodności daje null. Przy zgodności błędny stan zgłaszamy wyjątkiem.
        public static (CargoFit.Verdict Status, IReadOnlyList<Balance> Balances) Calculate(
            IReadOnlyList<Stock> stocks, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (stocks == null) throw new ArgumentNullException(nameof(stocks));
            var balances = new Balance[stocks.Count];
            for (int i = 0; i < balances.Length; i++)
            {
                var stock = stocks[i];
                if (!ValidId(stock.BranchId) || !ValidId(stock.TypeId))
                    throw new ArgumentException("Nieprawidłowe ID filii lub typu skrzynki.", nameof(stocks));
                if (stock.Empty < 0 || stock.Reserve < 0 || stock.Confirmed < 0)
                    throw new ArgumentOutOfRangeException(nameof(stocks), "Liczby skrzynek muszą być nieujemne.");
                balances[i] = new Balance(stock);
            }

            Array.Sort(balances, (a, b) =>
            {
                int branch = string.CompareOrdinal(a.BranchId, b.BranchId);
                return branch != 0 ? branch : string.CompareOrdinal(a.TypeId, b.TypeId);
            });
            for (int i = 1; i < balances.Length; i++)
                if (balances[i - 1].BranchId == balances[i].BranchId &&
                    balances[i - 1].TypeId == balances[i].TypeId)
                    throw new ArgumentException("Powtórzony stan filii i typu skrzynki.", nameof(stocks));

            return (fit.Status, Array.AsReadOnly(balances));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim() && !Array.Exists(id.ToCharArray(), char.IsControl);
    }
}
