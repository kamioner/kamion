using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ReamMass;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic paper, packaging and capacity data.
    public class B6403Tests
    {
        [Test]
        public void IncludesEachWrapAndOnePallet()
        {
            var lines = new[] { new Line("paper", 62370, 80, 500, 2, 5) };
            var result = Calculate(Pallets | Refrigeration, lines, 100, 5200);
            Assert.AreEqual(Compatible, result.Status);
            Assert.AreEqual(5100L, result.Mass.GrossGrams);
            Assert.AreEqual(100L, result.Mass.MarginGrams);
            Assert.IsTrue(result.Mass.WithinLimit);
        }

        [Test]
        public void FractionsReachExactLimitWithoutChangingInput()
        {
            var first = new Line("a", 2000, 100, 1, 2, 0);
            var second = new Line("A", 6000, 100, 1, 1, 0);
            var lines = new[] { first, second };
            var mass = Calculate(Pallets, lines, 0, 1).Mass;
            Assert.AreEqual(1L, mass.GrossGrams);
            Assert.AreEqual(0L, mass.MarginGrams);
            Assert.IsTrue(mass.WithinLimit);
            var repeat = Calculate(Pallets, lines, 0, 1).Mass;
            Assert.AreEqual(mass.GrossGrams, repeat.GrossGrams);
            Assert.AreEqual(mass.MarginGrams, repeat.MarginGrams);
            Assert.AreEqual(first, lines[0]);
            Assert.AreEqual(second, lines[1]);
        }

        [Test]
        public void OneMicrogramRoundsToOneGramOverLimit()
        {
            var result = Calculate(Pallets, new[] { new Line("x", 1, 1, 1, 1, 0) }, 100, 100);
            Assert.AreEqual(Compatible, result.Status);
            Assert.AreEqual(101L, result.Mass.GrossGrams);
            Assert.AreEqual(-1L, result.Mass.MarginGrams);
            Assert.IsFalse(result.Mass.WithinLimit);
        }

        [Test]
        public void CargoGatePrecedesCalculation()
        {
            var absent = Calculate(null, null, -1, -1);
            Assert.AreEqual(Unknown, absent.Status);
            Assert.IsNull(absent.Mass);
            var unknown = Calculate((CargoFit.Feature)9, null, 0, 0);
            Assert.AreEqual(Unknown, unknown.Status);
            Assert.IsNull(unknown.Mass);
            var rejected = Calculate(None, null, 0, 0);
            Assert.AreEqual(Incompatible, rejected.Status);
            Assert.IsNull(rejected.Mass);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, 0, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, Array.Empty<Line>(), 0, 1));
            foreach (string id in new[] { null, "", " " })
                Assert.Throws<ArgumentException>(() => Calculate(Pallets,
                    new[] { new Line(id, 1, 1, 1, 1, 0) }, 0, 1));
            var pair = new[] { new Line("x", 1, 1, 1, 1, 0), new Line("x", 2, 1, 1, 1, 0) };
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, pair, 0, 1));
        }

        [Test]
        public void RejectsInvalidQuantities()
        {
            foreach (var bad in new[]
            {
                new Line("x", 0, 1, 1, 1, 0), new Line("x", 1, -1, 1, 1, 0),
                new Line("x", 1, 1, 0, 1, 0), new Line("x", 1, 1, 1, 0, 0),
                new Line("x", 1, 1, 1, 1, -1)
            })
                Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { bad }, 0, 1));
            var lines = new[] { new Line("x", 1, 1, 1, 1, 0) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, lines, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, lines, 0, -1));
        }

        [Test]
        public void PreservesLastMicrogramAndRejectsOverflow()
        {
            const long max = long.MaxValue;
            var tiny = new[] { new Line("x", 1, 1, 1, 1, 0) };
            var mass = Calculate(Pallets, tiny, max - 1, 0).Mass;
            Assert.AreEqual(max, mass.GrossGrams);
            Assert.AreEqual(-max, mass.MarginGrams);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, tiny, max, max));
            var huge = new[] { new Line("x", max, max, 1, 1, 0) };
            Assert.Throws<OverflowException>(() => Calculate(Pallets, huge, 0, max));
        }
    }
}
