using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CinemaCircuit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic minutes around midnight.
    public class B6512Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Cinema A = new Cinema("A", 1450, 1455, 5);
        private static readonly Cinema B = new Cinema("B", 1430, 1500, 3);

        private static Leg[] Roads() => new[]
        {
            new Leg("D", "A", 2), new Leg("A", "B", 4), new Leg("B", "D", 8),
            new Leg("D", "B", 2), new Leg("B", "A", 1), new Leg("A", "D", 1)
        };

        [Test]
        public void EarlierReturnIncludesWaitingAndFullService()
        {
            var result = Choose(Pallets | CargoFit.Feature.LooseBulk, "D", 1435, A, B, Roads());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Planned, result.Outcome);
            var route = result.Plan;
            Assert.AreEqual("B", route.First.Id);
            Assert.AreEqual(1437L, route.First.Arrival);
            Assert.AreEqual(1437L, route.First.Start);
            Assert.AreEqual(1440L, route.First.Finish);
            Assert.AreEqual("A", route.Second.Id);
            Assert.AreEqual(1441L, route.Second.Arrival);
            Assert.AreEqual(1450L, route.Second.Start);
            Assert.AreEqual(1455L, route.Second.Finish);
            Assert.AreEqual(1456L, route.ReturnMinute);
        }

        [Test]
        public void MissingReverseLegLeavesOnlyForwardOrder()
        {
            var legs = Roads();
            var route = Choose(Pallets, "D", 1435, A, B, Array.FindAll(legs, l => l.From != "B" || l.To != "A")).Plan;
            Assert.AreEqual("A", route.First.Id);
            Assert.AreEqual(1450L, route.First.Start);
            Assert.AreEqual(1459L, route.Second.Arrival);
            Assert.AreEqual(1470L, route.ReturnMinute);
        }

        [Test]
        public void ReturnLegCanReverseChoice()
        {
            var legs = Roads();
            legs[5] = new Leg("A", "D", 16);
            Assert.AreEqual("A", Choose(Pallets, "D", 1435, A, B, legs).Plan.First.Id);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndPreservesInputs()
        {
            var legs = Roads();
            legs[5] = new Leg("A", "D", 15);
            var copy = (Leg[])legs.Clone();
            for (int i = 0; i < 2; i++)
            {
                var route = Choose(Pallets, "D", 1435, B, A, legs).Plan;
                Assert.AreEqual("A", route.First.Id);
                Assert.AreEqual(1470L, route.ReturnMinute);
            }
            for (int i = 0; i < legs.Length; i++) Assert.AreEqual(copy[i], legs[i]);
            Array.Reverse(legs);
            Assert.AreEqual("A", Choose(Pallets, "D", 1435, A, B, legs).Plan.First.Id);
        }

        [Test]
        public void NeitherOrderFits()
        {
            var late = new Cinema("A", 1450, 1454, 5);
            var result = Choose(Pallets, "D", 1435, late, B, Roads());
            Assert.AreEqual(Status.Infeasible, result.Outcome);
            Assert.AreEqual(null, result.Plan);
            Assert.AreEqual(Status.Infeasible, Choose(Pallets, "D", 1435, A, B, Array.Empty<Leg>()).Outcome);
            Assert.AreEqual(Status.Infeasible, Choose(Pallets, "D", 1453, A, B, Roads()).Outcome);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Choose(declared, "D", 1435, A, B, Roads());
                Assert.AreEqual(expected, result.Verdict);
                Assert.AreEqual(null, result.Outcome);
                Assert.AreEqual(null, result.Plan);
            }
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)9, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidDefinitions()
        {
            void Invalid(Cinema cinema, Leg[] legs, long departure = 0, string depot = "D")
            {
                var result = Choose(Pallets, depot, departure, cinema, B, legs);
                Assert.AreEqual(Status.InvalidData, result.Outcome);
                Assert.AreEqual(null, result.Plan);
            }
            Invalid(B, Roads());
            Invalid(A, Roads(), 0, "A");
            Invalid(A, Roads(), 0, null);
            Invalid(A, Roads(), -1);
            Invalid(A, null);
            Invalid(new Cinema(" ", 0, 1, 1), Roads());
            Invalid(new Cinema("A", -1, 1, 1), Roads());
            Invalid(new Cinema("A", 1, 1, 1), Roads());
            Invalid(new Cinema("A", 0, 1, 0), Roads());
            Invalid(A, new[] { new Leg("A", "B", 1), new Leg("A", "B", 2) });
            Invalid(A, new[] { new Leg("X", "B", 1) });
            Invalid(A, new[] { new Leg("A", "A", 1) });
            Invalid(A, new[] { new Leg("A", "B", -1) });
        }

        [Test]
        public void CheckedTimeline()
        {
            Assert.AreEqual(Status.InvalidData, Choose(Pallets, "D", long.MaxValue, A, B, Roads()).Outcome);
            var huge = new Cinema("A", 1, long.MaxValue, long.MaxValue);
            Assert.AreEqual(Status.InvalidData, Choose(Pallets, "D", 0, huge, B, Roads()).Outcome);
            var legs = Roads();
            legs[5] = new Leg("A", "D", long.MaxValue - 1455);
            Assert.AreEqual(1470L, Choose(Pallets, "D", 1435, A, B, legs).Plan.ReturnMinute);
            legs[5] = new Leg("A", "D", long.MaxValue - 1454);
            Assert.AreEqual(Status.InvalidData, Choose(Pallets, "D", 1435, A, B, legs).Outcome);
        }
    }
}
