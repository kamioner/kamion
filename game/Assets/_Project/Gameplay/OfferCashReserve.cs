using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OfferCashReserve
    {
        /// <summary>Missing PLN before payment, in offer order. Null means no fuel estimate.</summary>
        public static decimal?[] ShortfallsPln(IReadOnlyList<OfferMargin> offers, decimal availablePln)
        {
            var missing = new decimal?[offers.Count];
            for (int i = 0; i < missing.Length; i++)
            {
                if (offers[i].FuelCostPln is decimal cost)
                    missing[i] = Math.Max(0m, cost - availablePln);
            }
            return missing;
        }
    }
}
