using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryGatePass;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic gates, millimetres, grams and simulation minutes.
    public class B8201Tests
    {
        const CargoFit.Feature Ready = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        static Gate Route(string id, long travel, params Closure[] blocks) =>
            new Gate(id, travel, 4, 4000, 20000000, blocks);

        static readonly Gate Rear = Route("rear", 20);

        static void Check(Gate front, Gate rear, string id, long finish, long wait)
        {
            var plan = Plan(Ready, 1438, 4000, 20000000, front, rear);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Fit);
            Assert.AreEqual(Outcome.Scheduled, plan.Status);
            Assert.AreEqual(id, plan.Result.Value.GateId);
            Assert.AreEqual(finish, plan.Result.Value.FinishMinute);
            Assert.AreEqual(wait, plan.Result.Value.WaitMinutes);
        }

        [Test]
        public void ExactLimitsAndGapAcrossMidnight()
        {
            Check(Route("front", 1, new Closure("a", 1430, 1439),
                new Closure("b", 1443, 1450)), Rear, "front", 1443, 0);
        }

        [Test]
        public void ShortGapAndOverlappingClosuresRequireFullRestart()
        {
            var blocks = new[] { new Closure("a", 1440, 1444), new Closure("b", 1447, 1450),
                new Closure("c", 1448, 1451), new Closure("d", 1451, 1452) };
            var front = Route("front", 2, blocks);
            Check(front, Rear, "front", 1456, 12);
            Check(front, Rear, "front", 1456, 12);
            Assert.AreEqual(new Closure("a", 1440, 1444), blocks[0]);
            Assert.AreEqual(new Closure("d", 1451, 1452), blocks[3]);
        }

        [Test]
        public void DetourWinsEvenWithItsOwnWait()
        {
            Check(Route("front", 0, new Closure("a", 1441, 1460)),
                Route("rear", 6, new Closure("b", 1443, 1446)), "rear", 1450, 2);
        }

        [Test]
        public void OrdinalTieIndependentOfOrder()
        {
            var a = Route("a", 2);
            var z = Route("Z", 1, new Closure("x", 1439, 1440));
            Check(a, z, "Z", 1444, 1);
            Check(z, a, "Z", 1444, 1);
        }

        [Test]
        public void BothUnavailableForDifferentReasons()
        {
            var low = new Gate("low", 0, 1, 3999, 20000000, new Closure[0]);
            var light = new Gate("light", 0, 1, 4000, 19999999, new Closure[0]);
            var plan = Plan(Ready, 0, 4000, 20000000, low, light);
            Assert.AreEqual(Outcome.Infeasible, plan.Status);
            Assert.IsNull(plan.Result);
            Check(low, Rear, "rear", 1462, 0);
            Check(light, Rear, "rear", 1462, 0);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8,
                CargoFit.Feature.None, CargoFit.Feature.Pallets, CargoFit.Feature.Refrigeration })
            {
                var plan = Plan(feature, -1, 0, 0, default, default);
                Assert.AreEqual(feature == null || feature == (CargoFit.Feature)8
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, plan.Fit);
                Assert.AreEqual(Outcome.NotEvaluated, plan.Status);
                Assert.IsNull(plan.Result);
            }
        }

        [Test]
        public void InvalidSecondGateDiscardsCandidate()
        {
            var x = new Closure("x", 2, 4);
            foreach (var gate in new[] { default(Gate), Rear, Route(" ", 0), Route("r", -1),
                Route("r", 0, null), Route("r", 0, x, x), Route("r", 0, x, new Closure("y", 1, 3)),
                Route("r", 0, new Closure("", 0, 1)), Route("r", 0, new Closure("x", -1, 2)),
                Route("r", 0, new Closure("x", 1, 1)), new Gate("r", 1, 0, 1, 1, new Closure[0]),
                new Gate("r", 1, 1, 0, 1, new Closure[0]), new Gate("r", 1, 1, 1, 0, new Closure[0]),
                Route("r", long.MaxValue), Route("r", 0, new Closure("x", 0, long.MaxValue)) })
            {
                var plan = Plan(Ready, 1, 1, 1, Rear, gate);
                Assert.AreEqual(Outcome.InvalidData, plan.Status);
                Assert.IsNull(plan.Result);
            }
        }

        [Test]
        public void VehicleAndClockBounds()
        {
            var front = Route("front", 0);
            Assert.AreEqual(Outcome.InvalidData, Plan(Ready, -1, 1, 1, front, Rear).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Ready, 0, 0, 1, front, Rear).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Ready, 0, 1, 0, front, Rear).Status);
            var plan = Plan(Ready, long.MaxValue - 4, 1, 1, front, Route("r", 0));
            Assert.AreEqual(long.MaxValue, plan.Result.Value.FinishMinute);
        }
    }
}
