using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfStack;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample masses and limits are in grams.
    public class B7804Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SinglePlateCarriesNothing()
        {
            var result = Evaluate(Pallets, new[] { new Plate("A", 50, 0) }, Array.Empty<long>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.WithinLimits, result.Status);
            Assert.AreEqual(1, result.Loads.Count);
            Assert.AreEqual(0L, result.Loads[0].AboveG);
            Assert.AreEqual(false, result.Loads[0].Exceeded);
        }

        [Test]
        public void OnlyTheSpacerPushesLoadOverLimit()
        {
            var plates = new[] { new Plate("A", 20, 10), new Plate("a", 10, 0) };
            var exact = Evaluate(Pallets, plates, new long[] { 0 });
            Assert.AreEqual(Outcome.WithinLimits, exact.Status);
            Assert.AreEqual(10L, exact.Loads[0].AboveG);
            Assert.AreEqual(false, exact.Loads[0].Exceeded);
            var over = Evaluate(Pallets, plates, new long[] { 1 });
            Assert.AreEqual(Outcome.Overloaded, over.Status);
            Assert.AreEqual(11L, over.Loads[0].AboveG);
            Assert.AreEqual(true, over.Loads[0].Exceeded);
            Assert.AreEqual(0L, over.Loads[1].AboveG);
            Assert.AreEqual(false, over.Loads[1].Exceeded);
        }

        [Test]
        public void ReportsEveryViolationInStackOrderWithoutMutatingInputs()
        {
            var plates = new[] { new Plate("Z", 50, 37), new Plate("A", 20, 14), new Plate("B", 10, 0) };
            var spacers = new long[] { 3, 5 };
            var original = (Plate[])plates.Clone();
            var first = Evaluate(Pallets | CargoFit.Feature.Refrigeration, plates, spacers);
            var again = Evaluate(Pallets | CargoFit.Feature.Refrigeration, plates, spacers);
            Assert.AreEqual(Outcome.Overloaded, first.Status);
            Assert.AreEqual(3, first.Loads.Count);
            Assert.AreEqual(first.Status, again.Status);
            for (int i = 0; i < original.Length; i++)
            {
                Assert.AreEqual(original[i], plates[i]);
                Assert.AreEqual(original[i].Id, first.Loads[i].Id);
                Assert.AreEqual(original[i].LimitG, first.Loads[i].LimitG);
                Assert.AreEqual(new long[] { 38, 15, 0 }[i], first.Loads[i].AboveG);
                Assert.AreEqual(i < 2, first.Loads[i].Exceeded);
                Assert.AreEqual(first.Loads[i], again.Loads[i]);
            }
            Assert.AreEqual(3L, spacers[0]);
            Assert.AreEqual(5L, spacers[1]);
        }

        [Test]
        public void ChecksDeclarationBeforeStackData()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Evaluate(declared, null, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(null, result.Status);
            Assert.AreEqual(null, result.Loads);
        }

        [Test]
        public void RejectsMalformedStacks()
        {
            var a = new Plate("A", 1, 0);
            var b = new Plate("B", 1, 0);
            Invalid(null);
            Invalid(Array.Empty<Plate>());
            Invalid(new[] { a }, null);
            Invalid(new[] { a, b });
            Invalid(new[] { a }, 1);
            Invalid(new[] { a, b }, -1);
            Invalid(new[] { a, a }, 0);
            Invalid(new[] { default(Plate) });
            Invalid(new[] { new Plate(null, 1, 0) });
            Invalid(new[] { new Plate(" ", 1, 0) });
            Invalid(new[] { new Plate(" A", 1, 0) });
            Invalid(new[] { new Plate("A", 0, 0) });
            Invalid(new[] { new Plate("A", -1, 0) });
            Invalid(new[] { new Plate("A", 1, -1) });
        }

        [Test]
        public void AcceptsMaximumLoadButRejectsOverflowWithoutPartialResults()
        {
            var bottom = new Plate("D", 1, long.MaxValue);
            var top = new Plate("T", long.MaxValue, 0);
            var exact = Evaluate(Pallets, new[] { bottom, top }, new long[] { 0 });
            Assert.AreEqual(Outcome.WithinLimits, exact.Status);
            Assert.AreEqual(long.MaxValue, exact.Loads[0].AboveG);
            Invalid(new[] { bottom, top }, 1);
            Invalid(new[] { bottom, new Plate("M", 1, 0), top }, 0, 0);
        }

        private static void Invalid(Plate[] plates, params long[] spacers)
        {
            var result = Evaluate(Pallets, plates, spacers);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.Loads);
        }
    }
}
