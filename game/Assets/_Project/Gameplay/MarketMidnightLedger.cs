using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-10315: kursy na przełomie nocy (jarmark bożonarodzeniowy na Podlasiu).
    // Czysty C# (LangVersion 9.0), jedyna zależność: CargoFit.
    // D102: waluta PLN (wszystkie kwoty w groszach, 1 PLN = 100 gr), stała cena paliwa
    // z ustawień, nowe oferty stałego klienta po 3 udanych opłaconych dostawach,
    // jedna firma na profil, raport dnia rozliczany o północy czasu symulacji.
    // Czas w ciągłych minutach symulacji; doba d to półotwarty przedział [d * 1440, (d + 1) * 1440).
    // Płatność dokładnie o północy (np. minuta 1440) trafia do kolejnej doby (doba 1).
    public static class MarketMidnightLedger
    {
        public const long MinutesPerDay = 24L * 60L;
        public const long GroszPerPln = 100L;
        public const int LoyalCustomerThreshold = 3;
        public const long MaxReportDays = 36500L; // WORKING_VALUE: limit horyzontu raportu (100 lat)

        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Settled
        }

        public enum PendingReason
        {
            Unpaid,
            AfterWindow
        }

        public readonly struct Settings
        {
            public readonly string CompanyId;
            public readonly long FuelPriceGroszPerLiter;
            public readonly long OpeningBalanceGrosz;
            public readonly long WindowStartDay;
            public readonly long WindowEndDay;
            public readonly long? MinClosingBalanceGrosz;

            public Settings(
                string companyId,
                long fuelPriceGroszPerLiter,
                long openingBalanceGrosz,
                long windowStartDay,
                long windowEndDay,
                long? minClosingBalanceGrosz = null)
            {
                CompanyId = companyId;
                FuelPriceGroszPerLiter = fuelPriceGroszPerLiter;
                OpeningBalanceGrosz = openingBalanceGrosz;
                WindowStartDay = windowStartDay;
                WindowEndDay = windowEndDay;
                MinClosingBalanceGrosz = minClosingBalanceGrosz;
            }
        }

        public readonly struct Client
        {
            public readonly string Id;
            public readonly int PriorSuccessfulPaidDeliveries;

            public Client(string id, int priorSuccessfulPaidDeliveries)
            {
                Id = id;
                PriorSuccessfulPaidDeliveries = priorSuccessfulPaidDeliveries;
            }
        }

        public readonly struct Trip
        {
            public readonly string Id;
            public readonly string CompanyId;
            public readonly string ClientId;
            public readonly long StartMinute;
            public readonly long EndMinute;
            public readonly long? PaymentMinute; // null = nieopłacony
            public readonly bool Succeeded;
            public readonly long CargoMassG;
            public readonly long CargoLengthMm;
            public readonly long FuelMilliLiters;
            public readonly long OtherCostGrosz;
            public readonly long RevenueGrosz;

            public Trip(
                string id,
                string companyId,
                string clientId,
                long startMinute,
                long endMinute,
                long? paymentMinute,
                bool succeeded,
                long cargoMassG,
                long cargoLengthMm,
                long fuelMilliLiters,
                long otherCostGrosz,
                long revenueGrosz)
            {
                Id = id;
                CompanyId = companyId;
                ClientId = clientId;
                StartMinute = startMinute;
                EndMinute = endMinute;
                PaymentMinute = paymentMinute;
                Succeeded = succeeded;
                CargoMassG = cargoMassG;
                CargoLengthMm = cargoLengthMm;
                FuelMilliLiters = fuelMilliLiters;
                OtherCostGrosz = otherCostGrosz;
                RevenueGrosz = revenueGrosz;
            }
        }

        public sealed class TripEntry
        {
            public readonly string Id;
            public readonly string ClientId;
            public readonly long StartMinute;
            public readonly long EndMinute;
            public readonly long PaymentMinute;
            public readonly long Day;
            public readonly bool Succeeded;
            public readonly long CargoMassG;
            public readonly long CargoLengthMm;
            public readonly long FuelMilliLiters;
            public readonly long FuelCostGrosz;
            public readonly long OtherCostGrosz;
            public readonly long TotalCostGrosz;
            public readonly long RevenueGrosz;
            public readonly long NetGrosz;

            internal TripEntry(
                Trip trip,
                long paymentMinute,
                long day,
                long fuelCostGrosz,
                long totalCostGrosz,
                long netGrosz)
            {
                Id = trip.Id;
                ClientId = trip.ClientId;
                StartMinute = trip.StartMinute;
                EndMinute = trip.EndMinute;
                PaymentMinute = paymentMinute;
                Day = day;
                Succeeded = trip.Succeeded;
                CargoMassG = trip.CargoMassG;
                CargoLengthMm = trip.CargoLengthMm;
                FuelMilliLiters = trip.FuelMilliLiters;
                FuelCostGrosz = fuelCostGrosz;
                OtherCostGrosz = trip.OtherCostGrosz;
                TotalCostGrosz = totalCostGrosz;
                RevenueGrosz = trip.RevenueGrosz;
                NetGrosz = netGrosz;
            }
        }

        public sealed class PendingTrip
        {
            public readonly string Id;
            public readonly string ClientId;
            public readonly long StartMinute;
            public readonly long EndMinute;
            public readonly long? PaymentMinute;
            public readonly PendingReason Reason;

            internal PendingTrip(Trip trip, PendingReason reason)
            {
                Id = trip.Id;
                ClientId = trip.ClientId;
                StartMinute = trip.StartMinute;
                EndMinute = trip.EndMinute;
                PaymentMinute = trip.PaymentMinute;
                Reason = reason;
            }
        }

        public sealed class DayReport
        {
            public readonly long Day;
            public readonly long StartMinute;
            public readonly long EndMinute;
            public readonly long OpeningBalanceGrosz;
            public readonly int PaidTripCount;
            public readonly int SuccessfulPaidCount;
            public readonly long RevenueGrosz;
            public readonly long FuelCostGrosz;
            public readonly long OtherCostGrosz;
            public readonly long TotalCostGrosz;
            public readonly long NetGrosz;
            public readonly long ClosingBalanceGrosz;
            public readonly long CargoMassG;
            public readonly long CargoLengthMm;
            public readonly IReadOnlyList<TripEntry> Trips;

            internal DayReport(
                long day,
                long startMinute,
                long endMinute,
                long openingBalanceGrosz,
                int paidTripCount,
                int successfulPaidCount,
                long revenueGrosz,
                long fuelCostGrosz,
                long otherCostGrosz,
                long totalCostGrosz,
                long netGrosz,
                long closingBalanceGrosz,
                long cargoMassG,
                long cargoLengthMm,
                IReadOnlyList<TripEntry> trips)
            {
                Day = day;
                StartMinute = startMinute;
                EndMinute = endMinute;
                OpeningBalanceGrosz = openingBalanceGrosz;
                PaidTripCount = paidTripCount;
                SuccessfulPaidCount = successfulPaidCount;
                RevenueGrosz = revenueGrosz;
                FuelCostGrosz = fuelCostGrosz;
                OtherCostGrosz = otherCostGrosz;
                TotalCostGrosz = totalCostGrosz;
                NetGrosz = netGrosz;
                ClosingBalanceGrosz = closingBalanceGrosz;
                CargoMassG = cargoMassG;
                CargoLengthMm = cargoLengthMm;
                Trips = trips;
            }
        }

        public sealed class ClientStatus
        {
            public readonly string ClientId;
            public readonly int PriorSuccessfulPaidDeliveries;
            public readonly int NewSuccessfulPaidDeliveries;
            public readonly int TotalSuccessfulPaidDeliveries;
            public readonly bool OffersUnlocked;

            internal ClientStatus(
                string clientId,
                int priorSuccessfulPaidDeliveries,
                int newSuccessfulPaidDeliveries,
                int totalSuccessfulPaidDeliveries)
            {
                ClientId = clientId;
                PriorSuccessfulPaidDeliveries = priorSuccessfulPaidDeliveries;
                NewSuccessfulPaidDeliveries = newSuccessfulPaidDeliveries;
                TotalSuccessfulPaidDeliveries = totalSuccessfulPaidDeliveries;
                OffersUnlocked = totalSuccessfulPaidDeliveries >= LoyalCustomerThreshold;
            }
        }

        public sealed class Report
        {
            public readonly string CompanyId;
            public readonly long FuelPriceGroszPerLiter;
            public readonly long WindowStartDay;
            public readonly long WindowEndDay;
            public readonly long OpeningBalanceGrosz;
            public readonly long ClosingBalanceGrosz;
            public readonly int TotalPaidTrips;
            public readonly int TotalSuccessfulPaidDeliveries;
            public readonly long TotalRevenueGrosz;
            public readonly long TotalFuelCostGrosz;
            public readonly long TotalOtherCostGrosz;
            public readonly long TotalCostGrosz;
            public readonly long TotalNetGrosz;
            public readonly long TotalCargoMassG;
            public readonly long TotalCargoLengthMm;
            public readonly IReadOnlyList<DayReport> Days;
            public readonly IReadOnlyList<ClientStatus> Clients;
            public readonly IReadOnlyList<PendingTrip> PendingTrips;

            internal Report(
                string companyId,
                long fuelPriceGroszPerLiter,
                long windowStartDay,
                long windowEndDay,
                long openingBalanceGrosz,
                long closingBalanceGrosz,
                int totalPaidTrips,
                int totalSuccessfulPaidDeliveries,
                long totalRevenueGrosz,
                long totalFuelCostGrosz,
                long totalOtherCostGrosz,
                long totalCostGrosz,
                long totalNetGrosz,
                long totalCargoMassG,
                long totalCargoLengthMm,
                IReadOnlyList<DayReport> days,
                IReadOnlyList<ClientStatus> clients,
                IReadOnlyList<PendingTrip> pendingTrips)
            {
                CompanyId = companyId;
                FuelPriceGroszPerLiter = fuelPriceGroszPerLiter;
                WindowStartDay = windowStartDay;
                WindowEndDay = windowEndDay;
                OpeningBalanceGrosz = openingBalanceGrosz;
                ClosingBalanceGrosz = closingBalanceGrosz;
                TotalPaidTrips = totalPaidTrips;
                TotalSuccessfulPaidDeliveries = totalSuccessfulPaidDeliveries;
                TotalRevenueGrosz = totalRevenueGrosz;
                TotalFuelCostGrosz = totalFuelCostGrosz;
                TotalOtherCostGrosz = totalOtherCostGrosz;
                TotalCostGrosz = totalCostGrosz;
                TotalNetGrosz = totalNetGrosz;
                TotalCargoMassG = totalCargoMassG;
                TotalCargoLengthMm = totalCargoLengthMm;
                Days = days;
                Clients = clients;
                PendingTrips = pendingTrips;
            }
        }

        private readonly struct IndexedEntry
        {
            public readonly TripEntry Entry;
            public readonly int InputIndex;

            public IndexedEntry(TripEntry entry, int inputIndex)
            {
                Entry = entry;
                InputIndex = inputIndex;
            }
        }

        public static decimal ToPln(long grosz) => grosz / (decimal)GroszPerPln;

        public static (CargoFit.Verdict Fit, Outcome Status, Report Result) Settle(
            CargoFit.Feature? declared,
            Settings settings,
            IReadOnlyList<Client> clients,
            IReadOnlyList<Trip> trips)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.FitBlocked, null);

            // 1. Walidacja ustawień i kolekcji wejściowych (błędne dane).
            if (!IsValidId(settings.CompanyId) ||
                settings.FuelPriceGroszPerLiter < 0 ||
                settings.WindowStartDay < 0 ||
                settings.WindowEndDay < settings.WindowStartDay ||
                clients == null ||
                trips == null)
            {
                return (fit.Status, Outcome.InvalidData, null);
            }

            // 2. Walidacja klientów (unikalne ID, nieujemny licznik poprzednich dostaw).
            var clientPrior = new Dictionary<string, int>(clients.Count, StringComparer.Ordinal);
            var clientNewCount = new Dictionary<string, int>(clients.Count, StringComparer.Ordinal);
            for (int i = 0; i < clients.Count; i++)
            {
                Client client = clients[i];
                if (!IsValidId(client.Id) ||
                    client.PriorSuccessfulPaidDeliveries < 0 ||
                    clientPrior.ContainsKey(client.Id))
                {
                    return (fit.Status, Outcome.InvalidData, null);
                }

                clientPrior.Add(client.Id, client.PriorSuccessfulPaidDeliveries);
                clientNewCount.Add(client.Id, 0);
            }

            // 3. Walidacja zakresu czasowego i reprezentowalności granic minutowych.
            if (settings.WindowStartDay > long.MaxValue / MinutesPerDay ||
                settings.WindowEndDay > long.MaxValue / MinutesPerDay)
            {
                return (fit.Status, Outcome.Infeasible, null);
            }

            long dayCount = settings.WindowEndDay - settings.WindowStartDay;
            if (dayCount > MaxReportDays)
                return (fit.Status, Outcome.Infeasible, null);

            long windowStartMinute = settings.WindowStartDay * MinutesPerDay;
            long windowEndMinute = settings.WindowEndDay * MinutesPerDay;

            // 4. Pełna walidacja wszystkich kursów przed zgłoszeniem niewykonalności.
            var seenTripIds = new HashSet<string>(trips.Count, StringComparer.Ordinal);
            for (int i = 0; i < trips.Count; i++)
            {
                Trip trip = trips[i];
                if (!IsValidId(trip.Id) || !seenTripIds.Add(trip.Id))
                    return (fit.Status, Outcome.InvalidData, null);

                // D102: jedna firma na profil.
                if (!IsValidId(trip.CompanyId) ||
                    !string.Equals(trip.CompanyId, settings.CompanyId, StringComparison.Ordinal))
                {
                    return (fit.Status, Outcome.InvalidData, null);
                }

                if (!IsValidId(trip.ClientId) || !clientPrior.ContainsKey(trip.ClientId))
                    return (fit.Status, Outcome.InvalidData, null);

                if (trip.StartMinute < 0 || trip.EndMinute <= trip.StartMinute)
                    return (fit.Status, Outcome.InvalidData, null);

                if (trip.CargoMassG < 0 ||
                    trip.CargoLengthMm < 0 ||
                    trip.FuelMilliLiters < 0 ||
                    trip.OtherCostGrosz < 0 ||
                    trip.RevenueGrosz < 0)
                {
                    return (fit.Status, Outcome.InvalidData, null);
                }

                if (trip.PaymentMinute.HasValue)
                {
                    long paid = trip.PaymentMinute.Value;
                    if (paid < 0 || paid < trip.EndMinute || paid < windowStartMinute)
                        return (fit.Status, Outcome.InvalidData, null);
                }
            }

            // 5. Sprawdzenie minimalnego salda dla stanu początkowego.
            if (settings.MinClosingBalanceGrosz.HasValue &&
                settings.OpeningBalanceGrosz < settings.MinClosingBalanceGrosz.Value)
            {
                return (fit.Status, Outcome.Infeasible, null);
            }

            // 6. Podział kursów na doby według północy oraz na odłożone/nieopłacone.
            int daysLength = (int)dayCount;
            var dayBuckets = new List<IndexedEntry>[daysLength];
            var pending = new List<PendingTrip>();

            for (int i = 0; i < trips.Count; i++)
            {
                Trip trip = trips[i];
                if (!trip.PaymentMinute.HasValue)
                {
                    pending.Add(new PendingTrip(trip, PendingReason.Unpaid));
                    continue;
                }

                long paid = trip.PaymentMinute.Value;
                if (paid >= windowEndMinute)
                {
                    pending.Add(new PendingTrip(trip, PendingReason.AfterWindow));
                    continue;
                }

                long day = paid / MinutesPerDay;
                int bucketIndex = (int)(day - settings.WindowStartDay);

                if (!TryComputeFuelCostGrosz(trip.FuelMilliLiters, settings.FuelPriceGroszPerLiter, out long fuelCost))
                    return (fit.Status, Outcome.Infeasible, null);

                if (!TryAdd(fuelCost, trip.OtherCostGrosz, out long totalCost))
                    return (fit.Status, Outcome.Infeasible, null);

                if (!TrySub(trip.RevenueGrosz, totalCost, out long net))
                    return (fit.Status, Outcome.Infeasible, null);

                var entry = new TripEntry(trip, paid, day, fuelCost, totalCost, net);
                if (dayBuckets[bucketIndex] == null)
                    dayBuckets[bucketIndex] = new List<IndexedEntry>();
                dayBuckets[bucketIndex].Add(new IndexedEntry(entry, i));
            }

            // 7. Budowa raportów dziennych i sprawdzanie sald oraz przepełnień.
            var dayReports = new DayReport[daysLength];
            long runningBalance = settings.OpeningBalanceGrosz;

            int totalPaidTrips = 0;
            int totalSuccessfulPaid = 0;
            long totalRevenue = 0;
            long totalFuelCost = 0;
            long totalOtherCost = 0;
            long totalCostAll = 0;
            long totalNetAll = 0;
            long totalMassG = 0;
            long totalLengthMm = 0;

            for (int d = 0; d < daysLength; d++)
            {
                long day = settings.WindowStartDay + d;
                long startMin = day * MinutesPerDay;
                long endMin = startMin + MinutesPerDay;
                long dayOpening = runningBalance;

                List<IndexedEntry> bucket = dayBuckets[d];
                TripEntry[] entries;
                int dayPaid = 0;
                int daySuccessful = 0;
                long dayRevenue = 0;
                long dayFuel = 0;
                long dayOther = 0;
                long dayCost = 0;
                long dayNet = 0;
                long dayMass = 0;
                long dayLength = 0;

                if (bucket == null || bucket.Count == 0)
                {
                    entries = Array.Empty<TripEntry>();
                }
                else
                {
                    // Kolejność zdarzeń: po minucie płatności, remisy wg kolejności wejścia.
                    bucket.Sort((a, b) =>
                    {
                        int cmp = a.Entry.PaymentMinute.CompareTo(b.Entry.PaymentMinute);
                        return cmp != 0 ? cmp : a.InputIndex.CompareTo(b.InputIndex);
                    });

                    entries = new TripEntry[bucket.Count];
                    for (int j = 0; j < bucket.Count; j++)
                    {
                        TripEntry entry = bucket[j].Entry;
                        entries[j] = entry;

                        if (!TryAddInt(dayPaid, 1, out dayPaid) ||
                            !TryAdd(dayRevenue, entry.RevenueGrosz, out dayRevenue) ||
                            !TryAdd(dayFuel, entry.FuelCostGrosz, out dayFuel) ||
                            !TryAdd(dayOther, entry.OtherCostGrosz, out dayOther) ||
                            !TryAdd(dayCost, entry.TotalCostGrosz, out dayCost) ||
                            !TryAdd(dayNet, entry.NetGrosz, out dayNet) ||
                            !TryAdd(dayMass, entry.CargoMassG, out dayMass) ||
                            !TryAdd(dayLength, entry.CargoLengthMm, out dayLength))
                        {
                            return (fit.Status, Outcome.Infeasible, null);
                        }

                        if (entry.Succeeded)
                        {
                            if (!TryAddInt(daySuccessful, 1, out daySuccessful))
                                return (fit.Status, Outcome.Infeasible, null);

                            if (!TryAddInt(clientNewCount[entry.ClientId], 1, out int updatedClientCount))
                                return (fit.Status, Outcome.Infeasible, null);
                            clientNewCount[entry.ClientId] = updatedClientCount;
                        }
                    }
                }

                if (!TryAdd(dayOpening, dayNet, out long dayClosing))
                    return (fit.Status, Outcome.Infeasible, null);

                if (settings.MinClosingBalanceGrosz.HasValue && dayClosing < settings.MinClosingBalanceGrosz.Value)
                    return (fit.Status, Outcome.Infeasible, null);

                if (!TryAddInt(totalPaidTrips, dayPaid, out totalPaidTrips) ||
                    !TryAddInt(totalSuccessfulPaid, daySuccessful, out totalSuccessfulPaid) ||
                    !TryAdd(totalRevenue, dayRevenue, out totalRevenue) ||
                    !TryAdd(totalFuelCost, dayFuel, out totalFuelCost) ||
                    !TryAdd(totalOtherCost, dayOther, out totalOtherCost) ||
                    !TryAdd(totalCostAll, dayCost, out totalCostAll) ||
                    !TryAdd(totalNetAll, dayNet, out totalNetAll) ||
                    !TryAdd(totalMassG, dayMass, out totalMassG) ||
                    !TryAdd(totalLengthMm, dayLength, out totalLengthMm))
                {
                    return (fit.Status, Outcome.Infeasible, null);
                }

                dayReports[d] = new DayReport(
                    day,
                    startMin,
                    endMin,
                    dayOpening,
                    dayPaid,
                    daySuccessful,
                    dayRevenue,
                    dayFuel,
                    dayOther,
                    dayCost,
                    dayNet,
                    dayClosing,
                    dayMass,
                    dayLength,
                    Array.AsReadOnly(entries));

                runningBalance = dayClosing;
            }

            // 8. Podsumowanie stałych klientów (D102: >= 3 udanych opłaconych dostaw), sortowane po ID ordinal.
            var sortedClientIds = new List<string>(clientPrior.Keys);
            sortedClientIds.Sort(StringComparer.Ordinal);
            var clientStatuses = new ClientStatus[sortedClientIds.Count];
            for (int i = 0; i < sortedClientIds.Count; i++)
            {
                string id = sortedClientIds[i];
                int prior = clientPrior[id];
                int added = clientNewCount[id];
                if (!TryAddInt(prior, added, out int total))
                    return (fit.Status, Outcome.Infeasible, null);
                clientStatuses[i] = new ClientStatus(id, prior, added, total);
            }

            // 9. Kursy nieopłacone lub opłacone po oknie: po EndMinute, remisy po ID ordinal.
            pending.Sort((a, b) =>
            {
                int cmp = a.EndMinute.CompareTo(b.EndMinute);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Id, b.Id);
            });

            var report = new Report(
                settings.CompanyId,
                settings.FuelPriceGroszPerLiter,
                settings.WindowStartDay,
                settings.WindowEndDay,
                settings.OpeningBalanceGrosz,
                runningBalance,
                totalPaidTrips,
                totalSuccessfulPaid,
                totalRevenue,
                totalFuelCost,
                totalOtherCost,
                totalCostAll,
                totalNetAll,
                totalMassG,
                totalLengthMm,
                Array.AsReadOnly(dayReports),
                Array.AsReadOnly(clientStatuses),
                pending.AsReadOnly());

            return (fit.Status, Outcome.Settled, report);
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        // Dokładny koszt paliwa w groszach bez zmiennoprzecinkowości i bez wyjątków przy przepełnieniu.
        // Zaokrąglenie połówkowe w górę (half-up) z mililitrów na litr.
        private static bool TryComputeFuelCostGrosz(long fuelMilliLiters, long fuelPriceGroszPerLiter, out long fuelCostGrosz)
        {
            fuelCostGrosz = 0;
            if (fuelMilliLiters == 0 || fuelPriceGroszPerLiter == 0)
                return true;

            long q = fuelMilliLiters / 1000L;
            long r = fuelMilliLiters % 1000L;
            if (q > 0 && fuelPriceGroszPerLiter > long.MaxValue / q)
                return false;
            long whole = q * fuelPriceGroszPerLiter;

            long pq = fuelPriceGroszPerLiter / 1000L;
            long pr = fuelPriceGroszPerLiter % 1000L;
            long fracWhole = r * pq;
            long fracRem = r * pr;
            long extra = fracWhole + (fracRem + 500L) / 1000L;

            if (whole > long.MaxValue - extra)
                return false;
            fuelCostGrosz = whole + extra;
            return true;
        }

        private static bool TryAdd(long a, long b, out long result)
        {
            if (b > 0 && a > long.MaxValue - b)
            {
                result = 0;
                return false;
            }
            if (b < 0 && a < long.MinValue - b)
            {
                result = 0;
                return false;
            }
            result = a + b;
            return true;
        }

        private static bool TrySub(long a, long b, out long result)
        {
            if (b < 0 && a > long.MaxValue + b)
            {
                result = 0;
                return false;
            }
            if (b > 0 && a < long.MinValue + b)
            {
                result = 0;
                return false;
            }
            result = a - b;
            return true;
        }

        private static bool TryAddInt(int a, int b, out int result)
        {
            if (b > 0 && a > int.MaxValue - b)
            {
                result = 0;
                return false;
            }
            result = a + b;
            return true;
        }
    }
}
