using System;
using Game.Gameplay;
using NUnit.Framework;
using Panel = Game.Gameplay.DetourFeet.Panel;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public class B7002Tests
    {
        // WORKING_VALUE: synthetic panels and cargo declarations.
        static DetourFeet.Result Plan(params Panel[] panels) =>
            DetourFeet.Count(panels, Feature.Pallets).Operation;

        [Test]
        public void EmptyAndIsolated()
        {
            Assert.That(Plan().FootCount, Is.EqualTo(0));
            Assert.That(Plan(new Panel("p", "a", "A")).FootCount, Is.EqualTo(2));
        }

        [Test]
        public void SharedEndThenClosedCircuitAndSeparatePanel()
        {
            var a = new Panel("1", "A", "B");
            var b = new Panel("2", "C", "B");
            var c = new Panel("3", "C", "A");
            Assert.That(Plan(a, b).FootCount, Is.EqualTo(3));
            Assert.That(Plan(a, b, c).FootCount, Is.EqualTo(3));
            var result = DetourFeet.Count(new[] { a, b, c, new Panel("4", "D", "E") },
                Feature.Pallets | Feature.LooseBulk);
            Assert.That(result.Status, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Operation.FootCount, Is.EqualTo(5));
            Assert.That(result.Operation.Conflicts, Is.Empty);
        }

        [Test]
        public void ThirdPanelConflictsAndRepeatedRunsPreserveInput()
        {
            var panels = new[] {
                new Panel("3", "a", "Z"), new Panel("2", "B", "a"),
                new Panel("1", "a", "C"), new Panel("4", "Z", "D"),
                new Panel("5", "E", "Z"), new Panel("6", "a", "F")
            };
            var original = (Panel[])panels.Clone();
            var first = Plan(panels);
            Assert.That(first.FootCount, Is.Null);
            Assert.That(first.Conflicts, Is.EqualTo(new[] { "Z", "a" }));
            Assert.That(Plan(panels).Conflicts, Is.EqualTo(first.Conflicts));
            Assert.That(panels, Is.EqualTo(original));
            Array.Reverse(panels);
            Assert.That(Plan(panels).Conflicts, Is.EqualTo(first.Conflicts));
        }

        [Test]
        public void RejectsInvalidIdsAndSelfLoop()
        {
            Assert.Throws<ArgumentNullException>(() => Plan(null));
            Assert.Throws<ArgumentException>(() => Plan(default(Panel)));
            Assert.Throws<ArgumentException>(() => Plan(new Panel(" ", "A", "B")));
            Assert.Throws<ArgumentException>(() => Plan(new Panel("1", null, "B")));
            Assert.Throws<ArgumentException>(() => Plan(new Panel("1", "A", " B")));
            Assert.Throws<ArgumentException>(() => Plan(new Panel("1", "A", "A")));
        }

        [Test]
        public void RejectsRepeatedDefinitions()
        {
            var p = new Panel("1", "A", "B");
            Assert.Throws<ArgumentException>(() => Plan(p, new Panel("1", "C", "D")));
            Assert.Throws<ArgumentException>(() => Plan(p, new Panel("2", "A", "B")));
            Assert.Throws<ArgumentException>(() => Plan(p, new Panel("2", "B", "A")));
        }

        [Test]
        public void UnknownCargoStopsBeforeCounting()
        {
            var missing = DetourFeet.Count(null, null);
            Assert.That(missing.Status, Is.EqualTo(Verdict.Unknown));
            Assert.That(missing.Operation, Is.Null);
            var unknown = DetourFeet.Count(new[] { new Panel("1", "A", "B") }, (Feature)9);
            Assert.That(unknown.Status, Is.EqualTo(Verdict.Unknown));
            Assert.That(unknown.Operation, Is.Null);
        }

        [Test]
        public void IncompatibleCargoHasNoOperation()
        {
            var result = DetourFeet.Count(new[] { new Panel("1", "A", "B") }, Feature.Refrigeration);
            Assert.That(result.Status, Is.EqualTo(Verdict.Incompatible));
            Assert.That(result.Operation, Is.Null);
        }
    }
}
