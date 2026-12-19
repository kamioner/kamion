using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailExpoCrew;

namespace Game.Tests
{
    // WORKING_VALUE: fictional jobs and simulation minutes.
    public sealed class B8508Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LongestBranchCrossesMidnight()
        {
            var plan = Plan(Pallets | CargoFit.Feature.LooseBulk, 1435, 1445, new[]
            {
                new Job("open", 2, "track", "lights"), new Job("track", 3, "offload"),
                new Job("lights", 7, "offload"), new Job("offload", 5)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Fit);
            Assert.AreEqual(Outcome.Scheduled, plan.Status);
            Assert.AreEqual(new[] { ("offload", 1440L), ("track", 1443L),
                ("lights", 1447L), ("open", 1449L) }, plan.Result.Finishes);
            Assert.AreEqual(new[] { "offload", "lights", "open" }, plan.Result.CriticalPath);
            Assert.AreEqual(1449L, plan.Result.ReadyMinute);
            Assert.AreEqual(4L, plan.Result.LateMinutes);
        }

        [Test]
        public void EqualBranchesFinishExactlyAtOpening()
        {
            var requires = new[] { "a", "Z" };
            var jobs = new[] { new Job("a", 5, "unload"), new Job("Z", 5, "unload"),
                new Job("unload", 2), new Job("check", 1, requires) };
            var first = Plan(Pallets, 100, 108, jobs).Result;
            var again = Plan(Pallets, 100, 108, jobs).Result;
            var reordered = Plan(Pallets, 100, 108,
                new[] { jobs[3], jobs[2], jobs[1], jobs[0] }).Result;
            Assert.AreEqual(new[] { ("unload", 102L), ("Z", 107L), ("a", 107L),
                ("check", 108L) }, first.Finishes);
            Assert.AreEqual(new[] { "unload", "Z", "check" }, first.CriticalPath);
            Assert.AreEqual(0L, first.LateMinutes);
            Assert.AreEqual(first.Finishes, again.Finishes);
            Assert.AreEqual(first.CriticalPath, again.CriticalPath);
            Assert.AreEqual(first.Finishes, reordered.Finishes);
            Assert.AreEqual(first.CriticalPath, reordered.CriticalPath);
            Assert.AreEqual(new[] { "a", "Z" }, requires);
            Assert.AreEqual(new[] { "a", "Z", "unload", "check" },
                System.Array.ConvertAll(jobs, job => job.Id));
        }

        [Test]
        public void TiedTerminalJobsAndMaximumMinute()
        {
            var result = Plan(Pallets, long.MaxValue - 1, long.MaxValue,
                new[] { new Job("b", 1), new Job("A", 1) }).Result;
            Assert.AreEqual(new[] { "A" }, result.CriticalPath);
            Assert.AreEqual(long.MaxValue, result.ReadyMinute);
            Assert.AreEqual(0L, result.LateMinutes);
        }

        [Test]
        public void CyclePreventsPartialSchedule()
        {
            foreach (var jobs in new[]
            {
                new[] { new Job("a", 1, "a") },
                new[] { new Job("root", 1), new Job("a", 1, "b"), new Job("b", 1, "a") }
            })
            {
                var plan = Plan(Pallets, 0, 5, jobs);
                Assert.AreEqual(Outcome.Cycle, plan.Status);
                Assert.IsNull(plan.Result);
            }
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8,
                CargoFit.Feature.None, CargoFit.Feature.Refrigeration })
            {
                var plan = Plan(feature, -1, -1, null);
                Assert.AreEqual(feature == null || feature == (CargoFit.Feature)8
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, plan.Fit);
                Assert.IsNull(plan.Status);
                Assert.IsNull(plan.Result);
            }
        }

        [Test]
        public void InvalidDefinitionsReferencesAndArithmetic()
        {
            var a = new Job("a", 1);
            Invalid(0, 1, null);
            Invalid(0, 1);
            Invalid(0, 1, (Job)null);
            Invalid(-1, 1, a);
            Invalid(0, -1, a);
            Invalid(0, 1, new Job(" ", 1));
            Invalid(0, 1, new Job("x", 0));
            Invalid(0, 1, new Job("x", -1));
            Invalid(0, 1, a, new Job("a", 2));
            Invalid(0, 1, new Job("x", 1, null));
            Invalid(0, 1, new Job("x", 1, (string)null));
            Invalid(0, 1, a, new Job("x", 1, "A"));
            Invalid(0, 1, a, new Job("x", 1, "a", "a"));
            Invalid(long.MaxValue - 1, long.MaxValue, a, new Job("x", 1, "a"));
        }

        static void Invalid(long start, long opening, params Job[] jobs)
        {
            var plan = Plan(Pallets, start, opening, jobs);
            Assert.AreEqual(Outcome.InvalidData, plan.Status);
            Assert.IsNull(plan.Result);
        }
    }
}
