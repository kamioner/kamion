using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArchiveUrgentBox;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic stops, windows and directed travel minutes.
    public sealed class B8309Tests
    {
        const CargoFit.Feature Truck = CargoFit.Feature.Pallets;
        static Stop Pickup => new Stop("P", 0, 100, 4);
        static Stop[] Route(long open = 0, long close = 100) => new[]
        {
            new Stop("A", 0, 100, 2), new Stop("B", open, close, 3),
            new Stop("C", 0, 100, 2)
        };

        static Leg[] Roads(long last = 9) => new[]
        {
            new Leg("A", "B", 10), new Leg("B", "C", 10),
            new Leg("A", "P", 5), new Leg("P", "B", 6),
            new Leg("B", "P", 4), new Leg("P", "C", last)
        };

        [Test]
        public void CheapestDetourMissesServiceDeadlineAtB()
        {
            var result = Evaluate(Truck, 0, Route(0, 18), Pickup, 1, Roads());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            var plan = result.Schedule;
            Assert.AreEqual(1, plan.Gap);
            Assert.AreEqual(3, plan.ExtraDriving);
            Assert.AreEqual("B", plan.Visits[1].Id);
            Assert.AreEqual(15, plan.Visits[1].End);
            Assert.AreEqual("P", plan.Visits[2].Id);
            Assert.AreEqual(19, plan.Visits[2].Arrival);
            Assert.AreEqual("C", plan.Visits[3].Id);
            Assert.AreEqual(35, plan.Visits[3].End);
        }

        [Test]
        public void WaitingAbsorbsPickupAndDetour()
        {
            var plan = Evaluate(Truck, 0, Route(20, 23), new Stop("P", 8, 12, 4), 0, Roads()).Schedule;
            Assert.AreEqual(0, plan.Gap);
            Assert.AreEqual(1, plan.ExtraDriving);
            Assert.AreEqual(1, plan.Visits[1].Waiting);
            Assert.AreEqual(12, plan.Visits[1].End);
            Assert.AreEqual(18, plan.Visits[2].Arrival);
            Assert.AreEqual(2, plan.Visits[2].Waiting);
            Assert.AreEqual(20, plan.Visits[2].Start);
            Assert.AreEqual(35, plan.Visits[3].End);
        }

        [Test]
        public void DeliveryAcrossMidnightMayFinishExactlyAtClose()
        {
            var route = new[] { new Stop("a", 1430, 1440, 2), new Stop("A", 1440, 1446, 1) };
            var legs = new[] { new Leg("a", "A", 8), new Leg("a", "P", 5), new Leg("P", "A", 4) };
            var pickup = new Stop("P", 1437, 1440, 2);
            var plan = Evaluate(Truck, 1420, route, pickup, 2, legs).Schedule;
            Assert.AreEqual(10, plan.Visits[0].Waiting);
            Assert.AreEqual(1446, plan.Visits[2].End);
            var late = Evaluate(Truck, 1420, route, pickup, 3, legs);
            Assert.AreEqual(Outcome.Infeasible, late.Status);
            Assert.IsNull(late.Schedule);
        }

        [Test]
        public void StartAtCloseFailsEvenWithZeroService()
        {
            var result = Evaluate(Truck, 0, Route(), new Stop("P", 0, 7, 0), 0, Roads());
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Schedule);
        }

        [Test]
        public void EqualDrivingPrefersFirstGapEvenIfFinishIsLater()
        {
            var route = Route();
            var legs = Roads(7);
            var pickup = new Stop("P", 19, 50, 4);
            var first = Evaluate(Truck, 0, route, pickup, 0, legs).Schedule;
            Assert.AreEqual(0, first.Gap);
            Assert.AreEqual(44, first.Visits[3].End);
            Assert.AreEqual("B", route[1].Id);
            Assert.AreEqual("A", legs[0].From);
            Array.Reverse(legs);
            var second = Evaluate(Truck, 0, route, pickup, 0, legs).Schedule;
            Assert.AreEqual(first.Gap, second.Gap);
            CollectionAssert.AreEqual(first.Visits, second.Visits);
            Assert.AreEqual(1, Evaluate(Truck, 0, route, pickup, 0, Roads(6)).Schedule.Gap);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Evaluate(declared, -1, null, default, -1, null);
                Assert.AreEqual(expected, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Schedule);
            }
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void RejectsMalformedManifestAndOverflow()
        {
            void Invalid(Stop[] route, Stop pickup, Leg[] legs, long arrival = 0, long unload = 0)
            {
                var result = Evaluate(Truck, arrival, route, pickup, unload, legs);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Schedule);
            }
            Invalid(null, Pickup, Roads());
            Invalid(new[] { Pickup }, Pickup, Roads());
            Invalid(Route(), Pickup, null);
            Invalid(Route(), new Stop(" ", 0, 8, 1), Roads());
            Invalid(Route(), Route()[0], Roads());
            Invalid(Route(3, 3), Pickup, Roads());
            Invalid(Route(-1), Pickup, Roads());
            Invalid(Route(), new Stop("P", 0, 8, -1), Roads());
            Invalid(Route(), Pickup, Roads(), -1);
            Invalid(Route(), Pickup, Roads(), 0, -1);
            Invalid(Route(), Pickup, Roads(-1));
            Invalid(Route(), Pickup, Roads(long.MaxValue));
            Invalid(Route(), Pickup, Roads(), 0, long.MaxValue);
            var legs = Roads();
            legs[5] = legs[0];
            Invalid(Route(), Pickup, legs);
            legs[5] = new Leg("X", "C", 9);
            Invalid(Route(), Pickup, legs);
            legs[5] = new Leg("C", "P", 9);
            Invalid(Route(), Pickup, legs);
            var route = Route();
            route[0] = new Stop("A", 0, long.MaxValue, 2);
            Invalid(route, Pickup, Roads(), long.MaxValue - 1);
        }
    }
}
