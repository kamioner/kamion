using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PotatoReturnSweep;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample route, counts and weights.
    public class B3915Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void KeepsRouteOrderAndContinuesAfterHeavyCrate()
        {
            var route = new[] { new Point("Z", 2, 6), new Point("A", 1, 5), new Point("a", 3, 2) };
            var result = Plan(Pallets | CargoFit.Feature.LooseBulk, 6, 16, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var rows = result.Pickups;
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual(("Z", 2, 0), (rows[0].Id, rows[0].Taken, rows[0].Remaining));
            Assert.AreEqual(("A", 0, 1), (rows[1].Id, rows[1].Taken, rows[1].Remaining));
            Assert.AreEqual(("a", 2, 1), (rows[2].Id, rows[2].Taken, rows[2].Remaining));
            Assert.AreEqual(("a", 3, 2L), (route[2].Id, route[2].Count, route[2].CrateKg));
        }

        [Test]
        public void SlotsLimitPickupAndLaterPointsStayVisible()
        {
            var rows = Plan(Pallets, 2, 100, new[] { new Point("B", 3, 4), new Point("A", 2, 1) }).Pickups;
            Assert.AreEqual((2, 1), (rows[0].Taken, rows[0].Remaining));
            Assert.AreEqual((0, 2), (rows[1].Taken, rows[1].Remaining));
        }

        [Test]
        public void NoRoomAndEmptyStockAreValid()
        {
            var route = new[] { new Point("A", 1, 3) };
            Assert.AreEqual(0, Plan(Pallets, 0, 3, route).Pickups[0].Taken);
            Assert.AreEqual(1, Plan(Pallets, 1, 0, route).Pickups[0].Remaining);
            Assert.AreEqual(0, Plan(Pallets, 1, 3, new[] { new Point("A", 0, 3) }).Pickups[0].Taken);
            Assert.AreEqual(0, Plan(Pallets, 1, 3, Array.Empty<Point>()).Pickups.Count);
        }

        [Test]
        public void BoundsMassBeforeMultiplying()
        {
            var route = new[] { new Point("A", int.MaxValue, long.MaxValue), new Point("B", 1, 1) };
            var rows = Plan(Pallets, int.MaxValue, long.MaxValue, route).Pickups;
            Assert.AreEqual(1, rows[0].Taken);
            Assert.AreEqual(int.MaxValue - 1, rows[0].Remaining);
            Assert.AreEqual(0, rows[1].Taken);
        }

        [Test]
        public void CargoFitStopsBeforeValidation()
        {
            var unknown = Plan(null, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(0, unknown.Pickups.Count);
            Assert.AreEqual(CargoFit.Verdict.Unknown, Plan((CargoFit.Feature)9, -1, -1, null).Status);
            var blocked = Plan(CargoFit.Feature.None, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.AreEqual(0, blocked.Pickups.Count);
        }

        [Test]
        public void RejectsInvalidDataEvenAfterCapacityRunsOut()
        {
            var point = new Point("A", 1, 1);
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, 1, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, -1, 1, new[] { point }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 1, -1, new[] { point }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 1, 1, new[] { new Point("A", -1, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 1, 1, new[] { new Point("A", 1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 1, 1, new[] { new Point("A", 1, -1) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 1, 1, new[] { new Point(null, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 1, 1, new[] { new Point(" ", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 1, 1, new[] { point, point }));
        }
    }
}
