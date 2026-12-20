using System;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions in mm.
    public class B1601Tests
    {
        [TestCase(2400, true, 2, 3, 6, false)]
        [TestCase(2399, true, 2, 2, 4, true)]
        [TestCase(2399, false, 1, 3, 3, false)]
        public void UniformRows(int length, bool allowRotation, int rows, int columns, int count, bool rotated)
        {
            var result = PalletRowCapacity.Calculate(Feature.Pallets, 2400, length, 800, 1200, allowRotation);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var grid = result.Grid.Value;
            Assert.AreEqual(rows, grid.Rows);
            Assert.AreEqual(columns, grid.Columns);
            Assert.AreEqual(count, grid.Count);
            Assert.AreEqual(rotated, grid.Rotated);
        }

        [TestCase(null, Verdict.Unknown, 2400)]
        [TestCase(Feature.None, Verdict.Incompatible, 2400)]
        [TestCase((Feature)8, Verdict.Unknown, 0)]
        [TestCase(Feature.None, Verdict.Incompatible, 0)]
        public void DeclarationPrecedesGeometry(Feature? declared, Verdict expected, int size)
        {
            var result = PalletRowCapacity.Calculate(declared, size, size, 800, 1200, true);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Grid.HasValue);
        }

        [Test]
        public void CompatibleButTooSmall()
        {
            var result = PalletRowCapacity.Calculate(Feature.Pallets | Feature.Refrigeration, 1, 1, 2, 3, true);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(0L, result.Grid.Value.Count);
            Assert.IsFalse(result.Grid.Value.Rotated);
        }

        [Test]
        public void ProductFitsLong()
        {
            var grid = PalletRowCapacity.Calculate(Feature.Pallets, int.MaxValue, int.MaxValue, 1, 1, true).Grid.Value;
            Assert.AreEqual(4611686014132420609L, grid.Count);
            Assert.IsFalse(grid.Rotated);
        }

        [TestCase(0, 1, 1, 1)]
        [TestCase(1, -1, 1, 1)]
        [TestCase(1, 1, 0, 1)]
        [TestCase(1, 1, 1, -1)]
        public void RejectsNonPositiveDimensions(int width, int length, int palletWidth, int palletLength)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                PalletRowCapacity.Calculate(Feature.Pallets, width, length, palletWidth, palletLength, true));
        }
    }
}
