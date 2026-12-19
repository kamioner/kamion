using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressCasePick;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B9402Tests
    {
        private static readonly Amount A = new Amount("A", 1);
        private static readonly Amount B = new Amount("B", 1);

        private static void Plan(Result result, long grams, params string[] ids)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(grams, result.MassG);
            CollectionAssert.AreEqual(ids, result.CaseIds);
        }

        private static void NoPlan(Result result, Outcome status,
            CargoFit.Verdict fit = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.IsNull(result.MassG);
            Assert.IsNull(result.CaseIds);
        }

        [Test]
        public void TwoSmallCasesBeatFullCase()
        {
            var demand = new[] { new Amount("A", 2), B };
            var cases = new[] { new Case("full", 800, demand), new Case("y", 300, A, B),
                new Case("x", 200, A, new Amount("Ł", 3)) };
            Plan(Pick(Pallets, demand, cases), 500, "x", "y");
            Plan(Pick(Pallets, demand, cases), 500, "x", "y");
            CollectionAssert.AreEqual(new[] { "full", "y", "x" }, Array.ConvertAll(cases, c => c.Id));
            Assert.AreEqual(2, demand[0].Count);
            Assert.AreEqual("A", cases[1].Stock[0].Symbol);
        }

        [Test]
        public void FewerCasesWinBeforeIds()
        {
            Plan(Pick(Pallets, new[] { A, B }, new[] { new Case("a", 1, A),
                new Case("b", 2, B), new Case("z", 3, A, B) }), 3, "z");
        }

        [Test]
        public void OrdinalTieAfterSharedPrefix()
        {
            var cases = new[] { new Case("a", 2, B), new Case("Z", 2, B), new Case("0", 1, A) };
            Plan(Pick(Pallets, new[] { A, B }, cases), 3, "0", "Z");
            Array.Reverse(cases);
            Plan(Pick(Pallets, new[] { B, A }, cases), 3, "0", "Z");
        }

        [Test]
        public void CannotReuseOneCase()
        {
            NoPlan(Pick(Pallets, new[] { new Amount("A", 2) },
                new[] { new Case("one", 1, A, new Amount("a", 2)) }), Outcome.Infeasible);
        }

        [Test]
        public void EmptyDemandNeedsNothing()
        {
            Plan(Pick(Pallets | Refrigeration, Array.Empty<Amount>(), Array.Empty<Case>()), 0);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            NoPlan(Pick(null, null, null), Outcome.Blocked, CargoFit.Verdict.Unknown);
            NoPlan(Pick((CargoFit.Feature)128, null, null), Outcome.Blocked, CargoFit.Verdict.Unknown);
            NoPlan(Pick(None, null, null), Outcome.Blocked, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void RejectsMalformedDefinitionsEvenIfSurplus()
        {
            var demand = new[] { A };
            var valid = new Case("x", 1, A);
            foreach (var bad in new Case[] { null, new Case("x", 2, B), new Case(" ", 1, B),
                new Case("y", 0, A), new Case("y", 1, null), new Case("y", 1, B, B),
                new Case("y", 1, new Amount("B", -1)), new Case("y", 1, default(Amount)) })
                NoPlan(Pick(Pallets, demand, new[] { valid, bad }), Outcome.InvalidData);
            NoPlan(Pick(Pallets, demand, null), Outcome.InvalidData);
            NoPlan(Pick(Pallets, null, new[] { valid }), Outcome.InvalidData);
            NoPlan(Pick(Pallets, new[] { A, A }, new[] { valid }), Outcome.InvalidData);
            NoPlan(Pick(Pallets, new[] { new Amount("A", 0) }, new[] { valid }), Outcome.InvalidData);
        }

        [Test]
        public void WideTotalsPreserveMassAndSurplus()
        {
            var many = new Amount("A", int.MaxValue);
            Plan(Pick(Pallets, new[] { many, B, new Amount("C", 1) },
                new[] { new Case("a", int.MaxValue, many, B),
                    new Case("b", int.MaxValue, many, new Amount("C", 1)) }),
                2L * int.MaxValue, "a", "b");
        }
    }
}
