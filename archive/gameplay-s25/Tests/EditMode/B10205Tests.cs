using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryStandSpan;

namespace Game.Tests.EditMode
{
    // B-10205: fictional tournament scenario data, all widths in mm are WORKING_VALUE.
    public sealed class B10205Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Stand[] TypicalStands() => new[]
        {
            new Stand("S-compact", 400, 600),
            new Stand("S-standard", 600, 900),
            new Stand("S-universal", 400, 1220)
        };

        static Target[] TypicalTargets() => new[]
        {
            new Target("T-d", 1300), // szersza niż każdy stojak — brak
            new Target("T-a", 500),
            new Target("T-c", 1000),
            new Target("T-b", 700)
        };

        [Test]
        public void CargoGatePrecedesValidationAndCoversAllVerdicts()
        {
            var unknownNull = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownNull.Status);
            Assert.IsNull(unknownNull.Output);

            var unknownFlag = Evaluate((CargoFit.Feature)8, TypicalStands(), TypicalTargets());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.FitBlocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Output);

            var incompatible = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.FitBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Output);

            var compatible = Evaluate(Pallets, TypicalStands(), TypicalTargets());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Outcome.Infeasible, compatible.Status);
            Assert.IsNotNull(compatible.Output);
        }

        [Test]
        public void AssignsTypicalScenarioExactlyWithLowestUpperLimitChoice()
        {
            var (fit, status, output) = Evaluate(Pallets, TypicalStands(), TypicalTargets());
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Infeasible, status);
            Assert.IsNotNull(output);
            Assert.AreEqual(3, output.PairCount);
            Assert.AreEqual(1, output.MissingCount);
            Assert.AreEqual(3, output.Pairs.Count);
            Assert.AreEqual(1, output.Missing.Count);

            // Tarczownice rosnąco po szerokości: T-a (500), T-b (700), T-c (1000), T-d (1300).
            // T-a: pasuje S-compact (max 600) i S-universal (max 1220) -> najniższy górny limit S-compact.
            Assert.AreEqual("S-compact", output.Pairs[0].StandId);
            Assert.AreEqual("T-a", output.Pairs[0].TargetId);
            Assert.AreEqual(500L, output.Pairs[0].TargetWidth);
            // T-b: pasuje S-standard (max 900) i S-universal -> S-standard.
            Assert.AreEqual("S-standard", output.Pairs[1].StandId);
            Assert.AreEqual("T-b", output.Pairs[1].TargetId);
            Assert.AreEqual(700L, output.Pairs[1].TargetWidth);
            // T-c (1000): pasuje tylko S-universal.
            Assert.AreEqual("S-universal", output.Pairs[2].StandId);
            Assert.AreEqual("T-c", output.Pairs[2].TargetId);
            Assert.AreEqual(1000L, output.Pairs[2].TargetWidth);
            // T-d (1300): brak wolnego pasującego stojaka.
            Assert.AreEqual("T-d", output.Missing[0].Id);
            Assert.AreEqual(1300L, output.Missing[0].Width);
        }

        [Test]
        public void WiderTargetRequiresTheOnlyUniversalStand()
        {
            // Próba graniczna: szersza tarczownica wymaga jedynego uniwersalnego stojaka.
            var stands = new[]
            {
                new Stand("S-narrow", 400, 600),
                new Stand("S-universal", 400, 1220)
            };
            var targets = new[]
            {
                new Target("T-wide", 1220), // dokładnie górna granica S-universal (przedział domknięty)
                new Target("T-mid", 550)
            };

            var (fit, status, output) = Evaluate(Pallets, stands, targets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Outcome.Assigned, status);
            Assert.AreEqual(2, output.PairCount);
            Assert.AreEqual(0, output.MissingCount);

            // T-mid (550) idzie pierwsza: pasuje oba stojaki, najniższy górny limit = S-narrow.
            Assert.AreEqual("S-narrow", output.Pairs[0].StandId);
            Assert.AreEqual("T-mid", output.Pairs[0].TargetId);
            // T-wide (1220) zostaje tylko S-universal; 1220 == MaxWidth wchodzi (domknięte).
            Assert.AreEqual("S-universal", output.Pairs[1].StandId);
            Assert.AreEqual("T-wide", output.Pairs[1].TargetId);
            Assert.AreEqual(1220L, output.Pairs[1].TargetWidth);
        }

        [Test]
        public void ClosedIntervalIncludesBothBoundsAndExtremeWidthsDoNotOverflow()
        {
            var narrow = new[] { new Stand("S-narrow", 400, 600) };
            var both = new[] { new Stand("S-narrow", 400, 600), new Stand("S-universal", 400, 1220) };

            // Szerokość równa dolnej granicy (400 == MinWidth) wchodzi; wybór = najniższy górny limit.
            var lo = Evaluate(Pallets, both, new[] { new Target("T-lo", 400) });
            Assert.AreEqual(Outcome.Assigned, lo.Status);
            Assert.AreEqual("S-narrow", lo.Output.Pairs[0].StandId);
            Assert.AreEqual("T-lo", lo.Output.Pairs[0].TargetId);

            // Szerokość równa górnej granicy (600 == MaxWidth) wchodzi.
            var hi = Evaluate(Pallets, narrow, new[] { new Target("T-hi", 600) });
            Assert.AreEqual(Outcome.Assigned, hi.Status);
            Assert.AreEqual("S-narrow", hi.Output.Pairs[0].StandId);

            // Jedno ponad górną granicą (601) już nie pasuje.
            var over = Evaluate(Pallets, narrow, new[] { new Target("T-over", 601) });
            Assert.AreEqual(Outcome.Infeasible, over.Status);
            Assert.AreEqual(0, over.Output.PairCount);
            Assert.AreEqual(1, over.Output.MissingCount);
            Assert.AreEqual("T-over", over.Output.Missing[0].Id);

            // Jedno poniżej dolnej granicy (399) nie pasuje.
            var under = Evaluate(Pallets, narrow, new[] { new Target("T-under", 399) });
            Assert.AreEqual(Outcome.Infeasible, under.Status);
            Assert.AreEqual("T-under", under.Output.Missing[0].Id);

            // Ekstremalna szerokość long.MaxValue: tylko porównania, bez arytmetyki i przepełnienia.
            var extreme = Evaluate(Pallets,
                new[] { new Stand("S-max", 1, long.MaxValue) },
                new[] { new Target("T-max", long.MaxValue) });
            Assert.AreEqual(Outcome.Assigned, extreme.Status);
            Assert.AreEqual(1, extreme.Output.PairCount);
            Assert.AreEqual("S-max", extreme.Output.Pairs[0].StandId);
            Assert.AreEqual(long.MaxValue, extreme.Output.Pairs[0].TargetWidth);
        }

        [Test]
        public void TiesBreakByIdOrdinalForTargetsAndStands()
        {
            var stands = new[]
            {
                new Stand("S-b", 400, 600),
                new Stand("S-a", 400, 600) // ten sam górny limit — remis po ID ordinal: S-a przed S-b
            };
            var targets = new[]
            {
                new Target("T-2", 500), // równe szerokości — kolejność po ID ordinal: T-1 przed T-2
                new Target("T-1", 500)
            };

            var (_, status, output) = Evaluate(Pallets, stands, targets);
            Assert.AreEqual(Outcome.Assigned, status);
            Assert.AreEqual(2, output.PairCount);
            Assert.AreEqual(0, output.MissingCount);

            Assert.AreEqual("T-1", output.Pairs[0].TargetId);
            Assert.AreEqual("S-a", output.Pairs[0].StandId);
            Assert.AreEqual("T-2", output.Pairs[1].TargetId);
            Assert.AreEqual("S-b", output.Pairs[1].StandId);
        }

        [Test]
        public void RejectsInvalidStandAndTargetData()
        {
            var validStands = new[] { new Stand("S1", 400, 600) };
            var validTargets = new[] { new Target("T1", 500) };

            // Null collections.
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, null, validTargets).Status);
            Assert.IsNull(Evaluate(Pallets, null, validTargets).Output);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(Pallets, validStands, null).Status);

            // Invalid stand IDs and ranges.
            foreach (var bad in new[]
            {
                new Stand("", 400, 600),
                new Stand(" S1", 400, 600),
                new Stand("S1 ", 400, 600),
                new Stand("  ", 400, 600),
                new Stand(null, 400, 600),
                new Stand("S1", 0, 600),      // MinWidth <= 0
                new Stand("S1", -5, 600),
                new Stand("S1", 601, 600),     // MinWidth > MaxWidth
                new Stand("S1", 400, 399)
            })
            {
                var res = Evaluate(Pallets, new[] { bad }, validTargets);
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }

            // Duplicate stand IDs.
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, new[] { validStands[0], validStands[0] }, validTargets).Status);

            // Invalid target IDs and widths.
            foreach (var bad in new[]
            {
                new Target("", 500),
                new Target(" T1", 500),
                new Target(null, 500),
                new Target("T1", 0),
                new Target("T1", -1)
            })
            {
                var res = Evaluate(Pallets, validStands, new[] { bad });
                Assert.AreEqual(Outcome.InvalidData, res.Status);
                Assert.IsNull(res.Output);
            }

            // Duplicate target IDs.
            Assert.AreEqual(Outcome.InvalidData,
                Evaluate(Pallets, validStands, new[] { validTargets[0], validTargets[0] }).Status);
        }

        [Test]
        public void EmptyScenarioIsAssignedAndAllTargetsMissingWithoutStands()
        {
            var empty = Evaluate(Pallets, new Stand[0], new Target[0]);
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Fit);
            Assert.AreEqual(Outcome.Assigned, empty.Status);
            Assert.AreEqual(0, empty.Output.PairCount);
            Assert.AreEqual(0, empty.Output.MissingCount);

            var noStands = Evaluate(Pallets, new Stand[0], TypicalTargets());
            Assert.AreEqual(Outcome.Infeasible, noStands.Status);
            Assert.AreEqual(0, noStands.Output.PairCount);
            Assert.AreEqual(4, noStands.Output.MissingCount);
            // Braki w kolejności przetwarzania: rosnąco po szerokości.
            Assert.AreEqual("T-a", noStands.Output.Missing[0].Id);
            Assert.AreEqual("T-b", noStands.Output.Missing[1].Id);
            Assert.AreEqual("T-c", noStands.Output.Missing[2].Id);
            Assert.AreEqual("T-d", noStands.Output.Missing[3].Id);
        }

        [Test]
        public void IsRepeatableAndLeavesInputsUnchanged()
        {
            var stands = TypicalStands();
            var targets = TypicalTargets();
            var standsCopy = (Stand[])stands.Clone();
            var targetsCopy = (Target[])targets.Clone();

            var first = Evaluate(Pallets, stands, targets);
            var second = Evaluate(Pallets, stands, targets);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Output.PairCount, second.Output.PairCount);
            Assert.AreEqual(first.Output.MissingCount, second.Output.MissingCount);
            for (int i = 0; i < first.Output.PairCount; i++)
            {
                Assert.AreEqual(first.Output.Pairs[i].StandId, second.Output.Pairs[i].StandId);
                Assert.AreEqual(first.Output.Pairs[i].TargetId, second.Output.Pairs[i].TargetId);
                Assert.AreEqual(first.Output.Pairs[i].TargetWidth, second.Output.Pairs[i].TargetWidth);
            }
            for (int i = 0; i < first.Output.MissingCount; i++)
            {
                Assert.AreEqual(first.Output.Missing[i].Id, second.Output.Missing[i].Id);
                Assert.AreEqual(first.Output.Missing[i].Width, second.Output.Missing[i].Width);
            }

            CollectionAssert.AreEqual(standsCopy, stands);
            CollectionAssert.AreEqual(targetsCopy, targets);
            Assert.AreEqual("S-compact", stands[0].Id);
            Assert.AreEqual("T-d", targets[0].Id); // kolejność wejścia niezmieniona
        }
    }
}
