using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishMidnightLedger
    {
        private const int MinutesPerDay = 24 * 60;

        public readonly struct Trip
        {
            public readonly string Id;
            public readonly string StandId;
            public readonly long? PaidMinute;
            public readonly long RevenueGrosz;
            public readonly long CostGrosz;

            // Null oznacza brak płatności, również przy zerowej cenie kursu.
            public Trip(string id, string standId, long? paidMinute, long revenueGrosz, long costGrosz)
            {
                Id = id;
                StandId = standId;
                PaidMinute = paidMinute;
                RevenueGrosz = revenueGrosz;
                CostGrosz = costGrosz;
            }
        }

        public readonly struct Row
        {
            public readonly string StandId;
            public readonly long Day;
            public readonly int Count;
            public readonly long RevenueGrosz;
            public readonly long CostGrosz;
            public long BalanceGrosz => RevenueGrosz - CostGrosz;

            internal Row(Trip trip, long day, Row previous)
            {
                StandId = trip.StandId;
                Day = day;
                checked
                {
                    Count = previous.Count + 1;
                    RevenueGrosz = previous.RevenueGrosz + trip.RevenueGrosz;
                    CostGrosz = previous.CostGrosz + trip.CostGrosz;
                }
            }
        }

        // Doby od zera, potem ID stanowiska ordinal. Błędne dane i przepełnienie
        // zgłaszamy wyjątkami, brak zgodności palet przez werdykt bez wierszy.
        public static (CargoFit.Verdict Status, IReadOnlyList<Row> Rows) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<string> standIds, IReadOnlyList<Trip> trips)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (standIds == null) throw new ArgumentNullException(nameof(standIds));
            if (trips == null) throw new ArgumentNullException(nameof(trips));

            var stands = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in standIds)
                if (string.IsNullOrWhiteSpace(id) || !stands.Add(id))
                    throw new ArgumentException("Puste lub powtórzone ID stanowiska.", nameof(standIds));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<(long Day, string Stand), Row>();
            foreach (Trip trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !seen.Add(trip.Id))
                    throw new ArgumentException("Puste lub powtórzone ID kursu.", nameof(trips));
                if (!stands.Contains(trip.StandId))
                    throw new ArgumentException("Nieznane stanowisko.", nameof(trips));
                if (trip.PaidMinute < 0 || trip.RevenueGrosz < 0 || trip.CostGrosz < 0)
                    throw new ArgumentOutOfRangeException(nameof(trips), "Ujemna minuta lub kwota.");
                if (!trip.PaidMinute.HasValue) continue;

                long day = trip.PaidMinute.Value / MinutesPerDay;
                var key = (day, trip.StandId);
                groups.TryGetValue(key, out Row previous);
                groups[key] = new Row(trip, day, previous);
            }

            var rows = new List<Row>(groups.Values);
            rows.Sort((a, b) => a.Day != b.Day
                ? a.Day.CompareTo(b.Day)
                : string.CompareOrdinal(a.StandId, b.StandId));
            return (fit.Status, rows.AsReadOnly());
        }
    }
}
