using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BrassSpareReeds;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fictional shops and order, times cross midnight.
    public class B10912Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static Shop Store(string id, int reeds = 4, int oils = 2, long opens = 1440,
            long closes = 1450, long back = 10, long distanceBack = 300000)
            => new Shop(id, reeds, oils, opens, closes, 5, 200000, distanceBack, 5, back);

        [Test]
        public void ShortestThenEarliestThenOrdinalAcrossMidnight()
        {
            var shops = new[]
            {
                Store("far", opens: 1430, back: 1, distanceBack: 300001),
                Store("early-close", closes: 1444, distanceBack: 1),
                Store("slow", back: 11), Store("a"), Store("Z")
            };
            var result = Choose(Pallets, 4, 2, 1430, 1460, shops);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Found, result.Status);
            var trip = result.Selection.Value;
            Assert.AreEqual("Z", trip.ShopId);
            Assert.AreEqual(500000L, trip.DistanceMm);
            Assert.AreEqual(1435L, trip.Arrival);
            Assert.AreEqual(1440L, trip.IssueStart);
            Assert.AreEqual(1445L, trip.IssueEnd);
            Assert.AreEqual(1455L, trip.ReturnAt);
        }

        [Test]
        public void StockedShopOpensOneMinuteTooLate()
        {
            var result = Choose(Pallets, 4, 2, 1430, 1455,
                new[] { Store("late", opens: 1441), Store("empty", oils: 0) });
            Assert.AreEqual(Outcome.TooLate, result.Status);
            Assert.IsNull(result.Selection);
        }

        [Test]
        public void IssueCanEndAtClosingAndReturnAtDeadline()
        {
            var shop = Store("A", opens: 1430, closes: 1440);
            var result = Choose(Pallets, 4, 2, 1430, 1450, new[] { shop });
            Assert.AreEqual(1435L, result.Selection.Value.IssueStart);
            Assert.AreEqual(1450L, result.Selection.Value.ReturnAt);
            Assert.AreEqual(Outcome.TooLate, Choose(Pallets, 4, 2, 1435, 1460, new[] { shop }).Status);
        }

        [Test]
        public void SeparateStocksCannotBeCombined()
        {
            var result = Choose(Pallets, 4, 2, 1430, 1455,
                new[] { Store("A", reeds: 3), Store("B", oils: 1) });
            Assert.AreEqual(Outcome.NoStock, result.Status);
            Assert.IsNull(result.Selection);
            Assert.AreEqual(Outcome.NoStock, Choose(Pallets, 4, 2, 1430, 1455, new Shop[0]).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Choose(null, 4, 2, 1430, 1455, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Selection);
            var blocked = Choose(CargoFit.Feature.None, 4, 2, 1430, 1455, new[] { Store("A") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.IsNull(blocked.Status);
            Assert.IsNull(blocked.Selection);
        }

        [Test]
        public void InvalidShopAfterValidCandidateRejectsWholeInput()
        {
            foreach (var bad in new[] { Store(" "), Store("A"), Store("B", oils: -1),
                Store("B", closes: 1440), Store("B", back: -1), Store("B", back: long.MaxValue),
                Store("B", distanceBack: long.MaxValue) })
            {
                var result = Choose(Pallets, 4, 2, 1430, 1455, new[] { Store("A"), bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Selection);
            }
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 4, 2, 1, 0, new Shop[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 0, 2, 0, 1, new Shop[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, 4, 2, 0, 1, null).Status);
        }

        [Test]
        public void RepeatableWithoutReorderingOrConsumingStock()
        {
            var shops = new[] { Store("B"), Store("A") };
            var before = (Shop[])shops.Clone();
            var first = Choose(Pallets, 4, 2, 1430, 1455, shops);
            Assert.AreEqual("A", first.Selection.Value.ShopId);
            Assert.AreEqual(first, Choose(Pallets, 4, 2, 1430, 1455, shops));
            Assert.AreEqual(before, shops);
            Assert.AreEqual(first, Choose(Pallets, 4, 2, 1430, 1455, new[] { before[1], before[0] }));
        }
    }
}
