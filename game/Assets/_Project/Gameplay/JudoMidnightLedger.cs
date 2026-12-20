using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class JudoMidnightLedger
    {
        public enum Status { Success, InvalidData, Overflow, CargoBlocked }

        public readonly struct Trip
        {
            public readonly string Id, HallId;
            public readonly long? PaymentMinute; // null = unpaid
            public readonly long RevenueGr, OtherCostGr, FuelMl;

            public Trip(string id, string hallId, long? paymentMinute, long revenueGr,
                long otherCostGr, long fuelMl)
            {
                Id = id;
                HallId = hallId;
                PaymentMinute = paymentMinute;
                RevenueGr = revenueGr;
                OtherCostGr = otherCostGr;
                FuelMl = fuelMl;
            }
        }

        public readonly struct Row
        {
            public readonly string HallId;
            public readonly long Day, RevenueGr, CostGr;
            public readonly int Count;
            public long BalanceGr => RevenueGr - CostGr;

            internal Row(string hallId, long day, int count, long revenueGr, long costGr)
            {
                HallId = hallId;
                Day = day;
                Count = count;
                RevenueGr = revenueGr;
                CostGr = costGr;
            }
        }

        // Day zero starts at simulation minute zero. Price comes from scenario settings.
        public static (Status State, CargoFit.Verdict Fit, IReadOnlyList<Row> Rows) Calculate(
            CargoFit.Feature? declared, long fuelGrPerLitre,
            IReadOnlyList<string> hallIds, IReadOnlyList<Trip> trips)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (Status.CargoBlocked, fit, null);
            if (fuelGrPerLitre <= 0 || hallIds == null || trips == null)
                return (Status.InvalidData, fit, null);

            var halls = new HashSet<string>(StringComparer.Ordinal);
            foreach (string hall in hallIds)
                if (string.IsNullOrWhiteSpace(hall) || !halls.Add(hall))
                    return (Status.InvalidData, fit, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<(long Day, string Hall), Row>();
            foreach (var trip in trips)
            {
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id) ||
                    !halls.Contains(trip.HallId) || trip.PaymentMinute < 0 ||
                    trip.RevenueGr < 0 || trip.OtherCostGr < 0 || trip.FuelMl < 0)
                    return (Status.InvalidData, fit, null);
                if (!trip.PaymentMinute.HasValue) continue;

                long day = trip.PaymentMinute.Value / (24 * 60);
                var key = (day, trip.HallId);
                groups.TryGetValue(key, out var previous);
                try
                {
                    checked
                    {
                        // Round each trip to whole grosze, half up. Widen before multiplication.
                        long fuelGr = (long)(((decimal)trip.FuelMl * fuelGrPerLitre + 500) / 1000);
                        groups[key] = new Row(trip.HallId, day, previous.Count + 1,
                            previous.RevenueGr + trip.RevenueGr,
                            previous.CostGr + trip.OtherCostGr + fuelGr);
                    }
                }
                catch (OverflowException)
                {
                    return (Status.Overflow, fit, null);
                }
            }

            return (Status.Success, fit, groups.Values.OrderBy(row => row.Day)
                .ThenBy(row => row.HallId, StringComparer.Ordinal).ToArray());
        }
    }
}
