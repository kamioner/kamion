using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class ArcheryMidnightLedger
    {
        public readonly struct Trip
        {
            public readonly string Id, TrackId;
            public readonly long? PaymentMinute;
            public readonly long RevenueGrosz, CostGrosz;

            public Trip(string id, string trackId, long? paymentMinute, long revenueGrosz, long costGrosz)
            {
                Id = id;
                TrackId = trackId;
                PaymentMinute = paymentMinute;
                RevenueGrosz = revenueGrosz;
                CostGrosz = costGrosz;
            }
        }

        public readonly struct Row
        {
            public readonly long Day;
            public readonly string TrackId;
            public readonly int Count;
            public readonly long RevenueGrosz, CostGrosz;
            public long BalanceGrosz => RevenueGrosz - CostGrosz;

            internal Row(long day, string trackId, int count, long revenue, long cost)
            {
                Day = day;
                TrackId = trackId;
                Count = count;
                RevenueGrosz = revenue;
                CostGrosz = cost;
            }
        }

        // Null payment means unpaid. Day zero starts at simulation minute zero.
        // Invalid data throws ArgumentException, unrepresentable totals throw OverflowException.
        public static (CargoFit.Verdict Status, IReadOnlyList<Row> Rows) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<string> trackIds, IReadOnlyList<Trip> trips)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (trackIds == null) throw new ArgumentNullException(nameof(trackIds));
            if (trips == null) throw new ArgumentNullException(nameof(trips));

            var tracks = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in trackIds)
                if (string.IsNullOrWhiteSpace(id) || !tracks.Add(id))
                    throw new ArgumentException("Invalid or duplicate track ID.", nameof(trackIds));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<(long Day, string Track), Row>();
            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !seen.Add(trip.Id) || !tracks.Contains(trip.TrackId))
                    throw new ArgumentException("Invalid trip ID or track reference.", nameof(trips));
                if (trip.PaymentMinute < 0 || trip.RevenueGrosz < 0 || trip.CostGrosz < 0)
                    throw new ArgumentOutOfRangeException(nameof(trips));
                if (!trip.PaymentMinute.HasValue) continue;

                long day = trip.PaymentMinute.Value / (24 * 60);
                var key = (day, trip.TrackId);
                totals.TryGetValue(key, out var previous);
                checked
                {
                    totals[key] = new Row(day, trip.TrackId, previous.Count + 1,
                        previous.RevenueGrosz + trip.RevenueGrosz, previous.CostGrosz + trip.CostGrosz);
                }
            }

            return (fit.Status, totals.Values.OrderBy(row => row.Day)
                .ThenBy(row => row.TrackId, StringComparer.Ordinal).ToArray());
        }
    }
}
