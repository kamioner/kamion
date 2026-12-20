using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingOpticsBond
    {
        public readonly struct Issue
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly long BondGr;

            public Issue(string id, long minute, long bondGr)
            {
                Id = id;
                Minute = minute;
                BondGr = bondGr;
            }
        }

        public readonly struct Return
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly long RepairGr;

            public Return(string id, long minute, long repairGr)
            {
                Id = id;
                Minute = minute;
                RepairGr = repairGr;
            }
        }

        public readonly struct Settlement
        {
            public readonly long TotalGr;
            public readonly long ReleasedGr;
            public readonly long RetainedGr;

            internal Settlement(long total, long released, long retained)
            {
                TotalGr = total;
                ReleasedGr = released;
                RetainedGr = retained;
            }
        }

        // Manifest obejmuje wyłącznie lunety wydane do chwili rozliczenia.
        // Walidujemy cały dziennik, ale późniejsze zwroty nie zmieniają salda.
        public static (CargoFit.Verdict Status, Settlement? Result) Settle(
            CargoFit.Feature? declared, IReadOnlyList<Issue> manifest,
            IReadOnlyList<Return> returns, long settlementMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (returns == null) throw new ArgumentNullException(nameof(returns));
            if (settlementMinute < 0) throw new ArgumentOutOfRangeException(nameof(settlementMinute));

            var issued = new Dictionary<string, Issue>(StringComparer.Ordinal);
            long total = 0;
            foreach (var item in manifest)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Minute < 0 ||
                    item.Minute > settlementMinute || item.BondGr < 0)
                    throw new ArgumentException("Błędne wydanie lunety.", nameof(manifest));

                issued.Add(item.Id, item);
                total = checked(total + item.BondGr);
            }

            var returned = new HashSet<string>(StringComparer.Ordinal);
            long released = 0;
            long retained = total;
            foreach (var entry in returns)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || !issued.TryGetValue(entry.Id, out var item))
                    throw new ArgumentException("Nieznana luneta.", nameof(returns));
                if (entry.Minute < item.Minute || entry.RepairGr < 0)
                    throw new ArgumentException("Błędny czas lub koszt zwrotu.", nameof(returns));
                if (!returned.Add(entry.Id))
                    throw new ArgumentException("Powtórny zwrot lunety.", nameof(returns));
                if (entry.Minute > settlementMinute) continue;

                long refund = item.BondGr - Math.Min(item.BondGr, entry.RepairGr);
                released = checked(released + refund);
                retained -= refund;
            }

            if (retained < 0 || checked(released + retained) != total)
                throw new InvalidOperationException("Niezgodne saldo kaucji.");

            return (fit.Status, new Settlement(total, released, retained));
        }
    }
}
