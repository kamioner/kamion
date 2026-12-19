using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MarketMidnightLedger;

namespace Game.Tests.EditMode
{
    // B-10315: fikcyjne dane scenariusza jarmarku bożonarodzeniowego na Podlasiu.
    // D102: PLN (grosze), stała cena paliwa z ustawień, próg stałego klienta = 3 udane
    // opłacone dostawy, jedna firma na profil, raport rozliczany o północy symulacji.
    // Wszystkie liczby są WORKING_VALUE.
    public sealed class B10315Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        const string Company = "PodlasieJarmarkTrans";
        const long FuelPrice = 629L; // WORKING_VALUE: 6,29 PLN/L (629 gr/L)
        const long Opening = 100000L; // WORKING_VALUE: 1 000,00 PLN
        const long Day = MinutesPerDay; // 1440

        static Settings TypicalSettings(
            long windowStartDay = 0L,
            long windowEndDay = 3L,
            long openingBalanceGrosz = Opening,
            long fuelPriceGroszPerLiter = FuelPrice,
            long? minClosingBalanceGrosz = 0L) =>
            new Settings(Company, fuelPriceGroszPerLiter, openingBalanceGrosz,
                windowStartDay, windowEndDay, minClosingBalanceGrosz);

        static List<Client> TypicalClients() => new List<Client>
        {
            new Client("K-miod", 1),   // po 2 udanych opłaconych -> 3 (odblokowane!)
            new Client("K-szopka", 0), // po 1 udanej opłaconej -> 1 (nieodblokowane)
            new Client("K-choinka", 2) // 1 udana opłacona + 1 nieopłacona -> 3 (odblokowane!)
        };

        // Fikcyjny scenariusz:
        // - T1: K-miod, dzień 0 [600, 720), płatność 750 (doba 0), sukces, 12 000 mL * 629 = 7 548 gr, inne 500, przychód 40 000 -> netto 31 952
        // - T2: K-choinka, dzień 0->1 [1380, 1435), płatność 1439 (doba 0, 1 min przed północą), sukces, 12 500 mL * 629 = 7 862,5 -> 7 863 gr, inne 0, przychód 25 000 -> netto 17 137
        // - T3: K-miod, [1400, 1440), płatność 1440 (DOKŁADNIE północ -> doba 1!), sukces, 10 000 mL * 629 = 6 290 gr, inne 1 000, przychód 30 000 -> netto 22 710
        // - T4: K-szopka, [1600, 1700), płatność 1800 (doba 1), nieudany (nie liczy się do stałego klienta), 5 000 mL * 629 = 3 145 gr, inne 200, przychód 5 000 -> netto 1 655
        // - T5: K-szopka, [1750, 1790), płatność 1800 (doba 1, remis z T4 -> kolejność wejścia T4 przed T5!), sukces, 0 mL, inne 400, przychód 10 000 -> netto 9 600
        // - T6: K-choinka, [2500, 2600), płatność null (nieopłacony -> Pending Unpaid)
        // - T7: K-miod, [3000, 3100), płatność 4320 (DOKŁADNIE północ końca okna [0, 3) -> Pending AfterWindow)
        // Doba 2 jest bez płatności — przenosi saldo z doby 1.
        static List<Trip> TypicalTrips() => new List<Trip>
        {
            new Trip("T1", Company, "K-miod", 600L, 720L, 750L, true, 850000L, 2400L, 12000L, 500L, 40000L),
            new Trip("T2", Company, "K-choinka", 1380L, 1435L, 1439L, true, 420000L, 1800L, 12500L, 0L, 25000L),
            new Trip("T3", Company, "K-miod", 1400L, 1440L, 1440L, true, 600000L, 2000L, 10000L, 1000L, 30000L),
            new Trip("T4", Company, "K-szopka", 1600L, 1700L, 1800L, false, 150000L, 1200L, 5000L, 200L, 5000L),
            new Trip("T5", Company, "K-szopka", 1750L, 1790L, 1800L, true, 120000L, 1000L, 0L, 400L, 10000L),
            new Trip("T6", Company, "K-choinka", 2500L, 2600L, null, true, 300000L, 1600L, 8000L, 0L, 20000L),
            new Trip("T7", Company, "K-miod", 3000L, 3100L, 3L * Day, true, 200000L, 1400L, 4000L, 0L, 15000L)
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Settle(null, TypicalSettings(), TypicalClients(), TypicalTrips());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Result);

            var unknownFlag = Settle((CargoFit.Feature)8, TypicalSettings(), TypicalClients(), TypicalTrips());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Result);

            var incompatible = Settle(CargoFit.Feature.None, TypicalSettings(), TypicalClients(), TypicalTrips());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Result);

            // Zgodny CargoFit z innymi flagami (np. chłodnia + palety) przechodzi do walidacji.
            var compatibleWithInvalidData = Settle(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration,
                TypicalSettings(), null, TypicalTrips());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleWithInvalidData.Fit);
            Assert.AreEqual(Outcome.InvalidData, compatibleWithInvalidData.Status);
            Assert.IsNull(compatibleWithInvalidData.Result);
        }

        [Test]
        public void SettlesTypicalScenarioExactly()
        {
            var res = Settle(Pallets, TypicalSettings(), TypicalClients(), TypicalTrips());
            Assert.AreEqual(CargoFit.Verdict.Compatible, res.Fit);
            Assert.AreEqual(Outcome.Settled, res.Status);
            Assert.IsNotNull(res.Result);

            Report r = res.Result;
            Assert.AreEqual(Company, r.CompanyId);
            Assert.AreEqual(FuelPrice, r.FuelPriceGroszPerLiter);
            Assert.AreEqual(0L, r.WindowStartDay);
            Assert.AreEqual(3L, r.WindowEndDay);
            Assert.AreEqual(100000L, r.OpeningBalanceGrosz);
            Assert.AreEqual(5, r.TotalPaidTrips);
            Assert.AreEqual(4, r.TotalSuccessfulPaidDeliveries);
            Assert.AreEqual(110000L, r.TotalRevenueGrosz);
            Assert.AreEqual(24846L, r.TotalFuelCostGrosz);
            Assert.AreEqual(2100L, r.TotalOtherCostGrosz);
            Assert.AreEqual(26946L, r.TotalCostGrosz);
            Assert.AreEqual(83054L, r.TotalNetGrosz);
            Assert.AreEqual(183054L, r.ClosingBalanceGrosz);
            Assert.AreEqual(1830.54m, ToPln(r.ClosingBalanceGrosz));
            Assert.AreEqual(2140000L, r.TotalCargoMassG);
            Assert.AreEqual(8400L, r.TotalCargoLengthMm);
            Assert.AreEqual(3, r.Days.Count);

            // Doba 0: [0, 1440) -> T1 (750), T2 (1439)
            DayReport d0 = r.Days[0];
            Assert.AreEqual(0L, d0.Day);
            Assert.AreEqual(0L, d0.StartMinute);
            Assert.AreEqual(1440L, d0.EndMinute);
            Assert.AreEqual(100000L, d0.OpeningBalanceGrosz);
            Assert.AreEqual(2, d0.PaidTripCount);
            Assert.AreEqual(2, d0.SuccessfulPaidCount);
            Assert.AreEqual(65000L, d0.RevenueGrosz);
            Assert.AreEqual(15411L, d0.FuelCostGrosz); // 7548 + 7863 (half-up)
            Assert.AreEqual(500L, d0.OtherCostGrosz);
            Assert.AreEqual(15911L, d0.TotalCostGrosz);
            Assert.AreEqual(49089L, d0.NetGrosz);
            Assert.AreEqual(149089L, d0.ClosingBalanceGrosz);
            Assert.AreEqual(1270000L, d0.CargoMassG);
            Assert.AreEqual(4200L, d0.CargoLengthMm);
            Assert.AreEqual(2, d0.Trips.Count);
            Assert.AreEqual("T1", d0.Trips[0].Id);
            Assert.AreEqual("T2", d0.Trips[1].Id);
            Assert.AreEqual(7863L, d0.Trips[1].FuelCostGrosz);

            // Doba 1: [1440, 2880) -> T3 (1440, dokładnie północ!), T4 (1800, nieudany), T5 (1800, remis po T4)
            DayReport d1 = r.Days[1];
            Assert.AreEqual(1L, d1.Day);
            Assert.AreEqual(1440L, d1.StartMinute);
            Assert.AreEqual(2880L, d1.EndMinute);
            Assert.AreEqual(149089L, d1.OpeningBalanceGrosz);
            Assert.AreEqual(3, d1.PaidTripCount);
            Assert.AreEqual(2, d1.SuccessfulPaidCount);
            Assert.AreEqual(45000L, d1.RevenueGrosz);
            Assert.AreEqual(9435L, d1.FuelCostGrosz); // 6290 + 3145 + 0
            Assert.AreEqual(1600L, d1.OtherCostGrosz);
            Assert.AreEqual(11035L, d1.TotalCostGrosz);
            Assert.AreEqual(33965L, d1.NetGrosz);
            Assert.AreEqual(183054L, d1.ClosingBalanceGrosz);
            Assert.AreEqual(870000L, d1.CargoMassG);
            Assert.AreEqual(4200L, d1.CargoLengthMm);
            Assert.AreEqual(3, d1.Trips.Count);
            Assert.AreEqual("T3", d1.Trips[0].Id);
            Assert.AreEqual("T4", d1.Trips[1].Id);
            Assert.AreEqual("T5", d1.Trips[2].Id);

            // Doba 2: [2880, 4320) -> brak płatności, przeniesienie salda
            DayReport d2 = r.Days[2];
            Assert.AreEqual(2L, d2.Day);
            Assert.AreEqual(2880L, d2.StartMinute);
            Assert.AreEqual(4320L, d2.EndMinute);
            Assert.AreEqual(183054L, d2.OpeningBalanceGrosz);
            Assert.AreEqual(0, d2.PaidTripCount);
            Assert.AreEqual(0, d2.SuccessfulPaidCount);
            Assert.AreEqual(0L, d2.RevenueGrosz);
            Assert.AreEqual(0L, d2.TotalCostGrosz);
            Assert.AreEqual(0L, d2.NetGrosz);
            Assert.AreEqual(183054L, d2.ClosingBalanceGrosz);
            Assert.AreEqual(0, d2.Trips.Count);

            // Klienci (D102: >= 3 udanych opłaconych dostaw) w kolejności ID ordinal
            Assert.AreEqual(3, r.Clients.Count);
            Assert.AreEqual("K-choinka", r.Clients[0].ClientId);
            Assert.AreEqual(2, r.Clients[0].PriorSuccessfulPaidDeliveries);
            Assert.AreEqual(1, r.Clients[0].NewSuccessfulPaidDeliveries);
            Assert.AreEqual(3, r.Clients[0].TotalSuccessfulPaidDeliveries);
            Assert.IsTrue(r.Clients[0].OffersUnlocked);

            Assert.AreEqual("K-miod", r.Clients[1].ClientId);
            Assert.AreEqual(1, r.Clients[1].PriorSuccessfulPaidDeliveries);
            Assert.AreEqual(2, r.Clients[1].NewSuccessfulPaidDeliveries);
            Assert.AreEqual(3, r.Clients[1].TotalSuccessfulPaidDeliveries);
            Assert.IsTrue(r.Clients[1].OffersUnlocked);

            Assert.AreEqual("K-szopka", r.Clients[2].ClientId);
            Assert.AreEqual(0, r.Clients[2].PriorSuccessfulPaidDeliveries);
            Assert.AreEqual(1, r.Clients[2].NewSuccessfulPaidDeliveries);
            Assert.AreEqual(1, r.Clients[2].TotalSuccessfulPaidDeliveries);
            Assert.IsFalse(r.Clients[2].OffersUnlocked);

            // Oczekujące kursy: T6 (nieopłacony), T7 (płatność dokładnie o północy końca okna)
            Assert.AreEqual(2, r.PendingTrips.Count);
            Assert.AreEqual("T6", r.PendingTrips[0].Id);
            Assert.AreEqual(PendingReason.Unpaid, r.PendingTrips[0].Reason);
            Assert.IsNull(r.PendingTrips[0].PaymentMinute);
            Assert.AreEqual("T7", r.PendingTrips[1].Id);
            Assert.AreEqual(PendingReason.AfterWindow, r.PendingTrips[1].Reason);
            Assert.AreEqual(4320L, r.PendingTrips[1].PaymentMinute);
        }

        [Test]
        public void MidnightBoundaryAssignsExactMidnightPaymentToNextDay()
        {
            var clients = new List<Client> { new Client("K1", 0) };
            var trips = new List<Trip>
            {
                new Trip("T-before", Company, "K1", 1000L, 1439L, 1439L, true, 100000L, 1200L, 1000L, 0L, 5000L),
                new Trip("T-midnight", Company, "K1", 1400L, 1440L, 1440L, true, 100000L, 1200L, 1000L, 0L, 7000L),
                new Trip("T-day1-end", Company, "K1", 2800L, 2879L, 2879L, true, 100000L, 1200L, 1000L, 0L, 9000L),
                new Trip("T-day2-start", Company, "K1", 2810L, 2880L, 2880L, true, 100000L, 1200L, 1000L, 0L, 11000L)
            };

            var res = Settle(Pallets, TypicalSettings(0L, 3L, 0L, 500L, 0L), clients, trips);
            Assert.AreEqual(Outcome.Settled, res.Status);

            Report r = res.Result;
            Assert.AreEqual(1, r.Days[0].PaidTripCount);
            Assert.AreEqual("T-before", r.Days[0].Trips[0].Id);
            Assert.AreEqual(0L, r.Days[0].Trips[0].Day);
            Assert.AreEqual(4500L, r.Days[0].ClosingBalanceGrosz);

            Assert.AreEqual(2, r.Days[1].PaidTripCount);
            Assert.AreEqual("T-midnight", r.Days[1].Trips[0].Id);
            Assert.AreEqual(1L, r.Days[1].Trips[0].Day);
            Assert.AreEqual("T-day1-end", r.Days[1].Trips[1].Id);
            Assert.AreEqual(1L, r.Days[1].Trips[1].Day);
            Assert.AreEqual(19500L, r.Days[1].ClosingBalanceGrosz); // 4500 + 6500 + 8500

            Assert.AreEqual(1, r.Days[2].PaidTripCount);
            Assert.AreEqual("T-day2-start", r.Days[2].Trips[0].Id);
            Assert.AreEqual(2L, r.Days[2].Trips[0].Day);
            Assert.AreEqual(30000L, r.Days[2].ClosingBalanceGrosz); // 19500 + 10500

            // To samo okno obcięte do [0, 2): płatność o 2880 (północ końca doby 1) wypada poza raport!
            var clipped = Settle(Pallets, TypicalSettings(0L, 2L, 0L, 500L, 0L), clients, trips);
            Assert.AreEqual(Outcome.Settled, clipped.Status);
            Assert.AreEqual(19500L, clipped.Result.ClosingBalanceGrosz);
            Assert.AreEqual(1, clipped.Result.PendingTrips.Count);
            Assert.AreEqual("T-day2-start", clipped.Result.PendingTrips[0].Id);
            Assert.AreEqual(PendingReason.AfterWindow, clipped.Result.PendingTrips[0].Reason);
        }

        [Test]
        public void PreservesEventOrderAndBreaksOtherTiesByOrdinalId()
        {
            var clients = new List<Client>
            {
                new Client("k-z", 0),
                new Client("K-a", 0),
                new Client("k-b", 0)
            };

            // T-z przed T-a z tą samą minutą płatności 1440 (kolejność zdarzeń zachowana!).
            // Nieopłacone T-p2 i T-p1 z tym samym EndMinute=500 -> remis po ID ordinal (T-p1 przed T-p2).
            var trips = new List<Trip>
            {
                new Trip("T-z", Company, "k-z", 1300L, 1400L, 1440L, true, 1000L, 100L, 0L, 0L, 100L),
                new Trip("T-a", Company, "K-a", 1350L, 1410L, 1440L, true, 1000L, 100L, 0L, 0L, 200L),
                new Trip("T-p2", Company, "k-b", 400L, 500L, null, true, 1000L, 100L, 0L, 0L, 300L),
                new Trip("T-p1", Company, "K-a", 410L, 500L, null, true, 1000L, 100L, 0L, 0L, 400L),
                new Trip("T-early", Company, "k-z", 100L, 200L, 300L, true, 1000L, 100L, 0L, 0L, 500L)
            };

            var res = Settle(Pallets, TypicalSettings(0L, 2L, 0L, 0L, 0L), clients, trips);
            Assert.AreEqual(Outcome.Settled, res.Status);

            Assert.AreEqual("T-z", res.Result.Days[1].Trips[0].Id);
            Assert.AreEqual("T-a", res.Result.Days[1].Trips[1].Id);

            // Ordinal: wielkie litery przed małymi ('K-a' < 'k-b' < 'k-z')
            Assert.AreEqual("K-a", res.Result.Clients[0].ClientId);
            Assert.AreEqual("k-b", res.Result.Clients[1].ClientId);
            Assert.AreEqual("k-z", res.Result.Clients[2].ClientId);

            // Nieopłacone z tym samym EndMinute: ordinal ID ('T-p1' < 'T-p2')
            Assert.AreEqual("T-p1", res.Result.PendingTrips[0].Id);
            Assert.AreEqual("T-p2", res.Result.PendingTrips[1].Id);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var c = TypicalClients();
            var t = TypicalTrips();

            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), null, t).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), c, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, new Settings(" ", FuelPrice, 0, 0, 2), c, t).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, new Settings("Firma ", FuelPrice, 0, 0, 2), c, t).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(fuelPriceGroszPerLiter: -1), c, t).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(windowStartDay: -1), c, t).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(windowStartDay: 3, windowEndDay: 2), c, t).Status);

            // Duplikat klienta / błędne ID / ujemna historia
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(),
                new[] { new Client("K1", 0), new Client("K1", 1) }, Array.Empty<Trip>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(),
                new[] { new Client("K1", -1) }, Array.Empty<Trip>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(),
                new[] { new Client("", 0) }, Array.Empty<Trip>()).Status);

            // Duplikat kursu, obca firma (D102), brak klienta, zły przedział, ujemne wartości, płatność przed końcem
            var oneClient = new[] { new Client("K1", 0) };
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 30, true, 1, 1, 1, 0, 10),
                new Trip("T1", Company, "K1", 40, 50, 60, true, 1, 1, 1, 0, 10)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), oneClient, new[]
            {
                new Trip("T1", "InnaFirma", "K1", 10, 20, 30, true, 1, 1, 1, 0, 10)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), oneClient, new[]
            {
                new Trip("T1", Company, "K-nieznany", 10, 20, 30, true, 1, 1, 1, 0, 10)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 20, 20, 30, true, 1, 1, 1, 0, 10)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 19, true, 1, 1, 1, 0, 10)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 30, true, -1, 1, 1, 0, 10)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 30, true, 1, -1, 1, 0, 10)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 30, true, 1, 1, -1, 0, 10)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 30, true, 1, 1, 1, -1, 10)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 30, true, 1, 1, 1, 0, -1)
            }).Status);

            // Płatność przed początkiem okna [1, 3) -> InvalidData
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalSettings(1L, 3L), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 1439L, true, 1, 1, 1, 0, 10)
            }).Status);
        }

        [Test]
        public void DistinguishesInfeasibleFromInvalidDataAndHandlesOverflow()
        {
            var oneClient = new[] { new Client("K1", 0) };

            // Spadek poniżej minimalnego salda (próg 0 gr): niewykonalne, nie błędne dane.
            var belowFloor = Settle(Pallets, TypicalSettings(0L, 1L, 500L, 1000L, 0L), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 30, true, 100, 100, 1000L, 0L, 400L) // netto -600 -> saldo -100
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, belowFloor.Fit);
            Assert.AreEqual(Outcome.Infeasible, belowFloor.Status);
            Assert.IsNull(belowFloor.Result);

            // Bez progu minimalnego salda ten sam scenariusz jest rozliczany poprawnie.
            var allowNegative = Settle(Pallets, TypicalSettings(0L, 1L, 500L, 1000L, null), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 30, true, 100, 100, 1000L, 0L, 400L)
            });
            Assert.AreEqual(Outcome.Settled, allowNegative.Status);
            Assert.AreEqual(-100L, allowNegative.Result.ClosingBalanceGrosz);

            // Przepełnienie kosztu paliwa (2 L * long.MaxValue) -> Infeasible.
            var fuelOverflow = Settle(Pallets, TypicalSettings(0L, 1L, 0L, long.MaxValue, null), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 30, true, 1, 1, 2000L, 0L, 10L)
            });
            Assert.AreEqual(Outcome.Infeasible, fuelOverflow.Status);
            Assert.IsNull(fuelOverflow.Result);

            // Przepełnienie salda -> Infeasible.
            var balanceOverflow = Settle(Pallets, TypicalSettings(0L, 1L, long.MaxValue, 0L, null), oneClient, new[]
            {
                new Trip("T1", Company, "K1", 10, 20, 30, true, 1, 1, 0L, 0L, 1L)
            });
            Assert.AreEqual(Outcome.Infeasible, balanceOverflow.Status);
            Assert.IsNull(balanceOverflow.Result);

            // Zbyt duży horyzont dni -> Infeasible.
            var hugeWindow = Settle(Pallets, TypicalSettings(0L, MaxReportDays + 1L, 0L, 0L, null), oneClient, Array.Empty<Trip>());
            Assert.AreEqual(Outcome.Infeasible, hugeWindow.Status);
            Assert.IsNull(hugeWindow.Result);

            // Przepełnienie granicy minutowej okna -> Infeasible.
            var minuteOverflow = Settle(Pallets, TypicalSettings(0L, long.MaxValue, 0L, 0L, null), oneClient, Array.Empty<Trip>());
            Assert.AreEqual(Outcome.Infeasible, minuteOverflow.Status);
            Assert.IsNull(minuteOverflow.Result);

            // Przepełnienie licznika stałego klienta -> Infeasible.
            var clientOverflow = Settle(Pallets, TypicalSettings(0L, 1L, 0L, 0L, null),
                new[] { new Client("K1", int.MaxValue) },
                new[] { new Trip("T1", Company, "K1", 10, 20, 30, true, 1, 1, 0L, 0L, 0L) });
            Assert.AreEqual(Outcome.Infeasible, clientOverflow.Status);
            Assert.IsNull(clientOverflow.Result);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var clients = TypicalClients();
            var trips = TypicalTrips();
            var clientsSnapshot = new List<Client>(clients);
            var tripsSnapshot = new List<Trip>(trips);
            var settings = TypicalSettings();

            var first = Settle(Pallets, settings, clients, trips);
            var second = Settle(Pallets, settings, clients, trips);

            Assert.AreEqual(Outcome.Settled, first.Status);
            Assert.AreEqual(Outcome.Settled, second.Status);
            Assert.AreEqual(first.Result.ClosingBalanceGrosz, second.Result.ClosingBalanceGrosz);
            Assert.AreEqual(first.Result.TotalNetGrosz, second.Result.TotalNetGrosz);
            Assert.AreEqual(first.Result.Days.Count, second.Result.Days.Count);
            for (int i = 0; i < first.Result.Days.Count; i++)
            {
                Assert.AreEqual(first.Result.Days[i].ClosingBalanceGrosz, second.Result.Days[i].ClosingBalanceGrosz);
                Assert.AreEqual(first.Result.Days[i].Trips.Count, second.Result.Days[i].Trips.Count);
                for (int j = 0; j < first.Result.Days[i].Trips.Count; j++)
                    Assert.AreEqual(first.Result.Days[i].Trips[j].Id, second.Result.Days[i].Trips[j].Id);
            }

            // Wejście nie zostało zmienione.
            Assert.AreEqual(clientsSnapshot.Count, clients.Count);
            for (int i = 0; i < clients.Count; i++)
                Assert.AreEqual(clientsSnapshot[i].Id, clients[i].Id);
            Assert.AreEqual(tripsSnapshot.Count, trips.Count);
            for (int i = 0; i < trips.Count; i++)
                Assert.AreEqual(tripsSnapshot[i].Id, trips[i].Id);
        }

        [Test]
        public void HandlesEmptyWindowAndEmptyTrips()
        {
            var clients = TypicalClients();
            var emptyTrips = Settle(Pallets, TypicalSettings(0L, 2L, 5000L, FuelPrice, 0L), clients, Array.Empty<Trip>());
            Assert.AreEqual(Outcome.Settled, emptyTrips.Status);
            Assert.AreEqual(2, emptyTrips.Result.Days.Count);
            Assert.AreEqual(5000L, emptyTrips.Result.Days[0].ClosingBalanceGrosz);
            Assert.AreEqual(5000L, emptyTrips.Result.Days[1].ClosingBalanceGrosz);
            Assert.AreEqual(0, emptyTrips.Result.TotalPaidTrips);
            Assert.AreEqual(0, emptyTrips.Result.PendingTrips.Count);

            var emptyWindow = Settle(Pallets, TypicalSettings(2L, 2L, 5000L, FuelPrice, 0L), clients,
                new[] { new Trip("T-late", Company, "K-miod", 2800L, 2870L, 2880L, true, 100L, 100L, 0L, 0L, 1000L) });
            Assert.AreEqual(Outcome.Settled, emptyWindow.Status);
            Assert.AreEqual(0, emptyWindow.Result.Days.Count);
            Assert.AreEqual(5000L, emptyWindow.Result.ClosingBalanceGrosz);
            Assert.AreEqual(1, emptyWindow.Result.PendingTrips.Count);
            Assert.AreEqual(PendingReason.AfterWindow, emptyWindow.Result.PendingTrips[0].Reason);
        }
    }
}
