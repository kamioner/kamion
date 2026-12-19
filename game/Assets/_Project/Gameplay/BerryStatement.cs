using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryStatement
    {
        public enum Kind { Freight, Refrigeration }

        public readonly struct Posting
        {
            public readonly string Id, CompanyId, TripId;
            public readonly long Minute, Grosze;
            public readonly Kind Type;

            public Posting(string id, string companyId, string tripId, long minute, Kind type, long grosze)
            {
                Id = id;
                CompanyId = companyId;
                TripId = tripId;
                Minute = minute;
                Type = type;
                Grosze = grosze;
            }
        }

        public readonly struct Amounts
        {
            public readonly long FreightGrosze, RefrigerationGrosze;
            public long BalanceGrosze => checked(FreightGrosze - RefrigerationGrosze);

            private Amounts(long freight, long refrigeration)
            {
                FreightGrosze = freight;
                RefrigerationGrosze = refrigeration;
            }

            internal Amounts Add(Posting entry)
            {
                checked
                {
                    return entry.Type == Kind.Freight
                        ? new Amounts(FreightGrosze + entry.Grosze, RefrigerationGrosze)
                        : new Amounts(FreightGrosze, RefrigerationGrosze + entry.Grosze);
                }
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<(string TripId, Amounts Sum)> Trips { get; }
            public Amounts Total { get; }

            internal Report(SortedDictionary<string, Amounts> trips, Amounts total)
            {
                var rows = new List<(string, Amounts)>(trips.Count);
                foreach (var pair in trips) rows.Add((pair.Key, pair.Value));
                Trips = rows.AsReadOnly();
                Total = total;
            }
        }

        private static void CheckId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Nieprawidłowy identyfikator.", nameof(id));
        }

        // Continuous simulation minutes, midnight at minute zero. Both amounts are unsigned PLN magnitudes.
        public static (CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing, Report Result)
            Build(string companyId, long midnightMinute, CargoFit.Feature? declared, IEnumerable<Posting> entries)
        {
            const int day = 24 * 60;
            CheckId(companyId);
            if (midnightMinute < 0 || midnightMinute % day != 0)
                throw new ArgumentOutOfRangeException(nameof(midnightMinute));
            long end = checked(midnightMinute + day);
            if (entries == null) throw new ArgumentNullException(nameof(entries));

            var unique = new Dictionary<string, Posting>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                CheckId(entry.Id);
                CheckId(entry.CompanyId);
                CheckId(entry.TripId);
                if (entry.Minute < 0 || entry.Grosze < 0 ||
                    (entry.Type != Kind.Freight && entry.Type != Kind.Refrigeration))
                    throw new ArgumentOutOfRangeException(nameof(entries), entry.Id);
                if (unique.TryGetValue(entry.Id, out var previous))
                {
                    if (!previous.Equals(entry))
                        throw new ArgumentException("Sprzeczne księgowania: " + entry.Id, nameof(entries));
                    continue;
                }
                unique.Add(entry.Id, entry);
            }

            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, fit.Missing, null);

            var trips = new SortedDictionary<string, Amounts>(StringComparer.Ordinal);
            var total = new Amounts();
            foreach (var entry in unique.Values)
            {
                if (entry.CompanyId != companyId || entry.Minute < midnightMinute || entry.Minute >= end)
                    continue;
                trips.TryGetValue(entry.TripId, out var sum);
                trips[entry.TripId] = sum.Add(entry);
                total = total.Add(entry);
            }
            return (fit.Status, fit.Missing, new Report(trips, total));
        }
    }
}
