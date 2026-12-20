using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FloorballSpareBalls;

namespace Game.Tests.EditMode
{
    public sealed class B9912Tests
    {
        // WORKING_VALUE: fictional tournament, simulation minutes and mm.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Warehouse Depot(string id) => new Warehouse
        {
            Id = id, Stock = new[] { "soft", "hard" },
            OpenMinute = 1445, CloseMinute = 1450, IssueMinutes = 5,
            OutboundMinutes = 10, ReturnMinutes = 8,
            OutboundMm = 3000000, ReturnMm = 2000000
        };

        private static void Reject(Outcome expected, params Warehouse[] options)
        {
            var result = Plan(Pallets, "hard", 1430, 1458, options);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Selection);
        }

        [Test]
        public void ShorterTripWinsEvenWhenReturningAtDeadline()
        {
            var fast = Depot("A");
            fast.OutboundMm = 1000000;
            fast.ReturnMm = 5000000;
            fast.OpenMinute = 1430;
            var wrong = Depot("B");
            wrong.Stock = new[] { "soft" };
            wrong.ReturnMm = 1;
            var result = Plan(Pallets, "hard", 1430, 1458, new[] { fast, wrong, Depot("C") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            var trip = result.Selection.Value;
            Assert.AreEqual("C", trip.WarehouseId);
            Assert.AreEqual(5000000L, trip.TotalMm);
            Assert.AreEqual(1440L, trip.ArrivalMinute);
            Assert.AreEqual(1445L, trip.IssueStartMinute);
            Assert.AreEqual(1450L, trip.DepartureMinute);
            Assert.AreEqual(1458L, trip.ReturnMinute);
        }

        [Test]
        public void LateOpeningDiffersFromNoStock()
        {
            var w = Depot("A");
            w.OpenMinute++;
            w.CloseMinute++;
            Reject(Outcome.Late, w);
            w.Stock = new[] { "HARD" };
            Reject(Outcome.NoStock, w);
            Reject(Outcome.NoStock);
        }

        [Test]
        public void ServiceMustFitWindow()
        {
            var w = Depot("A");
            w.CloseMinute--;
            Reject(Outcome.Late, w);
            w.OpenMinute = 1430;
            w.CloseMinute = 1440;
            w.IssueMinutes = 0;
            Reject(Outcome.Late, w);
        }

        [Test]
        public void ReturnThenOrdinalIdAreStable()
        {
            var slow = Depot("A");
            var first = Depot("Z");
            var second = Depot("a");
            first.ReturnMinutes = second.ReturnMinutes = 7;
            var options = new[] { second, slow, first };
            var result = Plan(Pallets, "hard", 1430, 1458, options);
            Assert.AreEqual("Z", result.Selection.Value.WarehouseId);
            Assert.AreEqual(1457L, result.Selection.Value.ReturnMinute);
            Assert.AreEqual(result, Plan(Pallets, "hard", 1430, 1458, options));
            Assert.AreEqual(result, Plan(Pallets, "hard", 1430, 1458, new[] { first, second, slow }));
            Assert.AreEqual(second, options[0]);
            Assert.AreEqual("soft", second.Stock[0]);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Plan(null, null, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Selection);
            var blocked = Plan(CargoFit.Feature.None, null, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.IsNull(blocked.Status);
            Assert.IsNull(blocked.Selection);
        }

        [Test]
        public void InvalidInputInvalidatesWholePlan()
        {
            Reject(Outcome.InvalidData, Depot("A"), Depot("A"));
            Reject(Outcome.InvalidData, Depot(" "));
            var w = Depot("B");
            w.Stock = new[] { "soft", "soft" };
            Reject(Outcome.InvalidData, w);
            w = Depot("B");
            w.ReturnMinutes = -1;
            Reject(Outcome.InvalidData, Depot("A"), w);
            w = Depot("B");
            w.CloseMinute = w.OpenMinute;
            Reject(Outcome.InvalidData, w);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, "hard", 2, 1, new[] { Depot("A") }).Status);
        }

        [Test]
        public void OverflowIsInvalid()
        {
            var w = Depot("A");
            w.ReturnMm = long.MaxValue;
            Reject(Outcome.InvalidData, w);
            w = Depot("A");
            w.ReturnMinutes = long.MaxValue;
            Reject(Outcome.InvalidData, w);
        }
    }
}
