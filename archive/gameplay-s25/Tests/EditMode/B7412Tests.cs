using System;
using Game.Gameplay;
using NUnit.Framework;
using Loop = Game.Gameplay.BookRelayReturnLoop;

namespace Game.Tests.EditMode
{
    // All examples are WORKING_VALUE.
    public class B7412Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Loop.Variant Route(string id, long first = 100, long last = 200,
            long drive = 5, long back = 10, long open = 1440, long close = 1445, long service = 5)
            => new Loop.Variant(id, first, last, drive, back, open, close, service);

        private static Loop.Plan? Pick(params Loop.Variant[] routes)
            => Loop.Select(Pallets, 1430, 1445, routes).Result;

        [Test]
        public void ShortestCompleteLoopWaitsAndFinishesAtBothLimits()
        {
            var result = Loop.Select(Pallets | CargoFit.Feature.Refrigeration, 1430, 1445,
                new[] { Route("late", 1, close: 1450, service: 6), Route("long", 2, 400), Route("ok") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Result.Value;
            Assert.AreEqual("ok", plan.Id);
            Assert.AreEqual(300L, plan.DistanceMm);
            Assert.AreEqual(1435L, plan.ArrivalMinute);
            Assert.AreEqual(5L, plan.WaitMinutes);
            Assert.AreEqual(1440L, plan.ServiceStartMinute);
            Assert.AreEqual(1445L, plan.ReturnedMinute);
            Assert.AreEqual(1455L, plan.WarehouseMinute);
        }

        [Test]
        public void OneMinuteLateDespiteOpenPoint()
        {
            var result = Loop.Select(Pallets, 1430, 1444, new[] { Route("x") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void WindowAndEmptySet()
        {
            Assert.IsNull(Pick(Route("x", close: 1444)));
            Assert.IsNull(Pick(Route("x", drive: 15, service: 0)));
            Assert.IsNull(Pick());
            Assert.AreEqual(0L, Pick(Route("x", drive: 10)).Value.WaitMinutes);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndLeavesOrderIntact()
        {
            var routes = new[] { Route("a", open: 1430), Route("Z", 200, 100) };
            Assert.AreEqual("Z", Pick(routes).Value.Id);
            Assert.AreEqual("Z", Pick(routes).Value.Id);
            Assert.AreEqual("Z", Pick(routes[1], routes[0]).Value.Id);
            Assert.AreEqual("a", routes[0].Id);
            Assert.AreEqual("Z", routes[1].Id);
        }

        [Test]
        public void CargoGatePrecedesPlanning()
        {
            var unknown = Loop.Select(null, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var invalid = Loop.Select((CargoFit.Feature)8, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
            var missing = Loop.Select(CargoFit.Feature.None, 1430, 1445, new[] { Route("x") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Result);
        }

        [Test]
        public void RejectsBadDefinitionsEvenAfterValidRoute()
        {
            Assert.Throws<ArgumentNullException>(() => Pick(null));
            Assert.Throws<ArgumentException>(() => Pick(Route(null)));
            Assert.Throws<ArgumentException>(() => Pick(Route(" ")));
            Assert.Throws<ArgumentException>(() => Pick(Route(" x")));
            Assert.Throws<ArgumentException>(() => Pick(Route("x"), Route("x", 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick(Route("x"), Route("y", close: 1440)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick(Route("x", last: -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick(Route("x", service: -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pick(Route("x", drive: -1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Loop.Select(Pallets, -1, 0, new Loop.Variant[0]));
            Assert.Throws<ArgumentOutOfRangeException>(() => Loop.Select(Pallets, 0, -1, new Loop.Variant[0]));
        }

        [Test]
        public void CheckedTotals()
        {
            Assert.Throws<OverflowException>(() => Pick(Route("x", first: long.MaxValue)));
            Assert.Throws<OverflowException>(() => Pick(Route("x", drive: long.MaxValue)));
            Assert.Throws<OverflowException>(() => Pick(Route("x", service: long.MaxValue)));
            Assert.Throws<OverflowException>(() => Pick(Route("x", back: long.MaxValue)));
            Assert.AreEqual(long.MaxValue, Pick(Route("x", long.MaxValue, 0)).Value.DistanceMm);
        }
    }
}
