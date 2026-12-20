using System;
using Game.Gameplay;
using NUnit.Framework;
using Run = Game.Gameplay.PotteryRunStack;
using Tray = Game.Gameplay.PotteryRunStack.Tray;

namespace Game.Tests.EditMode
{
    // B-9504: fikcyjne dane zlecenia, wszystkie wysokości w mm (WORKING_VALUE).
    public sealed class B9504Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        // Typowy stojak: podstawa 250, limit 1000, dystans 30 między poziomami.
        // T-1: 250+200=450; T-2: 450+30+300=780; T-3: 780+30+150=960; T-4: 960+30+400=1390 > 1000.
        private static readonly Tray[] TypicalTrays =
        {
            new Tray("T-1", 200), new Tray("T-2", 300), new Tray("T-3", 150), new Tray("T-4", 400)
        };

        [Test]
        public void TypicalStackTakesLongestPrefixExactly()
        {
            var (fit, status, result) = Run.Compute(Pallets, 250, 1000, 30, TypicalTrays);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Run.Outcome.Stacked, status);
            Assert.IsNotNull(result);

            Assert.AreEqual(3, result.AcceptedIds.Count);
            Assert.AreEqual("T-1", result.AcceptedIds[0]);
            Assert.AreEqual("T-2", result.AcceptedIds[1]);
            Assert.AreEqual("T-3", result.AcceptedIds[2]);

            Assert.AreEqual(960L, result.UsedHeightMm);
            Assert.AreEqual(40L, result.SlackMm);

            Assert.IsTrue(result.FirstRejected.HasValue);
            Assert.AreEqual(3, result.FirstRejected.Value.Index);
            Assert.AreEqual("T-4", result.FirstRejected.Value.Id);
            Assert.AreEqual(400L, result.FirstRejected.Value.HeightMm);
        }

        [Test]
        public void BoundaryExactFitIsAcceptedAndOneMmLessIsRejected()
        {
            // Limit dokładnie równy wysokości trzech tac: mieści się, luz 0.
            var exact = Run.Compute(Pallets, 250, 960, 30, TypicalTrays);
            Assert.AreEqual(Run.Outcome.Stacked, exact.Status);
            Assert.AreEqual(3, exact.Result.AcceptedIds.Count);
            Assert.AreEqual(960L, exact.Result.UsedHeightMm);
            Assert.AreEqual(0L, exact.Result.SlackMm);
            Assert.AreEqual("T-4", exact.Result.FirstRejected.Value.Id);

            // Jeden mm mniej: trzecia taca już się nie mieści.
            var tight = Run.Compute(Pallets, 250, 959, 30, TypicalTrays);
            Assert.AreEqual(Run.Outcome.Stacked, tight.Status);
            Assert.AreEqual(2, tight.Result.AcceptedIds.Count);
            Assert.AreEqual(780L, tight.Result.UsedHeightMm);
            Assert.AreEqual(179L, tight.Result.SlackMm);
            Assert.AreEqual(2, tight.Result.FirstRejected.Value.Index);
            Assert.AreEqual("T-3", tight.Result.FirstRejected.Value.Id);

            // Dystans nie jest dodawany przed pierwszą tacą: 250+200=450 mieści się w 460.
            var noSpacerBeforeFirst = Run.Compute(Pallets, 250, 460, 30, new[] { new Tray("T-1", 200) });
            Assert.AreEqual(Run.Outcome.Stacked, noSpacerBeforeFirst.Status);
            Assert.AreEqual(1, noSpacerBeforeFirst.Result.AcceptedIds.Count);
            Assert.AreEqual(450L, noSpacerBeforeFirst.Result.UsedHeightMm);
            Assert.AreEqual(10L, noSpacerBeforeFirst.Result.SlackMm);
            Assert.IsFalse(noSpacerBeforeFirst.Result.FirstRejected.HasValue);
        }

        [Test]
        public void TooHighTrayIsNotSkippedForLowerBehindIt()
        {
            var trays = new[] { new Tray("A", 200), new Tray("B", 900), new Tray("C", 100) };
            var (fit, status, result) = Run.Compute(Pallets, 0, 500, 0, trays);
            Assert.AreEqual(Run.Outcome.Stacked, status);

            // "B" (900) nie mieści się za "A" (200+900 > 500) — fragment kończy się na "A",
            // "C" (100), choć samo by się zmieściło, nie jest brane pod uwagę.
            Assert.AreEqual(1, result.AcceptedIds.Count);
            Assert.AreEqual("A", result.AcceptedIds[0]);
            Assert.AreEqual(200L, result.UsedHeightMm);
            Assert.AreEqual(300L, result.SlackMm);
            Assert.AreEqual(1, result.FirstRejected.Value.Index);
            Assert.AreEqual("B", result.FirstRejected.Value.Id);
            Assert.AreEqual(900L, result.FirstRejected.Value.HeightMm);
        }

        [Test]
        public void EmptyTrayListAndBaseAtLimitStackNothing()
        {
            var empty = Run.Compute(Pallets, 250, 1000, 30, new Tray[0]);
            Assert.AreEqual(Run.Outcome.Stacked, empty.Status);
            Assert.AreEqual(0, empty.Result.AcceptedIds.Count);
            Assert.AreEqual(250L, empty.Result.UsedHeightMm);
            Assert.AreEqual(750L, empty.Result.SlackMm);
            Assert.IsFalse(empty.Result.FirstRejected.HasValue);

            // Podstawa równa limitowi: pusty fragment jeszcze pasuje (luz 0), każda taca odrzucona.
            var baseAtLimit = Run.Compute(Pallets, 1000, 1000, 30, TypicalTrays);
            Assert.AreEqual(Run.Outcome.Stacked, baseAtLimit.Status);
            Assert.AreEqual(0, baseAtLimit.Result.AcceptedIds.Count);
            Assert.AreEqual(0L, baseAtLimit.Result.SlackMm);
            Assert.AreEqual(0, baseAtLimit.Result.FirstRejected.Value.Index);
            Assert.AreEqual("T-1", baseAtLimit.Result.FirstRejected.Value.Id);

            // Sama podstawa ponad limitem: niewykonalne, wyniku brak.
            var infeasible = Run.Compute(Pallets, 1001, 1000, 30, TypicalTrays);
            Assert.AreEqual(CargoFit.Verdict.Compatible, infeasible.Fit);
            Assert.AreEqual(Run.Outcome.Infeasible, infeasible.Status);
            Assert.IsNull(infeasible.Result);
        }

        [Test]
        public void CargoFitVerdictsPrecedeValidation()
        {
            var unknown = Run.Compute(null, 0, 100, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Run.Outcome.CargoBlocked, unknown.Status);
            Assert.IsNull(unknown.Result);

            var unknownBits = Run.Compute((CargoFit.Feature)8, 0, 100, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.AreEqual(Run.Outcome.CargoBlocked, unknownBits.Status);
            Assert.IsNull(unknownBits.Result);

            var incompatible = Run.Compute(CargoFit.Feature.None, 0, 100, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Run.Outcome.CargoBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Result);

            var withExtra = Run.Compute(Pallets | CargoFit.Feature.Refrigeration, 250, 1000, 30, TypicalTrays);
            Assert.AreEqual(CargoFit.Verdict.Compatible, withExtra.Fit);
            Assert.AreEqual(Run.Outcome.Stacked, withExtra.Status);
            Assert.IsNotNull(withExtra.Result);
        }

        [Test]
        public void InvalidDataIsDistinguishedFromInfeasible()
        {
            AssertInvalid(0, 100, 0, null);
            AssertInvalid(-1, 100, 0, new Tray[0]);            // podstawa < 0
            AssertInvalid(0, 0, 0, new Tray[0]);               // limit <= 0
            AssertInvalid(0, -5, 0, new Tray[0]);
            AssertInvalid(0, 100, -1, new Tray[0]);            // dystans < 0
            AssertInvalid(0, 100, 0, new[] { new Tray(" ", 10) });
            AssertInvalid(0, 100, 0, new[] { new Tray(null, 10) });
            AssertInvalid(0, 100, 0, new[] { new Tray("A", 10), new Tray("A", 20) }); // duplikat ID
            AssertInvalid(0, 100, 0, new[] { new Tray("A", 0) });  // wysokość tacy <= 0
            AssertInvalid(0, 100, 0, new[] { new Tray("A", -5) });

            // Przepełnienie sumy: podstawa blisko maksa, taca 20 mm.
            AssertInvalid(long.MaxValue - 10, long.MaxValue, 0, new[] { new Tray("A", 20) });
            // Przepełnienie przez dystans między poziomami.
            AssertInvalid(0, long.MaxValue, long.MaxValue, new[] { new Tray("A", 1), new Tray("B", 1) });
        }

        [Test]
        public void RepeatCallsAreDeterministic()
        {
            var first = Run.Compute(Pallets, 250, 1000, 30, TypicalTrays);
            var second = Run.Compute(Pallets, 250, 1000, 30, TypicalTrays);
            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Result.UsedHeightMm, second.Result.UsedHeightMm);
            Assert.AreEqual(first.Result.SlackMm, second.Result.SlackMm);
            Assert.AreEqual(first.Result.AcceptedIds.Count, second.Result.AcceptedIds.Count);
            for (int i = 0; i < first.Result.AcceptedIds.Count; i++)
                Assert.AreEqual(first.Result.AcceptedIds[i], second.Result.AcceptedIds[i]);
            Assert.AreEqual(first.Result.FirstRejected.HasValue, second.Result.FirstRejected.HasValue);
            Assert.AreEqual(first.Result.FirstRejected.Value.Id, second.Result.FirstRejected.Value.Id);
            Assert.AreEqual(first.Result.FirstRejected.Value.Index, second.Result.FirstRejected.Value.Index);
        }

        [Test]
        public void InputsAreNotMutated()
        {
            var trays = new[] { new Tray("T-2", 300), new Tray("T-1", 200) };
            var (fit, status, result) = Run.Compute(Pallets, 250, 600, 30, trays);
            Assert.AreEqual(Run.Outcome.Stacked, status);
            Assert.AreEqual(1, result.AcceptedIds.Count);

            Assert.AreEqual("T-2", trays[0].Id);
            Assert.AreEqual(300L, trays[0].HeightMm);
            Assert.AreEqual("T-1", trays[1].Id);
            Assert.AreEqual(200L, trays[1].HeightMm);
        }

        private static void AssertInvalid(long baseHeightMm, long heightLimitMm, long spacerMm, Tray[] trays)
        {
            var (fit, status, result) = Run.Compute(Pallets, baseHeightMm, heightLimitMm, spacerMm, trays);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Run.Outcome.InvalidData, status);
            Assert.IsNull(result);
        }
    }
}
