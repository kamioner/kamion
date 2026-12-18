using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KayakDrain;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: simulation minutes and scenario IDs.
    public class B4713Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static void CheckService(Service s, string boat, string station, long start, long end)
        {
            Assert.AreEqual(boat, s.BoatId);
            Assert.AreEqual(station, s.StationId);
            Assert.AreEqual(start, s.StartMinute);
            Assert.AreEqual(end, s.EndMinute);
        }

        static void NoPlan(Result result, Outcome status,
            CargoFit.Verdict verdict = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(verdict, result.Verdict);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(0, result.Services.Count);
            Assert.IsNull(result.ReadyMinute);
        }

        [Test]
        public void ArrivalOrderAndLongestFinish()
        {
            var boats = new[] { new Boat("D", 1443, 1), new Boat("C", 1439, 2),
                new Boat("a", 1438, 3), new Boat("Z", 1438, 12) };
            var stations = new[] { "b", "A" };
            var result = Plan(Pallets | CargoFit.Feature.LooseBulk, boats, stations);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(4, result.Services.Count);
            CheckService(result.Services[0], "Z", "A", 1438, 1450);
            CheckService(result.Services[1], "a", "b", 1438, 1441);
            CheckService(result.Services[2], "C", "b", 1441, 1443);
            CheckService(result.Services[3], "D", "b", 1443, 1444);
            Assert.AreEqual(1450L, result.ReadyMinute);
            Assert.AreEqual("D", boats[0].Id);
            Assert.AreEqual("b", stations[0]);
        }

        [Test]
        public void SimultaneousReturnsBeforeNextBoat()
        {
            var result = Plan(Pallets, new[] { new Boat("1", 0, 5), new Boat("2", 1, 4),
                new Boat("3", 5, 1) }, new[] { "a", "Z" });
            CheckService(result.Services[2], "3", "Z", 5, 6);
            Assert.AreEqual(6L, result.ReadyMinute);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            NoPlan(Plan(null, null, null), Outcome.CargoBlocked, CargoFit.Verdict.Unknown);
            NoPlan(Plan((CargoFit.Feature)9, null, null), Outcome.CargoBlocked, CargoFit.Verdict.Unknown);
            NoPlan(Plan(CargoFit.Feature.None, null, null), Outcome.CargoBlocked, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void NoStations()
        {
            NoPlan(Plan(Pallets, new[] { new Boat("A", 0, 1) }, Array.Empty<string>()), Outcome.NoStation);
            var empty = Plan(Pallets, Array.Empty<Boat>(), Array.Empty<string>());
            Assert.AreEqual(Outcome.Planned, empty.Status);
            Assert.AreEqual(0L, empty.ReadyMinute);
            Assert.AreEqual(0, empty.Services.Count);
        }

        [Test]
        public void MissingAndDuplicateDefinitions()
        {
            var boat = new Boat("K", 0, 1);
            var one = new[] { boat };
            NoPlan(Plan(Pallets, null, Array.Empty<string>()), Outcome.InvalidData);
            NoPlan(Plan(Pallets, one, null), Outcome.InvalidData);
            NoPlan(Plan(Pallets, one, new[] { " " }), Outcome.InvalidData);
            NoPlan(Plan(Pallets, one, new[] { "S", "S" }), Outcome.InvalidData);
            NoPlan(Plan(Pallets, new[] { boat, boat }, Array.Empty<string>()), Outcome.InvalidData);
        }

        [TestCase(null, 0L, 1L)]
        [TestCase("", 0L, 1L)]
        [TestCase(" ", 0L, 1L)]
        [TestCase("K", -1L, 1L)]
        [TestCase("K", 0L, 0L)]
        [TestCase("K", 0L, -1L)]
        [TestCase("K", long.MaxValue, 1L)]
        public void InvalidBoat(string id, long arrival, long duration)
        {
            NoPlan(Plan(Pallets, new[] { new Boat(id, arrival, duration) }, new[] { "S" }),
                Outcome.InvalidData);
        }

        [Test]
        public void OverflowAfterWaitingDiscardsPartialPlan()
        {
            var first = new Boat("A", long.MaxValue - 1, 1);
            var stations = new[] { "S" };
            Assert.AreEqual(long.MaxValue, Plan(Pallets, new[] { first }, stations).ReadyMinute);
            NoPlan(Plan(Pallets, new[] { first, new Boat("B", first.ArrivalMinute, 1) }, stations),
                Outcome.InvalidData);
        }
    }
}
