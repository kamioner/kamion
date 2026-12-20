using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Read-only daily summary for empty crates returned on pallets. All amounts in grosze.</summary>
    public static class CrateMidnightReport
    {
        public enum Kind { Deposit, Payout, Deduction }

        public readonly struct Row
        {
            public readonly string CompanyId;
            public readonly long Opening, Deposits, Payouts, Deductions, Closing;

            internal Row(string id, long opening, long deposits, long payouts, long deductions)
            {
                CompanyId = id;
                Opening = opening;
                Deposits = deposits;
                Payouts = payouts;
                Deductions = deductions;
                // Widen before cancellation so only an unrepresentable result fails.
                Closing = checked((long)((decimal)opening + deposits - payouts - deductions));
            }
        }

        public static (CargoFit.Verdict Status, IReadOnlyList<Row> Rows) Calculate(
            CargoFit.Feature? declared, long midnightSeconds,
            IReadOnlyList<(string CompanyId, long Amount)> openings,
            IReadOnlyList<(string CompanyId, long Seconds, Kind Type, long Amount)> events)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Array.Empty<Row>());

            const long day = 24 * 60 * 60;
            if (midnightSeconds < 0 || midnightSeconds % day != 0)
                throw new ArgumentOutOfRangeException(nameof(midnightSeconds));
            long end = checked(midnightSeconds + day);
            if (openings == null) throw new ArgumentNullException(nameof(openings));
            if (events == null) throw new ArgumentNullException(nameof(events));

            var totals = new SortedDictionary<string, (long Opening, long Deposits, long Payouts, long Deductions)>(
                StringComparer.Ordinal);
            foreach (var item in openings)
            {
                if (string.IsNullOrWhiteSpace(item.CompanyId))
                    throw new ArgumentException("Missing company ID.", nameof(openings));
                totals.Add(item.CompanyId, (item.Amount, 0, 0, 0));
            }

            foreach (var item in events)
            {
                if (item.Seconds < 0) throw new ArgumentOutOfRangeException(nameof(events));
                if (item.Seconds < midnightSeconds || item.Seconds >= end) continue;
                if (string.IsNullOrWhiteSpace(item.CompanyId) || item.Amount < 0)
                    throw new ArgumentException("Invalid company ID or amount.", nameof(events));

                // A company's first deposit may arrive without a prior balance.
                totals.TryGetValue(item.CompanyId, out var sum);
                checked
                {
                    switch (item.Type)
                    {
                        case Kind.Deposit: sum.Deposits += item.Amount; break;
                        case Kind.Payout: sum.Payouts += item.Amount; break;
                        case Kind.Deduction: sum.Deductions += item.Amount; break;
                        default: throw new ArgumentOutOfRangeException(nameof(events));
                    }
                }
                totals[item.CompanyId] = sum;
            }

            var rows = new List<Row>(totals.Count);
            foreach (var pair in totals)
            {
                var sum = pair.Value;
                rows.Add(new Row(pair.Key, sum.Opening, sum.Deposits, sum.Payouts, sum.Deductions));
            }
            return (fit.Status, rows.AsReadOnly());
        }
    }
}
