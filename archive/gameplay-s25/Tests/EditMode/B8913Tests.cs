using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStagePodiumLoad;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dismantling scenarios, in minutes.
    public sealed class B8913Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LatestParentDeterminesStartAcrossMidnight()
        {
            var result = Plan(Pallets, new[] {
                new Job("pack", 0, 3, "base", "sign"), new Job("base", 1439, 4),
                new Job("sign", 1439, 2) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(1446L, result.ReadyMinute);
            CollectionAssert.AreEqual(new[] { "base", "pack" }, result.CriticalChain);
        }

        [Test]
        public void IndependentBranchFinishesAfterLastEntry()
        {
            var result = Plan(Pallets, new[] {
                new Job("roof", 10, 9), new Job("sign", 10, 2), new Job("box", 0, 1, "sign") });
            Assert.AreEqual(19L, result.ReadyMinute);
            CollectionAssert.AreEqual(new[] { "roof" }, result.CriticalChain);
        }

        [Test]
        public void GapBreaksChainButTouchingIntervalsKeepIt()
        {
            var result = Plan(Pallets, new[] {
                new Job("a", 0, 2), new Job("b", 3, 2, "a"), new Job("c", 5, 1, "b") });
            Assert.AreEqual(6L, result.ReadyMinute);
            CollectionAssert.AreEqual(new[] { "b", "c" }, result.CriticalChain);
        }

        [Test]
        public void OrdinalTiesRepeatWithoutChangingInput()
        {
            var jobs = new[] { new Job("z", 0, 4), new Job("Z", 0, 2, "a", "A"),
                new Job("a", 0, 2), new Job("A", 0, 2) };
            for (int i = 0; i < 2; i++)
                CollectionAssert.AreEqual(new[] { "A", "Z" }, Plan(Pallets, jobs).CriticalChain);
            Assert.AreEqual("z", jobs[0].Id);
            CollectionAssert.AreEqual(new[] { "a", "A" }, jobs[1].Predecessors);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Plan(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.UnknownCargo, unknown.Status);
            Assert.IsNull(unknown.ReadyMinute);
            Assert.IsEmpty(unknown.CriticalChain);
            var blocked = Plan(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.Infeasible, blocked.Status);
            Assert.IsNull(blocked.ReadyMinute);
            Assert.IsEmpty(blocked.CriticalChain);
        }

        [Test]
        public void CyclePreventsPartialPlan()
        {
            var result = Plan(Pallets, new[] {
                new Job("free", 0, 9), new Job("a", 0, 1, "b"), new Job("b", 0, 1, "a") });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.ReadyMinute);
            Assert.IsEmpty(result.CriticalChain);
        }

        [Test]
        public void InvalidDefinitionsAndReferences()
        {
            var a = new Job("a", 0, 1);
            foreach (var jobs in new Job[][] {
                null, Array.Empty<Job>(), new Job[] { null }, new[] { a, a },
                new[] { new Job(" ", 0, 1) }, new[] { new Job("b", -1, 1) },
                new[] { new Job("b", 0, 0) }, new[] { new Job("b", 0, 1, "missing") },
                new[] { a, new Job("b", 0, 1, "a", "a") }, new[] { new Job("b", 0, 1, null) } })
                Assert.AreEqual(Outcome.InvalidData, Plan(Pallets, jobs).Status);
        }

        [Test]
        public void RejectsOverflowFromParentFinish()
        {
            var a = new Job("a", long.MaxValue - 1, 1);
            Assert.AreEqual(long.MaxValue, Plan(Pallets, new[] { a }).ReadyMinute);
            var result = Plan(Pallets, new[] { a, new Job("b", 0, 1, "a") });
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.ReadyMinute);
        }
    }
}
