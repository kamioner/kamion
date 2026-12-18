using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlassArtRemake;
using static Game.Gameplay.GlassArtRemake.Condition;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample manifest and simulation minutes.
    public class B5513Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, string)[] Single = { ("A", "rose") };
        static readonly (string, long, Condition)[] Empty = Array.Empty<(string, long, Condition)>();

        [Test]
        public void GroupsByPatternAndOrdersIdsOrdinally()
        {
            var manifest = new[] { ("a","z"), ("x","m"), ("A","z"), ("B","Z"), ("Y","m") };
            var history = new[] { ("a", 3L, Damaged), ("B", 2L, Damaged), ("A", 0L, Damaged) };
            var original = history.ToArray();
            var panes = manifest.ToArray();
            for (int pass = 0; pass < 2; pass++)
            {
                var (status, plan) = Evaluate(Pallets | CargoFit.Feature.Refrigeration, manifest, history);
                Assert.IsTrue(status == CargoFit.Verdict.Compatible);
                Assert.IsTrue(!plan.AllAccepted);
                Assert.IsTrue(plan.Remakes.Count == 2);
                Assert.IsTrue(plan.Remakes[0].PatternId == "Z");
                Assert.IsTrue(plan.Remakes[0].PaneIds.Single() == "B");
                Assert.IsTrue(plan.Remakes[1].PatternId == "z");
                Assert.IsTrue(plan.Remakes[1].Count == 2);
                Assert.IsTrue(plan.Remakes[1].PaneIds.SequenceEqual(new[] { "A", "a" }));
                Assert.IsTrue(plan.Uninspected.SequenceEqual(new[] { "Y", "x" }));
                Assert.IsTrue(history.SequenceEqual(original));
                Assert.IsTrue(manifest.SequenceEqual(panes));
            }
        }

        [Test]
        public void RepeatedDamageCountsOnce()
        {
            var plan = Evaluate(Pallets, Single, new[] { ("A", 1L, Damaged), ("A", 2L, Damaged) }).Result;
            Assert.IsTrue(plan.Remakes.Single().Count == 1);
            Assert.IsTrue(plan.Uninspected.Count == 0);
        }

        [Test]
        public void LatestAcceptanceWinsEvenWithOldEntryAtEnd()
        {
            var history = new[] { ("A", 0L, Damaged), ("A", long.MaxValue, Accepted), ("A", 1441L, Damaged) };
            Assert.IsTrue(Evaluate(Pallets, Single, history).Result.AllAccepted);
        }

        [Test]
        public void LastEntryBreaksMinuteTie()
        {
            var history = new[] { ("A", 9L, Accepted), ("A", 9L, Damaged) };
            Assert.IsTrue(Evaluate(Pallets, Single, history).Result.Remakes.Single().Count == 1);
            Assert.IsTrue(Evaluate(Pallets, Single, history.Reverse().ToArray()).Result.AllAccepted);
        }

        [Test]
        public void NoInspectionsLeavesPanePending()
        {
            var plan = Evaluate(Pallets, Single, Empty).Result;
            Assert.IsTrue(plan.Uninspected.Single() == "A");
            Assert.IsTrue(plan.Remakes.Count == 0);
            Assert.IsTrue(!plan.AllAccepted);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.IsTrue(unknown.Status == CargoFit.Verdict.Unknown);
            Assert.IsTrue(unknown.Result == null);
            var unsupported = Evaluate(CargoFit.Feature.None, Single, Empty);
            Assert.IsTrue(unsupported.Status == CargoFit.Verdict.Incompatible);
            Assert.IsTrue(unsupported.Result == null);
            var flags = Evaluate((CargoFit.Feature)128, Single, Empty);
            Assert.IsTrue(flags.Status == CargoFit.Verdict.Unknown && flags.Result == null);
        }

        [Test]
        public void RejectsInvalidManifest()
        {
            var missing = Evaluate(Pallets, null, Empty);
            Assert.IsTrue(missing.Status == CargoFit.Verdict.Compatible && missing.Result == null);
            Assert.IsTrue(Evaluate(Pallets, Array.Empty<(string,string)>(), Empty).Result == null);
            Assert.IsTrue(Evaluate(Pallets, new[] { (" ", "p") }, Empty).Result == null);
            Assert.IsTrue(Evaluate(Pallets, new[] { ("A", "") }, Empty).Result == null);
            Assert.IsTrue(Evaluate(Pallets, new[] { ("A","p"), ("A","q") }, Empty).Result == null);
        }

        [Test]
        public void RejectsInvalidHistoryWithoutPartialPlan()
        {
            Assert.IsTrue(Evaluate(Pallets, Single, null).Result == null);
            Assert.IsTrue(Evaluate(Pallets, Single, new[] { ("A", 1L, Accepted), ("a", 0L, Damaged) }).Result == null);
            Assert.IsTrue(Evaluate(Pallets, Single, new[] { ("", 1L, Accepted) }).Result == null);
            Assert.IsTrue(Evaluate(Pallets, Single, new[] { ("A", -1L, Accepted) }).Result == null);
            Assert.IsTrue(Evaluate(Pallets, Single, new[] { ("A", 0L, (Condition)99) }).Result == null);
        }
    }
}
