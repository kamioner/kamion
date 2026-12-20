using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PuppetSpareRun;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional warehouses, continuous minutes and millimetres.
    public class B11012Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Warehouse Site(string id, long opens = 1450, long back = 3000000) =>
            new Warehouse
            {
                Id = id, Stock = new[] { Category.Puppet }, OpensAt = opens,
                ClosesAt = 1500, IssueMinutes = 5, OutboundMinutes = 12,
                ReturnMinutes = 15, OutboundMm = 2000000, ReturnMm = back
            };

        [Test]
        public void ShorterTripWinsEvenWithWaitingAcrossMidnight()
        {
            var sites = new[] { Site("far", 1430, 4000000), Site("near"), Site("late", 1451, 1) };
            sites[1].ClosesAt = 1455;
            var result = Plan(Pallets, Category.Puppet, 1430, 1470, sites);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.OnTime, result.Status);
            Assert.AreEqual("near", result.Route.WarehouseId);
            Assert.AreEqual(5000000L, result.Route.DistanceMm);
            Assert.AreEqual(1442L, result.Route.Arrival);
            Assert.AreEqual(1450L, result.Route.IssueStart);
            Assert.AreEqual(1455L, result.Route.IssueEnd);
            Assert.AreEqual(1470L, result.Route.ReturnAt);
            Assert.AreEqual("far", sites[0].Id);
            Assert.AreEqual(Category.Puppet, sites[1].Stock[0]);
        }

        [Test]
        public void OpensOneMinuteTooLate()
        {
            var result = Plan(Pallets, Category.Puppet, 1430, 1470, new[] { Site("A", 1451) });
            Assert.AreEqual(Outcome.TooLate, result.Status);
            Assert.AreEqual(null, result.Route);
        }

        [Test]
        public void IssueMustFitBeforeClosing()
        {
            var site = Site("A");
            site.ClosesAt = 1454;
            Assert.AreEqual(Outcome.TooLate, Plan(Pallets, Category.Puppet, 1430, 1500, new[] { site }).Status);
        }

        [Test]
        public void RequiresMatchingStock()
        {
            var sites = new[] { Site("A") };
            var result = Plan(Pallets, Category.Spotlight, 1430, 1470, sites);
            Assert.AreEqual(Outcome.NoStock, result.Status);
            Assert.AreEqual(null, result.Route);
            sites[0].Stock = new[] { Category.Puppet, Category.Spotlight };
            Assert.AreEqual(Outcome.OnTime, Plan(Pallets, Category.Spotlight, 1430, 1470, sites).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, Category.Puppet, 0, 0, null);
            var incompatible = Plan(CargoFit.Feature.None, Category.Puppet, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(null, unknown.Status);
            Assert.AreEqual(null, unknown.Route);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(null, incompatible.Status);
            Assert.AreEqual(null, incompatible.Route);
        }

        [Test]
        public void InvalidRowAfterWinnerInvalidatesPlan()
        {
            var bad = Site("B");
            var sites = new[] { Site("A"), bad };
            void Reject()
            {
                var result = Plan(Pallets, Category.Puppet, 1430, 1470, sites);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(null, result.Route);
            }
            bad.ReturnMm = long.MaxValue;
            Reject();
            bad.ReturnMm = 1;
            bad.ReturnMinutes = long.MaxValue;
            Reject();
            bad.ReturnMinutes = -1;
            Reject();
            bad.ReturnMinutes = 1;
            bad.Id = "A";
            Reject();
            bad.Id = " ";
            Reject();
            bad.Id = "B";
            bad.Stock = new[] { (Category)99 };
            Reject();
            bad.Stock = null;
            Reject();
            sites[1] = null;
            Reject();
        }

        [Test]
        public void TiesUseReturnThenOrdinalIdRegardlessOfOrder()
        {
            var sites = new[] { Site("A"), Site("a", 1430), Site("Z", 1430) };
            for (int i = 0; i < 3; i++)
            {
                var result = Plan(Pallets, Category.Puppet, 1430, 1470, sites);
                Assert.AreEqual("Z", result.Route.WarehouseId);
                Assert.AreEqual(1462L, result.Route.ReturnAt);
                if (i == 1) System.Array.Reverse(sites);
            }
        }
    }
}
