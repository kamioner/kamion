using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FlaxOilStops;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times are synthetic simulation minutes.
    public class B6911Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        [Test]
        public void DirectionAndWaitingAcrossMidnight()
        {
            var a = new Shop("A", 1450, 1500, 3, 2, 8, 1);
            var b = new Shop("B", 1440, 1500, 4, 1, 2, 10);
            var result = Choose(Load, 1438, a, b);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Planned, result.State);
            var route = result.Plan.Value;
            Assert.AreEqual("B", route.First.Id);
            Assert.AreEqual(1439L, route.First.Arrival);
            Assert.AreEqual(1L, route.First.Wait);
            Assert.AreEqual(1444L, route.First.End);
            Assert.AreEqual("A", route.Second.Id);
            Assert.AreEqual(1446L, route.Second.Arrival);
            Assert.AreEqual(4L, route.Second.Wait);
            Assert.AreEqual(1450L, route.Second.Start);
            Assert.AreEqual(1453L, route.Second.End);
            Assert.AreEqual(1454L, route.ReturnMinute);
        }

        [Test]
        public void ReturnLegDecides()
        {
            var a = new Shop("A", 0, 100, 1, 1, 1, 1);
            var b = new Shop("B", 0, 100, 1, 1, 2, 8);
            var plan = Choose(Load, 0, a, b).Plan.Value;
            Assert.AreEqual("B", plan.First.Id);
            Assert.AreEqual(6L, plan.ReturnMinute);
        }

        [Test]
        public void BothCloseExactlyAndReverseMisses()
        {
            var a = new Shop("A", 0, 6, 2, 1, 1, 1);
            var b = new Shop("B", 0, 3, 2, 1, 1, 1);
            var plan = Choose(Load, 0, a, b).Plan.Value;
            Assert.AreEqual("B", plan.First.Id);
            Assert.AreEqual(3L, plan.First.End);
            Assert.AreEqual(6L, plan.Second.End);
            Assert.AreEqual(7L, plan.ReturnMinute);
        }

        [Test]
        public void NeitherOrderFits()
        {
            var a = new Shop("A", 0, 4, 2, 1, 1, 1);
            var b = new Shop("B", 0, 4, 2, 1, 1, 1);
            var result = Choose(Load, 0, a, b);
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.AreEqual(null, result.Plan);
            Assert.AreEqual(Status.Infeasible, Choose(Load, 3, a, b).State);
        }

        [Test]
        public void OrdinalTieIsRepeatable()
        {
            var a = new Shop("a", 0, 10, 1, 0, 0, 0);
            var z = new Shop("Z", 0, 10, 1, 0, 0, 0);
            var plan = Choose(Load, 0, a, z).Plan.Value;
            Assert.AreEqual("Z", plan.First.Id);
            Assert.AreEqual(plan, Choose(Load, 0, z, a).Plan.Value);
            Assert.AreEqual(plan, Choose(Load, 0, a, z).Plan.Value);
        }

        [Test]
        public void CargoGate()
        {
            var a = new Shop("A", 0, 10, 1, 1, 1, 1);
            var b = new Shop("B", 0, 10, 1, 1, 1, 1);
            var unknown = Choose(null, 0, a, b);
            var incompatible = Choose(CargoFit.Feature.None, 0, a, b);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Status.Blocked, unknown.State);
            Assert.AreEqual(null, unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Status.Blocked, incompatible.State);
            Assert.AreEqual(null, incompatible.Plan);
        }

        [Test]
        public void InvalidDefinitionsAndOverflow()
        {
            var a = new Shop("A", 0, 10, 1, 1, 1, 1);
            void Reject(Shop b, long departure = 0)
            {
                var result = Choose(Load, departure, a, b);
                Assert.AreEqual(Status.Invalid, result.State);
                Assert.AreEqual(null, result.Plan);
            }
            Reject(default);
            Reject(a);
            Reject(new Shop(" ", 0, 10, 1, 1, 1, 1));
            Reject(new Shop("B", 2, 2, 1, 1, 1, 1));
            Reject(new Shop("B", 0, 10, 0, 1, 1, 1));
            Reject(new Shop("B", 0, 10, 1, 1, -1, 1));
            Reject(new Shop("B", 0, 10, 1, 1, 1, 1), -1);
            Reject(new Shop("B", 0, 10, 1, 1, 1, 1), long.MaxValue);
            Reject(new Shop("B", 0, 10, long.MaxValue, 1, 1, 1));
            Reject(new Shop("B", 0, 10, 1, 1, 1, long.MaxValue));
        }
    }
}
