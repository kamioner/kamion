using System.Collections.Generic;
using System.Numerics;

namespace Game.Gameplay
{
    /// <summary>Zero-based offer indices in input order. Losses compete on the same terms as profits.</summary>
    public sealed class OfferReturnRatio
    {
        public IReadOnlyList<int> Leaders { get; }
        public IReadOnlyList<int> ZeroCost { get; }
        public IReadOnlyList<int> UnknownCost { get; }

        public OfferReturnRatio(IReadOnlyList<OfferMargin> offers)
        {
            var leaders = new List<int>();
            var zero = new List<int>();
            var unknown = new List<int>();
            BigInteger bestPayment = 0, bestCost = 0;
            for (int i = 0; i < offers.Count; i++)
            {
                var offer = offers[i];
                if (!(offer.FuelCostPln is decimal cost))
                {
                    unknown.Add(i);
                    continue;
                }
                if (cost == 0m)
                {
                    zero.Add(i);
                    continue;
                }

                // (payment - cost) / cost = payment / cost - 1. Compare exact products
                // to avoid division rounding and decimal overflow for very large quotes.
                var paymentUnits = Units(offer.PaymentPln);
                var costUnits = Units(cost);
                int order = leaders.Count == 0 ? 1 :
                    (paymentUnits * bestCost).CompareTo(bestPayment * costUnits);
                if (order > 0)
                {
                    leaders.Clear();
                    bestPayment = paymentUnits;
                    bestCost = costUnits;
                }
                if (order >= 0)
                    leaders.Add(i);
            }

            Leaders = leaders.AsReadOnly();
            ZeroCost = zero.AsReadOnly();
            UnknownCost = unknown.AsReadOnly();
        }

        // Express both decimal amounts at the maximum decimal scale without rounding.
        static BigInteger Units(decimal amount)
        {
            int[] bits = decimal.GetBits(amount);
            var magnitude = ((BigInteger)(uint)bits[2] << 64)
                + ((BigInteger)(uint)bits[1] << 32) + (uint)bits[0];
            int scale = (bits[3] >> 16) & 0xff;
            return (amount < 0 ? -magnitude : magnitude) * BigInteger.Pow(10, 28 - scale);
        }
    }
}
