using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PrintFreight
    {
        public enum Operation { Delivery, Pickup }

        public sealed class Settlement
        {
            public int Deliveries { get; }
            public int Pickups { get; }
            public long BaseGr { get; }
            public long DeliveryGr { get; }
            public long PickupGr { get; }
            public long RevenueGr { get; }
            public long FuelGr { get; }
            public long NetGr { get; }

            internal Settlement(int deliveries, int pickups, long baseGr, long perDeliveryGr,
                long perPickupGr, long fuelMl, long priceGrPerL)
            {
                Deliveries = deliveries;
                Pickups = pickups;
                BaseGr = baseGr;
                checked
                {
                    DeliveryGr = deliveries * perDeliveryGr;
                    PickupGr = pickups * perPickupGr;
                    RevenueGr = BaseGr + DeliveryGr + PickupGr;
                    // Keep the full product until rounding the cost of the entire trip.
                    decimal cost = (decimal)fuelMl * priceGrPerL / 1000m;
                    FuelGr = (long)decimal.Round(cost, 0, MidpointRounding.AwayFromZero);
                    NetGr = RevenueGr - FuelGr;
                }
            }
        }

        // Each entry confirms one operation. An open trip has no settlement.
        public static (CargoFit.Verdict Fit, Settlement Result) Quote(
            CargoFit.Feature? declared, bool completed,
            IReadOnlyList<(string PalletId, Operation Kind)> confirmations,
            long baseGr, long perDeliveryGr, long perPickupGr, long fuelMl, long priceGrPerL)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);

            if (confirmations == null) throw new ArgumentNullException(nameof(confirmations));
            if (baseGr < 0) throw new ArgumentOutOfRangeException(nameof(baseGr));
            if (perDeliveryGr < 0) throw new ArgumentOutOfRangeException(nameof(perDeliveryGr));
            if (perPickupGr < 0) throw new ArgumentOutOfRangeException(nameof(perPickupGr));
            if (fuelMl < 0) throw new ArgumentOutOfRangeException(nameof(fuelMl));
            if (priceGrPerL < 0) throw new ArgumentOutOfRangeException(nameof(priceGrPerL));

            var deliveries = new HashSet<string>(StringComparer.Ordinal);
            var pickups = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (id, kind) in confirmations)
            {
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                    throw new ArgumentException("Invalid pallet ID.", nameof(confirmations));
                switch (kind)
                {
                    case Operation.Delivery: deliveries.Add(id); break;
                    case Operation.Pickup: pickups.Add(id); break;
                    default: throw new ArgumentException("Invalid operation.", nameof(confirmations));
                }
            }

            if (!completed) return (fit, null);
            return (fit, new Settlement(deliveries.Count, pickups.Count, baseGr,
                perDeliveryGr, perPickupGr, fuelMl, priceGrPerL));
        }
    }
}
