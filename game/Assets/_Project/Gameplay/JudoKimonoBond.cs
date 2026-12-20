using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class JudoKimonoBond
    {
        public readonly struct Settlement
        {
            public readonly long TotalGrosze;
            public readonly long ReleasedGrosze;
            public readonly long RetainedGrosze;

            internal Settlement(long total, long released)
            {
                TotalGrosze = total;
                ReleasedGrosze = released;
                RetainedGrosze = checked(total - released);
            }
        }

        // Manifest obejmuje wyłącznie wydane komplety. Walidujemy cały dziennik,
        // ale późniejsze zwroty nie zwalniają kaucji w tym rozliczeniu.
        public static (CargoFit.Verdict Status, Settlement? Result) Settle(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, long BondGrosze)> issued,
            IReadOnlyList<(string Id, long Minute, long CostGrosze)> returns,
            long settlementMinute)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (issued == null) throw new ArgumentNullException(nameof(issued));
            if (returns == null) throw new ArgumentNullException(nameof(returns));
            if (settlementMinute < 0) throw new ArgumentOutOfRangeException(nameof(settlementMinute));

            var outstanding = new Dictionary<string, long>(StringComparer.Ordinal);
            long total = 0;
            foreach (var item in issued)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.BondGrosze < 0)
                    throw new ArgumentException("Nieprawidłowy komplet lub kaucja.", nameof(issued));
                outstanding.Add(item.Id, item.BondGrosze);
                total = checked(total + item.BondGrosze);
            }

            long released = 0;
            foreach (var entry in returns)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || entry.Minute < 0 || entry.CostGrosze < 0)
                    throw new ArgumentException("Nieprawidłowe dane zwrotu.", nameof(returns));
                if (!outstanding.TryGetValue(entry.Id, out long bond))
                    throw new ArgumentException("Nieznany komplet lub ponowny zwrot.", nameof(returns));

                outstanding.Remove(entry.Id);
                if (entry.Minute <= settlementMinute)
                    released = checked(released + (bond - Math.Min(bond, entry.CostGrosze)));
            }

            return (status, new Settlement(total, released));
        }
    }
}
