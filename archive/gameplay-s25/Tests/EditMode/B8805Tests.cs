using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReliefMapRack;

namespace Game.Tests.EditMode
{
    // Fictional fixtures: WORKING_VALUE.
    public class B8805Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesOrderAndSplitsOnThicknessThenMass()
        {
            var input = new[] { new Panel("z", 2, 4), new Panel("Z", 3, 5),
                                new Panel("b", 7, 2), new Panel("a", 4, 1) };
            var original = (Panel[])input.Clone();
            var first = Pack(Pallets, input, 10, 10);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Packed, first.Status);
            Assert.AreEqual(3, first.Cassettes.Count);
            CheckRange(first.Cassettes[0], 0, 2, 5, 1);
            CheckRange(first.Cassettes[1], 2, 3, 3, 8);
            CheckRange(first.Cassettes[2], 3, 4, 6, 9);
            CollectionAssert.AreEqual(first.Cassettes, Pack(Pallets, input, 10, 10).Cassettes);
            CollectionAssert.AreEqual(original, input);
        }

        static void CheckRange(Cassette c, int start, int end, long g, long mm)
        {
            Assert.AreEqual((start, end, g, mm), (c.Start, c.EndExclusive, c.FreeMassG, c.FreeThicknessMm));
        }

        [Test]
        public void ExactFitAndOverflowSafeSplit()
        {
            const long max = long.MaxValue;
            var input = new[] { new Panel("a", max - 1, max - 1), new Panel("b", 1, 1), new Panel("c", 1, 1) };
            var result = Pack(Pallets, input, max, max);
            Assert.AreEqual(2, result.Cassettes.Count);
            CheckRange(result.Cassettes[0], 0, 2, 0, 0);
            CheckRange(result.Cassettes[1], 2, 3, max - 1, max - 1);
        }

        [Test]
        public void MassAloneExceedsLimit()
        {
            var result = Pack(Pallets, new[] { new Panel("a", 11, 2) }, 10, 10);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(0, result.Cassettes.Count);
        }

        [Test]
        public void OversizedThicknessLeavesNoPartialPlan()
        {
            var result = Pack(Pallets, new[] { new Panel("a", 1, 1), new Panel("b", 1, 11) }, 10, 10);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(0, result.Cassettes.Count);
        }

        [Test]
        public void InvalidInputTakesPrecedence()
        {
            var input = new[] { new Panel("a", 11, 1), new Panel("a", 1, 1) };
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, input, 10, 10).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, null, 10, 10).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, new Panel[0], 0, 10).Status);
            foreach (var panel in new[] { default(Panel), new Panel(" ", 1, 1),
                                          new Panel("a", 0, 1), new Panel("a", 1, -1) })
                Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, new[] { panel }, 10, 10).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Pack(null, null, 0, 0);
            var incompatible = Pack(CargoFit.Feature.None, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Skipped, unknown.Status);
            Assert.AreEqual(Outcome.Skipped, incompatible.Status);
            Assert.AreEqual(0, unknown.Cassettes.Count);
            Assert.AreEqual(0, incompatible.Cassettes.Count);
        }

        [Test]
        public void EmptyInputNeedsNoCassette()
        {
            var result = Pack(Pallets, new Panel[0], 1, 1);
            Assert.AreEqual(Outcome.Packed, result.Status);
            Assert.AreEqual(0, result.Cassettes.Count);
        }
    }
}
