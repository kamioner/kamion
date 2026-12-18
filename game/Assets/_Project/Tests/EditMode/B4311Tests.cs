using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageFreightStrike;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes and crew IDs.
    public class B4311Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void NightTieEndsAtClosingWithoutReordering()
        {
            var crews = new[] { new Crew("a", 30), new Crew("Z", 30), new Crew("A", 10) };
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, crews, 1430, 1420, 15, 1475);
            Assert.AreEqual(Outcome.Feasible, result.Status);
            Assert.AreEqual("Z", result.LastCrewId);
            Assert.AreEqual(1460L, result.ReadyMinute);
            Assert.AreEqual(1460L, result.PickupMinute);
            Assert.AreEqual(1475L, result.FinishMinute);
            Assert.AreEqual(0L, result.LateMinutes);
            Assert.AreEqual("a", crews[0].Id);
            Assert.AreEqual("Z", crews[1].Id);
            Assert.AreEqual("A", crews[2].Id);
        }

        [Test]
        public void ArrivalDelaysLoadingPastGate()
        {
            var crews = new[] { new Crew("A", 0), new Crew("B", 10) };
            var result = Plan(Pallets, crews, 100, 120, 11, 130);
            Assert.AreEqual(Outcome.GateMissed, result.Status);
            Assert.AreEqual("B", result.LastCrewId);
            Assert.AreEqual(110L, result.ReadyMinute);
            Assert.AreEqual(120L, result.PickupMinute);
            Assert.AreEqual(131L, result.FinishMinute);
            Assert.AreEqual(1L, result.LateMinutes);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Plan(null, null, -1, 0, 0, 0).Status);
            Assert.AreEqual(Outcome.Unknown, Plan((CargoFit.Feature)8, null, 0, 0, 0, 0).Status);
            Assert.AreEqual(Outcome.Incompatible, Plan(CargoFit.Feature.None, null, 0, 0, 0, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, null, 0, 0, 1, 1).Status);
        }

        [Test]
        public void InvalidCrewDefinitions()
        {
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, new Crew[0], 0, 0, 1, 1).Status);
            foreach (var id in new string[] { null, "", " ", "A" })
            {
                var crews = new[] { new Crew("A", 0), new Crew(id, 1) };
                Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, crews, 0, 0, 1, 2).Status);
            }
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, new[] { new Crew("X", -1) }, 2, 0, 1, 3).Status);
        }

        [Test]
        public void InvalidTimesAndOverflow()
        {
            var crews = new[] { new Crew("X", 1) };
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, crews, -1, 0, 1, 2).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, crews, 0, -1, 1, 2).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, crews, 0, 0, 0, 2).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, crews, 0, 0, -1, 2).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, crews, 0, 0, 1, -1).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, crews, long.MaxValue, 0, 1, 2).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, crews, 0, long.MaxValue, 1, 2).Status);
            Assert.AreEqual(Outcome.Feasible, Plan(Pallets, crews, long.MaxValue - 2, 0, 1, long.MaxValue).Status);
        }
    }
}
