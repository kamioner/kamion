using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KayakRecovery;
using static Game.Gameplay.KayakRecovery.Kind;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B4712Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Plan Run(params Entry[] entries) =>
            Replay(Pallets, new[] { "a", "Z" }, new[] { "G", "g" }, entries).Plan;

        [Test]
        public void ForeignReturnAndDuplicateIssueLeaveOwnerUnchanged()
        {
            var original = new Entry(0, Issue, "a", "G");
            var plan = Run(original, new Entry(1, Return, "a", "g"),
                new Entry(2, Issue, "a", "g"), new Entry(3, Issue, "a", "G"));
            Assert.That(plan.Active, Is.EqualTo(new[] { original }));
            Assert.That(plan.RejectedIndices, Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void ReturnPrecedesReissueAndSecondReturnFails()
        {
            var entries = new[] {
                new Entry(1439, Issue, "a", "G"),
                new Entry(1440, Issue, "a", "g"),
                new Entry(1440, Return, "a", "G"),
                new Entry(1440, Return, "a", "G"),
                new Entry(long.MaxValue, Issue, "Z", "g")
            };
            var before = (Entry[])entries.Clone();
            var plan = Run(entries);
            Assert.That(entries, Is.EqualTo(before));
            Assert.That(plan.Active, Is.EqualTo(new[] { before[4], before[1] }));
            Assert.That(plan.RejectedIndices, Is.EqualTo(new[] { 3 }));
        }

        [Test]
        public void SameMinuteKeepsFirstIssueAndReportsOriginalIndices()
        {
            var first = new Entry(0, Issue, "a", "g");
            var plan = Run(first, new Entry(0, Issue, "a", "G"), new Entry(0, Return, "a", "g"));
            Assert.That(plan.Active, Is.EqualTo(new[] { first }));
            Assert.That(plan.RejectedIndices, Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void MatchingReturnClosesOnlyItsHull()
        {
            var other = new Entry(0, Issue, "Z", "G");
            var plan = Run(other, new Entry(0, Issue, "a", "G"), new Entry(1, Return, "a", "G"));
            Assert.That(plan.Active, Is.EqualTo(new[] { other }));
            Assert.That(plan.RejectedIndices, Is.Empty);
        }

        [Test]
        public void EmptyLogHasValidPlan()
        {
            var result = Replay(Pallets | CargoFit.Feature.Refrigeration,
                Array.Empty<string>(), Array.Empty<string>(), Array.Empty<Entry>());
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Plan.Active, Is.Empty);
            Assert.That(result.Plan.RejectedIndices, Is.Empty);
        }

        [TestCase(true, CargoFit.Verdict.Unknown)]
        [TestCase(false, CargoFit.Verdict.Incompatible)]
        public void CargoGateSkipsScenario(bool absent, CargoFit.Verdict expected)
        {
            var result = Replay(absent ? (CargoFit.Feature?)null : CargoFit.Feature.None, null, null, null);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Plan, Is.Null);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var one = new[] { "a" };
            var twice = new[] { "a", "a" };
            var empty = Array.Empty<Entry>();
            Assert.Throws<ArgumentException>(() => Replay(Pallets, twice, one, empty));
            Assert.Throws<ArgumentException>(() => Replay(Pallets, one, twice, empty));
            Assert.Throws<ArgumentException>(() => Replay(Pallets, one, new[] { " " }, empty));
            Assert.Throws<ArgumentNullException>(() => Replay(Pallets, one, one, null));
        }

        [Test]
        public void InvalidLog()
        {
            Assert.Throws<ArgumentException>(() => Run(new Entry(-1, Issue, "a", "G")));
            Assert.Throws<ArgumentException>(() => Run(new Entry(2, Issue, "a", "G"),
                new Entry(1, Return, "a", "G")));
            Assert.Throws<ArgumentException>(() => Run(new Entry(0, (Kind)99, "a", "G")));
            Assert.Throws<ArgumentException>(() => Run(new Entry(0, Issue, "", "G")));
            Assert.Throws<ArgumentException>(() => Run(new Entry(0, Issue, "a", null)));
            Assert.Throws<ArgumentException>(() => Run(new Entry(0, Issue, "X", "G")));
            Assert.Throws<ArgumentException>(() => Run(new Entry(0, Return, "a", "X")));
        }
    }
}
