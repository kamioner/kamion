using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using EventKind = Game.Gameplay.FloorballStickBond.EventKind;
using ManifestEntry = Game.Gameplay.FloorballStickBond.ManifestEntry;
using Outcome = Game.Gameplay.FloorballStickBond.Outcome;
using StickEvent = Game.Gameplay.FloorballStickBond.StickEvent;
using StickSettlement = Game.Gameplay.FloorballStickBond.StickSettlement;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie floorball tournament deposits (grosze, WORKING_VALUE) and
    // continuous whole simulation minutes.
    public sealed class B9914Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static ManifestEntry[] Manifest() => new[]
        {
            new ManifestEntry("KIJ-UNI-95", 30000L),   // 300,00 PLN kaucji
            new ManifestEntry("KIJ-UNI-100", 45000L),  // 450,00 PLN kaucji
            new ManifestEntry("KIJ-BRAM-104", 60000L)  // 600,00 PLN kaucji (bramkarz)
        };

        private static StickEvent Issue(string id, string stickId, string modelId, long minute) =>
            new StickEvent(EventKind.Issue, id, stickId, modelId, minute, 0L);

        private static StickEvent Return(string id, string stickId, long minute, long damageGrosze) =>
            new StickEvent(EventKind.Return, id, stickId, null, minute, damageGrosze);

        // Rozliczenie w minucie 180; zdarzenia celowo podane poza kolejnością czasową.
        private static StickEvent[] TypicalEvents() => new[]
        {
            Issue("w3", "K-003", "KIJ-UNI-100", 20L),
            Return("z1", "K-001", 90L, 5000L),
            Issue("w1", "K-001", "KIJ-UNI-100", 10L),
            Return("z2", "K-002", 180L, 0L),   // zwrot dokładnie w chwili rozliczenia
            Issue("w2", "K-002", "KIJ-UNI-95", 15L),
            Issue("w4", "K-004", "KIJ-BRAM-104", 200L), // po rozliczeniu — ignorowane
            Return("z3", "K-003", 200L, 9000L)          // po rozliczeniu — ignorowane
        };

        [Test]
        public void TypicalSettlementReleasesAndRetainsDeposits()
        {
            var events = TypicalEvents();
            var result = FloorballStickBond.Evaluate(Pallets, 180L, Manifest(), events);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);

            var report = result.Output;
            Assert.AreEqual(180L, report.SettleMinute);
            Assert.AreEqual(3, report.Sticks.Count);
            Assert.AreEqual(3L, report.TotalIssued);
            Assert.AreEqual(2L, report.TotalReturned);
            Assert.AreEqual(120000L, report.TotalDepositGrosze);
            Assert.AreEqual(70000L, report.TotalReleasedGrosze);
            Assert.AreEqual(45000L, report.TotalRetainedGrosze);
            Assert.AreEqual(5000L, report.TotalWithheldGrosze);
            Assert.IsTrue(report.SumConserved);
            Assert.AreEqual(5L, report.EventsApplied);
            Assert.AreEqual(2L, report.EventsIgnored);

            var k1 = report.Sticks[0];
            Assert.AreEqual("K-001", k1.StickId);
            Assert.AreEqual("KIJ-UNI-100", k1.ModelId);
            Assert.AreEqual(45000L, k1.DepositGrosze);
            Assert.IsTrue(k1.Returned);
            Assert.AreEqual(90L, k1.ReturnMinute.Value);
            Assert.AreEqual("z1", k1.ReturnEventId);
            Assert.AreEqual(5000L, k1.DamageGrosze);
            Assert.AreEqual(5000L, k1.WithheldGrosze);
            Assert.AreEqual(40000L, k1.ReleasedGrosze);
            Assert.AreEqual(0L, k1.RetainedGrosze);

            var k2 = report.Sticks[1];
            Assert.AreEqual("K-002", k2.StickId);
            Assert.AreEqual(30000L, k2.DepositGrosze);
            Assert.IsTrue(k2.Returned);
            Assert.AreEqual(180L, k2.ReturnMinute.Value);
            Assert.AreEqual("z2", k2.ReturnEventId);
            Assert.AreEqual(0L, k2.WithheldGrosze);
            Assert.AreEqual(30000L, k2.ReleasedGrosze);
            Assert.AreEqual(0L, k2.RetainedGrosze);

            var k3 = report.Sticks[2];
            Assert.AreEqual("K-003", k3.StickId);
            Assert.AreEqual(45000L, k3.DepositGrosze);
            Assert.IsFalse(k3.Returned);
            Assert.IsNull(k3.ReturnMinute);
            Assert.IsNull(k3.ReturnEventId);
            Assert.AreEqual(0L, k3.WithheldGrosze);
            Assert.AreEqual(0L, k3.ReleasedGrosze);
            Assert.AreEqual(45000L, k3.RetainedGrosze);
        }

        [Test]
        public void EdgeDamageExceedsSingleStickDepositClampsWithholding()
        {
            // Próba graniczna: koszt uszkodzenia przewyższa kaucję jednego kija.
            var manifest = new[]
            {
                new ManifestEntry("KIJ-UNI-100", 50000L),
                new ManifestEntry("KIJ-BRAM-104", 60000L)
            };
            var events = new[]
            {
                Issue("w1", "K-1", "KIJ-UNI-100", 5L),
                Issue("w2", "K-2", "KIJ-BRAM-104", 6L),
                Return("z1", "K-1", 100L, 120000L),          // 1200,00 PLN > kaucja 500,00 PLN
                Return("z2", "K-2", 100L, long.MaxValue)     // skrajny koszt
            };

            var result = FloorballStickBond.Evaluate(Pallets, 100L, manifest, events);

            Assert.AreEqual(Outcome.Settled, result.Status);
            var report = result.Output;
            Assert.AreEqual(2, report.Sticks.Count);

            var k1 = report.Sticks[0];
            Assert.AreEqual("K-1", k1.StickId);
            Assert.AreEqual(120000L, k1.DamageGrosze);
            Assert.AreEqual(50000L, k1.WithheldGrosze);  // ograniczone do kaucji
            Assert.AreEqual(0L, k1.ReleasedGrosze);
            Assert.AreEqual(0L, k1.RetainedGrosze);

            var k2 = report.Sticks[1];
            Assert.AreEqual("K-2", k2.StickId);
            Assert.AreEqual(60000L, k2.WithheldGrosze);
            Assert.AreEqual(0L, k2.ReleasedGrosze);

            Assert.AreEqual(110000L, report.TotalDepositGrosze);
            Assert.AreEqual(0L, report.TotalReleasedGrosze);
            Assert.AreEqual(0L, report.TotalRetainedGrosze);
            Assert.AreEqual(110000L, report.TotalWithheldGrosze);
            Assert.IsTrue(report.SumConserved);
        }

        [Test]
        public void SettlementWindowIncludesSettleMinuteAndIgnoresLaterEvents()
        {
            var manifest = new[] { new ManifestEntry("KIJ-UNI-95", 30000L) };
            var events = new[]
            {
                Return("z-late", "K-1", 61L, 7000L),  // ponowny zwrot po rozliczeniu — ignorowany
                Issue("w2", "K-2", "KIJ-UNI-95", 61L), // wydanie po rozliczeniu — ignorowane
                Return("z1", "K-1", 60L, 1000L),      // zwrot w chwili rozliczenia — uwzględniony
                Issue("w1", "K-1", "KIJ-UNI-95", 60L)  // wydanie w chwili rozliczenia — uwzględnione
            };

            var result = FloorballStickBond.Evaluate(Pallets, 60L, manifest, events);

            Assert.AreEqual(Outcome.Settled, result.Status);
            var report = result.Output;
            Assert.AreEqual(1, report.Sticks.Count);
            Assert.AreEqual(1L, report.TotalIssued);
            Assert.AreEqual(1L, report.TotalReturned);
            Assert.AreEqual(30000L, report.TotalDepositGrosze);
            Assert.AreEqual(1000L, report.TotalWithheldGrosze);
            Assert.AreEqual(29000L, report.TotalReleasedGrosze);
            Assert.AreEqual(0L, report.TotalRetainedGrosze);
            Assert.IsTrue(report.SumConserved);
            Assert.AreEqual(2L, report.EventsApplied);
            Assert.AreEqual(2L, report.EventsIgnored);
            Assert.AreEqual(60L, report.Sticks[0].ReturnMinute.Value);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = FloorballStickBond.Evaluate(null, 10L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = FloorballStickBond.Evaluate((CargoFit.Feature)8, 10L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var none = FloorballStickBond.Evaluate(CargoFit.Feature.None, 10L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.Output);

            var refrigeration = FloorballStickBond.Evaluate(CargoFit.Feature.Refrigeration, 10L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, refrigeration.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, refrigeration.MissingFeatures);
            Assert.IsNull(refrigeration.Output);

            var compatible = FloorballStickBond.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration, 10L,
                Array.Empty<ManifestEntry>(), Array.Empty<StickEvent>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.FitStatus);
            Assert.AreEqual(Outcome.Settled, compatible.Status);
            Assert.IsNotNull(compatible.Output);
            Assert.AreEqual(0, compatible.Output.Sticks.Count);
            Assert.AreEqual(0L, compatible.Output.TotalDepositGrosze);
            Assert.IsTrue(compatible.Output.SumConserved);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesDuplicatesAndOverflow()
        {
            var manifest = Manifest();
            var okEvents = new[] { Issue("w1", "K-1", "KIJ-UNI-100", 10L) };

            var invalidCases = new List<FloorballStickBond.Result>
            {
                FloorballStickBond.Evaluate(Pallets, -1L, manifest, okEvents),
                FloorballStickBond.Evaluate(Pallets, 10L, null, okEvents),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, null),
                FloorballStickBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry(null, 100L) }, okEvents),
                FloorballStickBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry(" ", 100L) }, okEvents),
                FloorballStickBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry("KIJ-X ", 100L) }, okEvents),
                FloorballStickBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry("KIJ-UNI-95", 100L), new ManifestEntry("KIJ-UNI-95", 200L) }, okEvents),
                FloorballStickBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry("KIJ-ZERO", 0L) }, okEvents),
                FloorballStickBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry("KIJ-NEG", -5L) }, okEvents),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("", "K-1", "KIJ-UNI-100", 10L) }),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1 ", "K-1", "KIJ-UNI-100", 10L) }),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, new[] { okEvents[0], okEvents[0] }),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1", null, "KIJ-UNI-100", 10L) }),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1", "K-1", "KIJ-UNI-100", -1L) }),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, new[] { new StickEvent((EventKind)99, "w1", "K-1", "KIJ-UNI-100", 10L, 0L) }),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1", "K-1", "KIJ-BRAK", 10L) }),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1", "K-1", "KIJ-UNI-100", 10L), Issue("w2", "K-1", "KIJ-UNI-95", 20L) }),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, new[] { Return("z1", "K-999", 20L, 0L) }),
                FloorballStickBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1", "K-1", "KIJ-UNI-100", 10L), Return("z1", "K-1", 20L, -1L) }),
                // zwrot przed wydaniem w oknie rozliczenia
                FloorballStickBond.Evaluate(Pallets, 100L, manifest, new[] { Issue("w1", "K-1", "KIJ-UNI-100", 50L), Return("z1", "K-1", 40L, 0L) }),
                // ponowny zwrot tego samego kija — odrzucony
                FloorballStickBond.Evaluate(Pallets, 100L, manifest, new[] { Issue("w1", "K-1", "KIJ-UNI-100", 10L), Return("z1", "K-1", 20L, 0L), Return("z2", "K-1", 30L, 0L) }),
                // zwrot w oknie kija wydanego dopiero po rozliczeniu
                FloorballStickBond.Evaluate(Pallets, 100L, manifest, new[] { Issue("w1", "K-1", "KIJ-UNI-100", 200L), Return("z1", "K-1", 50L, 0L) }),
                // przepełnienie long przy sumie kaucji
                FloorballStickBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry("A", long.MaxValue), new ManifestEntry("B", long.MaxValue) },
                    new[] { Issue("w1", "K-1", "A", 1L), Issue("w2", "K-2", "B", 2L) })
            };

            foreach (var invalid in invalidCases)
            {
                Assert.AreEqual(CargoFit.Verdict.Compatible, invalid.FitStatus);
                Assert.AreEqual(Outcome.InvalidData, invalid.Status);
                Assert.IsFalse(string.IsNullOrEmpty(invalid.Error));
                Assert.IsNull(invalid.Output);
            }
        }

        [Test]
        public void SumIsConservedPerStickAndInTotal()
        {
            var events = new[]
            {
                Issue("w1", "K-1", "KIJ-UNI-100", 10L),
                Issue("w2", "K-2", "KIJ-UNI-95", 12L),
                Issue("w3", "K-3", "KIJ-BRAM-104", 14L),
                Return("z1", "K-1", 80L, 5000L),
                Return("z2", "K-2", 170L, 999999L) // powyżej kaucji — docięte
            };

            var result = FloorballStickBond.Evaluate(Pallets, 180L, Manifest(), events);

            Assert.AreEqual(Outcome.Settled, result.Status);
            var report = result.Output;
            long released = 0L, retained = 0L, withheld = 0L, deposit = 0L;
            foreach (StickSettlement stick in report.Sticks)
            {
                Assert.AreEqual(stick.DepositGrosze,
                    stick.ReleasedGrosze + stick.RetainedGrosze + stick.WithheldGrosze,
                    $"per-stick conservation failed for {stick.StickId}");
                if (stick.Returned)
                {
                    Assert.LessOrEqual(stick.WithheldGrosze, stick.DepositGrosze);
                    Assert.AreEqual(stick.DepositGrosze - stick.WithheldGrosze, stick.ReleasedGrosze);
                }
                else
                {
                    Assert.AreEqual(stick.DepositGrosze, stick.RetainedGrosze);
                }

                released += stick.ReleasedGrosze;
                retained += stick.RetainedGrosze;
                withheld += stick.WithheldGrosze;
                deposit += stick.DepositGrosze;
            }

            Assert.AreEqual(deposit, report.TotalDepositGrosze);
            Assert.AreEqual(released, report.TotalReleasedGrosze);
            Assert.AreEqual(retained, report.TotalRetainedGrosze);
            Assert.AreEqual(withheld, report.TotalWithheldGrosze);
            Assert.AreEqual(report.TotalDepositGrosze,
                report.TotalReleasedGrosze + report.TotalRetainedGrosze + report.TotalWithheldGrosze);
            Assert.IsTrue(report.SumConserved);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var manifest = Manifest();
            var events = TypicalEvents();
            var originalManifest = (ManifestEntry[])manifest.Clone();
            var originalEvents = (StickEvent[])events.Clone();

            var first = FloorballStickBond.Evaluate(Pallets, 180L, manifest, events);
            var second = FloorballStickBond.Evaluate(Pallets, 180L, manifest, events);

            Assert.AreEqual(Outcome.Settled, first.Status);
            Assert.AreEqual(Outcome.Settled, second.Status);
            Assert.AreEqual(first.Output.Sticks.Count, second.Output.Sticks.Count);
            for (int i = 0; i < first.Output.Sticks.Count; i++)
            {
                Assert.AreEqual(first.Output.Sticks[i].StickId, second.Output.Sticks[i].StickId);
                Assert.AreEqual(first.Output.Sticks[i].ReleasedGrosze, second.Output.Sticks[i].ReleasedGrosze);
                Assert.AreEqual(first.Output.Sticks[i].RetainedGrosze, second.Output.Sticks[i].RetainedGrosze);
                Assert.AreEqual(first.Output.Sticks[i].WithheldGrosze, second.Output.Sticks[i].WithheldGrosze);
            }

            Assert.AreEqual(first.Output.TotalDepositGrosze, second.Output.TotalDepositGrosze);
            Assert.AreEqual(first.Output.TotalReleasedGrosze, second.Output.TotalReleasedGrosze);
            Assert.AreEqual(first.Output.TotalRetainedGrosze, second.Output.TotalRetainedGrosze);
            Assert.AreEqual(first.Output.TotalWithheldGrosze, second.Output.TotalWithheldGrosze);
            Assert.AreEqual(first.Output.SumConserved, second.Output.SumConserved);
            Assert.AreEqual(first.Output.EventsApplied, second.Output.EventsApplied);
            Assert.AreEqual(first.Output.EventsIgnored, second.Output.EventsIgnored);
            CollectionAssert.AreEqual(originalManifest, manifest);
            CollectionAssert.AreEqual(originalEvents, events);
        }
    }
}
