using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuppetMidnightLedger
    {
        public const int MinutesPerDay = 24 * 60;
        public enum Status { InvalidData, CargoBlocked, NotMidnight, Closed }

        // One history belongs to one profile and its single company.
        public sealed class Settings
        {
            public string ProfileId, CompanyId;
            public long FuelGroszPerLitre;
            public int PaidDeliveriesForOffers = 3;
        }

        public readonly struct Trip
        {
            public readonly string Id, ClientId;
            public readonly long CompletedMinute, FuelLitres;
            public readonly bool Successful;

            public Trip(string id, string clientId, long completedMinute, long fuelLitres, bool successful)
            {
                Id = id;
                ClientId = clientId;
                CompletedMinute = completedMinute;
                FuelLitres = fuelLitres;
                Successful = successful;
            }
        }

        // One full settlement per trip. Absence means unpaid.
        public readonly struct Payment
        {
            public readonly string TripId;
            public readonly long Minute, Grosz;

            public Payment(string tripId, long minute, long grosz)
            {
                TripId = tripId;
                Minute = minute;
                Grosz = grosz;
            }
        }

        public sealed class Report
        {
            public string Currency => "PLN";
            public string ProfileId { get; internal set; }
            public string CompanyId { get; internal set; }
            public long FromMinute { get; internal set; }
            public long UntilMinute => FromMinute + MinutesPerDay;
            public IReadOnlyList<Trip> Trips { get; internal set; }
            public IReadOnlyList<Payment> Payments { get; internal set; }
            public IReadOnlyList<string> RegularClientIds { get; internal set; }
            public long IncomeGrosz { get; internal set; }
            public long FuelGrosz { get; internal set; }
            public long NetGrosz => IncomeGrosz - FuelGrosz;
        }

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Both streams are chronological, including prior days for client eligibility.
        // Equal-minute events retain input order. The closing minute is exclusive.
        public static (Status State, CargoFit.Verdict Fit, Report Day) CloseDay(
            CargoFit.Feature? declared, Settings settings, long closingMinute,
            IReadOnlyList<Trip> trips, IReadOnlyList<Payment> payments)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (Status.CargoBlocked, fit, null);

            var invalid = (Status.InvalidData, fit, (Report)null);
            if (settings == null || !ValidId(settings.ProfileId) || !ValidId(settings.CompanyId) ||
                settings.FuelGroszPerLitre <= 0 || settings.PaidDeliveriesForOffers <= 0 ||
                closingMinute <= 0 || trips == null || payments == null)
                return invalid;
            if (closingMinute % MinutesPerDay != 0)
                return (Status.NotMidnight, fit, null);

            long start = closingMinute - MinutesPerDay;
            var byId = new Dictionary<string, Trip>(StringComparer.Ordinal);
            var paid = new HashSet<string>(StringComparer.Ordinal);
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var regular = new List<string>();
            var completed = new List<Trip>();
            var receipts = new List<Payment>();
            long fuel = 0, income = 0, previous = 0;
            try
            {
                foreach (var trip in trips)
                {
                    if (!ValidId(trip.Id) || !ValidId(trip.ClientId) ||
                        trip.CompletedMinute < previous || trip.FuelLitres < 0 ||
                        byId.ContainsKey(trip.Id))
                        return invalid;
                    byId.Add(trip.Id, trip);
                    previous = trip.CompletedMinute;
                    if (previous < start || previous >= closingMinute) continue;
                    completed.Add(trip);
                    fuel = checked(fuel + trip.FuelLitres * settings.FuelGroszPerLitre);
                }

                previous = 0;
                foreach (var payment in payments)
                {
                    if (!ValidId(payment.TripId) || payment.Minute < previous || payment.Grosz <= 0 ||
                        !byId.TryGetValue(payment.TripId, out var trip) ||
                        payment.Minute < trip.CompletedMinute || !paid.Add(payment.TripId))
                        return invalid;
                    previous = payment.Minute;
                    if (previous >= closingMinute) continue;
                    if (trip.Successful)
                    {
                        counts.TryGetValue(trip.ClientId, out int count);
                        counts[trip.ClientId] = checked(count + 1);
                        if (counts[trip.ClientId] == settings.PaidDeliveriesForOffers)
                            regular.Add(trip.ClientId);
                    }
                    if (previous < start) continue;
                    receipts.Add(payment);
                    income = checked(income + payment.Grosz);
                }
            }
            catch (OverflowException)
            {
                return invalid;
            }

            regular.Sort(StringComparer.Ordinal);
            return (Status.Closed, fit, new Report
            {
                ProfileId = settings.ProfileId, CompanyId = settings.CompanyId,
                FromMinute = start, Trips = completed.AsReadOnly(), Payments = receipts.AsReadOnly(),
                RegularClientIds = regular.AsReadOnly(), IncomeGrosz = income, FuelGrosz = fuel
            });
        }
    }
}
