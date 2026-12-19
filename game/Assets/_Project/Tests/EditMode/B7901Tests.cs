using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PaneRescueRecall;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic batch, pane and address IDs.
    public sealed class B7901Tests
    {
        private static Pane[] Single() => new[] { new Pane("P", "B") };

        [Test]
        public void MoveGroupsOnlyAffectedPanesAndRepeatsWithoutChangingInputs()
        {
            var panes = new[] { new Pane("a", "B"), new Pane("A", "B"),
                new Pane("X", "b"), new Pane("D", "B") };
            var history = new[] { Change.Mount("A", "z"), Change.Mount("a", "Z"),
                Change.Mount("D", "a"), Change.Mount("X", "Z"), Change.Mount("A", "Z") };
            var originalPanes = (Pane[])panes.Clone();
            var originalHistory = (Change[])history.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = Build(Feature.Pallets | Feature.LooseBulk, "B", panes, history);
                Assert.AreEqual(Verdict.Compatible, result.Status);
                var visits = result.Result.Visits;
                Assert.AreEqual(2, visits.Count);
                Assert.AreEqual("Z", visits[0].AddressId);
                CollectionAssert.AreEqual(new[] { "A", "a" }, visits[0].PaneIds);
                Assert.AreEqual("a", visits[1].AddressId);
                CollectionAssert.AreEqual(new[] { "D" }, visits[1].PaneIds);
                Assert.AreEqual(0, result.Result.DetachedIds.Count);
                CollectionAssert.AreEqual(originalPanes, panes);
                CollectionAssert.AreEqual(originalHistory, history);
            }
        }

        [Test]
        public void DetachedAndNeverMountedHaveNoVisit()
        {
            var plan = Build(Feature.Pallets, "B", new[] { new Pane("q", "B"), new Pane("Q", "B") },
                new[] { Change.Mount("q", "A"), Change.Detach("q") }).Result;
            Assert.AreEqual(0, plan.Visits.Count);
            CollectionAssert.AreEqual(new[] { "Q", "q" }, plan.DetachedIds);
        }

        [Test]
        public void RemountRestoresVisit()
        {
            var plan = Build(Feature.Pallets, "B", Single(),
                new[] { Change.Mount("P", "A"), Change.Detach("P"), Change.Mount("P", "B") }).Result;
            Assert.AreEqual(0, plan.DetachedIds.Count);
            Assert.AreEqual(1, plan.Visits.Count);
            Assert.AreEqual("B", plan.Visits[0].AddressId);
        }

        [Test]
        public void MissingBatchHasNoPlan()
        {
            var result = Build(Feature.Pallets, "b", Single(), Array.Empty<Change>());
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            CheckBlocked(null, Verdict.Unknown);
            CheckBlocked((Feature)(-1), Verdict.Unknown);
            CheckBlocked(Feature.None, Verdict.Incompatible);
            CheckBlocked(Feature.Refrigeration, Verdict.Incompatible);
        }

        private static void CheckBlocked(Feature? declared, Verdict expected)
        {
            var result = Build(declared, null, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndReferencesEvenOutsideBatch()
        {
            var empty = Array.Empty<Change>();
            const Feature ok = Feature.Pallets;
            Assert.Throws<ArgumentNullException>(() => Build(ok, "B", null, empty));
            Assert.Throws<ArgumentNullException>(() => Build(ok, "B", Single(), null));
            Assert.Throws<ArgumentException>(() => Build(ok, " ", Single(), empty));
            Assert.Throws<ArgumentException>(() => Build(ok, "B", new[] { new Pane(null, "B") }, empty));
            Assert.Throws<ArgumentException>(() => Build(ok, "B", new[] { new Pane("P", "") }, empty));
            Assert.Throws<ArgumentException>(() => Build(ok, "B",
                new[] { new Pane("P", "B"), new Pane("P", "C") }, empty));
            Assert.Throws<ArgumentException>(() => Build(ok, "C", Single(), new[] { Change.Detach("p") }));
            Assert.Throws<ArgumentException>(() => Build(ok, "C", Single(), new[] { Change.Mount("P", null) }));
            Assert.Throws<ArgumentException>(() => Build(ok, "B", Single(), new[] { Change.Mount("P", " Z") }));
            Assert.Throws<ArgumentException>(() => Build(ok, "B", Single(), new[] { default(Change) }));
        }
    }
}
