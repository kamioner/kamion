using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class MicrofilmNightLedger
    {
        const long MinutesPerDay = 24 * 60;

        public readonly struct Report
        {
            public readonly long RevenueGr, CostGr;
            public long NetGr => RevenueGr - CostGr;

            internal Report(long revenueGr, long costGr)
            {
                RevenueGr = revenueGr;
                CostGr = costGr;
            }
        }

        // Day zero starts at simulation minute zero. Null PaidAt means unpaid.
        // Each list defines its own IDs. Invalid data throws, cargo refusal has no report.
        public static (CargoFit.Verdict Status, Report? Result) Calculate(
            CargoFit.Feature? declared, long day,
            IReadOnlyList<(string Id, long? PaidAt, long AmountGr)> handovers,
            IReadOnlyList<(string Id, long Start, long End, long GrPerMinute)> stops)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (day < 0) throw new ArgumentOutOfRangeException(nameof(day));
            if (handovers == null) throw new ArgumentNullException(nameof(handovers));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            checked
            {
                long start = day * MinutesPerDay;
                long end = start + MinutesPerDay;
                long revenue = 0, cost = 0;
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var h in handovers.OrderBy(x => x.PaidAt).ThenBy(x => x.Id, StringComparer.Ordinal))
                {
                    ValidateId(ids, h.Id, nameof(handovers));
                    if (h.PaidAt < 0 || h.AmountGr < 0)
                        throw new ArgumentOutOfRangeException(nameof(handovers));
                    if (h.PaidAt >= start && h.PaidAt < end)
                        revenue += h.AmountGr;
                }

                ids.Clear();
                foreach (var s in stops.OrderBy(x => x.Start).ThenBy(x => x.Id, StringComparer.Ordinal))
                {
                    ValidateId(ids, s.Id, nameof(stops));
                    if (s.Start < 0 || s.End <= s.Start || s.GrPerMinute < 0)
                        throw new ArgumentOutOfRangeException(nameof(stops));
                    long minutes = Math.Min(end, s.End) - Math.Max(start, s.Start);
                    if (minutes > 0) cost += minutes * s.GrPerMinute;
                }

                return (status, new Report(revenue, cost));
            }
        }

        static void ValidateId(HashSet<string> ids, string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                throw new ArgumentException("Expected a nonblank unique ID.", parameter);
        }
    }
}
