using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CragTourMargin
    {
        public enum Kind { Freight, Toll, Fuel }

        // One entry per freight or purchase. Only unpaid freight has no settlement minute.
        public readonly struct Entry
        {
            public readonly string Id;
            public readonly Kind Type;
            public readonly long? Minute;
            public readonly long Amount; // ml for fuel, PLN grosze otherwise

            public Entry(string id, Kind type, long? minute, long amount)
            {
                Id = id;
                Type = type;
                Minute = minute;
                Amount = amount;
            }
        }

        public readonly struct Report
        {
            public readonly long RevenueGr, TollsGr, FuelGr, MarginGr;

            internal Report(long revenue, long tolls, long fuel)
            {
                RevenueGr = revenue;
                TollsGr = tolls;
                FuelGr = fuel;
                MarginGr = checked(revenue - tolls - fuel);
            }
        }

        // Day zero begins at minute zero. Invalid ledgers throw, a loss is a valid report.
        public static (CargoFit.Verdict Verdict, Report? Plan) Calculate(
            CargoFit.Feature? declared, long day, int priceGrPerLitre, IReadOnlyList<Entry> entries)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            const int minutesPerDay = 24 * 60;
            if (day < 0 || day > long.MaxValue / minutesPerDay)
                throw new ArgumentOutOfRangeException(nameof(day));
            if (priceGrPerLitre <= 0)
                throw new ArgumentOutOfRangeException(nameof(priceGrPerLitre));
            if (entries == null)
                throw new ArgumentNullException(nameof(entries));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long revenue = 0, tolls = 0, fuel = 0;
            checked
            {
                foreach (var entry in entries)
                {
                    if (string.IsNullOrWhiteSpace(entry.Id) || !ids.Add(entry.Id))
                        throw new ArgumentException("Missing or repeated entry ID.", nameof(entries));
                    if (entry.Type < Kind.Freight || entry.Type > Kind.Fuel || entry.Amount <= 0 ||
                        entry.Minute < 0 || (!entry.Minute.HasValue && entry.Type != Kind.Freight))
                        throw new ArgumentException("Invalid transaction: " + entry.Id, nameof(entries));

                    // Division avoids constructing a potentially overflowing next midnight.
                    if (entry.Minute / minutesPerDay != day)
                        continue;

                    switch (entry.Type)
                    {
                        case Kind.Freight:
                            revenue += entry.Amount;
                            break;
                        case Kind.Toll:
                            tolls += entry.Amount;
                            break;
                        case Kind.Fuel:
                            decimal cost = (decimal)entry.Amount * priceGrPerLitre / 1000m;
                            fuel += (long)decimal.Round(cost, 0, MidpointRounding.AwayFromZero);
                            break;
                    }
                }
            }
            return (verdict, new Report(revenue, tolls, fuel));
        }
    }
}
