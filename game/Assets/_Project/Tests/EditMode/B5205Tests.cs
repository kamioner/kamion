using System;
using Game.Gameplay;
using NUnit.Framework;
using Table = Game.Gameplay.ChessTables.Table;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic tournament dimensions in mm and board counts.
    public sealed class B5205Tests
    {
        [Test]
        public void MinimumSelectionIsOrdinalAndRepeatable()
        {
            var tables = new[] { new Table("a", 900, 440), new Table("Z", 900, 440),
                new Table("X", 1350, 440), new Table("B", 450, 440) };
            for (int i = 0; i < 2; i++)
            {
                var run = ChessTables.Check(Feature.Pallets | Feature.LooseBulk, tables, 4, 400, 50, 25, 20);
                Assert.AreEqual(Verdict.Compatible, run.Status);
                Assert.IsTrue(run.Result.Feasible);
                CollectionAssert.AreEqual(new[] { "X", "Z" }, run.Result.SelectedIds);
                Assert.AreEqual("a", tables[0].Id);
                Assert.AreEqual("X", tables[2].Id);
            }
        }

        [TestCase(900, 440, 2)]
        [TestCase(899, 440, 1)]
        [TestCase(900, 439, 0)]
        [TestCase(450, 440, 1)]
        [TestCase(449, 440, 0)]
        [TestCase(900, 1000, 2)]
        public void OneRowWithoutTrailingGap(int length, int depth, int expected)
        {
            var plan = ChessTables.Check(Feature.Pallets, new[] { new Table("T", length, depth) },
                3, 400, 50, 25, 20).Result;
            Assert.AreEqual(expected, plan.CapacityById["T"]);
            Assert.IsFalse(plan.Feasible);
            Assert.AreEqual(3 - expected, plan.MissingBoards);
            Assert.IsEmpty(plan.SelectedIds);
        }

        [Test]
        public void ZeroDemandNeedsNoTables()
        {
            var plan = ChessTables.Check(Feature.Pallets, Array.Empty<Table>(), 0, 1, 0, 0, 0).Result;
            Assert.IsTrue(plan.Feasible);
            Assert.IsEmpty(plan.SelectedIds);
        }

        [Test]
        public void LargeInputsDoNotWrap()
        {
            const int max = int.MaxValue;
            var tables = new[] { new Table("A", max, max), new Table("B", max, max) };
            var plan = ChessTables.Check(Feature.Pallets, tables, max, 1, 0, 0, 0).Result;
            Assert.AreEqual(max, plan.CapacityById["A"]);
            CollectionAssert.AreEqual(new[] { "A" }, plan.SelectedIds);
            Assert.AreEqual(1, ChessTables.Check(Feature.Pallets, tables, 1, 1, max, 0, 0).Result.CapacityById["B"]);
            Assert.AreEqual(0, ChessTables.Check(Feature.Pallets, tables, 1, 1, 0, max, max).Result.CapacityById["A"]);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        public void CargoPrecedesValidation(Feature? declared, Verdict expected)
        {
            var run = ChessTables.Check(declared, null, -1, 0, -1, -1, -1);
            Assert.AreEqual(expected, run.Status);
            Assert.IsNull(run.Result);
        }

        [Test]
        public void InvalidDefinitionsAreRejectedEvenWithoutDemand()
        {
            var t = new Table("A", 1, 1);
            void Check(params Table[] tables) => ChessTables.Check(Feature.Pallets, tables, 0, 1, 0, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Check(null));
            Assert.Throws<ArgumentException>(() => Check(t, t));
            Assert.Throws<ArgumentException>(() => Check(new Table(null, 1, 1)));
            Assert.Throws<ArgumentException>(() => Check(new Table(" ", 1, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Table("A", 0, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Table("A", 1, -1)));
        }

        [TestCase(-1, 1, 0, 0, 0)]
        [TestCase(1, 0, 0, 0, 0)]
        [TestCase(1, 1, -1, 0, 0)]
        [TestCase(1, 1, 0, -1, 0)]
        [TestCase(1, 1, 0, 0, -1)]
        public void InvalidRanges(int demand, int side, int gap, int end, int depth)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ChessTables.Check(Feature.Pallets, Array.Empty<Table>(), demand, side, gap, end, depth));
        }
    }
}
