using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassHarnessPeak
    {
        public readonly struct Loan
        {
            public readonly string Id, SizeId;
            public readonly long FromMinute, ToMinute, Count;

            public Loan(string id, string sizeId, long fromMinute, long toMinute, long count)
            {
                Id = id;
                SizeId = sizeId;
                FromMinute = fromMinute;
                ToMinute = toMinute;
                Count = count;
            }
        }

        // Invalid schedules throw ArgumentException. A stock shortage is covered by delivery.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string SizeId, long Peak, long Delivery)> Rows)
            Calculate(CargoFit.Feature? declared, IReadOnlyList<(string SizeId, long Count)> stock,
                IReadOnlyList<Loan> loans)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (loans == null) throw new ArgumentNullException(nameof(loans));

            var inventory = new SortedDictionary<string, long>(StringComparer.Ordinal);
            var events = new Dictionary<string, List<(long Minute, long Delta, string Id)>>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                if (string.IsNullOrWhiteSpace(item.SizeId) || item.Count < 0 || inventory.ContainsKey(item.SizeId))
                    throw new ArgumentException("Invalid or duplicate stock entry.", nameof(stock));
                inventory.Add(item.SizeId, item.Count);
                events.Add(item.SizeId, new List<(long, long, string)>());
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var loan in loans)
            {
                if (string.IsNullOrWhiteSpace(loan.Id) || !ids.Add(loan.Id) ||
                    string.IsNullOrWhiteSpace(loan.SizeId) || !events.TryGetValue(loan.SizeId, out var timeline) ||
                    loan.FromMinute < 0 || loan.ToMinute <= loan.FromMinute || loan.Count <= 0)
                    throw new ArgumentException("Invalid loan or unknown size.", nameof(loans));

                timeline.Add((loan.FromMinute, loan.Count, loan.Id));
                timeline.Add((loan.ToMinute, -loan.Count, loan.Id));
            }

            var rows = new List<(string, long, long)>(inventory.Count);
            foreach (var item in inventory)
            {
                var timeline = events[item.Key];
                timeline.Sort((a, b) =>
                {
                    int time = a.Minute.CompareTo(b.Minute);
                    if (time != 0) return time;
                    // Half-open intervals release stock before new issues.
                    int kind = (a.Delta > 0).CompareTo(b.Delta > 0);
                    return kind != 0 ? kind : string.CompareOrdinal(a.Id, b.Id);
                });

                long active = 0, peak = 0;
                foreach (var change in timeline)
                {
                    active = checked(active + change.Delta);
                    peak = Math.Max(peak, active);
                }
                rows.Add((item.Key, peak, Math.Max(0L, peak - item.Value)));
            }
            return (verdict, rows.AsReadOnly());
        }
    }
}
