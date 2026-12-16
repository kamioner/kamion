using System;
using System.Collections.Generic;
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

    /// <summary>Feed each receipt once, with elapsed and paused seconds from the same interval.</summary>
    public sealed class ClientDrivingEarnings
    {
        public readonly struct Total
        {
            public decimal NetPln { get; }
            public long DrivingSeconds { get; }
            public decimal? PlnPerHour => DrivingSeconds == 0 ? (decimal?)null : NetPln * 3600m / DrivingSeconds;

            internal Total(decimal netPln, long drivingSeconds)
            {
                NetPln = netPln;
                DrivingSeconds = drivingSeconds;
            }
        }

        readonly Guid profileId;
        readonly Dictionary<string, Total> clients = new Dictionary<string, Total>(StringComparer.Ordinal);
        public IReadOnlyDictionary<string, Total> Clients => clients;

        public ClientDrivingEarnings(Guid profileId)
        {
            if (profileId == Guid.Empty) throw new ArgumentException("Missing profile ID.", nameof(profileId));
            this.profileId = profileId;
        }

        public void Add(Guid receiptProfileId, string clientId, TripNetSummary trip,
            long elapsedSeconds, long pausedSeconds)
        {
            if (receiptProfileId != profileId) return;
            if (trip == null) throw new ArgumentNullException(nameof(trip));
            if (!trip.Profit.HasValue) return;
            if (string.IsNullOrWhiteSpace(clientId)) throw new ArgumentException("Missing client ID.", nameof(clientId));
            if (elapsedSeconds < 0) throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            if (pausedSeconds < 0 || pausedSeconds > elapsedSeconds)
                throw new ArgumentOutOfRangeException(nameof(pausedSeconds));

            clients.TryGetValue(clientId, out var previous);
            clients[clientId] = new Total(previous.NetPln + trip.Profit.Value,
                checked(previous.DrivingSeconds + (elapsedSeconds - pausedSeconds)));
        }
    }
}
