using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.JudoSpareBelts;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament, absolute minutes and millimetres.
    public class B10512Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Warehouse Depot(string id, long opens = 110, long closes = 115,
            long issue = 5, long backMm = 300000, long backMinutes = 7)
        {
            return new Warehouse(id, new[] { "BELT", "TAPE" }, 200000, backMm,
                4, backMinutes, opens, closes, issue);
        }

        [Test]
        public void ShorterTripWinsEvenWhenLaterAndBothLimitsAreExact()
        {
            var options = new[] {
                Depot("fast", opens: 100, backMm: 300001),
                Depot("late", backMm: 1, backMinutes: 8),
                Depot("best")
            };
            var result = Choose(Pallets, "TAPE", 100, 122, options);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            var trip = result.Route.Value;
            Assert.AreEqual("best", trip.WarehouseId);
            Assert.AreEqual(500000L, trip.DistanceMm);
            Assert.AreEqual(104L, trip.ArrivalAt);
            Assert.AreEqual(110L, trip.IssueAt);
            Assert.AreEqual(115L, trip.DepartureAt);
            Assert.AreEqual(122L, trip.ReturnAt);
        }

        [Test]
        public void StockAvailableButOpensOneMinuteTooLate()
        {
            var result = Choose(Pallets, "BELT", 100, 122, new[] { Depot("A", 111, 116) });
            Assert.AreEqual(Outcome.TooLate, result.Status);
            Assert.IsNull(result.Route);
        }

        [Test]
        public void ClosingExcludesInstantStartAndIncompleteIssue()
        {
            var options = new[] { Depot("A", 100, 104, 0), Depot("B", closes: 114) };
            Assert.AreEqual(Outcome.TooLate, Choose(Pallets, "BELT", 100, 200, options).Status);
        }

        [Test]
        public void MissingExactCodeIsNoStock()
        {
            var result = Choose(Pallets, "belt", 100, 122, new[] { Depot("A") });
            Assert.AreEqual(Outcome.NoStock, result.Status);
            Assert.IsNull(result.Route);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Choose(null, null, -1, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Route);
            var blocked = Choose(CargoFit.Feature.None, "BELT", 100, 122, new[] { Depot("A") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.IsNull(blocked.Status);
            Assert.IsNull(blocked.Route);
        }

        [Test]
        public void InvalidOptionAfterValidCandidateRejectsWholeRequest()
        {
            foreach (var bad in new[] {
                Depot("A"), Depot(" "), Depot("B", closes: 110), Depot("C", issue: -1),
                Depot("D", backMm: long.MaxValue), Depot("E", backMinutes: long.MaxValue),
                new Warehouse("F", new[] { "" }, 1, 1, 1, 1, 0, 200, 1)
            })
            {
                var result = Choose(Pallets, "BELT", 100, 122, new[] { Depot("A"), bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Route);
            }
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, " ", 0, 1, new Warehouse[0]).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, "X", 2, 1, new Warehouse[0]).Status);
        }

        [Test]
        public void EqualDistanceUsesReturnThenOrdinalIdWithoutReordering()
        {
            var options = new[] { Depot("A"), Depot("a", 109), Depot("Z", 109) };
            var first = Choose(Pallets, "BELT", 100, 122, options);
            Assert.AreEqual("Z", first.Route.Value.WarehouseId);
            Assert.AreEqual(121L, first.Route.Value.ReturnAt);
            Assert.AreEqual(first, Choose(Pallets, "BELT", 100, 122, options));
            Assert.AreEqual("A", options[0].Id);
            Assert.AreEqual("a", options[1].Id);
            Assert.AreEqual("Z", options[2].Id);
            Assert.AreEqual(first, Choose(Pallets, "BELT", 100, 122,
                new[] { options[2], options[1], options[0] }));
        }
    }
}
