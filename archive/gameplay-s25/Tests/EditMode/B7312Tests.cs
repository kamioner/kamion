using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BalloonMeetRecall;
using static Game.Gameplay.BalloonMeetRecall.ActionKind;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs and simulation minutes are test fixtures.
    public class B7312Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CancellationIncludesItsMinuteAndPreservesInputs()
        {
            var log = new[]
            {
                new Movement(1439, Load, "a"), new Movement(1439, Load, "Z"),
                new Movement(1439, Load, "C"), new Movement(1439, Load, "B"),
                new Movement(1440, Issue, "a", "T1"), new Movement(1440, Issue, "B", "T2"),
                new Movement(1440, Issue, "Z", "T1"), new Movement(1440, Return, "Z", "T1"),
                new Movement(1441, Return, "B", "T2"), new Movement(1441, Load, "D")
            };
            var original = (Movement[])log.Clone();
            for (int i = 0; i < 2; i++)
            {
                var r = Evaluate(Pallets | CargoFit.Feature.LooseBulk, 1440, log);
                Assert.That(r.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(r.Status, Is.EqualTo(Outcome.Success));
                Assert.That(r.Result.InTruck, Is.EqualTo(new[] { "C", "Z" }));
                Assert.That(r.Result.ToCollect, Is.EqualTo(new[] { ("B", "T2"), ("a", "T1") }));
                Assert.That(log, Is.EqualTo(original));
            }
            Assert.That(Evaluate(Pallets, 1441, log).Result.InTruck, Is.EqualTo(new[] { "B", "C", "D", "Z" }));
        }

        [Test]
        public void SameMinuteAllowsReissueOnlyAfterReturn()
        {
            var load = new Movement(0, Load, "A");
            var issue = new Movement(0, Issue, "A", "X");
            var back = new Movement(0, Return, "A", "X");
            var next = new Movement(0, Issue, "A", "Y");
            var r = Evaluate(Pallets, 0, new[] { load, issue, back, next });
            Assert.That(r.Result.ToCollect, Is.EqualTo(new[] { ("A", "Y") }));
            Assert.That(r.Result.InTruck, Is.Empty);
            Reject(Outcome.Infeasible, load, back, issue, next);
            Reject(Outcome.Infeasible, load, issue, next, back);
            Reject(Outcome.Infeasible, load, issue, back, back);
            Reject(Outcome.Infeasible, load, next, back);
            Reject(Outcome.Infeasible, issue);
        }

        private static void Reject(Outcome expected, params Movement[] log)
        {
            var r = Evaluate(Pallets, 1, log);
            Assert.That(r.Status, Is.EqualTo(expected));
            Assert.That(r.Result, Is.Null);
        }

        [Test]
        public void RejectsMalformedDefinitionsAndTimeline()
        {
            const Outcome bad = Outcome.InvalidData;
            var load = new Movement(0, Load, "A");
            Reject(bad, load, load);
            Reject(bad, new Movement(1, Load, "B"), load);
            Reject(bad, new Movement(-1, Load, "A"));
            Reject(bad, new Movement(0, (ActionKind)99, "A"));
            Reject(bad, new Movement(0, Load, "A", "X"));
            Reject(bad, new Movement(0, Load, null));
            Reject(bad, new Movement(0, Load, " A"));
            Reject(bad, load, new Movement(1, Issue, "A", " "));
            Reject(bad, load, new Movement(1, Return, "A"));
            Reject(bad, null);
            Assert.That(Evaluate(Pallets, -1, Array.Empty<Movement>()).Status, Is.EqualTo(bad));
        }

        [Test]
        public void NoTimeArithmeticAtUpperLimit()
        {
            var log = new[] { new Movement(long.MaxValue, Load, "A") };
            var before = Evaluate(Pallets, long.MaxValue - 1, log);
            Assert.That(before.Result.InTruck, Is.Empty);
            Assert.That(before.Result.ToCollect, Is.Empty);
            Assert.That(Evaluate(Pallets, long.MaxValue, log).Result.InTruck, Is.EqualTo(new[] { "A" }));
        }

        [Test]
        public void CargoFitBlocksReplay()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)128, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        private static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var r = Evaluate(declared, 0, new[] { new Movement(0, Load, "A") });
            Assert.That(r.Fit, Is.EqualTo(expected));
            Assert.That(r.Status, Is.Null);
            Assert.That(r.Result, Is.Null);
        }
    }
}
