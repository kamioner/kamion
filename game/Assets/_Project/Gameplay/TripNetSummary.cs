using System.Globalization;

namespace Game.Gameplay
{
    /// <summary>Amounts for a single receipt, before rounding for display.</summary>
    public sealed class TripNetSummary
    {
        public decimal? Payment { get; }
        public decimal FuelCost { get; }
        public decimal? Profit { get; }

        public TripNetSummary(DeliveryReceipt delivery, FuelLedger.Snapshot fuel)
        {
            Payment = delivery.Payment;
            Profit = fuel.Profit(delivery);
            // Fuel purchases are known even while payment is pending.
            foreach (var receipt in fuel.Costs)
                if (receipt.DeliveryId == delivery.DeliveryId)
                    FuelCost += receipt.Cost;
        }

        public string FormatPolish(EconomySettings settings)
        {
            string Amount(decimal value) =>
                value.ToString("F2", CultureInfo.GetCultureInfo("pl-PL")) + " " + settings.Currency;

            string payment = Payment.HasValue ? Amount(Payment.Value) : "brak płatności";
            string profit = Profit.HasValue ? Amount(Profit.Value) : "—";
            return $"Zapłata: {payment}\nPaliwo: {Amount(FuelCost)}\nWynik: {profit}";
        }
    }
}
