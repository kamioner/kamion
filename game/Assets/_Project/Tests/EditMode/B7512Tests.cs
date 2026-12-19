using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ClockDialBench;

namespace Game.Tests.EditMode
{
    // All scenario inputs are WORKING_VALUE.
    public class B7512Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;
        private static readonly Bench Table = new Bench("B", "X", 0);
        private static readonly Mechanism Job = new Mechanism("M", "X", 0, 1);

        [Test]
        public void ArrivalOrderAndLatestFinishAcrossMidnight()
        {
            var jobs = new[] { new Mechanism("A", "Y", 1441, 2), new Mechanism("Z", "X", 1435, 15) };
            var benches = new[] { new Bench("A", "Y", 0), Table };
            var result = Evaluate(P | CargoFit.Feature.Refrigeration, jobs, benches, 1460);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Ready, result.Status);
            var plan = result.Schedule;
            Assert.AreEqual(1450L, plan.LastRepairMinute);
            Assert.AreEqual(10L, plan.SlackMinutes);
            Assert.AreEqual(2, plan.Assignments.Count);
            Check(plan.Assignments[0], "Z", "B", 1435, 1450);
            Check(plan.Assignments[1], "A", "A", 1441, 1443);
        }

        [Test]
        public void OccupiedBenchesAndExactPickup()
        {
            var jobs = new[] { Job, new Mechanism("N", "X", 1, 7), new Mechanism("O", "X", 2, 1) };
            var benches = new[] { new Bench("A", "X", 9), new Bench("B", "X", 5) };
            var result = Evaluate(P, jobs, benches, 13);
            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(0L, result.Schedule.SlackMinutes);
            Check(result.Schedule.Assignments[0], "M", "B", 5, 6);
            Check(result.Schedule.Assignments[1], "N", "B", 6, 13);
            Check(result.Schedule.Assignments[2], "O", "A", 9, 10);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutChangingInputs()
        {
            var jobs = new[] { new Mechanism("a", "X", 5, 2), new Mechanism("Z", "X", 5, 1) };
            var benches = new[] { new Bench("a", "X", 0), new Bench("Z", "X", 4) };
            for (int i = 0; i < 2; i++)
            {
                var result = Evaluate(P, jobs, benches, 6);
                Assert.AreEqual(Outcome.Late, result.Status);
                Assert.AreEqual(-1L, result.Schedule.SlackMinutes);
                Check(result.Schedule.Assignments[0], "Z", "Z", 5, 6);
                Check(result.Schedule.Assignments[1], "a", "a", 5, 7);
                Assert.AreEqual("a", jobs[0].Id);
                Assert.AreEqual("a", benches[0].Id);
                Assert.AreEqual(4L, benches[1].FreeFromMinute);
            }
        }

        [Test]
        public void NoPartialSchedule()
        {
            var jobs = new[] { Job, new Mechanism("N", "x", 2, 1) };
            var result = Evaluate(P, jobs, new[] { Table }, 9);
            Assert.AreEqual(Outcome.NoCompatibleBench, result.Status);
            Assert.IsNull(result.Schedule);
            Assert.AreEqual(Outcome.NoCompatibleBench, Evaluate(P, jobs, new Bench[0], 9).Status);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            Gate(null, CargoFit.Verdict.Unknown);
            Gate((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Gate(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Gate(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidCollectionsAndIds()
        {
            var jobs = new[] { Job };
            var benches = new[] { Table };
            Invalid(null, benches);
            Invalid(jobs, null);
            Invalid(new Mechanism[0], benches);
            Invalid(new[] { Job, Job }, benches);
            Invalid(jobs, new[] { Table, Table });
            Invalid(new[] { new Mechanism(null, "X", 0, 1) }, benches);
            Invalid(new[] { new Mechanism("A", " ", 0, 1) }, benches);
            Invalid(jobs, new[] { new Bench(" B", "X", 0) });
            Invalid(jobs, new[] { new Bench("B", "", 0) });
        }

        [Test]
        public void InvalidTimesAndOverflow()
        {
            var benches = new[] { Table };
            Invalid(new[] { Job }, benches, -1);
            Invalid(new[] { Job }, new[] { new Bench("B", "X", -1) });
            Invalid(new[] { new Mechanism("A", "X", -1, 1) }, benches);
            Invalid(new[] { new Mechanism("A", "X", 0, 0) }, benches);
            Invalid(new[] { new Mechanism("A", "X", 0, -1) }, benches);
            Invalid(new[] { new Mechanism("A", "X", long.MaxValue, 1) }, benches);
            var busy = new[] { new Bench("B", "X", long.MaxValue - 1) };
            Invalid(new[] { Job, new Mechanism("N", "X", 1, 1) }, busy);
            var result = Evaluate(P, new[] { Job }, busy, 0);
            Assert.AreEqual(long.MaxValue, result.Schedule.LastRepairMinute);
            Assert.AreEqual(-long.MaxValue, result.Schedule.SlackMinutes);
        }

        private static void Invalid(Mechanism[] jobs, Bench[] benches, long pickup = 10)
        {
            var result = Evaluate(P, jobs, benches, pickup);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Schedule);
        }

        private static void Gate(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Evaluate(declared, null, null, -1);
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Schedule);
        }

        private static void Check(Assignment item, string job, string bench, long start, long end)
        {
            Assert.AreEqual(job, item.MechanismId);
            Assert.AreEqual(bench, item.BenchId);
            Assert.AreEqual(start, item.StartMinute);
            Assert.AreEqual(end, item.EndMinute);
        }
    }
}
