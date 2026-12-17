using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PalletFloorBounds;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic floor and placements in mm.
    public class B1603Tests
    {
        [Test]
        public void GatePrecedesGeometry()
        {
            foreach (var f in new Feature?[] { null, Feature.None, (Feature)8 })
            {
                var result = Check(f, 0, 0, null);
                Assert.AreEqual(f == Feature.None ? Verdict.Incompatible : Verdict.Unknown, result.Status);
                Assert.AreEqual(0, result.ById.Count);
            }
        }

        [Test]
        public void CornersContactAndRotationById()
        {
            var rows = new[] {
                new Placement("A", -3, -7, 40, 60), new Placement("B", 60, 140, 40, 60),
                new Placement("C", 60, 140, 60, 40), new Placement("D", 80, 190, 40, 60)
            };
            var copy = (Placement[])rows.Clone();
            var (status, map) = Check(Feature.Pallets, 100, 200, rows);
            Assert.AreEqual(Verdict.Compatible, status);
            Assert.AreEqual(4, map.Count);
            Assert.AreEqual((3L, 0L, 7L, 0L), map["A"]);
            Assert.AreEqual((0L, 0L, 0L, 0L), map["B"]);
            Assert.AreEqual((0L, 20L, 0L, 0L), map["C"]);
            Assert.AreEqual((0L, 20L, 0L, 50L), map["D"]);
            CollectionAssert.AreEqual(copy, rows);
        }

        [Test]
        public void WidensBeforeArithmetic()
        {
            var p = new Placement("X", int.MinValue, int.MaxValue, 1, int.MaxValue);
            var result = Check(Feature.Pallets | Feature.Refrigeration, 1, 1, new[] { p });
            Assert.AreEqual((2147483648L, 0L, 0L, 4294967293L), result.ById["X"]);
        }

        [Test]
        public void RejectsInvalidGeometryAndAmbiguousIds()
        {
            const Feature f = Feature.Pallets;
            var p = new Placement("A", 0, 0, 1, 1);
            Assert.Throws<ArgumentNullException>(() => Check(f, 1, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(f, 0, 1, new[] { p }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(f, 1, -1, new[] { p }));
            foreach (var bad in new[] { p, new Placement(" ", 0, 0, 1, 1),
                new Placement("B", 0, 0, 0, 1), new Placement("B", 0, 0, 1, -1) })
                Assert.Throws<ArgumentException>(() => Check(f, 1, 1, new[] { p, bad }));
        }
    }
}
