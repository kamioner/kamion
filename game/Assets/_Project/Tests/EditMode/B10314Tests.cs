using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MarketStallBond;

namespace Game.Tests.EditMode
{
    // B-10314: fikcyjne dane scenariusza jarmarku, kwoty w groszach PLN, czas w minutach
    // symulacji (dzień = minute / 1440). Wszystkie wartości WORKING_VALUE.
    public sealed class B10314Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        const long Day = MinutesPerDay; // 1440

        static Club TypicalClub() => new Club("KlubJarmarkowy", 100000L);

        static List<StallModel> TypicalModels() => new List<StallModel>
        {
            new StallModel("M-standard", 2L * Day, new[]
            {
                new DayRate(0L, 5000L), new DayRate(1L, 7000L), new DayRate(2L, 9000L)
            }),
            new StallModel("M-premium", Day, new[]
            {
                new DayRate(0L, 12000L), new DayRate(1L, 15000L), new DayRate(2L, 18000L)
            })
        };

        static List<Renter> TypicalRenters() => new List<Renter>
        {
            new Renter("R-ania"), new Renter("R-bartek"), new Renter("R-cezary")
        };

        static List<Stall> TypicalStalls() => new List<Stall>
        {
            new Stall("S1", "M-standard"), new Stall("S2", "M-standard"), new Stall("S3", "M-premium")
        };

        // Strumień zdarzeń: wydania i zwroty w kolejności minut (remis 1500 zachowany
        // w kolejności wejścia). now = 4380 (dzień 3, 60. minuta).
        static List<BondEvent> TypicalEvents() => new List<BondEvent>
        {
            new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 100L),
            new BondEvent("E2", EventKind.Issue, "S2", "R-bartek", 1500L),
            new BondEvent("E3", EventKind.Issue, "S3", "R-ania", 1500L),
            new BondEvent("E4", EventKind.Return, "S3", "R-ania", 2000L),
            new BondEvent("E5", EventKind.Issue, "S3", "R-cezary", 3000L),
            new BondEvent("E6", EventKind.Return, "S1", "R-ania", 4000L)
        };

        static (CargoFit.Verdict, Outcome, Report) Typical(long now) =>
            Settle(Pallets, TypicalClub(), TypicalModels(), TypicalRenters(), TypicalStalls(), TypicalEvents(), now);

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Settle(null, TypicalClub(), TypicalModels(), TypicalRenters(),
                TypicalStalls(), TypicalEvents(), 4380L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Item1);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Item2);
            Assert.IsNull(unknownNull.Item3);

            var unknownFlag = Settle((CargoFit.Feature)8, TypicalClub(), TypicalModels(), TypicalRenters(),
                TypicalStalls(), TypicalEvents(), 4380L);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Item1);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Item2);
            Assert.IsNull(unknownFlag.Item3);

            var incompatible = Settle(CargoFit.Feature.None, TypicalClub(), TypicalModels(), TypicalRenters(),
                TypicalStalls(), TypicalEvents(), 4380L);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Item1);
            Assert.AreEqual(Outcome.FitBlocked, incompatible.Item2);
            Assert.IsNull(incompatible.Item3);

            // Bramka przed walidacją: zgodny Fit przechodzi do walidacji nawet przy złych danych.
            var invalid = Settle(Pallets, TypicalClub(), null, TypicalRenters(),
                TypicalStalls(), TypicalEvents(), 4380L);
            Assert.AreEqual(CargoFit.Verdict.Compatible, invalid.Item1);
            Assert.AreEqual(Outcome.InvalidData, invalid.Item2);
            Assert.IsNull(invalid.Item3);
        }

        [Test]
        public void SettlesTypicalScenarioExactly()
        {
            var (fit, status, report) = Typical(4380L);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Settled, status);
            Assert.IsNotNull(report);

            Assert.AreEqual("KlubJarmarkowy", report.ClubId);
            Assert.AreEqual(100000L, report.LimitGrosz);
            Assert.AreEqual(45000L, report.ChargedGrosz); // 5000 + 7000 + 15000 + 18000
            Assert.AreEqual(25000L, report.OpenGrosz);    // S2 (7000) + S3 (18000)
            Assert.AreEqual(1, report.OverdueCount);
            Assert.AreEqual(450m, ToPln(report.ChargedGrosz));
            Assert.AreEqual(250m, ToPln(report.OpenGrosz));

            Assert.AreEqual(3, report.Renters.Count);
            // Wynajmujący po ID ordinal.
            Assert.AreEqual("R-ania", report.Renters[0].RenterId);
            Assert.AreEqual("R-bartek", report.Renters[1].RenterId);
            Assert.AreEqual("R-cezary", report.Renters[2].RenterId);

            var ania = report.Renters[0];
            Assert.AreEqual(0L, ania.OpenGrosz);
            Assert.AreEqual(0L, ania.OverdueGrosz);
            Assert.AreEqual(0, ania.OverdueCount);
            Assert.AreEqual(2, ania.Rentals.Count);
            // Remis po minucie wydania (100 < 1500) — kolejność po IssueMinute, potem ID ordinal.
            var a0 = ania.Rentals[0];
            Assert.AreEqual("E1", a0.Id);
            Assert.AreEqual("S1", a0.StallId);
            Assert.AreEqual("M-standard", a0.ModelId);
            Assert.AreEqual("R-ania", a0.RenterId);
            Assert.AreEqual(100L, a0.IssueMinute);
            Assert.AreEqual(0L, a0.Day);
            Assert.AreEqual(100L + 2L * Day, a0.DueMinute);
            Assert.AreEqual(4000L, a0.EndMinute);
            Assert.AreEqual(5000L, a0.DepositGrosz);
            Assert.AreEqual(RentalState.Returned, a0.State);
            var a1 = ania.Rentals[1];
            Assert.AreEqual("E3", a1.Id);
            Assert.AreEqual("S3", a1.StallId);
            Assert.AreEqual("M-premium", a1.ModelId);
            Assert.AreEqual(1500L, a1.IssueMinute);
            Assert.AreEqual(1L, a1.Day);
            Assert.AreEqual(15000L, a1.DepositGrosz);
            Assert.AreEqual(2000L, a1.EndMinute);
            Assert.AreEqual(RentalState.Returned, a1.State);

            var bartek = report.Renters[1];
            Assert.AreEqual(1, bartek.Rentals.Count);
            var b0 = bartek.Rentals[0];
            Assert.AreEqual("E2", b0.Id);
            Assert.AreEqual("S2", b0.StallId);
            Assert.AreEqual(1500L, b0.IssueMinute);
            Assert.AreEqual(1L, b0.Day);
            Assert.AreEqual(7000L, b0.DepositGrosz);
            Assert.AreEqual(1500L + 2L * Day, b0.DueMinute); // 4380
            Assert.AreEqual(long.MinValue, b0.EndMinute);
            // due == now -> przeterminowane (okno [issue, due) już zamknięte).
            Assert.AreEqual(RentalState.Overdue, b0.State);
            Assert.AreEqual(7000L, bartek.OpenGrosz);
            Assert.AreEqual(7000L, bartek.OverdueGrosz);
            Assert.AreEqual(1, bartek.OverdueCount);

            var cezary = report.Renters[2];
            Assert.AreEqual(1, cezary.Rentals.Count);
            var c0 = cezary.Rentals[0];
            Assert.AreEqual("E5", c0.Id);
            Assert.AreEqual("S3", c0.StallId);
            Assert.AreEqual(3000L, c0.IssueMinute);
            Assert.AreEqual(2L, c0.Day);
            Assert.AreEqual(18000L, c0.DepositGrosz);
            Assert.AreEqual(3000L + Day, c0.DueMinute); // 4440 > 4380 -> jeszcze nie przeterminowane
            Assert.AreEqual(RentalState.Open, c0.State);
            Assert.AreEqual(18000L, cezary.OpenGrosz);
            Assert.AreEqual(0L, cezary.OverdueGrosz);
            Assert.AreEqual(0, cezary.OverdueCount);
        }

        [Test]
        public void BoundaryDepositChargedExactlyToClubLimitIsSettled()
        {
            var club = new Club("KlubGranica", 27000L);
            var events = new List<BondEvent>
            {
                new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 100L),
                new BondEvent("E2", EventKind.Issue, "S2", "R-bartek", 1500L),
                new BondEvent("E3", EventKind.Issue, "S3", "R-ania", 1500L)
            };
            var (fit, status, report) = Settle(Pallets, club, TypicalModels(), TypicalRenters(),
                TypicalStalls(), events, 2000L);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Settled, status);
            Assert.IsNotNull(report);
            // 5000 + 7000 + 15000 = 27000 == limit: naliczone dokładnie do górnego limitu.
            Assert.AreEqual(27000L, report.OpenGrosz);
            Assert.AreEqual(27000L, report.LimitGrosz);

            // Jeden grosz ponad limit -> niewykonalne, bez wyniku.
            var over = Settle(Pallets, new Club("KlubGranica", 26999L), TypicalModels(), TypicalRenters(),
                TypicalStalls(), events, 2000L);
            Assert.AreEqual(Outcome.Infeasible, over.Item2);
            Assert.IsNull(over.Item3);

            // Kolejne wydanie ponad limit (27000 + 9000 > 27000) -> niewykonalne.
            var stalls = TypicalStalls();
            stalls.Add(new Stall("S4", "M-standard"));
            var renters = TypicalRenters();
            var withExtra = new List<BondEvent>(events)
            {
                new BondEvent("E7", EventKind.Issue, "S4", "R-cezary", 3000L)
            };
            var exceeded = Settle(Pallets, club, TypicalModels(), renters, stalls, withExtra, 4000L);
            Assert.AreEqual(Outcome.Infeasible, exceeded.Item2);
            Assert.IsNull(exceeded.Item3);
        }

        [Test]
        public void OverdueBoundaryUsesHalfOpenWindow()
        {
            var models = new List<StallModel>
            {
                new StallModel("M-krotkie", 100L, new[] { new DayRate(0L, 1000L) })
            };
            var stalls = new List<Stall> { new Stall("S1", "M-krotkie") };
            var renters = new List<Renter> { new Renter("R-ania") };
            var issue = new List<BondEvent>
            {
                new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 0L)
            };

            // due = 0 + 100; now = 100 -> [0, 100) zamknięte -> przeterminowane.
            var atDue = Settle(Pallets, new Club("K", 100000L), models, renters, stalls, issue, 100L);
            Assert.AreEqual(Outcome.Settled, atDue.Item2);
            Assert.AreEqual(RentalState.Overdue, atDue.Item3.Renters[0].Rentals[0].State);
            Assert.AreEqual(1, atDue.Item3.OverdueCount);

            // now = 99 -> jeszcze w oknie -> otwarte, nieprzeterminowane.
            var beforeDue = Settle(Pallets, new Club("K", 100000L), models, renters, stalls, issue, 99L);
            Assert.AreEqual(Outcome.Settled, beforeDue.Item2);
            Assert.AreEqual(RentalState.Open, beforeDue.Item3.Renters[0].Rentals[0].State);
            Assert.AreEqual(0, beforeDue.Item3.OverdueCount);
        }

        [Test]
        public void RejectsInvalidData()
        {
            // Parametry globalne.
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), TypicalStalls(), TypicalEvents(), -1L).Item2);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, new Club(null, 100L), TypicalModels(),
                TypicalRenters(), TypicalStalls(), TypicalEvents(), 10L).Item2);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, new Club("K", -1L), TypicalModels(),
                TypicalRenters(), TypicalStalls(), TypicalEvents(), 10L).Item2);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), null,
                TypicalRenters(), TypicalStalls(), TypicalEvents(), 10L).Item2);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                null, TypicalStalls(), TypicalEvents(), 10L).Item2);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), null, TypicalEvents(), 10L).Item2);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), TypicalStalls(), null, 10L).Item2);

            // Modele: ID, duplikaty, zakresy, taryfa.
            foreach (var bad in new[]
            {
                new StallModel(null, Day, new[] { new DayRate(0L, 1L) }),
                new StallModel("", Day, new[] { new DayRate(0L, 1L) }),
                new StallModel(" M1", Day, new[] { new DayRate(0L, 1L) }),
                new StallModel("M1", 0L, new[] { new DayRate(0L, 1L) }),
                new StallModel("M1", -5L, new[] { new DayRate(0L, 1L) }),
                new StallModel("M1", Day, null),
                new StallModel("M1", Day, new DayRate[0]),
                new StallModel("M1", Day, new[] { new DayRate(-1L, 1L) }),
                new StallModel("M1", Day, new[] { new DayRate(0L, -1L) }),
                new StallModel("M1", Day, new[] { new DayRate(0L, 1L), new DayRate(0L, 2L) })
            })
            {
                var res = Settle(Pallets, TypicalClub(), new List<StallModel> { bad }, TypicalRenters(),
                    TypicalStalls(), TypicalEvents(), 10L);
                Assert.AreEqual(Outcome.InvalidData, res.Item2);
                Assert.IsNull(res.Item3);
            }
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(),
                new List<StallModel> { TypicalModels()[0], TypicalModels()[0] }, TypicalRenters(),
                TypicalStalls(), TypicalEvents(), 10L).Item2);

            // Wynajmujący i stoiska: ID, duplikaty, odwołania.
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                new List<Renter> { new Renter("R-x"), new Renter("R-x") }, TypicalStalls(),
                TypicalEvents(), 10L).Item2);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                new List<Renter> { new Renter(" R-x") }, TypicalStalls(), TypicalEvents(), 10L).Item2);
            foreach (var bad in new[]
            {
                new Stall(null, "M-standard"),
                new Stall("S1", null),
                new Stall("S1", "M-brak"),
                new Stall(" S1", "M-standard")
            })
            {
                Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                    TypicalRenters(), new List<Stall> { bad }, TypicalEvents(), 10L).Item2);
            }
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), new List<Stall> { TypicalStalls()[0], TypicalStalls()[0] },
                TypicalEvents(), 10L).Item2);

            // Zdarzenia: ID, rodzaj, odwołania, minuty, kolejność, przepełnienie.
            var validEvents = TypicalEvents();
            foreach (var bad in new[]
            {
                new BondEvent(null, EventKind.Issue, "S1", "R-ania", 0L),
                new BondEvent("E1 ", EventKind.Issue, "S1", "R-ania", 0L),
                new BondEvent("E1", (EventKind)99, "S1", "R-ania", 0L),
                new BondEvent("E1", EventKind.Issue, "S-brak", "R-ania", 0L),
                new BondEvent("E1", EventKind.Issue, "S1", "R-brak", 0L),
                new BondEvent("E1", EventKind.Issue, "S1", "R-ania", -1L),
                new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 4381L) // po now
            })
            {
                Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                    TypicalRenters(), TypicalStalls(), new List<BondEvent> { bad }, 4380L).Item2);
            }
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), TypicalStalls(),
                new List<BondEvent> { validEvents[0], validEvents[0] }, 4380L).Item2); // duplikat ID
            // Naruszona kolejność minut.
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), TypicalStalls(), new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 200L),
                    new BondEvent("E2", EventKind.Issue, "S2", "R-bartek", 100L)
                }, 4380L).Item2);
            // Podwójne wydanie tego samego stoiska.
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), TypicalStalls(), new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 100L),
                    new BondEvent("E2", EventKind.Issue, "S1", "R-bartek", 200L)
                }, 4380L).Item2);
            // Zwrot stoiska, które nie jest wydane / wydane dwa razy.
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), TypicalStalls(), new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Return, "S1", "R-ania", 100L)
                }, 4380L).Item2);
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), TypicalStalls(), new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 100L),
                    new BondEvent("E2", EventKind.Return, "S1", "R-ania", 200L),
                    new BondEvent("E3", EventKind.Return, "S1", "R-ania", 300L)
                }, 4380L).Item2);
            // Zwrot przez innego wynajmującego.
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), TypicalStalls(), new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 100L),
                    new BondEvent("E2", EventKind.Return, "S1", "R-bartek", 200L)
                }, 4380L).Item2);
            // Brak taryfy dla dnia wydania (dzień 5).
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), TypicalModels(),
                TypicalRenters(), TypicalStalls(), new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 5L * Day)
                }, 6L * Day).Item2);
            // Przepełnienie dueMinute: minute = long.MaxValue, max > 0.
            var maxModels = new List<StallModel>
            {
                new StallModel("M-max", 2L, new[] { new DayRate(long.MaxValue / Day, 1L) })
            };
            Assert.AreEqual(Outcome.InvalidData, Settle(Pallets, TypicalClub(), maxModels,
                TypicalRenters(), new List<Stall> { new Stall("S1", "M-max") }, new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Issue, "S1", "R-ania", long.MaxValue)
                }, long.MaxValue).Item2);
        }

        [Test]
        public void DistinguishesInfeasibleFromInvalidData()
        {
            // Puste okno zwrotu [t, t) -> niewykonalne (nie błędne dane).
            var emptyWindow = Settle(Pallets, TypicalClub(), TypicalModels(), TypicalRenters(),
                TypicalStalls(), new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 100L),
                    new BondEvent("E2", EventKind.Return, "S1", "R-ania", 100L)
                }, 4380L);
            Assert.AreEqual(CargoFit.Verdict.Compatible, emptyWindow.Item1);
            Assert.AreEqual(Outcome.Infeasible, emptyWindow.Item2);
            Assert.IsNull(emptyWindow.Item3);

            // Przekroczenie limitu klubu -> niewykonalne.
            var overLimit = Settle(Pallets, new Club("K", 100L), TypicalModels(), TypicalRenters(),
                TypicalStalls(), new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Issue, "S1", "R-ania", 100L) // kaucja 5000 > 100
                }, 4380L);
            Assert.AreEqual(Outcome.Infeasible, overLimit.Item2);
            Assert.IsNull(overLimit.Item3);

            // Zwrot po wydaniu zmniejsza sumę otwartą — limit liczony na bieżąco.
            var reissue = Settle(Pallets, new Club("K", 15000L), TypicalModels(), TypicalRenters(),
                TypicalStalls(), new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Issue, "S3", "R-ania", 1500L),  // 15000 == limit OK
                    new BondEvent("E2", EventKind.Return, "S3", "R-ania", 2000L),   // zwolnienie
                    new BondEvent("E3", EventKind.Issue, "S3", "R-bartek", 3000L)   // 18000 > 15000? nie: day2=18000 > 15000 -> Infeasible
                }, 4380L);
            Assert.AreEqual(Outcome.Infeasible, reissue.Item2);
            Assert.IsNull(reissue.Item3);

            var reissueOk = Settle(Pallets, new Club("K", 20000L), TypicalModels(), TypicalRenters(),
                TypicalStalls(), new List<BondEvent>
                {
                    new BondEvent("E1", EventKind.Issue, "S3", "R-ania", 1500L),  // 15000
                    new BondEvent("E2", EventKind.Return, "S3", "R-ania", 2000L),
                    new BondEvent("E3", EventKind.Issue, "S3", "R-bartek", 3000L)   // 18000 <= 20000 OK
                }, 4380L);
            Assert.AreEqual(Outcome.Settled, reissueOk.Item2);
            Assert.AreEqual(18000L, reissueOk.Item3.OpenGrosz);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var club = TypicalClub();
            var models = TypicalModels();
            var renters = TypicalRenters();
            var stalls = TypicalStalls();
            var events = TypicalEvents();
            var modelsCopy = models.ToArray();
            var rentersCopy = renters.ToArray();
            var stallsCopy = stalls.ToArray();
            var eventsCopy = events.ToArray();

            var first = Typical(4380L);
            var second = Typical(4380L);

            Assert.AreEqual(first.Item1, second.Item1);
            Assert.AreEqual(first.Item2, second.Item2);
            Assert.AreEqual(first.Item3.ChargedGrosz, second.Item3.ChargedGrosz);
            Assert.AreEqual(first.Item3.OpenGrosz, second.Item3.OpenGrosz);
            Assert.AreEqual(first.Item3.OverdueCount, second.Item3.OverdueCount);
            Assert.AreEqual(first.Item3.Renters.Count, second.Item3.Renters.Count);
            for (int i = 0; i < first.Item3.Renters.Count; i++)
            {
                var a = first.Item3.Renters[i];
                var b = second.Item3.Renters[i];
                Assert.AreEqual(a.RenterId, b.RenterId);
                Assert.AreEqual(a.OpenGrosz, b.OpenGrosz);
                Assert.AreEqual(a.OverdueGrosz, b.OverdueGrosz);
                Assert.AreEqual(a.OverdueCount, b.OverdueCount);
                Assert.AreEqual(a.Rentals.Count, b.Rentals.Count);
                for (int j = 0; j < a.Rentals.Count; j++)
                {
                    Assert.AreEqual(a.Rentals[j].Id, b.Rentals[j].Id);
                    Assert.AreEqual(a.Rentals[j].StallId, b.Rentals[j].StallId);
                    Assert.AreEqual(a.Rentals[j].DepositGrosz, b.Rentals[j].DepositGrosz);
                    Assert.AreEqual(a.Rentals[j].State, b.Rentals[j].State);
                    Assert.AreEqual(a.Rentals[j].DueMinute, b.Rentals[j].DueMinute);
                    Assert.AreEqual(a.Rentals[j].EndMinute, b.Rentals[j].EndMinute);
                }
            }

            // Wejście niezmienione.
            CollectionAssert.AreEqual(modelsCopy, models);
            CollectionAssert.AreEqual(rentersCopy, renters);
            CollectionAssert.AreEqual(stallsCopy, stalls);
            CollectionAssert.AreEqual(eventsCopy, events);
            Assert.AreEqual("E1", events[0].Id);
            Assert.AreEqual(100L, events[0].Minute);
            Assert.AreEqual("M-standard", stalls[0].ModelId);
        }

        [Test]
        public void HandlesEmptyEventStream()
        {
            var (fit, status, report) = Settle(Pallets, TypicalClub(), TypicalModels(), TypicalRenters(),
                TypicalStalls(), new List<BondEvent>(), 4380L);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Settled, status);
            Assert.AreEqual(0L, report.ChargedGrosz);
            Assert.AreEqual(0L, report.OpenGrosz);
            Assert.AreEqual(0, report.OverdueCount);
            Assert.AreEqual(0, report.Renters.Count);
        }
    }
}
