using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FlaxOilQueue;

namespace Game.Tests.EditMode
{
    // All example data are WORKING_VALUE.
    public class B6905Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void BusyPressesAndSimultaneousArrivals()
        {
            var presses = new[] { new Press("B", 8), new Press("A", 10) };
            var jobs = new[] { new Delivery("a", 5, 2), new Delivery("Z", 5, 4),
                new Delivery("C", 6, 3), new Delivery("D", 15, 1) };
            var result = Schedule(presses, jobs, Pallets | CargoFit.Feature.Refrigeration);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Scheduled, result.Status);
            Assert.AreEqual(4, result.Plan.Count);
            Check(result.Plan[0], "Z", "B", 8, 12, 3);
            Check(result.Plan[1], "a", "A", 10, 12, 5);
            Check(result.Plan[2], "C", "A", 12, 15, 6);
            Check(result.Plan[3], "D", "A", 15, 16, 0);
            Assert.AreEqual("B", presses[0].Id);
            Assert.AreEqual(8L, presses[0].FreeAtMinute);
            Assert.AreEqual("a", jobs[0].Id);
            var repeat = Schedule(presses, jobs, Pallets | CargoFit.Feature.Refrigeration);
            Assert.AreEqual(result.Plan.Count, repeat.Plan.Count);
            for (int i = 0; i < result.Plan.Count; i++)
                Assert.AreEqual(result.Plan[i], repeat.Plan[i]);
        }

        private static void Check(Assignment item, string job, string press, long start, long end, long wait)
        {
            Assert.AreEqual(job, item.DeliveryId);
            Assert.AreEqual(press, item.PressId);
            Assert.AreEqual(start, item.StartMinute);
            Assert.AreEqual(end, item.EndMinute);
            Assert.AreEqual(wait, item.WaitMinutes);
        }

        [Test]
        public void ContinuousMinutesAndOrdinalPressTie()
        {
            var plan = Schedule(new[] { new Press("a", 0), new Press("Z", 1439) },
                new[] { new Delivery("2", 1441, 1), new Delivery("1", 1439, 2) }, Pallets).Plan;
            Check(plan[0], "1", "Z", 1439, 1441, 0);
            Check(plan[1], "2", "Z", 1441, 1442, 0);
        }

        [Test]
        public void BlockedCargoHasNoPlan()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        private static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Schedule(new[] { new Press("P", 0) },
                new[] { new Delivery("D", 0, 1) }, declared);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(Outcome.CargoBlocked, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void NoPressIsInfeasibleOnlyWithWork()
        {
            var empty = Schedule(new Press[0], new Delivery[0], Pallets);
            Assert.AreEqual(Outcome.Scheduled, empty.Status);
            Assert.AreEqual(0, empty.Plan.Count);
            var result = Schedule(new Press[0], new[] { new Delivery("D", 0, 1) }, Pallets);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var presses = new[] { new Press("P", 0) };
            var jobs = new[] { new Delivery("D", 0, 1) };
            Invalid(null, jobs);
            Invalid(presses, null);
            Invalid(new[] { default(Press) }, jobs);
            Invalid(new[] { new Press(" P", 0) }, jobs);
            Invalid(new[] { new Press("P", -1) }, jobs);
            Invalid(new[] { presses[0], new Press("P", 1) }, jobs);
            Invalid(presses, new[] { new Delivery(" ", 0, 1) });
            Invalid(presses, new[] { new Delivery("D", -1, 1) });
            Invalid(presses, new[] { new Delivery("D", 0, 0) });
            Invalid(new Press[0], new[] { new Delivery("D", 0, -1) });
            Invalid(presses, new[] { jobs[0], new Delivery("D", 2, 3) });
        }

        private static void Invalid(Press[] presses, Delivery[] jobs)
        {
            var result = Schedule(presses, jobs, Pallets);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void MaximumEndIsValidButOverflowDiscardsEntirePlan()
        {
            var presses = new[] { new Press("P", long.MaxValue - 1) };
            var first = new Delivery("A", 0, 1);
            Check(Schedule(presses, new[] { first }, Pallets).Plan[0],
                "A", "P", long.MaxValue - 1, long.MaxValue, long.MaxValue - 1);
            Invalid(presses, new[] { first, new Delivery("B", 1, 1) });
        }
    }
}
