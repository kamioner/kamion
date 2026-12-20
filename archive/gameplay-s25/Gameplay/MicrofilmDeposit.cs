using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class MicrofilmDeposit
    {
        public sealed class Settlement
        {
            public long PayoutGrosze { get; }
            public IReadOnlyDictionary<string, long> OutstandingGroszeByBranch { get; }

            internal Settlement(long payout, SortedDictionary<string, long> balances)
            {
                PayoutGrosze = payout;
                OutstandingGroszeByBranch = new ReadOnlyDictionary<string, long>(balances);
            }
        }

        // Returns are in event order. Only unconditional acceptance releases the deposit.
        public static (CargoFit.Verdict Status, Settlement Result) Settle(
            CargoFit.Feature? declared,
            IReadOnlyList<(string CassetteId, string BranchId, long Grosze)> issued,
            IReadOnlyList<(string CassetteId, bool AcceptedWithoutReservations)> returns)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (issued == null) throw new ArgumentNullException(nameof(issued));
            if (returns == null) throw new ArgumentNullException(nameof(returns));

            var deposits = new Dictionary<string, (string Branch, long Grosze)>(StringComparer.Ordinal);
            var balances = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var (id, branch, amount) in issued)
            {
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(branch))
                    throw new ArgumentException("Cassette and branch IDs are required.", nameof(issued));
                if (amount < 0) throw new ArgumentOutOfRangeException(nameof(issued));
                deposits.Add(id, (branch, amount));
                balances.TryGetValue(branch, out long balance);
                balances[branch] = checked(balance + amount);
            }

            long payout = 0;
            var refunded = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (id, accepted) in returns)
            {
                if (id == null || !deposits.TryGetValue(id, out var deposit))
                    throw new ArgumentException("Return references an unissued cassette.", nameof(returns));
                if (!accepted || !refunded.Add(id)) continue;
                payout = checked(payout + deposit.Grosze);
                balances[deposit.Branch] -= deposit.Grosze;
            }

            return (status, new Settlement(payout, balances));
        }
    }
}
