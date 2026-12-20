using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueMidnightLedger
    {
        private const int MinutesPerDay = 24 * 60;

        // A null payment minute denotes an unpaid trip.
        public readonly struct Trip
        {
            public readonly string Id, CourtId;
            public readonly long? PaidMinute;
            public readonly long RevenueGr, CostGr;

            public Trip(string id, string courtId, long? paidMinute, long revenueGr, long costGr)
            {
                Id = id;
                CourtId = courtId;
                PaidMinute = paidMinute;
                RevenueGr = revenueGr;
                CostGr = costGr;
            }
        }

        public readonly struct Row
        {
            public readonly long Day;
            public readonly string CourtId;
            public readonly int Count;
            public readonly long RevenueGr, CostGr;
            public long BalanceGr => RevenueGr - CostGr;

            internal Row(long day, string courtId, Row previous, Trip trip)
            {
                Day = day;
                CourtId = courtId;
                checked
                {
                    Count = previous.Count + 1;
                    RevenueGr = previous.RevenueGr + trip.RevenueGr;
                    CostGr = previous.CostGr + trip.CostGr;
                }
            }
        }

        // Invalid input throws ArgumentException, unrepresentable totals throw OverflowException.
        // Only a failed pallet check returns null rows. Days are zero-based.
        public static (CargoFit.Verdict Status, IReadOnlyList<Row> Rows) Build(
            CargoFit.Feature? declared, IReadOnlyList<string> courtIds, IReadOnlyList<Trip> trips)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (courtIds == null) throw new ArgumentNullException(nameof(courtIds));
            if (trips == null) throw new ArgumentNullException(nameof(trips));

            var courts = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in courtIds)
                if (string.IsNullOrWhiteSpace(id) || !courts.Add(id))
                    throw new ArgumentException("Missing or duplicate court ID.", nameof(courtIds));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<(long Day, string CourtId), Row>();
            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id))
                    throw new ArgumentException("Missing or duplicate trip ID.", nameof(trips));
                if (!courts.Contains(trip.CourtId))
                    throw new ArgumentException("Unknown court.", nameof(trips));
                if (trip.PaidMinute < 0 || trip.RevenueGr < 0 || trip.CostGr < 0)
                    throw new ArgumentOutOfRangeException(nameof(trips), "Negative minute or amount.");
                if (!trip.PaidMinute.HasValue) continue;

                long day = trip.PaidMinute.Value / MinutesPerDay;
                var key = (day, trip.CourtId);
                totals.TryGetValue(key, out var previous);
                totals[key] = new Row(day, trip.CourtId, previous, trip);
            }

            var rows = new List<Row>(totals.Values);
            rows.Sort((a, b) => a.Day != b.Day
                ? a.Day.CompareTo(b.Day)
                : string.CompareOrdinal(a.CourtId, b.CourtId));
            return (fit.Status, rows.AsReadOnly());
        }
    }
}
