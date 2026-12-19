using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PaneRescueLedger
    {
        public readonly struct Delivery
        {
            public readonly string Id, ClientId;
            public readonly bool Successful;
            public readonly long FeeGrosze;

            public Delivery(string id, string clientId, bool successful, long feeGrosze)
            {
                Id = id;
                ClientId = clientId;
                Successful = successful;
                FeeGrosze = feeGrosze;
            }
        }

        public readonly struct Operation
        {
            public readonly long Minute, Litres;
            public readonly string DeliveryId;
            public readonly bool IsFuel;

            private Operation(long minute, string deliveryId, long litres, bool isFuel)
            {
                Minute = minute;
                DeliveryId = deliveryId;
                Litres = litres;
                IsFuel = isFuel;
            }

            public static Operation Payment(long minute, string deliveryId) =>
                new Operation(minute, deliveryId, 0, false);

            public static Operation Fuel(long minute, long litres) =>
                new Operation(minute, null, litres, true);
        }

        public readonly struct Day
        {
            public readonly long Number, RevenueGrosze, FuelGrosze;
            public long NetGrosze => checked(RevenueGrosze - FuelGrosze);

            internal Day(long number, long revenue, long fuel)
            {
                Number = number;
                RevenueGrosze = revenue;
                FuelGrosze = fuel;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Day> Days { get; }
            public IReadOnlyList<(string ClientId, long Minute)> Eligible { get; }

            internal Report(List<Day> days, List<(string, long)> eligible)
            {
                Days = days.AsReadOnly();
                Eligible = eligible.AsReadOnly();
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Full company history in simulation order. Minute zero starts day zero.
        // Equal minutes retain input order. Only posted operations open a day.
        public static (CargoFit.Verdict Status, Report Result) Settle(
            CargoFit.Feature? declared, long pricePerLitreGrosze, int requiredDeliveries,
            IReadOnlyList<Delivery> deliveries, IReadOnlyList<Operation> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (pricePerLitreGrosze <= 0) throw new ArgumentOutOfRangeException(nameof(pricePerLitreGrosze));
            if (requiredDeliveries <= 0) throw new ArgumentOutOfRangeException(nameof(requiredDeliveries));
            if (deliveries == null) throw new ArgumentNullException(nameof(deliveries));
            if (history == null) throw new ArgumentNullException(nameof(history));

            var byId = new Dictionary<string, Delivery>(StringComparer.Ordinal);
            foreach (var delivery in deliveries)
            {
                if (!ValidId(delivery.Id) || !ValidId(delivery.ClientId) || delivery.FeeGrosze <= 0)
                    throw new ArgumentException("Invalid delivery.", nameof(deliveries));
                byId.Add(delivery.Id, delivery);
            }

            var paid = new HashSet<string>(StringComparer.Ordinal);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var eligible = new List<(string, long)>();
            var days = new List<Day>();
            long previousMinute = -1;
            foreach (var op in history)
            {
                if (op.Minute < 0 || op.Minute < previousMinute)
                    throw new ArgumentException("Invalid simulation order.", nameof(history));
                previousMinute = op.Minute;

                long revenue = 0, fuel = 0;
                if (op.IsFuel)
                {
                    if (op.Litres <= 0) throw new ArgumentOutOfRangeException(nameof(history));
                    fuel = checked(op.Litres * pricePerLitreGrosze);
                }
                else
                {
                    if (!ValidId(op.DeliveryId) || !byId.TryGetValue(op.DeliveryId, out var delivery))
                        throw new ArgumentException("Unknown delivery.", nameof(history));
                    if (!delivery.Successful || !paid.Add(delivery.Id)) continue;

                    revenue = delivery.FeeGrosze;
                    counts.TryGetValue(delivery.ClientId, out int count);
                    counts[delivery.ClientId] = checked(count + 1);
                    if (count + 1 == requiredDeliveries)
                        eligible.Add((delivery.ClientId, op.Minute));
                }

                long number = op.Minute / (24 * 60);
                if (days.Count == 0 || days[days.Count - 1].Number != number)
                    days.Add(new Day(number, 0, 0));
                var day = days[days.Count - 1];
                days[days.Count - 1] = new Day(number, checked(day.RevenueGrosze + revenue),
                    checked(day.FuelGrosze + fuel));
            }
            return (fit.Status, new Report(days, eligible));
        }
    }
}
