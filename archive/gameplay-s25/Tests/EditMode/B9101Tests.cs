using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.EventHireSets;

namespace Game.Tests.EditMode
{
    // B-9101. All example quantities are WORKING_VALUE (fictional scenario data).
    public sealed class B9101Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void TypicalRunReportsExactSetsAndRemainders()
        {
            var (fit, result) = Calculate(Pallets, new Recipe(2, 4), 23, 30);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.NotNull(result);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(7, result.Sets);      // min(23/2=11, 30/4=7)
            Assert.AreEqual(9, result.TopsLeft);  // 23 - 7*2
            Assert.AreEqual(2, result.LegsLeft);  // 30 - 7*4
        }

        [Test]
        public void MissingOneLegCostsOneSetDespiteTopSurplus()
        {
            // Granica: 7 nóg to o jedną mniej niż 2 zestawy po 4 — mimo 9 blatów wynik to 1.
            var (fit, result) = Calculate(Pallets, new Recipe(1, 4), 9, 7);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(1, result.Sets);
            Assert.AreEqual(8, result.TopsLeft);
            Assert.AreEqual(3, result.LegsLeft);

            var full = Calculate(Pallets, new Recipe(1, 4), 9, 8).Result;
            Assert.AreEqual(2, full.Sets);
            Assert.AreEqual(7, full.TopsLeft);
            Assert.AreEqual(0, full.LegsLeft);
        }

        [Test]
        public void AllThreeCargoFitVerdictsReturnVerdictWithoutResult()
        {
            var unknownNull = Calculate(null, new Recipe(1, 4), 9, 8);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.IsNull(unknownNull.Result);

            var unknownBit = Calculate((CargoFit.Feature)8, new Recipe(1, 4), 9, 8);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Fit);
            Assert.IsNull(unknownBit.Result);

            var incompatible = Calculate(CargoFit.Feature.None, new Recipe(1, 4), 9, 8);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsNull(incompatible.Result);

            // Werdykt liczony przed walidacją danych — błędna receptura nie zmienia werdyktu.
            var unknownFirst = Calculate(null, new Recipe(0, 0), -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFirst.Fit);
            Assert.IsNull(unknownFirst.Result);
        }

        [Test]
        public void InvalidDataIsNotNoSolution()
        {
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, new Recipe(0, 4), 9, 8).Result.State);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, new Recipe(-1, 4), 9, 8).Result.State);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, new Recipe(1, 0), 9, 8).Result.State);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, new Recipe(1, -2), 9, 8).Result.State);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, new Recipe(1, 4), -1, 8).Result.State);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, new Recipe(1, 4), 9, -1).Result.State);

            var bad = Calculate(Pallets, new Recipe(1, 4), -1, -1).Result;
            Assert.AreEqual(0, bad.Sets);
            Assert.AreEqual(0, bad.TopsLeft);
            Assert.AreEqual(0, bad.LegsLeft);

            // Brak rozwiązania przy poprawnych danych: 0 pełnych zestawów, reszty = cały zapas.
            var none = Calculate(Pallets, new Recipe(1, 4), 3, 2).Result;
            Assert.AreEqual(Status.NoSolution, none.State);
            Assert.AreEqual(0, none.Sets);
            Assert.AreEqual(3, none.TopsLeft);
            Assert.AreEqual(2, none.LegsLeft);
        }

        [Test]
        public void RepeatIsDeterministicAndInputIsNotMutated()
        {
            var recipe = new Recipe(3, 5);
            var first = Calculate(Pallets, recipe, 100, 41);
            var second = Calculate(Pallets, recipe, 100, 41);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Result.State, second.Result.State);
            Assert.AreEqual(first.Result.Sets, second.Result.Sets);
            Assert.AreEqual(first.Result.TopsLeft, second.Result.TopsLeft);
            Assert.AreEqual(first.Result.LegsLeft, second.Result.LegsLeft);
            Assert.AreEqual(8, first.Result.Sets);      // min(100/3=33, 41/5=8)
            Assert.AreEqual(76, first.Result.TopsLeft); // 100 - 8*3
            Assert.AreEqual(1, first.Result.LegsLeft);  // 41 - 8*5

            Assert.AreEqual(3, recipe.TopsPerSet);
            Assert.AreEqual(5, recipe.LegsPerSet);
        }

        [Test]
        public void StockAtLimitsDoesNotOverflow()
        {
            var result = Calculate(Pallets, new Recipe(1, 1), long.MaxValue, long.MaxValue).Result;
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(long.MaxValue, result.Sets);
            Assert.AreEqual(0, result.TopsLeft);
            Assert.AreEqual(0, result.LegsLeft);
        }
    }
}
