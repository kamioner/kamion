using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryBowBond;

namespace Game.Tests.EditMode
{
    // B-10214: fikcyjny scenariusz turnieju łuczniczego na Podlasiu.
    // Wszystkie kwoty w groszach, czas w ciągłych minutach symulacji (WORKING_VALUE).
    public sealed class B10214Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        const long RecurveDeposit = 35000L;   // 350,00 PLN (WORKING_VALUE)
        const long CompoundDeposit = 80000L;  // 800,00 PLN (WORKING_VALUE)

        static ManifestEntry[] TypicalManifest() => new[]
        {
            new ManifestEntry("M-REK", RecurveDeposit),
            new ManifestEntry("M-BLOCZ", CompoundDeposit)
        };

        static BowEvent[] TypicalEvents() => new[]
        {
            // Zdarzenia podane celowo poza kolejnością chronologiczną.
            new BowEvent(EventKind.Return, "EV-R03-LATE", "B-03", null, 121L, 0L),
            new BowEvent(EventKind.Issue, "EV-I03", "B-03", "M-REK", 20L, 0L),
            new BowEvent(EventKind.Return, "EV-R01-EXACT", "B-01", null, 120L, 12500L),
            new BowEvent(EventKind.Issue, "EV-I02", "B-02", "M-REK", 10L, 0L),
            new BowEvent(EventKind.Return, "EV-R02", "B-02", null, 50L, 0L),
            new BowEvent(EventKind.Issue, "EV-I01", "B-01", "M-BLOCZ", 15L, 0L),
            new BowEvent(EventKind.Issue, "EV-I04-LATE", "B-04", "M-REK", 130L, 0L)
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Evaluate(null, -1L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.AreEqual(0, unknownNull.MissingFeatures.Count);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Evaluate((CargoFit.Feature)8, 120L, TypicalManifest(), TypicalEvents());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatibleNone = Evaluate(CargoFit.Feature.None, -5L, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleNone.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleNone.Status);
            Assert.AreEqual(1, incompatibleNone.MissingFeatures.Count);
            Assert.AreEqual(CargoFit.Feature.Pallets, incompatibleNone.MissingFeatures[0]);
            Assert.IsNull(incompatibleNone.Output);

            var incompatibleRef = Evaluate(CargoFit.Feature.Refrigeration, 120L, TypicalManifest(), TypicalEvents());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatibleRef.FitStatus);
            Assert.AreEqual(Outcome.FitBlocked, incompatibleRef.Status);
            Assert.AreEqual(1, incompatibleRef.MissingFeatures.Count);
            Assert.AreEqual(CargoFit.Feature.Pallets, incompatibleRef.MissingFeatures[0]);
            Assert.IsNull(incompatibleRef.Output);

            var compatible = Evaluate(CargoFit.Feature.Pallets | CargoFit.Feature.LooseBulk, 120L, TypicalManifest(), TypicalEvents());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.FitStatus);
            Assert.AreEqual(Outcome.Settled, compatible.Status);
            Assert.AreEqual(0, compatible.MissingFeatures.Count);
            Assert.IsNotNull(compatible.Output);
        }

        [Test]
        public void SettlesTypicalScenarioWithBoundaryReturnAndPreservesSum()
        {
            var result = Evaluate(Pallets, 120L, TypicalManifest(), TypicalEvents());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.FitStatus);
            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.IsNull(result.Error);
            Assert.IsNotNull(result.Output);

            var report = result.Output;
            Assert.AreEqual(120L, report.SettleMinute);
            Assert.AreEqual(3L, report.TotalIssued);
            Assert.AreEqual(2L, report.TotalReturned);
            Assert.AreEqual(150000L, report.TotalDepositGrosze);
            Assert.AreEqual(102500L, report.TotalReleasedGrosze);
            Assert.AreEqual(35000L, report.TotalRetainedGrosze);
            Assert.AreEqual(12500L, report.TotalWithheldGrosze);
            Assert.AreEqual(0L, report.TotalUncoveredRepairGrosze);
            Assert.IsTrue(report.SumConserved);
            Assert.AreEqual(5L, report.EventsApplied);
            Assert.AreEqual(2L, report.EventsIgnored);
            Assert.AreEqual(3, report.Bows.Count);

            // B-01: zwrócony dokładnie w chwili rozliczenia (120), potrącenie 12500.
            var b01 = report.Bows[0];
            Assert.AreEqual("B-01", b01.BowId);
            Assert.AreEqual("M-BLOCZ", b01.ModelId);
            Assert.AreEqual(80000L, b01.DepositGrosze);
            Assert.IsTrue(b01.Returned);
            Assert.AreEqual(120L, b01.ReturnMinute);
            Assert.AreEqual("EV-R01-EXACT", b01.ReturnEventId);
            Assert.AreEqual(12500L, b01.RepairGrosze);
            Assert.AreEqual(0L, b01.UncoveredRepairGrosze);
            Assert.AreEqual(12500L, b01.WithheldGrosze);
            Assert.AreEqual(67500L, b01.ReleasedGrosze);
            Assert.AreEqual(0L, b01.RetainedGrosze);

            // B-02: zwrócony bez uszkodzeń.
            var b02 = report.Bows[1];
            Assert.AreEqual("B-02", b02.BowId);
            Assert.AreEqual("M-REK", b02.ModelId);
            Assert.IsTrue(b02.Returned);
            Assert.AreEqual(50L, b02.ReturnMinute);
            Assert.AreEqual(0L, b02.WithheldGrosze);
            Assert.AreEqual(35000L, b02.ReleasedGrosze);
            Assert.AreEqual(0L, b02.RetainedGrosze);

            // B-03: zwrot dopiero w minucie 121 (po rozliczeniu) -> kaucja zatrzymana.
            var b03 = report.Bows[2];
            Assert.AreEqual("B-03", b03.BowId);
            Assert.AreEqual("M-REK", b03.ModelId);
            Assert.IsFalse(b03.Returned);
            Assert.IsNull(b03.ReturnMinute);
            Assert.IsNull(b03.ReturnEventId);
            Assert.AreEqual(0L, b03.WithheldGrosze);
            Assert.AreEqual(0L, b03.ReleasedGrosze);
            Assert.AreEqual(35000L, b03.RetainedGrosze);
        }

        [Test]
        public void RepairCostExceedingDepositCapsWithholdingAtSingleBowBond()
        {
            var events = new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-OVER", "M-REK", 10L, 0L),
                new BowEvent(EventKind.Issue, "I2", "B-OK", "M-REK", 12L, 0L),
                // Koszt naprawy 52000 gr przekracza kaucję jednego łuku (35000 gr).
                new BowEvent(EventKind.Return, "R1", "B-OVER", null, 120L, 52000L),
                new BowEvent(EventKind.Return, "R2", "B-OK", null, 95L, 0L)
            };

            var result = Evaluate(Pallets, 120L, TypicalManifest(), events);
            Assert.AreEqual(Outcome.Settled, result.Status);

            var report = result.Output;
            Assert.AreEqual(70000L, report.TotalDepositGrosze);
            Assert.AreEqual(35000L, report.TotalWithheldGrosze);
            Assert.AreEqual(35000L, report.TotalReleasedGrosze);
            Assert.AreEqual(0L, report.TotalRetainedGrosze);
            Assert.AreEqual(17000L, report.TotalUncoveredRepairGrosze);
            Assert.IsTrue(report.SumConserved);

            // Kolejność ordinal: B-OK, potem B-OVER.
            var ok = report.Bows[0];
            Assert.AreEqual("B-OK", ok.BowId);
            Assert.AreEqual(0L, ok.WithheldGrosze);
            Assert.AreEqual(35000L, ok.ReleasedGrosze);
            Assert.AreEqual(0L, ok.UncoveredRepairGrosze);

            var over = report.Bows[1];
            Assert.AreEqual("B-OVER", over.BowId);
            Assert.AreEqual(52000L, over.RepairGrosze);
            Assert.AreEqual(35000L, over.WithheldGrosze);
            Assert.AreEqual(0L, over.ReleasedGrosze);
            Assert.AreEqual(0L, over.RetainedGrosze);
            Assert.AreEqual(17000L, over.UncoveredRepairGrosze);
        }

        [Test]
        public void SameMinuteOrderingAndOrdinalTieBreaks()
        {
            // Wydanie przed zwrotem w tej samej minucie 0 przy chwili rozliczenia 0.
            var okSameMinute = new[]
            {
                new BowEvent(EventKind.Issue, "I1", "b-1", "M-REK", 40L, 0L),
                new BowEvent(EventKind.Issue, "I2", "A-1", "M-REK", 0L, 0L),
                new BowEvent(EventKind.Return, "R2", "A-1", null, 0L, 1000L),
                new BowEvent(EventKind.Issue, "I3", "a-1", "M-REK", 40L, 0L),
                new BowEvent(EventKind.Issue, "I4", "B-1", "M-REK", 40L, 0L),
                new BowEvent(EventKind.Return, "R1", "b-1", null, 40L, 0L)
            };

            var res = Evaluate(Pallets, 40L, TypicalManifest(), okSameMinute);
            Assert.AreEqual(Outcome.Settled, res.Status);
            Assert.AreEqual(4, res.Output.Bows.Count);
            Assert.AreEqual("A-1", res.Output.Bows[0].BowId);
            Assert.IsTrue(res.Output.Bows[0].Returned);
            Assert.AreEqual("B-1", res.Output.Bows[1].BowId);
            Assert.AreEqual("a-1", res.Output.Bows[2].BowId);
            Assert.AreEqual("b-1", res.Output.Bows[3].BowId);
            Assert.IsTrue(res.Output.Bows[3].Returned);
            Assert.IsTrue(res.Output.SumConserved);

            // Zwrot przed wydaniem w tej samej minucie -> błędne dane.
            var reversedSameMinute = new[]
            {
                new BowEvent(EventKind.Return, "R1", "B-1", null, 40L, 0L),
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-REK", 40L, 0L)
            };
            var bad = Evaluate(Pallets, 40L, TypicalManifest(), reversedSameMinute);
            Assert.AreEqual(Outcome.InvalidData, bad.Status);
            Assert.IsNull(bad.Output);
        }

        [Test]
        public void RejectsDuplicateReturnAndInvalidData()
        {
            var manifest = TypicalManifest();
            var emptyEvents = new BowEvent[0];

            // Ponowny zwrot w oknie rozliczenia.
            var dupReturn = new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-REK", 10L, 0L),
                new BowEvent(EventKind.Return, "R1", "B-1", null, 50L, 0L),
                new BowEvent(EventKind.Return, "R2", "B-1", null, 120L, 0L)
            };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 120L, manifest, dupReturn).Status);

            // Ponowny zwrot w tej samej minucie rozliczenia.
            var dupSameMin = new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-REK", 10L, 0L),
                new BowEvent(EventKind.Return, "R1", "B-1", null, 120L, 0L),
                new BowEvent(EventKind.Return, "R2", "B-1", null, 120L, 500L)
            };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 120L, manifest, dupSameMin).Status);

            // Nagłówek i kolekcje null.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, -1L, manifest, emptyEvents).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, null, emptyEvents).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, null).Status);

            // Manifest: nieprawidłowe/duplikatowe ID, niedodatnia kaucja.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, new[] { new ManifestEntry("", 100L) }, emptyEvents).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, new[] { new ManifestEntry(" M", 100L) }, emptyEvents).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, new[] { new ManifestEntry("M", 0L) }, emptyEvents).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, new[] { new ManifestEntry("M", -10L) }, emptyEvents).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, new[]
            {
                new ManifestEntry("M", 100L),
                new ManifestEntry("M", 200L)
            }, emptyEvents).Status);

            // Zdarzenia: ID, odwołania, zakresy, rodzaj.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent(EventKind.Issue, " ", "B-1", "M-REK", 1L, 0L)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-REK", 1L, 0L),
                new BowEvent(EventKind.Issue, "I1", "B-2", "M-REK", 2L, 0L)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1 ", "M-REK", 1L, 0L)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "UNKNOWN", 1L, 0L)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-REK", -1L, 0L)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent((EventKind)99, "I1", "B-1", "M-REK", 1L, 0L)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-REK", 1L, 0L),
                new BowEvent(EventKind.Issue, "I2", "B-1", "M-REK", 2L, 0L)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent(EventKind.Return, "R1", "B-UNKNOWN", null, 1L, 0L)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-REK", 5L, 0L),
                new BowEvent(EventKind.Return, "R1", "B-1", null, 4L, 0L)
            }).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-REK", 5L, 0L),
                new BowEvent(EventKind.Return, "R1", "B-1", null, 6L, -1L)
            }).Status);
            // Zwrot przed wydaniem także poza oknem rozliczenia.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, manifest, new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-REK", 40L, 0L),
                new BowEvent(EventKind.Return, "R1", "B-1", null, 35L, 0L)
            }).Status);
        }

        [Test]
        public void HandlesLongOverflowAndEmptyScenario()
        {
            var hugeManifest = new[] { new ManifestEntry("M-HUGE", long.MaxValue / 2L + 1L) };
            var overflowDeposit = new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-HUGE", 0L, 0L),
                new BowEvent(EventKind.Issue, "I2", "B-2", "M-HUGE", 1L, 0L)
            };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, hugeManifest, overflowDeposit).Status);

            var maxManifest = new[] { new ManifestEntry("M-MAX", long.MaxValue) };
            var maxSingle = new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-MAX", 0L, 0L),
                new BowEvent(EventKind.Return, "R1", "B-1", null, 5L, long.MaxValue)
            };
            var maxRes = Evaluate(Pallets, 10L, maxManifest, maxSingle);
            Assert.AreEqual(Outcome.Settled, maxRes.Status);
            Assert.AreEqual(long.MaxValue, maxRes.Output.TotalWithheldGrosze);
            Assert.AreEqual(0L, maxRes.Output.TotalReleasedGrosze);
            Assert.AreEqual(0L, maxRes.Output.TotalUncoveredRepairGrosze);
            Assert.IsTrue(maxRes.Output.SumConserved);

            var tinyManifest = new[] { new ManifestEntry("M-1", 1L) };
            var overflowUncovered = new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-1", 0L, 0L),
                new BowEvent(EventKind.Issue, "I2", "B-2", "M-1", 1L, 0L),
                new BowEvent(EventKind.Return, "R1", "B-1", null, 2L, long.MaxValue),
                new BowEvent(EventKind.Return, "R2", "B-2", null, 3L, long.MaxValue)
            };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, 10L, tinyManifest, overflowUncovered).Status);

            // Poprawne przyszłe zdarzenia spoza okna rozliczenia są ignorowane.
            var futureOnly = new[]
            {
                new BowEvent(EventKind.Issue, "I1", "B-1", "M-REK", 130L, 0L),
                new BowEvent(EventKind.Return, "R1", "B-1", null, 140L, 0L)
            };
            var futureRes = Evaluate(Pallets, 120L, TypicalManifest(), futureOnly);
            Assert.AreEqual(Outcome.Settled, futureRes.Status);
            Assert.AreEqual(0L, futureRes.Output.TotalIssued);
            Assert.AreEqual(0L, futureRes.Output.TotalDepositGrosze);
            Assert.AreEqual(0L, futureRes.Output.EventsApplied);
            Assert.AreEqual(2L, futureRes.Output.EventsIgnored);
            Assert.IsTrue(futureRes.Output.SumConserved);

            // Pusty scenariusz.
            var emptyRes = Evaluate(Pallets, 0L, new ManifestEntry[0], new BowEvent[0]);
            Assert.AreEqual(Outcome.Settled, emptyRes.Status);
            Assert.AreEqual(0L, emptyRes.Output.TotalIssued);
            Assert.AreEqual(0L, emptyRes.Output.TotalDepositGrosze);
            Assert.AreEqual(0, emptyRes.Output.Bows.Count);
            Assert.IsTrue(emptyRes.Output.SumConserved);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var manifest = TypicalManifest();
            var events = TypicalEvents();
            var manifestCopy = (ManifestEntry[])manifest.Clone();
            var eventsCopy = (BowEvent[])events.Clone();

            var first = Evaluate(Pallets, 120L, manifest, events);
            var second = Evaluate(Pallets, 120L, manifest, events);

            Assert.AreEqual(first.FitStatus, second.FitStatus);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.TotalDepositGrosze, second.Output.TotalDepositGrosze);
            Assert.AreEqual(first.Output.TotalReleasedGrosze, second.Output.TotalReleasedGrosze);
            Assert.AreEqual(first.Output.TotalRetainedGrosze, second.Output.TotalRetainedGrosze);
            Assert.AreEqual(first.Output.TotalWithheldGrosze, second.Output.TotalWithheldGrosze);
            Assert.AreEqual(first.Output.TotalUncoveredRepairGrosze, second.Output.TotalUncoveredRepairGrosze);
            Assert.AreEqual(first.Output.Bows.Count, second.Output.Bows.Count);

            for (int i = 0; i < first.Output.Bows.Count; i++)
            {
                Assert.AreEqual(first.Output.Bows[i].BowId, second.Output.Bows[i].BowId);
                Assert.AreEqual(first.Output.Bows[i].WithheldGrosze, second.Output.Bows[i].WithheldGrosze);
                Assert.AreEqual(first.Output.Bows[i].ReleasedGrosze, second.Output.Bows[i].ReleasedGrosze);
                Assert.AreEqual(first.Output.Bows[i].RetainedGrosze, second.Output.Bows[i].RetainedGrosze);
            }

            CollectionAssert.AreEqual(manifestCopy, manifest);
            CollectionAssert.AreEqual(eventsCopy, events);
            Assert.AreEqual("EV-R03-LATE", events[0].Id);
            Assert.AreEqual(121L, events[0].Minute);
        }
    }
}
