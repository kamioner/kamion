using Game.Gameplay;
using NUnit.Framework;
using N = Game.Gameplay.FoldCrateNesting;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions in mm and manufacturer limits.
    public class B6303Tests
    {
        static readonly N.Crate Standard = new N.Crate("A", 80, 20, 5);

        [TestCase(189, 0, 0)]
        [TestCase(190, 1, 190)]
        [TestCase(209, 1, 190)]
        [TestCase(249, 3, 230)]
        [TestCase(250, 4, 250)]
        [TestCase(900, 5, 270)]
        public void IncludesBaseAndOneLid(int clearance, int count, int height)
        {
            var answer = N.Calculate(F.Pallets | F.Refrigeration, clearance, 100, 10, new[] { Standard });
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Verdict);
            var stack = answer.Stack.Value;
            Assert.AreEqual(count == 0 ? N.Outcome.NoSpace : N.Outcome.Fits, stack.Status);
            Assert.AreEqual(count, stack.Count);
            Assert.AreEqual(height, stack.HeightMm);
            Assert.AreEqual(count == 0 ? null : "A", stack.CrateId);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((F)8, CargoFit.Verdict.Unknown)]
        [TestCase(F.None, CargoFit.Verdict.Incompatible)]
        public void FitPrecedesValidation(F? declared, CargoFit.Verdict expected)
        {
            var answer = N.Calculate(declared, -1, 0, 0, null);
            Assert.AreEqual(expected, answer.Verdict);
            Assert.IsFalse(answer.Stack.HasValue);
        }

        [TestCase(null, 80, 20, 5)]
        [TestCase(" ", 80, 20, 5)]
        [TestCase(" B", 80, 20, 5)]
        [TestCase("A", 90, 20, 5)]
        [TestCase("B", 0, 20, 5)]
        [TestCase("B", 80, 0, 5)]
        [TestCase("B", 80, 81, 5)]
        [TestCase("B", 80, 20, 0)]
        public void RejectsEntireInvalidCatalog(string id, int folded, int pitch, int limit)
        {
            var crates = new[] { Standard, new N.Crate(id, folded, pitch, limit) };
            Assert.AreEqual(N.Outcome.InvalidData, N.Calculate(F.Pallets, 500, 0, 0, crates).Stack.Value.Status);
        }

        [Test]
        public void RejectsMissingDefinitionsAndNegativeDimensions()
        {
            var crates = new[] { Standard };
            Assert.AreEqual(N.Outcome.InvalidData, N.Calculate(F.Pallets, 0, 0, 0, null).Stack.Value.Status);
            Assert.AreEqual(N.Outcome.InvalidData, N.Calculate(F.Pallets, 0, 0, 0, new N.Crate[0]).Stack.Value.Status);
            Assert.AreEqual(N.Outcome.InvalidData, N.Calculate(F.Pallets, -1, 0, 0, crates).Stack.Value.Status);
            Assert.AreEqual(N.Outcome.InvalidData, N.Calculate(F.Pallets, 100, -1, 0, crates).Stack.Value.Status);
            Assert.AreEqual(N.Outcome.InvalidData, N.Calculate(F.Pallets, 100, 0, -1, crates).Stack.Value.Status);
        }

        [Test]
        public void MaximizesCountThenUsesOrdinalIdWithoutSortingInput()
        {
            var small = new N.Crate("0", 80, 20, 1);
            var lower = new N.Crate("a", 80, 20, 5);
            var crates = new[] { lower, small, Standard };
            var first = N.Calculate(F.Pallets, 120, 0, 0, crates);
            Assert.AreEqual("A", first.Stack.Value.CrateId);
            Assert.AreEqual(3, first.Stack.Value.Count);
            Assert.AreEqual(first, N.Calculate(F.Pallets, 120, 0, 0, crates));
            Assert.AreEqual(first, N.Calculate(F.Pallets, 120, 0, 0, new[] { Standard, small, lower }));
            CollectionAssert.AreEqual(new[] { lower, small, Standard }, crates);
        }

        [Test]
        public void DoesNotWrapAtIntLimit()
        {
            const int max = int.MaxValue;
            var crates = new[] { new N.Crate("A", 1, 1, max) };
            Assert.AreEqual(N.Outcome.NoSpace, N.Calculate(F.Pallets, max, max, max, crates).Stack.Value.Status);
            var stack = N.Calculate(F.Pallets, max, 0, 0, crates).Stack.Value;
            Assert.AreEqual(max, stack.Count);
            Assert.AreEqual(max, stack.HeightMm);
        }
    }
}
