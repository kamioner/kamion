using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotClose
    {
        private const int MinutesPerDay = 24 * 60;

        // One confirmation per delivery. Null payment minute means still unpaid.
        public readonly struct Confirmation
        {
            public readonly string Id;
            public readonly string CollectionId;
            public readonly long Cartons;
            public readonly long Grosze;
            public readonly long DeliveredMinute;
            public readonly long? PaidMinute;

            public Confirmation(string id, string collectionId, long cartons, long grosze,
                long deliveredMinute, long? paidMinute)
            {
                Id = id;
                CollectionId = collectionId;
                Cartons = cartons;
                Grosze = grosze;
                DeliveredMinute = deliveredMinute;
                PaidMinute = paidMinute;
            }
        }

        public readonly struct Total
        {
            public readonly string CollectionId;
            public readonly long Cartons;
            public readonly long Grosze;

            internal Total(string collectionId, long cartons, long grosze)
            {
                CollectionId = collectionId;
                Cartons = cartons;
                Grosze = grosze;
            }
        }

        // Day zero starts at minute zero. Invalid histories throw even for conflicts
        // across midnight. A blocked course has no report, unlike an empty paid day.
        public static (CargoFit.Verdict Status, IReadOnlyList<Total> Report) Close(
            CargoFit.Feature? declared, long day, IEnumerable<Confirmation> confirmations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (day < 0 || day > long.MaxValue / MinutesPerDay)
                throw new ArgumentOutOfRangeException(nameof(day));
            if (confirmations == null)
                throw new ArgumentNullException(nameof(confirmations));

            var seen = new Dictionary<string, Confirmation>(StringComparer.Ordinal);
            var totals = new SortedDictionary<string, Total>(StringComparer.Ordinal);
            foreach (var item in confirmations)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.CollectionId) ||
                    item.Cartons <= 0 || item.Grosze < 0 || item.DeliveredMinute < 0 ||
                    item.PaidMinute < item.DeliveredMinute)
                    throw new ArgumentException("Invalid delivery confirmation.", nameof(confirmations));

                if (seen.TryGetValue(item.Id, out var previous))
                {
                    if (!previous.Equals(item))
                        throw new ArgumentException("Conflicting confirmation: " + item.Id, nameof(confirmations));
                    continue;
                }
                seen.Add(item.Id, item);

                // Division avoids overflowing the upper midnight for the last representable day.
                if (item.PaidMinute / MinutesPerDay != day)
                    continue;

                totals.TryGetValue(item.CollectionId, out var sum);
                totals[item.CollectionId] = new Total(item.CollectionId,
                    checked(sum.Cartons + item.Cartons), checked(sum.Grosze + item.Grosze));
            }
            return (fit.Status, new List<Total>(totals.Values).AsReadOnly());
        }
    }
}
