using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FossilTourHandoff;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional services and simulation minutes.
    public class B6113Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MixedRouteUsesLatestFittingServiceAcrossMidnight()
        {
            var legs = new[] {
                new Leg("z", 10),
                new Leg("a", 20, new[] { ("later", 1466L), ("best", 1450L), ("early", 1430L) }),
                new Leg("b", 5)
            };
            var result = Plan(Pallets | CargoFit.Feature.LooseBulk, 1500, 15, 5, 10, legs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(1420L, result.LatestStart);
            Assert.AreEqual(("z", (string)null, 1440L), result.Departures[0]);
            Assert.AreEqual(("a", "best", 1450L), result.Departures[1]);
            Assert.AreEqual(("b", (string)null, 1485L), result.Departures[2]);
        }

        [Test]
        public void ExactTransferAndOrdinalTieAreRepeatable()
        {
            var trips = new[] { ("a", 20L), ("Z", 20L) };
            var legs = new[] { new Leg("B", 10, trips), new Leg("A", 5, new[] { ("x", 30L) }) };
            for (int i = 0; i < 2; i++)
            {
                var result = Plan(Pallets, 40, 8, 12, 5, legs);
                Assert.AreEqual(0L, result.LatestStart);
                Assert.AreEqual(("B", "Z", 20L), result.Departures[0]);
                Assert.AreEqual(("A", "x", 30L), result.Departures[1]);
                Assert.AreEqual(("a", 20L), trips[0]);
                Assert.AreEqual("B", legs[0].Id);
            }
        }

        [Test]
        public void MissByOneMinuteWithoutEarlierService()
        {
            var legs = new[] { new Leg("B", 10, new[] { ("y", 21L) }),
                new Leg("A", 5, new[] { ("x", 30L) }) };
            var result = Plan(Pallets, 100, 0, 0, 0, legs);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.LatestStart);
            Assert.IsNull(result.Departures);
        }

        [Test]
        public void EmptyScheduleAndInsufficientTime()
        {
            var empty = new Leg("A", 1, new (string, long)[0]);
            Assert.AreEqual(Outcome.Infeasible, Plan(Pallets, 10, 0, 0, 0, new[] { empty }).Status);
            var legs = new[] { new Leg("A", 1) };
            Assert.AreEqual(Outcome.Infeasible, Plan(Pallets, 5, 2, 3, 0, legs).Status);
            Assert.AreEqual(Outcome.Infeasible, Plan(Pallets, 0, 0, 0, long.MaxValue, legs).Status);
        }

        [Test]
        public void CargoVerdictPrecedesPlanning()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8,
                CargoFit.Feature.None, CargoFit.Feature.Refrigeration })
            {
                var result = Plan(feature, 10, 1, 1, 1, new[] { new Leg("A", 1) });
                var expected = feature == null || feature == (CargoFit.Feature)8
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible;
                Assert.AreEqual(expected, result.Verdict);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.LatestStart);
                Assert.IsNull(result.Departures);
            }
        }

        [Test]
        public void InvalidDefinitionsTakePriorityOverImpossibleDeadline()
        {
            var leg = new Leg("A", 1);
            foreach (var route in new Leg[][] { null, new Leg[0], new[] { leg, leg },
                new[] { new Leg(" ", 1) }, new[] { new Leg(null, 2) }, new[] { new Leg("x", 0) },
                new[] { new Leg("x", -1) }, new[] { new Leg("x", 1, new[] { ("", 1L) }) },
                new[] { new Leg("x", 1, new[] { ("y", -1L) }) },
                new[] { new Leg("x", 1, new[] { ("y", 1L), ("y", 2L) }), leg } })
            {
                var result = Plan(Pallets, 0, 0, 0, 0, route);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.LatestStart);
                Assert.IsNull(result.Departures);
            }
        }

        [Test]
        public void RejectNegativeMinutes()
        {
            var legs = new[] { new Leg("A", 1) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, -1, 0, 0, 0, legs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 10, -1, 0, 0, legs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 10, 0, -1, 0, legs).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, 10, 0, 0, -1, legs).Status);
        }

        [Test]
        public void NoWrapAtMaximumMinute()
        {
            const long max = long.MaxValue;
            var legs = new[] { new Leg("A", 1, new[] { ("x", max - 1) }) };
            Assert.AreEqual(max - 1, Plan(Pallets, max, 0, 0, 0, legs).LatestStart);
            Assert.AreEqual(Outcome.Infeasible, Plan(Pallets, max, max, max, 0, legs).Status);
            var overflow = new[] { new Leg("A", 1, new[] { ("x", max) }) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, max, 0, 0, 0, overflow).Status);
        }
    }
}
