using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ApiaryBackhaul;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet counts and weights.
    public class B4215Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FullStartUnloadsBeforePickupAndRevisitsRemainingStock()
        {
            var points = new[] { new Point("A", 2, 100, 0), new Point("a", 1, 100, 4) };
            var route = new[] { "a", "A", "a" };
            var result = Plan(Pallets, 3, 300, 50, points, route);
            Assert.AreEqual(Status.Completed, result.Status);
            Assert.AreEqual(3, result.Stops.Count);
            Check(result.Stops[0], "a", 1, 1, 3, 2, 1, 250);
            Check(result.Stops[1], "A", 2, 0, 0, 0, 1, 50);
            Check(result.Stops[2], "a", 0, 2, 1, 0, 3, 150);
            Assert.AreEqual(4, points[1].DrumPallets);
            Assert.AreEqual(1, points[1].JarPallets);
            CollectionAssert.AreEqual(new[] { "a", "A", "a" }, route);
        }

        static void Check(Stop s, string id, int delivered, int taken, int left,
            int jars, int drums, int kg)
        {
            Assert.AreEqual(id, s.PointId);
            Assert.AreEqual(delivered, s.Delivered);
            Assert.AreEqual(taken, s.Collected);
            Assert.AreEqual(left, s.LeftAtPoint);
            Assert.AreEqual(jars, s.JarsOnBoard);
            Assert.AreEqual(drums, s.DrumsOnBoard);
            Assert.AreEqual(kg, s.LoadKg);
        }

        [TestCase(199, 0)]
        [TestCase(200, 1)]
        [TestCase(299, 1)]
        public void WeightLimitsWholePallets(int limit, int taken)
        {
            var points = new[] { new Point("X", 0, 0, 3), new Point("Y", 1, 100, 0) };
            var result = Plan(Pallets, 4, limit, 100, points, new[] { "X", "Y" });
            Assert.AreEqual(Status.Completed, result.Status);
            Check(result.Stops[0], "X", 0, taken, 3 - taken, 1, taken, 100 + taken * 100);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Plan(null, 0, 0, 0, null, null).Status);
            Assert.AreEqual(Status.Incompatible, Plan(CargoFit.Feature.None, 0, 0, 0, null, null).Status);
        }

        [Test]
        public void InvalidDefinitionsAndRoute()
        {
            var p = new Point("A", 1, 1, 0);
            var route = new[] { "A" };
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, 1, 1, new[] { p, p }, route).Status);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, 1, 1, new[] { p, default(Point) }, route).Status);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, 1, 1, new[] { p }, new[] { "B" }).Status);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, 1, 0, new[] { p }, route).Status);
            Assert.AreEqual(Status.InvalidData, Plan(Pallets, 1, 1, 1, new[] { new Point("A", 0, 0, -1) }, route).Status);
        }

        [TestCase(2, 1, 1)]
        [TestCase(int.MaxValue, 2, int.MaxValue)]
        public void ImpossibleStartHasNoPartialStops(int count, int mass, int slots)
        {
            var r = Plan(Pallets, slots, int.MaxValue, 1,
                new[] { new Point("A", count, mass, 0) }, new[] { "A" });
            Assert.AreEqual(Status.NoSolution, r.Status);
            Assert.AreEqual(0, r.Stops.Count);
        }
    }
}
