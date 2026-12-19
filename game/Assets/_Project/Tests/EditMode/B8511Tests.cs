using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailExpoSpare;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional parts, quantities and simulation minutes.
    public class B8511Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        private static Warehouse Site(string id = "A") => new Warehouse
        {
            Id = id, OutboundMinutes = 2, ReturnMinutes = 3, PickingMinutes = 5,
            Stock = new[] { ("tor", 2), ("styk", 1) },
            Windows = new[] { (0L, 107L) }
        };

        private static (CargoFit.Verdict Verdict, Outcome Status, Trip? Plan) Run(params Warehouse[] sites)
            => Select(Load, 100, 120, new[] { "tor", "styk" },
                new[] { ("tor", 2), ("styk", 1) }, sites);

        [Test]
        public void ClosingMidPickExcludesNearSite()
        {
            var near = Site();
            near.Windows = new[] { (100L, 106L), (107L, 111L) };
            var far = Site("B");
            far.OutboundMinutes = 6;
            far.ReturnMinutes = 7;
            far.Windows = new[] { (150L, 165L), (108L, 113L) };
            var result = Run(near, far);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Selected, result.Status);
            var trip = result.Plan.Value;
            Assert.AreEqual("B", trip.WarehouseId);
            Assert.AreEqual(106L, trip.Arrival);
            Assert.AreEqual(2L, trip.WaitingMinutes);
            Assert.AreEqual(108L, trip.PickingStart);
            Assert.AreEqual(113L, trip.PickingEnd);
            Assert.AreEqual(120L, trip.HallReturn);
            Assert.AreEqual(0L, trip.MarginMinutes);
        }

        [Test]
        public void ExactCloseAndLateReturn()
        {
            var site = Site();
            Assert.AreEqual(10L, Run(site).Plan.Value.MarginMinutes);
            site.ReturnMinutes = 15;
            Assert.AreEqual(-2L, Run(site).Plan.Value.MarginMinutes);
            site.Windows = new[] { (0L, 102L) };
            Assert.AreEqual(Outcome.Infeasible, Run(site).Status);
        }

        [Test]
        public void ReturnLegChangesWinner()
        {
            var slow = Site();
            slow.ReturnMinutes = 12;
            var fast = Site("B");
            fast.OutboundMinutes = 4;
            fast.Windows = new[] { (0L, 110L) };
            Assert.AreEqual("B", Run(slow, fast).Plan.Value.WarehouseId);
        }

        [Test]
        public void CannotPoolStock()
        {
            var a = Site();
            var b = Site("B");
            a.Stock = new[] { ("tor", 2) };
            b.Stock = new[] { ("tor", 1), ("styk", 1) };
            var result = Run(a, b);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Plan);
            Assert.AreEqual(Outcome.Infeasible, Run().Status);
        }

        [Test]
        public void OrdinalTieRepeatableWithoutMutation()
        {
            var sites = new[] { Site("a"), Site("Z") };
            sites[0].Windows = new[] { (150L, 165L), (0L, 107L) };
            var first = Run(sites).Plan.Value;
            Assert.AreEqual("Z", first.WarehouseId);
            Assert.AreEqual(first, Run(sites).Plan.Value);
            Assert.AreEqual(first, Run(sites[1], sites[0]).Plan.Value);
            Assert.AreEqual("a", sites[0].Id);
            Assert.AreEqual(150L, sites[0].Windows[0].Open);
            Assert.AreEqual(2, sites[1].Stock[0].Quantity);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (CargoFit.Feature? feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Select(feature, -1, 0, null, null, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, result.Verdict);
                Assert.AreEqual(Outcome.Blocked, result.Status);
                Assert.IsNull(result.Plan);
            }
        }

        [Test]
        public void InvalidDefinitionsAndReferences()
        {
            Assert.AreEqual(Outcome.InvalidData, Run(Site(), Site()).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(Site(), null).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Load, 0, 1, new[] { "x", "x" },
                new[] { ("x", 1) }, Array.Empty<Warehouse>()).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Load, 0, 1, new[] { "x" },
                new[] { ("y", 1) }, Array.Empty<Warehouse>()).Status);
            var bad = Site("B");
            bad.Stock = new[] { ("tor", 1), ("tor", 2) };
            Assert.AreEqual(Outcome.InvalidData, Run(bad).Status);
            bad.Stock = new[] { ("styk", 0) };
            Assert.AreEqual(Outcome.InvalidData, Run(bad).Status);
            bad.Stock = new[] { ("obca", 1) };
            var result = Run(Site(), bad);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void InvalidTimeAndOverflow()
        {
            var site = Site();
            site.Windows = new[] { (5L, 5L) };
            Assert.AreEqual(Outcome.InvalidData, Run(site).Status);
            site.Windows = new[] { (0L, 107L), (0L, 107L) };
            Assert.AreEqual(Outcome.InvalidData, Run(site).Status);
            site = Site();
            site.PickingMinutes = 0;
            Assert.AreEqual(Outcome.InvalidData, Run(site).Status);
            site = Site();
            site.ReturnMinutes = -1;
            Assert.AreEqual(Outcome.InvalidData, Run(site).Status);
            site.ReturnMinutes = long.MaxValue;
            Assert.AreEqual(Outcome.InvalidData, Run(site).Status);
            site = Site();
            site.OutboundMinutes = long.MaxValue;
            Assert.AreEqual(Outcome.InvalidData, Run(site).Status);
        }
    }
}
