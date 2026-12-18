using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KayakOverhang;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE, in mm.
    public sealed class B4705Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Part Rack = new Part("R", -200, 300);

        [Test]
        public void DifferentHullsLimitEachEndWithoutReordering()
        {
            var hulls = new[] { new Part("z", -400, 200), new Part("A", -100, 550) };
            var result = Check(Pallets | CargoFit.Feature.LooseBulk, -500, 700, 20, 50, Rack, hulls);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var range = result.Plan.Value;
            Assert.AreEqual(-80L, range.MinMm);
            Assert.AreEqual(100L, range.MaxMm);
            Assert.IsFalse(range.Contains(-81));
            Assert.IsTrue(range.Contains(-80));
            Assert.IsTrue(range.Contains(0));
            Assert.IsTrue(range.Contains(100));
            Assert.IsFalse(range.Contains(101));
            Assert.AreEqual("z", hulls[0].Id);
            Assert.AreEqual("A", hulls[1].Id);
        }

        [Test]
        public void RackLeavesExactlyOnePosition()
        {
            var range = Check(Pallets, 0, 530, 10, 20, Rack, new[] { new Part("r", 0, 10) }).Plan.Value;
            Assert.IsFalse(range.IsEmpty);
            Assert.IsTrue(range.Contains(210));
            Assert.IsFalse(range.Contains(209));
            Assert.IsFalse(range.Contains(211));
        }

        [TestCase(529, 10, 20)]
        [TestCase(500, 400, 400)]
        public void ValidButImpossible(int wall, int left, int right)
        {
            var result = Check(Pallets, 0, wall, left, right, Rack, Array.Empty<Part>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var range = result.Plan.Value;
            Assert.IsTrue(range.IsEmpty);
            Assert.IsFalse(range.Contains(range.MinMm));
            Assert.IsFalse(range.Contains(range.MaxMm));
        }

        [Test]
        public void WideArithmeticAndExtremeQueries()
        {
            var rack = new Part("R", int.MinValue, int.MinValue + 1);
            var range = Check(Pallets, 0, int.MaxValue, 1, 0, rack, Array.Empty<Part>()).Plan.Value;
            Assert.AreEqual(2147483649L, range.MinMm);
            Assert.AreEqual(4294967294L, range.MaxMm);
            Assert.IsFalse(range.Contains(long.MinValue));
            Assert.IsFalse(range.Contains(long.MaxValue));
            var empty = Check(Pallets, 1, 2, int.MaxValue, int.MaxValue, Rack, Array.Empty<Part>()).Plan.Value;
            Assert.IsTrue(empty.IsEmpty);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesGeometry(int? flags, CargoFit.Verdict expected)
        {
            var result = Check((CargoFit.Feature?)flags, 0, 0, -1, -1, default, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
        }

        [TestCase(null, 0, 1)]
        [TestCase(" ", 0, 1)]
        [TestCase("R", 0, 1)]
        [TestCase("A", 0, 1)]
        [TestCase("B", 1, 1)]
        [TestCase("B", 2, 1)]
        public void InvalidHullEvenWhenRackCannotFit(string id, int left, int right)
        {
            var hulls = new[] { new Part("A", 0, 1), new Part(id, left, right) };
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, 1, 0, 0, Rack, hulls));
        }

        [Test]
        public void InvalidRackWallsClearancesAndMissingList()
        {
            var none = Array.Empty<Part>();
            Assert.Throws<ArgumentException>(() => Check(Pallets, 0, 1, 0, 0, default, none));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, 0, 1, 0, 0, Rack, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, 1, 0, 0, Rack, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 2, 1, 0, 0, Rack, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 0, 1, -1, 0, Rack, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 0, 1, 0, -1, Rack, none));
        }
    }
}
