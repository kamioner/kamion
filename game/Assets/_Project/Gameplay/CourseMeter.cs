using System;

namespace Game.Gameplay
{
    /// <summary>
    /// Time, distance and fuel of one open delivery, taken from the counters of the cab trip computer. It lives for one
    /// session: after loading a game the values cover only the part since then (<see cref="FromStart"/> is false).
    /// </summary>
    public sealed class CourseMeter
    {
        public Guid DeliveryId { get; private set; }
        public bool FromStart { get; private set; }
        public double Seconds { get; private set; }
        public double Km { get; private set; }
        public double Litres { get; private set; }
        double lastKm, lastLitres;

        public void Begin(Guid deliveryId, bool fromStart, double totalKm, double totalLitres)
        {
            DeliveryId = deliveryId;
            FromStart = fromStart;
            Seconds = Km = Litres = 0;
            lastKm = totalKm;
            lastLitres = totalLitres;
        }

        public void Tick(double dt, double totalKm, double totalLitres)
        {
            if (DeliveryId == Guid.Empty) return;
            Seconds += Math.Max(0, dt);
            // A counter that was reset starts again from its new value.
            Km += Math.Max(0, totalKm - lastKm);
            Litres += Math.Max(0, totalLitres - lastLitres);
            lastKm = totalKm;
            lastLitres = totalLitres;
        }
    }

    /// <summary>D102: the company refills what the course used, at the price from EconomySettings.json.</summary>
    public static class CourseFuel
    {
        /// <summary>
        /// One purchase per delivery (the receipt ID is the delivery ID), so a repeated call neither charges nor fills
        /// again. Returns null when nothing was bought.
        /// </summary>
        public static FuelLedger.Receipt Refill(FuelLedger ledger, CourseMeter meter, double capacityLitres,
            ref double tankLitres)
        {
            // Tenths of a litre: the amount on the screen gives exactly the cost on the screen.
            double litres = Math.Round(meter.Litres, 1, MidpointRounding.AwayFromZero);
            if (meter.DeliveryId == Guid.Empty || litres <= 0) return null;
            long seconds = 0;
            foreach (var receipt in ledger.Read().Costs)
            {
                if (receipt.ReceiptId == meter.DeliveryId) return receipt;
                seconds = Math.Max(seconds, receipt.SimulationSeconds);
            }
            // The game saves no calendar yet. Add up the course times, so the entries stay in order.
            var bought = ledger.Purchase(meter.DeliveryId, meter.DeliveryId, seconds + (long)meter.Seconds,
                capacityLitres, tankLitres, litres);
            if (bought == null && tankLitres < capacityLitres)
                throw new System.IO.InvalidDataException("Brak ceny paliwa.");
            if (bought != null) tankLitres = Math.Min(capacityLitres, tankLitres + (double)bought.Litres);
            return bought;
        }
    }
}
