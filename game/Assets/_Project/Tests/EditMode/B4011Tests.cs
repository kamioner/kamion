using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.NewsprintBypass;

namespace Game.Tests.EditMode
{
    public class B4011Tests
    {
        // WORKING_VALUE: simulation minutes across midnight.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Point[] Points = { new Point("X", 50), new Point("A", 2), new Point("B", 1) };
        private static readonly Delivery[] Orders =
        {
            new Delivery("X", 500, 1500), new Delivery("A", 30, 1441),
            new Delivery("A", 20, 1445), new Delivery("B", 40, 1446)
        };

        private static Result Plan(Route baseline, params Route[] options) =>
            Choose(Pallets, 1435, "X", Points, Orders, baseline, options);

        [Test]
        public void BypassCountsEachBatchAtServiceCompletion()
        {
            var stops = new (string, long)[] { ("X", 4), ("A", 3), ("B", 2) };
            var result = Plan(new Route("base", stops), new Route("short", ("A", 4)),
                new Route("bypass", ("A", 4), ("B", 4)));
            Assert.AreEqual(Status.Planned, result.Decision);
            Assert.AreEqual(20L, result.Baseline.Value.OnTimeCopies);
            Assert.AreEqual(12L, result.Baseline.Value.DurationMinutes);
            Assert.AreEqual("bypass", result.Best.Value.RouteId);
            Assert.AreEqual(90L, result.Best.Value.OnTimeCopies);
            Assert.AreEqual(11L, result.Best.Value.DurationMinutes);
            Assert.AreEqual("X", stops[0].Item1);
            Assert.AreEqual(4L, stops[0].Item2);
            Assert.AreEqual(500L, Orders[0].Copies);
        }

        [Test]
        public void BaselineWinsByCopiesEvenWhenSlower()
        {
            var result = Plan(new Route("base", ("A", 4)), new Route("fast", ("B", 1)));
            Assert.AreEqual("base", result.Best.Value.RouteId);
            Assert.AreEqual(50L, result.Best.Value.OnTimeCopies);
        }

        [Test]
        public void DurationThenOrdinalIdBreakTiesInEitherOrder()
        {
            var slow = new Route("0", ("A", 4));
            var lower = new Route("a", ("A", 2));
            var upper = new Route("Z", ("A", 2));
            Assert.AreEqual("Z", Plan(slow, lower, upper).Best.Value.RouteId);
            Assert.AreEqual("Z", Plan(slow, upper, lower).Best.Value.RouteId);
        }

        [Test]
        public void NoOpenStopDiffersFromLateRoute()
        {
            var closed = new Route("closed", ("X", 1));
            var none = Plan(closed, new Route("empty"));
            Assert.AreEqual(Status.Infeasible, none.Decision);
            Assert.IsFalse(none.Best.HasValue);
            var late = Plan(closed, new Route("late", ("B", 11)));
            Assert.AreEqual(Status.Planned, late.Decision);
            Assert.AreEqual(0L, late.Best.Value.OnTimeCopies);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Result Gate(CargoFit.Feature? declared) => Choose(declared, -1, null, null, null, default, null);
            Assert.AreEqual(Status.Unknown, Gate(null).Decision);
            Assert.AreEqual(Status.Unknown, Gate((CargoFit.Feature)128).Decision);
            Assert.AreEqual(Status.Incompatible, Gate(CargoFit.Feature.None).Decision);
            Assert.AreEqual(Status.InvalidData, Gate(Pallets).Decision);
        }

        [Test]
        public void RejectsRepeatedStopsAndInvalidVariantsEvenAfterGoodRoute()
        {
            var good = new Route("base", ("A", 1));
            Assert.AreEqual(Status.InvalidData, Plan(good, new Route("r", ("A", 1), ("A", 1))).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(good, new Route("base")).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(good, new Route(" ")).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(good, new Route("r", ("?", 1))).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(good, new Route("r", ("X", -1))).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(good, default(Route)).Decision);
        }

        [Test]
        public void ValidatesDefinitionsAndEvents()
        {
            Status Check(Point point, Delivery order) => Choose(Pallets, 0, "X",
                new[] { Points[0], point }, new[] { order }, new Route("r"), Array.Empty<Route>()).Decision;
            Assert.AreEqual(Status.InvalidData, Check(Points[0], Orders[0]));
            Assert.AreEqual(Status.InvalidData, Check(new Point("", 1), Orders[0]));
            Assert.AreEqual(Status.InvalidData, Check(new Point("A", -1), Orders[0]));
            Assert.AreEqual(Status.InvalidData, Check(Points[1], Orders[3]));
            Assert.AreEqual(Status.InvalidData, Check(Points[1], new Delivery("A", 0, 1)));
            Assert.AreEqual(Status.InvalidData, Check(Points[1], new Delivery("A", 1, -1)));
        }

        [Test]
        public void RejectsDriveServiceAndCopyOverflow()
        {
            Assert.AreEqual(Status.InvalidData, Plan(new Route("r", ("A", long.MaxValue))).Decision);
            Assert.AreEqual(Status.InvalidData, Plan(new Route("r", ("A", long.MaxValue - 1435))).Decision);
            var orders = new[] { new Delivery("A", long.MaxValue, 2), new Delivery("A", 1, 2) };
            var result = Choose(Pallets, 0, "X", Points, orders, new Route("r", ("A", 0)), Array.Empty<Route>());
            Assert.AreEqual(Status.InvalidData, result.Decision);
        }
    }
}
