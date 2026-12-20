using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class SquashTowelPeak
    {
        public readonly struct Stock
        {
            public readonly string SizeId;
            public readonly long TowelSets;
            public readonly long Mats;

            public Stock(string SizeId, long TowelSets, long Mats)
            {
                this.SizeId = SizeId;
                this.TowelSets = TowelSets;
                this.Mats = Mats;
            }
        }

        public readonly struct Booking
        {
            public readonly string Id;
            public readonly string TeamId;
            public readonly long FromMinute;
            public readonly long UntilMinute;
            public readonly Stock Demand;

            public Booking(string Id, string TeamId, long FromMinute, long UntilMinute, Stock Demand)
            {
                this.Id = Id;
                this.TeamId = TeamId;
                this.FromMinute = FromMinute;
                this.UntilMinute = UntilMinute;
                this.Demand = Demand;
            }
        }

        public readonly struct Requirement
        {
            public readonly Stock Peak;
            public readonly Stock Delivery;

            public Requirement(Stock Peak, Stock Delivery)
            {
                this.Peak = Peak;
                this.Delivery = Delivery;
            }
        }

        private sealed class SizeEvents
        {
            public readonly Stock Available;
            public readonly List<(long Minute, bool Issue, Stock Demand)> Events = new List<(long, bool, Stock)>();

            public SizeEvents(Stock available) => Available = available;

            public Requirement Calculate()
            {
                long towels = 0, mats = 0, peakTowels = 0, peakMats = 0;
                // Stable sort preserves input order within returns and within issues.
                foreach (var e in Events.OrderBy(x => x.Minute).ThenBy(x => x.Issue))
                {
                    checked
                    {
                        towels += e.Issue ? e.Demand.TowelSets : -e.Demand.TowelSets;
                        mats += e.Issue ? e.Demand.Mats : -e.Demand.Mats;
                    }
                    peakTowels = Math.Max(peakTowels, towels);
                    peakMats = Math.Max(peakMats, mats);
                }

                return new Requirement(new Stock(Available.SizeId, peakTowels, peakMats),
                    new Stock(Available.SizeId, Math.Max(0, peakTowels - Available.TowelSets),
                        Math.Max(0, peakMats - Available.Mats)));
            }
        }

        private static bool Valid(Stock row) => !string.IsNullOrWhiteSpace(row.SizeId)
            && row.TowelSets >= 0 && row.Mats >= 0;

        // A missing plan indicates a blocked shipment. Invalid input throws ArgumentException.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Requirement> Plan) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Stock> club, IReadOnlyList<Booking> bookings)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (club == null) throw new ArgumentNullException(nameof(club));
            if (bookings == null) throw new ArgumentNullException(nameof(bookings));

            var sizes = new SortedDictionary<string, SizeEvents>(StringComparer.Ordinal);
            foreach (var row in club)
            {
                if (!Valid(row)) throw new ArgumentException("Invalid stock.", nameof(club));
                sizes.Add(row.SizeId, new SizeEvents(row));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var b in bookings)
            {
                var d = b.Demand;
                if (string.IsNullOrWhiteSpace(b.Id) || !ids.Add(b.Id) || string.IsNullOrWhiteSpace(b.TeamId)
                    || b.FromMinute < 0 || b.UntilMinute <= b.FromMinute || !Valid(d)
                    || (d.TowelSets == 0 && d.Mats == 0) || !sizes.TryGetValue(d.SizeId, out var size))
                    throw new ArgumentException("Invalid booking.", nameof(bookings));

                size.Events.Add((b.FromMinute, true, d));
                size.Events.Add((b.UntilMinute, false, d));
            }

            try
            {
                return (verdict, sizes.Values.Select(size => size.Calculate()).ToArray());
            }
            catch (OverflowException error)
            {
                throw new ArgumentException("Peak exceeds Int64.", nameof(bookings), error);
            }
        }
    }
}

