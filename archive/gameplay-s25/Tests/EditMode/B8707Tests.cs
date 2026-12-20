using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic route of a refrigerated pallet dairy haul, in Wh and simulation minutes.
    public class B8707Tests
    {
        private static DairyHaulRange.Segment Seg(string id, int from, int to, int whPerMin) =>
            new DairyHaulRange.Segment(id, from, to, whPerMin);

        private const CargoFit.Feature Declared =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        [Test]
        public void TypicalRouteReturnsExactRemainingStock()
        {
            var route = new[]
            {
                Seg("A", 0, 20, 5),   // 1000 - 100 = 900
                Seg("B", 20, 50, 10), // 900 - 300 = 600
                Seg("C", 50, 60, 20), // 600 - 200 = 400
            };
            var (fit, plan) = DairyHaulRange.Evaluate(Declared, 1000, 200, route);

            Assert.That(fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(plan.HasValue, Is.True);
            Assert.That(plan.Value.Status, Is.EqualTo(DairyHaulRange.Outcome.Completed));
            Assert.That(plan.Value.RemainingWh, Is.EqualTo(400));
            Assert.That(plan.Value.FailedSegmentId, Is.Null);
        }

        [Test]
        public void StateEqualToReserveStillArrives()
        {
            var route = new[] { Seg("A", 0, 40, 10) }; // 500 - 400 = 100 == reserve
            var (_, plan) = DairyHaulRange.Evaluate(Declared, 500, 100, route);

            Assert.That(plan.Value.Status, Is.EqualTo(DairyHaulRange.Outcome.Completed));
            Assert.That(plan.Value.RemainingWh, Is.EqualTo(100));
        }

        [Test]
        public void EmptyRouteReturnsFullStock()
        {
            var (_, plan) = DairyHaulRange.Evaluate(Declared, 700, 100, Array.Empty<DairyHaulRange.Segment>());

            Assert.That(plan.Value.Status, Is.EqualTo(DairyHaulRange.Outcome.Completed));
            Assert.That(plan.Value.RemainingWh, Is.EqualTo(700));
        }

        [Test]
        public void FirstSegmentBelowReserveIsReported()
        {
            var route = new[]
            {
                Seg("A", 0, 10, 20),  // 1000 - 200 = 800, ok
                Seg("B", 10, 20, 70), // 800 - 700 = 100 < 200, first violation
                Seg("C", 20, 30, 1),  // never reached, must not be reported
            };
            var (fit, plan) = DairyHaulRange.Evaluate(Declared, 1000, 200, route);

            Assert.That(fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(plan.Value.Status, Is.EqualTo(DairyHaulRange.Outcome.BelowReserve));
            Assert.That(plan.Value.FailedSegmentId, Is.EqualTo("B"));
        }

        [Test]
        public void InvalidInputsAreRejected()
        {
            Assert.That(DairyHaulRange.Evaluate(Declared, -1, 0, Array.Empty<DairyHaulRange.Segment>())
                .Plan.Value.Status, Is.EqualTo(DairyHaulRange.Outcome.InvalidData));
            Assert.That(DairyHaulRange.Evaluate(Declared, 100, -1, Array.Empty<DairyHaulRange.Segment>())
                .Plan.Value.Status, Is.EqualTo(DairyHaulRange.Outcome.InvalidData));
            Assert.That(DairyHaulRange.Evaluate(Declared, 100, 0, null)
                .Plan.Value.Status, Is.EqualTo(DairyHaulRange.Outcome.InvalidData));
        }

        [Test]
        public void InvalidSegmentsAreRejected()
        {
            DairyHaulRange.Segment[][] routes =
            {
                new[] { Seg("", 0, 10, 1) },                        // empty id
                new[] { Seg(" x", 0, 10, 1) },                      // untrimmed id
                new[] { Seg("A", 0, 10, 1), Seg("A", 10, 20, 1) },  // duplicate id
                new[] { Seg("A", -1, 10, 1) },                      // negative start
                new[] { Seg("A", 10, 10, 1) },                      // empty interval
                new[] { Seg("A", 20, 10, 1) },                      // inverted interval
                new[] { Seg("A", 0, 10, -1) },                      // negative drain
            };
            foreach (var route in routes)
            {
                var (fit, plan) = DairyHaulRange.Evaluate(Declared, 1000, 0, route);
                Assert.That(fit, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(plan.Value.Status, Is.EqualTo(DairyHaulRange.Outcome.InvalidData), route[0].Id);
            }
        }

        [Test]
        public void UnknownDeclaredFitReturnsVerdictWithoutResult()
        {
            // The fit check precedes validation: even broken input yields Unknown, never a plan.
            var (fit, plan) = DairyHaulRange.Evaluate(null, -1, 0, null);

            Assert.That(fit, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(plan, Is.Null);
        }

        [Test]
        public void IncompatibleDeclaredFitReturnsVerdictWithoutResult()
        {
            // Pallets without refrigeration cannot serve a pallet dairy haul.
            var (fit, plan) = DairyHaulRange.Evaluate(CargoFit.Feature.Pallets, 1000, 200,
                new[] { Seg("A", 0, 10, 1) });

            Assert.That(fit, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(plan, Is.Null);
        }

        [Test]
        public void ExtremeSegmentDoesNotOverflowAndBreaksReserve()
        {
            var route = new[] { Seg("MAX", 0, int.MaxValue, int.MaxValue) };
            var (fit, plan) = DairyHaulRange.Evaluate(Declared, int.MaxValue, 0, route);

            Assert.That(fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(plan.Value.Status, Is.EqualTo(DairyHaulRange.Outcome.BelowReserve));
            Assert.That(plan.Value.FailedSegmentId, Is.EqualTo("MAX"));
        }

        [Test]
        public void EvaluationIsRepeatableAndDoesNotMutateInput()
        {
            var route = new List<DairyHaulRange.Segment>
            {
                Seg("A", 0, 30, 8),  // 900 - 240 = 660
                Seg("B", 30, 45, 12), // 660 - 180 = 480
            };
            var first = DairyHaulRange.Evaluate(Declared, 900, 150, route);
            var second = DairyHaulRange.Evaluate(Declared, 900, 150, route);

            Assert.That(second, Is.EqualTo(first));
            Assert.That(first.Plan.Value.Status, Is.EqualTo(DairyHaulRange.Outcome.Completed));
            Assert.That(first.Plan.Value.RemainingWh, Is.EqualTo(480));
            Assert.That(route.Count, Is.EqualTo(2));
            Assert.That(route[0].Id, Is.EqualTo("A"));
            Assert.That(route[0].FromMinute, Is.EqualTo(0));
            Assert.That(route[0].ToMinute, Is.EqualTo(30));
            Assert.That(route[0].WhPerMinute, Is.EqualTo(8));
            Assert.That(route[1].Id, Is.EqualTo("B"));
            Assert.That(route[1].FromMinute, Is.EqualTo(30));
            Assert.That(route[1].ToMinute, Is.EqualTo(45));
            Assert.That(route[1].WhPerMinute, Is.EqualTo(12));
        }
    }
}
