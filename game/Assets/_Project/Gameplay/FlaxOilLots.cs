using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FlaxOilLots
    {
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly long Cartons;
            public readonly long ExpiryMinute;

            public Lot(string id, long cartons, long expiryMinute)
            {
                Id = id;
                Cartons = cartons;
                ExpiryMinute = expiryMinute;
            }
        }

        public sealed class Result
        {
            public long MissingCartons { get; }
            public IReadOnlyList<Lot> Reserved { get; }

            internal Result(long missing, List<Lot> reserved)
            {
                MissingCartons = missing;
                Reserved = reserved.AsReadOnly();
            }
        }

        // A blocked trip has no result. Invalid stock throws even for expired lots.
        public static (CargoFit.Verdict Verdict, Result Reservation) Reserve(
            CargoFit.Feature? declared, IEnumerable<Lot> lots, long requestedCartons, long deliveryMinute)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (lots == null) throw new ArgumentNullException(nameof(lots));
            if (requestedCartons <= 0) throw new ArgumentOutOfRangeException(nameof(requestedCartons));
            if (deliveryMinute < 0) throw new ArgumentOutOfRangeException(nameof(deliveryMinute));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Lot>();
            foreach (var lot in lots)
            {
                if (string.IsNullOrWhiteSpace(lot.Id) || lot.Id.Trim() != lot.Id || !ids.Add(lot.Id))
                    throw new ArgumentException("Expected a unique, unpadded lot ID.", nameof(lots));
                if (lot.Cartons < 0 || lot.ExpiryMinute < 0)
                    throw new ArgumentOutOfRangeException(nameof(lots));
                if (lot.ExpiryMinute > deliveryMinute && lot.Cartons > 0) eligible.Add(lot);
            }

            eligible.Sort((a, b) =>
            {
                int expiry = a.ExpiryMinute.CompareTo(b.ExpiryMinute);
                return expiry != 0 ? expiry : string.CompareOrdinal(a.Id, b.Id);
            });

            // Subtract bounded quantities so total stock need never fit in a long.
            long missing = requestedCartons;
            var reserved = new List<Lot>();
            foreach (var lot in eligible)
            {
                long take = Math.Min(missing, lot.Cartons);
                reserved.Add(new Lot(lot.Id, take, lot.ExpiryMinute));
                missing -= take;
                if (missing == 0) break;
            }
            if (missing > 0) reserved.Clear();
            return (verdict, new Result(missing, reserved));
        }
    }
}
