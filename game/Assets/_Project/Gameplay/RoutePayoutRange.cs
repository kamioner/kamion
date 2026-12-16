using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Wypłaty w PLN na jednej trasie. Bez opłaconych kursów kwoty pozostają null.</summary>
    public readonly struct RoutePayoutRange
    {
        public int PaidCount { get; }
        public decimal? Minimum { get; }
        public decimal? Maximum { get; }
        public decimal? Spread => Maximum - Minimum;

        RoutePayoutRange(int paidCount, decimal? minimum, decimal? maximum)
        {
            PaidCount = paidCount;
            Minimum = minimum;
            Maximum = maximum;
        }

        public static RoutePayoutRange Calculate(IReadOnlyList<DeliveryLedger.Delivery> deliveries, string definitionId)
        {
            int count = 0;
            decimal? minimum = null;
            decimal? maximum = null;
            for (int i = 0; i < deliveries.Count; i++)
            {
                var delivery = deliveries[i];
                if (delivery.DefinitionId != definitionId || !delivery.Payment.HasValue) continue;

                decimal amount = delivery.Payment.Value;
                if (!minimum.HasValue || amount < minimum.Value) minimum = amount;
                if (!maximum.HasValue || amount > maximum.Value) maximum = amount;
                count++;
            }
            return new RoutePayoutRange(count, minimum, maximum);
        }
    }
}
