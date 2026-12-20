using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using EventKind = Game.Gameplay.HandballGoalieBond.EventKind;
using KitEvent = Game.Gameplay.HandballGoalieBond.KitEvent;
using KitSettlement = Game.Gameplay.HandballGoalieBond.KitSettlement;
using ManifestEntry = Game.Gameplay.HandballGoalieBond.ManifestEntry;
using Outcome = Game.Gameplay.HandballGoalieBond.Outcome;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie handball tournament goalie-kit deposits (grosze, WORKING_VALUE) and
    // continuous whole simulation minutes.
    public sealed class B10114Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static ManifestEntry[] Manifest() => new[]
        {
            new ManifestEntry("KOM-BRAM-UNI", 40000L),  // 400,00 PLN kaucji
            new ManifestEntry("KOM-BRAM-PRO", 75000L),  // 750,00 PLN kaucji
            new ManifestEntry("KOM-BRAM-JUN", 25000L)   // 250,00 PLN kaucji
        };

        private static KitEvent Issue(string id, string kitId, string modelId, long minute) =>
            new KitEvent(EventKind.Issue, id, kitId, modelId, minute, 0L);

        private static KitEvent Return(string id, string kitId, long minute, long damageGrosze) =>
            new KitEvent(EventKind.Return, id, kitId, null, minute, damageGrosze);

        // Rozliczenie w minucie 180; zdarzenia celowo podane poza kolejnością czasową.
        private static KitEvent[] TypicalEvents() => new[]
        {
            Issue("w3", "KB-003", "KOM-BRAM-PRO", 20L),
            Return("z1", "KB-001", 90L, 8000L),
            Issue("w1", "KB-001", "KOM-BRAM-PRO", 10L),
            Return("z2", "KB-002", 180L, 0L),   // zwrot dokładnie w chwili rozliczenia
            Issue("w2", "KB-002", "KOM-BRAM-UNI", 15L),
            Issue("w4", "KB-004", "KOM-BRAM-JUN", 200L), // po rozliczeniu — ignorowane
            Return("z3", "KB-003", 200L, 12000L)         // po rozliczeniu — ignorowane
        };

        [Test]
        public void TypicalSettlementReleasesAndRetainsDeposits()
        {
            var events = TypicalEvents();
            var result = HandballGoalieBond.Evaluate(Pallets, 180L, Manifest(), events);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);

            var report = result.Output;
            Assert.AreEqual(180L, report.SettleMinute);
            Assert.AreEqual(3, report.Kits.Count);
            Assert.AreEqual(3L, report.TotalIssued);
            Assert.AreEqual(2L, report.TotalReturned);
            Assert.AreEqual(190000L, report.TotalDepositGrosze);
            Assert.AreEqual(107000L, report.TotalReleasedGrosze);
            Assert.AreEqual(75000L, report.TotalRetainedGrosze);
            Assert.AreEqual(8000L, report.TotalWithheldGrosze);
            Assert.IsTrue(report.SumConserved);
            Assert.AreEqual(5L, report.EventsApplied);
            Assert.AreEqual(2L, report.EventsIgnored);

            var kb1 = report.Kits[0];
            Assert.AreEqual("KB-001", kb1.KitId);
            Assert.AreEqual("KOM-BRAM-PRO", kb1.ModelId);
            Assert.AreEqual(75000L, kb1.DepositGrosze);
            Assert.IsTrue(kb1.Returned);
            Assert.AreEqual(90L, kb1.ReturnMinute.Value);
            Assert.AreEqual("z1", kb1.ReturnEventId);
            Assert.AreEqual(8000L, kb1.DamageGrosze);
            Assert.AreEqual(8000L, kb1.WithheldGrosze);
            Assert.AreEqual(67000L, kb1.ReleasedGrosze);
            Assert.AreEqual(0L, kb1.RetainedGrosze);

            var kb2 = report.Kits[1];
            Assert.AreEqual("KB-002", kb2.KitId);
            Assert.AreEqual(40000L, kb2.DepositGrosze);
            Assert.IsTrue(kb2.Returned);
            Assert.AreEqual(180L, kb2.ReturnMinute.Value);
            Assert.AreEqual("z2", kb2.ReturnEventId);
            Assert.AreEqual(0L, kb2.WithheldGrosze);
            Assert.AreEqual(40000L, kb2.ReleasedGrosze);
            Assert.AreEqual(0L, kb2.RetainedGrosze);

            var kb3 = report.Kits[2];
            Assert.AreEqual("KB-003", kb3.KitId);
            Assert.AreEqual(75000L, kb3.DepositGrosze);
            Assert.IsFalse(kb3.Returned);
            Assert.IsNull(kb3.ReturnMinute);
            Assert.IsNull(kb3.ReturnEventId);
            Assert.AreEqual(0L, kb3.WithheldGrosze);
            Assert.AreEqual(0L, kb3.ReleasedGrosze);
            Assert.AreEqual(75000L, kb3.RetainedGrosze);
        }

        [Test]
        public void EdgeDamageExceedsSingleKitDepositClampsWithholding()
        {
            // Próba graniczna: koszt uszkodzenia przewyższa kaucję jednego kompletu.
            var manifest = new[]
            {
                new ManifestEntry("KOM-UNI", 50000L),
                new ManifestEntry("KOM-BRAM", 60000L)
            };
            var events = new[]
            {
                Issue("w1", "KB-1", "KOM-UNI", 5L),
                Issue("w2", "KB-2", "KOM-BRAM", 6L),
                Return("z1", "KB-1", 100L, 120000L),          // 1200,00 PLN > kaucja 500,00 PLN
                Return("z2", "KB-2", 100L, long.MaxValue)     // skrajny koszt
            };

            var result = HandballGoalieBond.Evaluate(Pallets, 100L, manifest, events);

            Assert.AreEqual(Outcome.Settled, result.Status);
            var report = result.Output;
            Assert.AreEqual(2, report.Kits.Count);

            var kb1 = report.Kits[0];
            Assert.AreEqual("KB-1", kb1.KitId);
            Assert.AreEqual(120000L, kb1.DamageGrosze);
            Assert.AreEqual(50000L, kb1.WithheldGrosze);  // ograniczone do kaucji
            Assert.AreEqual(0L, kb1.ReleasedGrosze);
            Assert.AreEqual(0L, kb1.RetainedGrosze);

            var kb2 = report.Kits[1];
            Assert.AreEqual("KB-2", kb2.KitId);
            Assert.AreEqual(60000L, kb2.WithheldGrosze);
            Assert.AreEqual(0L, kb2.ReleasedGrosze);

            Assert.AreEqual(110000L, report.TotalDepositGrosze);
            Assert.AreEqual(0L, report.TotalReleasedGrosze);
            Assert.AreEqual(0L, report.TotalRetainedGrosze);
            Assert.AreEqual(110000L, report.TotalWithheldGrosze);
            Assert.IsTrue(report.SumConserved);
        }

        [Test]
        public void SettlementWindowIncludesSettleMinuteAndIgnoresLaterEvents()
        {
            var manifest = new[] { new ManifestEntry("KOM-BRAM-UNI", 30000L) };
            var events = new[]
            {
                Return("z-late", "KB-1", 61L, 7000L),  // zwrot po rozliczeniu — ignorowany
                Issue("w2", "KB-2", "KOM-BRAM-UNI", 61L), // wydanie po rozliczeniu — ignorowane
                Issue("w1", "KB-1", "KOM-BRAM-UNI", 60L), // wydanie w chwili rozliczenia — uwzględnione
                Return("z1", "KB-1", 60L, 1000L)       // zwrot w chwili rozliczenia — uwzględniony
            };

            var result = HandballGoalieBond.Evaluate(Pallets, 60L, manifest, events);

            Assert.AreEqual(Outcome.Settled, result.Status);
            var report = result.Output;
            Assert.AreEqual(1, report.Kits.Count);
            Assert.AreEqual(1L, report.TotalIssued);
            Assert.AreEqual(1L, report.TotalReturned);
            Assert.AreEqual(30000L, report.TotalDepositGrosze);
            Assert.AreEqual(1000L, report.TotalWithheldGrosze);
            Assert.AreEqual(29000L, report.TotalReleasedGrosze);
            Assert.AreEqual(0L, report.TotalRetainedGrosze);
            Assert.IsTrue(report.SumConserved);
            Assert.AreEqual(2L, report.EventsApplied);
            Assert.AreEqual(2L, report.EventsIgnored);
            Assert.AreEqual(60L, report.Kits[0].ReturnMinute.Value);
        }

        [Test]
        public void CargoFitVerdictsRunBeforeValidation()
        {
            var unknownNull = HandballGoalieBond.Evaluate(null, 10L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = HandballGoalieBond.Evaluate((CargoFit.Feature)8, 10L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var none = HandballGoalieBond.Evaluate(CargoFit.Feature.None, 10L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, none.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);
            Assert.IsNull(none.Output);

            var refrigeration = HandballGoalieBond.Evaluate(CargoFit.Feature.Refrigeration, 10L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, refrigeration.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, refrigeration.Status);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, refrigeration.MissingFeatures);
            Assert.IsNull(refrigeration.Output);

            var compatible = HandballGoalieBond.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration, 10L,
                Array.Empty<ManifestEntry>(), Array.Empty<KitEvent>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.FitStatus);
            Assert.AreEqual(Outcome.Settled, compatible.Status);
            Assert.IsNotNull(compatible.Output);
            Assert.AreEqual(0, compatible.Output.Kits.Count);
            Assert.AreEqual(0L, compatible.Output.TotalDepositGrosze);
            Assert.IsTrue(compatible.Output.SumConserved);
        }

        [Test]
        public void RejectsInvalidIdsReferencesRangesDuplicatesAndOverflow()
        {
            var manifest = Manifest();
            var okEvents = new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 10L) };

            var invalidCases = new List<HandballGoalieBond.Result>
            {
                HandballGoalieBond.Evaluate(Pallets, -1L, manifest, okEvents),
                HandballGoalieBond.Evaluate(Pallets, 10L, null, okEvents),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, null),
                HandballGoalieBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry(null, 100L) }, okEvents),
                HandballGoalieBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry(" ", 100L) }, okEvents),
                HandballGoalieBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry("KOM-X ", 100L) }, okEvents),
                HandballGoalieBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry("KOM-BRAM-UNI", 100L), new ManifestEntry("KOM-BRAM-UNI", 200L) }, okEvents),
                HandballGoalieBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry("KOM-ZERO", 0L) }, okEvents),
                HandballGoalieBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry("KOM-NEG", -5L) }, okEvents),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("", "KB-1", "KOM-BRAM-PRO", 10L) }),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1 ", "KB-1", "KOM-BRAM-PRO", 10L) }),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, new[] { okEvents[0], okEvents[0] }),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1", null, "KOM-BRAM-PRO", 10L) }),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", -1L) }),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, new[] { new KitEvent((EventKind)99, "w1", "KB-1", "KOM-BRAM-PRO", 10L, 0L) }),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAK", 10L) }),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 10L), Issue("w2", "KB-1", "KOM-BRAM-UNI", 20L) }),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, new[] { Return("z1", "KB-999", 20L, 0L) }),
                HandballGoalieBond.Evaluate(Pallets, 10L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 10L), Return("z1", "KB-1", 20L, -1L) }),
                // zwrot przed wydaniem w oknie rozliczenia
                HandballGoalieBond.Evaluate(Pallets, 100L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 50L), Return("z1", "KB-1", 40L, 0L) }),
                // ponowny zwrot tego samego kompletu — odrzucony
                HandballGoalieBond.Evaluate(Pallets, 100L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 10L), Return("z1", "KB-1", 20L, 0L), Return("z2", "KB-1", 30L, 0L) }),
                // zwrot w oknie kompletu wydanego dopiero po rozliczeniu
                HandballGoalieBond.Evaluate(Pallets, 100L, manifest, new[] { Issue("w1", "KB-1", "KOM-BRAM-PRO", 200L), Return("z1", "KB-1", 50L, 0L) }),
                // przepełnienie long przy sumie kaucji
                HandballGoalieBond.Evaluate(Pallets, 10L, new[] { new ManifestEntry("A", long.MaxValue), new ManifestEntry("B", long.MaxValue) },
                    new[] { Issue("w1", "KB-1", "A", 1L), Issue("w2", "KB-2", "B", 2L) })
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
        public void SumIsConservedPerKitAndInTotal()
        {
            var events = new[]
            {
                Issue("w1", "KB-1", "KOM-BRAM-PRO", 10L),
                Issue("w2", "KB-2", "KOM-BRAM-UNI", 12L),
                Issue("w3", "KB-3", "KOM-BRAM-JUN", 14L),
                Return("z1", "KB-1", 80L, 5000L),
                Return("z2", "KB-2", 170L, 999999L) // powyżej kaucji — docięte
            };

            var result = HandballGoalieBond.Evaluate(Pallets, 180L, Manifest(), events);

            Assert.AreEqual(Outcome.Settled, result.Status);
            var report = result.Output;
            long released = 0L, retained = 0L, withheld = 0L, deposit = 0L;
            foreach (KitSettlement kit in report.Kits)
            {
                Assert.AreEqual(kit.DepositGrosze,
                    kit.ReleasedGrosze + kit.RetainedGrosze + kit.WithheldGrosze,
                    $"per-kit conservation failed for {kit.KitId}");
                if (kit.Returned)
                {
                    Assert.LessOrEqual(kit.WithheldGrosze, kit.DepositGrosze);
                    Assert.AreEqual(kit.DepositGrosze - kit.WithheldGrosze, kit.ReleasedGrosze);
                }
                else
                {
                    Assert.AreEqual(kit.DepositGrosze, kit.RetainedGrosze);
                }

                released += kit.ReleasedGrosze;
                retained += kit.RetainedGrosze;
                withheld += kit.WithheldGrosze;
                deposit += kit.DepositGrosze;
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
            var originalEvents = (KitEvent[])events.Clone();

            var first = HandballGoalieBond.Evaluate(Pallets, 180L, manifest, events);
            var second = HandballGoalieBond.Evaluate(Pallets, 180L, manifest, events);

            Assert.AreEqual(Outcome.Settled, first.Status);
            Assert.AreEqual(Outcome.Settled, second.Status);
            Assert.AreEqual(first.Output.Kits.Count, second.Output.Kits.Count);
            for (int i = 0; i < first.Output.Kits.Count; i++)
            {
                Assert.AreEqual(first.Output.Kits[i].KitId, second.Output.Kits[i].KitId);
                Assert.AreEqual(first.Output.Kits[i].ReleasedGrosze, second.Output.Kits[i].ReleasedGrosze);
                Assert.AreEqual(first.Output.Kits[i].RetainedGrosze, second.Output.Kits[i].RetainedGrosze);
                Assert.AreEqual(first.Output.Kits[i].WithheldGrosze, second.Output.Kits[i].WithheldGrosze);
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
