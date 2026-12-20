using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingScopeMatch;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional observation points and inventory.
    public class B10701Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void FiltersAndOrdersByOrdinalId()
        {
            var match = Match(Pallets, new[] { new Point("P", "R", 50, 80, 2) }, new[]
            {
                new Scope("z", "R", 70), new Scope("a", "R", 60), new Scope("Z", "R", 50),
                new Scope("D", "X", 90, true), new Scope("X", "r", 60),
                new Scope("L", "R", 49), new Scope("H", "R", 81)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, match.Fit);
            Assert.AreEqual(Status.Covered, match.State);
            Assert.AreEqual(1, match.Result.Count);
            var row = match.Result[0];
            Assert.AreEqual("P", row.PointId);
            Assert.AreEqual(new[] { "Z", "a" }, row.Assigned);
            Assert.AreEqual(0, row.Missing);
            Assert.AreEqual(new[] { "D" }, row.Damaged);
            Assert.AreEqual(new[] { "X" }, row.WrongPrism);
            Assert.AreEqual(new[] { "H", "L" }, row.OutsideRange);
        }

        [Test]
        public void UpperLimitCoversDemand()
        {
            var match = Match(Pallets, new[] { new Point("P", "R", 50, 80, 1) },
                new[] { new Scope("S", "R", 80) });
            Assert.AreEqual(Status.Covered, match.State);
            Assert.AreEqual(new[] { "S" }, match.Result[0].Assigned);
        }

        [Test]
        public void ReassignsAndRepeatsWithoutReorderingInput()
        {
            var points = new[] { new Point("B", "R", 50, 50, 1), new Point("A", "R", 50, 80, 1) };
            var scopes = new[] { new Scope("2", "R", 80), new Scope("1", "R", 50) };
            for (int i = 0; i < 2; i++)
            {
                var match = Match(Pallets, points, scopes);
                Assert.AreEqual(Status.Covered, match.State);
                Assert.AreEqual("A", match.Result[0].PointId);
                Assert.AreEqual(new[] { "2" }, match.Result[0].Assigned);
                Assert.AreEqual("B", match.Result[1].PointId);
                Assert.AreEqual(new[] { "1" }, match.Result[1].Assigned);
                Assert.AreEqual(new[] { "2" }, match.Result[1].OutsideRange);
            }
            Assert.AreEqual("B", points[0].Id);
            Assert.AreEqual("2", scopes[0].Id);
        }

        [Test]
        public void ShortageDoesNotReuseStockOrOverflow()
        {
            var match = Match(Pallets, new[] { new Point("A", "R", 1, 1, int.MaxValue),
                new Point("B", "R", 1, 1, int.MaxValue) }, new[] { new Scope("S", "R", 1) });
            Assert.AreEqual(Status.Infeasible, match.State);
            Assert.AreEqual(int.MaxValue - 1, match.Result[0].Missing);
            Assert.AreEqual(int.MaxValue, match.Result[1].Missing);
            Assert.AreEqual(0, match.Result[1].Assigned.Count);
        }

        [Test]
        public void InvalidManifestHasNoAllocation()
        {
            var p = new Point("P", "R", 1, 2, 1);
            var s = new Scope("S", "R", 1);
            Assert.AreEqual(Status.InvalidData, Match(Pallets, new[] { p, p }, new[] { s }).State);
            Assert.AreEqual(Status.InvalidData, Match(Pallets, new[] { p }, new[] { s, s }).State);
            Assert.AreEqual(Status.InvalidData, Match(Pallets, new[] { p }, null).State);
            foreach (var bad in new[] { new Point(" ", "R", 1, 2, 1), new Point("P", "R", 2, 1, 1),
                new Point("P", "R", 1, 2, -1), new Point("P", "", 1, 2, 1) })
            {
                var match = Match(Pallets, new[] { bad }, new[] { s });
                Assert.AreEqual(Status.InvalidData, match.State);
                Assert.IsNull(match.Result);
            }
            Assert.AreEqual(Status.InvalidData, Match(Pallets, new[] { p },
                new[] { new Scope("S", "R", 0, true) }).State);
        }

        [Test]
        public void GatePrecedesManifestValidation()
        {
            var unknown = Match(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Status.Blocked, unknown.State);
            Assert.IsNull(unknown.Result);
            var blocked = Match(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Status.Blocked, blocked.State);
            Assert.IsNull(blocked.Result);
        }
    }
}
