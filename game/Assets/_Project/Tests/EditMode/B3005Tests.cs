using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BikeHandlebarGap;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all fixture positions and reaches in mm.
    public class B3005Tests
    {
        [Test]
        public void DeclarationPrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Check(null, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Check(Feature.None, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, Check(Feature.Pallets, null).Status);
        }

        [Test]
        public void InvalidDataRejectsWholeLoad()
        {
            var a = new Bike("A", 0, 0, 1, 1);
            foreach (var bad in new[] { default(Bike), new Bike(" ", 0, 0, 0, 1),
                new Bike("B", 0, 0, -1, 0), new Bike("B", 0, 0, 0, -1), a })
            {
                var result = Check(Feature.Pallets, new[] { a, new Bike("C", 0, 0, 1, 1), bad });
                Assert.AreEqual(Outcome.InvalidInput, result.Status);
                Assert.AreEqual(0, result.Collisions.Count);
            }
        }

        [Test]
        public void TouchEmptyAndOtherLevelAreClear()
        {
            var result = Check(Feature.Pallets, new[] {
                new Bike("B", 1, 200, 40, 20), new Bike("A", 1, 100, 30, 60),
                new Bike("C", 2, 100, 30, 60), new Bike("D", 1, 120, 0, 0) });
            Assert.AreEqual(Outcome.NoOverlap, result.Status);
            Assert.AreEqual(0, result.Collisions.Count);
        }

        [Test]
        public void FirstPerLevelIncludesEarlierNonNeighbour()
        {
            var result = Check(Feature.Pallets, new[] {
                new Bike("D", 1, 400, 400, 1), new Bike("C", 1, 300, 190, 10),
                new Bike("B", 1, 200, 10, 10), new Bike("A", 1, 100, 20, 25),
                new Bike("a", 2, 500, 10, 5), new Bike("Z", 2, 500, 20, 20) });
            Assert.AreEqual(Outcome.Overlap, result.Status);
            Assert.AreEqual(2, result.Collisions.Count);
            Verify(result.Collisions[0], 1, "A", "C", 15);
            Verify(result.Collisions[1], 2, "Z", "a", 15);
        }

        [Test]
        public void TiedMountUsesOrdinalEvenWhenLeftBarSortsLast()
        {
            var result = Check(Feature.Pallets, new[] { new Bike("A", 0, 10, 0, 8),
                new Bike("B", 0, 10, 5, 0), new Bike("C", 0, 20, 12, 0) });
            Verify(result.Collisions[0], 0, "A", "C", 8);
        }

        [Test]
        public void EndAndLengthExceedIntRange()
        {
            const int m = int.MaxValue;
            var result = Check(Feature.Pallets, new[] {
                new Bike("A", 0, m, m, m), new Bike("B", 0, m, m, m) });
            Verify(result.Collisions[0], 0, "A", "B", 2L * m);
        }

        private static void Verify(Collision hit, int level, string first, string second, long mm)
        {
            Assert.AreEqual(level, hit.Level);
            Assert.AreEqual(first, hit.FirstId);
            Assert.AreEqual(second, hit.SecondId);
            Assert.AreEqual(mm, hit.OverlapMm);
        }
    }
}
