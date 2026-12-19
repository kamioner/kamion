using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CinemaSetup;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // All scenario inputs are WORKING_VALUE.
    public sealed class B6509Tests
    {
        [Test]
        public void ParallelBranchesAcrossMidnightAreRepeatable()
        {
            var dependencies = new[] { "sound", "screen" };
            var check = new Activity("check", 3, dependencies);
            var tasks = new[]
            {
                check, new Activity("sound", 5, "unload"),
                new Activity("screen", 10, "unload"), new Activity("unload", 4)
            };
            for (int repeat = 0; repeat < 2; repeat++)
            {
                var result = Evaluate(Feature.Pallets, 1430, 1450, tasks);
                Assert.AreEqual(Verdict.Compatible, result.Verdict);
                Assert.AreEqual(Status.OnTime, result.Setup.Status);
                Assert.AreEqual(1447L, result.Setup.ReadyMinute);
                Assert.AreEqual(3L, result.Setup.SlackMinutes);
                Assert.AreSame(check, tasks[0]);
                Assert.AreEqual("sound", dependencies[0]);
            }
        }

        [Test]
        public void ExactDeadlineAndOrdinalIds()
        {
            var tasks = new[] { new Activity("a", 2), new Activity("A", 2, "a") };
            var result = Evaluate(Feature.Pallets | Feature.LooseBulk, 0, 4, tasks).Setup;
            Assert.AreEqual(Status.OnTime, result.Status);
            Assert.AreEqual(0L, result.SlackMinutes);
            Assert.AreEqual(4L, result.ReadyMinute);
        }

        [Test]
        public void LatestIndependentFinishCanMissScreening()
        {
            var tasks = new[] { new Activity("a", 9), new Activity("z", 1) };
            var result = Evaluate(Feature.Pallets, 10, 18, tasks).Setup;
            Assert.AreEqual(Status.Late, result.Status);
            Assert.AreEqual(19L, result.ReadyMinute);
            Assert.AreEqual(-1L, result.SlackMinutes);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)8, Verdict.Unknown);
            Blocked(Feature.None, Verdict.Incompatible);
            Blocked(Feature.Refrigeration, Verdict.Incompatible);
        }

        private static void Blocked(Feature? declared, Verdict expected)
        {
            var result = Evaluate(declared, 0, 0, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.IsNull(result.Setup);
        }

        private static void Reject(Status expected, params Activity[] tasks)
        {
            var result = Evaluate(Feature.Pallets, 0, 10, tasks).Setup;
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.ReadyMinute);
            Assert.IsNull(result.SlackMinutes);
        }

        [Test]
        public void DisconnectedCycleAndSelfLoop()
        {
            Reject(Status.Cycle, new Activity("root", 1),
                new Activity("a", 1, "b"), new Activity("b", 1, "a"));
            Reject(Status.Cycle, new Activity("a", 1, "a"));
        }

        [Test]
        public void UnknownPredecessorIsCaseSensitive()
        {
            Reject(Status.UnknownPredecessor, new Activity("a", 1), new Activity("b", 1, "A"));
        }

        [Test]
        public void InvalidDefinitionsAndEdges()
        {
            var a = new Activity("a", 1);
            Reject(Status.InvalidData, null);
            Reject(Status.InvalidData);
            Reject(Status.InvalidData, (Activity)null);
            Reject(Status.InvalidData, new Activity(" ", 1));
            Reject(Status.InvalidData, new Activity(null, 1));
            Reject(Status.InvalidData, a, new Activity("a", 2));
            Reject(Status.InvalidData, a, new Activity("b", 1, "a", "a"));
            Reject(Status.InvalidData, new Activity("b", 1, " "));
            Reject(Status.InvalidData, new Activity("b", 1, null));
        }

        [Test]
        public void InvalidMinutes()
        {
            Reject(Status.InvalidData, new Activity("a", 0));
            Reject(Status.InvalidData, new Activity("a", -1));
            var tasks = new[] { new Activity("a", 1) };
            Assert.AreEqual(Status.InvalidData, Evaluate(Feature.Pallets, -1, 0, tasks).Setup.Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Feature.Pallets, 0, -1, tasks).Setup.Status);
        }

        [Test]
        public void MaximumMinuteAndOverflow()
        {
            var a = new Activity("a", long.MaxValue);
            var result = Evaluate(Feature.Pallets, 0, 0, new[] { a }).Setup;
            Assert.AreEqual(long.MaxValue, result.ReadyMinute);
            Assert.AreEqual(-long.MaxValue, result.SlackMinutes);
            Reject(Status.Overflow, a, new Activity("b", 1, "a"));
            Assert.AreEqual(Status.Overflow, Evaluate(Feature.Pallets, 1, 2, new[] { a }).Setup.Status);
        }
    }
}
