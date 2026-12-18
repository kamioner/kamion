using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoCharge
    {
        public readonly struct Receipt
        {
            public readonly string PointId;
            public readonly string FlavorId;
            public readonly int AcceptedCartons;

            public Receipt(string pointId, string flavorId, int acceptedCartons)
            {
                PointId = pointId;
                FlavorId = flavorId;
                AcceptedCartons = acceptedCartons;
            }
        }

        // Each row is a separate receipt, even for the same flavor.
        // Null means no quote. A valid route with no accepted cartons earns zero.
        public static (CargoFit.Verdict Fit, long? TotalGrosze) Preview(
            CargoFit.Feature? declared, IReadOnlyList<Receipt> receipts,
            long perPointGrosze, long perCartonGrosze)
        {
            var fit = CargoFit.Check(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            if (receipts == null) throw new ArgumentNullException(nameof(receipts));
            if (perPointGrosze < 0) throw new ArgumentOutOfRangeException(nameof(perPointGrosze));
            if (perCartonGrosze < 0) throw new ArgumentOutOfRangeException(nameof(perCartonGrosze));

            var served = new HashSet<string>(StringComparer.Ordinal);
            long cartons = 0;
            checked
            {
                foreach (var receipt in receipts)
                {
                    if (string.IsNullOrWhiteSpace(receipt.PointId) ||
                        string.IsNullOrWhiteSpace(receipt.FlavorId))
                        throw new ArgumentException("Point and flavor IDs are required.", nameof(receipts));
                    if (receipt.AcceptedCartons < 0)
                        throw new ArgumentOutOfRangeException(nameof(receipts));
                    if (receipt.AcceptedCartons == 0) continue;

                    served.Add(receipt.PointId);
                    cartons += receipt.AcceptedCartons;
                }

                return (fit, served.Count * perPointGrosze + cartons * perCartonGrosze);
            }
        }
    }
}
