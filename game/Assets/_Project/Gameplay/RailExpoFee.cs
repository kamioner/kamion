using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class RailExpoFee
    {
        public enum Kind { PaidTrip, Expense, Fuel }

        public readonly struct Entry
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly Kind Type;
            public readonly long Grosze;
            public readonly long FuelMl;

            public Entry(string id, long minute, Kind type, long grosze = 0, long fuelMl = 0)
            {
                Id = id;
                Minute = minute;
                Type = type;
                Grosze = grosze;
                FuelMl = fuelMl;
            }
        }

        public sealed class Day
        {
            public long DayIndex { get; }
            public long RevenueGrosze { get; }
            public long CostGrosze { get; }
            public long NetGrosze => RevenueGrosze - CostGrosze;
            public IReadOnlyList<Entry> Entries { get; }

            internal Day(long index, long revenue, long cost, List<Entry> entries)
            {
                DayIndex = index;
                RevenueGrosze = revenue;
                CostGrosze = cost;
                Entries = entries.AsReadOnly();
            }
        }

        // Only days with postings, starting at minute 0. Invalid data throws
        // ArgumentException, unrepresentable totals throw OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Day> Days) Settle(
            CargoFit.Feature? declared, long priceGroszePerLitre, IEnumerable<Entry> entries)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            if (priceGroszePerLitre <= 0) throw new ArgumentOutOfRangeException(nameof(priceGroszePerLitre));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var days = new List<Day>();
            const int minutesPerDay = 24 * 60;
            var ordered = entries.OrderBy(e => e.Minute).ThenBy(e => e.Id, StringComparer.Ordinal);
            foreach (var group in ordered.GroupBy(e => e.Minute / minutesPerDay))
            {
                long revenue = 0, cost = 0;
                var postings = new List<Entry>();
                foreach (var entry in group)
                {
                    if (string.IsNullOrWhiteSpace(entry.Id) || !ids.Add(entry.Id))
                        throw new ArgumentException("Missing or duplicate posting ID.", nameof(entries));
                    if (entry.Minute < 0)
                        throw new ArgumentOutOfRangeException(nameof(entries), "Negative posting minute.");

                    checked
                    {
                        switch (entry.Type)
                        {
                            case Kind.PaidTrip when entry.Grosze > 0 && entry.FuelMl == 0:
                                revenue += entry.Grosze;
                                break;
                            case Kind.Expense when entry.Grosze > 0 && entry.FuelMl == 0:
                                cost += entry.Grosze;
                                break;
                            case Kind.Fuel when entry.FuelMl > 0 && entry.Grosze == 0:
                                // Decimal preserves every product whose rounded price fits in Int64.
                                decimal amount = (decimal)entry.FuelMl * priceGroszePerLitre / 1000m;
                                cost += (long)decimal.Round(amount, 0, MidpointRounding.AwayFromZero);
                                break;
                            default:
                                throw new ArgumentException("Invalid posting type or amount.", nameof(entries));
                        }
                    }
                    postings.Add(entry);
                }
                days.Add(new Day(group.Key, revenue, cost, postings));
            }
            return (status, days.AsReadOnly());
        }
    }
}
