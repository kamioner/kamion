using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkDropShares
    {
        // One order per recipient. A blocked calculation has no surplus estimate.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string Id, int Kg)> Shares, int? SurplusKg)
            Calculate(CargoFit.Feature? declared, int availableKg, IReadOnlyList<(string Id, int Kg)> orders)
        {
            var status = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<(string, int)>(), null);

            if (availableKg < 0) throw new ArgumentOutOfRangeException(nameof(availableKg));
            if (orders == null) throw new ArgumentNullException(nameof(orders));

            var shares = new (string Id, int Kg)[orders.Count];
            long demand = 0;
            for (int i = 0; i < shares.Length; i++)
            {
                var order = orders[i];
                if (string.IsNullOrWhiteSpace(order.Id) || order.Kg < 0)
                    throw new ArgumentException("Expected recipient ID and nonnegative kg.", nameof(orders));
                shares[i] = order;
                demand = checked(demand + order.Kg);
            }

            Array.Sort(shares, (x, y) => StringComparer.Ordinal.Compare(x.Id, y.Id));
            for (int i = 1; i < shares.Length; i++)
                if (StringComparer.Ordinal.Equals(shares[i - 1].Id, shares[i].Id))
                    throw new ArgumentException("Duplicate recipient ID.", nameof(orders));

            if (availableKg >= demand)
                return (status, Array.AsReadOnly(shares), availableKg - (int)demand);

            // All quotas have the same denominator. Index breaks ties in ordinal ID order.
            var rank = new (long Remainder, int Index)[shares.Length];
            int remaining = availableKg;
            for (int i = 0; i < shares.Length; i++)
            {
                long numerator = checked((long)availableKg * shares[i].Kg);
                shares[i].Kg = checked((int)(numerator / demand));
                remaining -= shares[i].Kg;
                rank[i] = (numerator % demand, i);
            }
            Array.Sort(rank, (x, y) => x.Remainder != y.Remainder
                ? y.Remainder.CompareTo(x.Remainder)
                : x.Index.CompareTo(y.Index));
            for (int i = 0; i < remaining; i++)
                shares[rank[i].Index].Kg++;

            return (status, Array.AsReadOnly(shares), 0);
        }
    }
}
