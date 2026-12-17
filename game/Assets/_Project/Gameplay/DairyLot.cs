using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyLot
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Fulfilled, Shortage }

        // Absolute simulation minutes. Expiry is exclusive. A null shortage means no allocation ran.
        public static (Outcome Status, IReadOnlyList<(string Id, int Pallets)> Picks, int? Shortage)
            Allocate(IReadOnlyList<(string Id, int Pallets, long ExpiryMinute)> lots,
                int requested, long receiptMinute, long minimumRemainingMinutes, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            var empty = Array.Empty<(string Id, int Pallets)>();
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, empty, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Incompatible, empty, null);

            if (lots == null || requested <= 0 || receiptMinute < 0 || minimumRemainingMinutes < 0 ||
                minimumRemainingMinutes > long.MaxValue - receiptMinute)
                return (Outcome.InvalidInput, empty, null);

            long threshold = receiptMinute + minimumRemainingMinutes;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<(string Id, int Pallets, long ExpiryMinute)>();
            foreach (var lot in lots)
            {
                if (string.IsNullOrWhiteSpace(lot.Id) || !ids.Add(lot.Id) ||
                    lot.Pallets <= 0 || lot.ExpiryMinute < 0)
                    return (Outcome.InvalidInput, empty, null);

                if (lot.ExpiryMinute > receiptMinute && lot.ExpiryMinute >= threshold)
                    eligible.Add(lot);
            }

            eligible.Sort((a, b) =>
            {
                int order = a.ExpiryMinute.CompareTo(b.ExpiryMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            var picks = new List<(string Id, int Pallets)>();
            int remaining = requested;
            foreach (var lot in eligible)
            {
                int take = Math.Min(remaining, lot.Pallets);
                picks.Add((lot.Id, take));
                remaining -= take;
                if (remaining == 0) break;
            }

            return (remaining == 0 ? Outcome.Fulfilled : Outcome.Shortage, picks.AsReadOnly(), remaining);
        }
    }
}
