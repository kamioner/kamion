using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.WindowRackAccess;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic window IDs, sites and shared capacity.
    public class B4606Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Window[] Empty = Array.Empty<Window>();

        [TestCase(1, Outcome.InsufficientSpace)]
        [TestCase(2, Outcome.Ready)]
        [TestCase(3, Outcome.Ready)]
        public void BothSidesKeepTheirBlockers(int slots, Outcome expected)
        {
            var left = new[] { new Window("1", "A"), new Window("z", "B"),
                new Window("2", "A"), new Window("tail", "B") };
            var right = new[] { new Window("a", "C"), new Window("3", "A") };
            var before = (Window[])left.Clone();
            var rightBefore = (Window[])right.Clone();
            var result = Evaluate(Pallets, "A", left, right, slots);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Access.LeftPrefix, Is.EqualTo(new[] { "1", "z", "2" }));
            Assert.That(result.Access.RightPrefix, Is.EqualTo(new[] { "a", "3" }));
            Assert.That(result.Access.SetAsideIds, Is.EqualTo(new[] { "z", "a" }));
            Assert.That(result.Access.RequiredSlots, Is.EqualTo(2));
            Assert.That(left, Is.EqualTo(before));
            Assert.That(right, Is.EqualTo(rightBefore));
        }

        [Test]
        public void ExposedRightOnlyNeedsNoSlots()
        {
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, "A",
                new[] { new Window("w", "a") }, new[] { new Window("W", "A") }, 0);
            Assert.That(result.Status, Is.EqualTo(Outcome.Ready));
            Assert.That(result.Access.LeftPrefix, Is.Empty);
            Assert.That(result.Access.RightPrefix, Is.EqualTo(new[] { "W" }));
            Assert.That(result.Access.SetAsideIds, Is.Empty);
        }

        [Test]
        public void AbsentSiteIsNotInvalid()
        {
            var result = Evaluate(Pallets, "A", new[] { new Window("w", "B") }, Empty, int.MaxValue);
            Assert.That(result.Status, Is.EqualTo(Outcome.SiteAbsent));
            Assert.That(result.Access, Is.Null);
            Assert.That(Evaluate(Pallets, "A", Empty, Empty, 0).Status, Is.EqualTo(Outcome.SiteAbsent));
        }

        [Test]
        public void MissingOrUnsupportedDeclarationSkipsPlanning()
        {
            var unknown = Evaluate(null, null, null, null, -1);
            Assert.That(unknown.Fit, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Status, Is.EqualTo(Outcome.NotEvaluated));
            Assert.That(unknown.Access, Is.Null);
            var incompatible = Evaluate(CargoFit.Feature.None, "A", new[] { new Window("w", "A") }, Empty, 0);
            Assert.That(incompatible.Fit, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(incompatible.Status, Is.EqualTo(Outcome.NotEvaluated));
            Assert.That(incompatible.Access, Is.Null);
            Assert.That(Evaluate((CargoFit.Feature)128, "A", Empty, Empty, 0).Fit,
                Is.EqualTo(CargoFit.Verdict.Unknown));
        }

        [Test]
        public void InvalidIncludingUntouchedTail()
        {
            var w = new Window("w", "A");
            Assert.That(Evaluate(Pallets, " ", Empty, Empty, 0).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Pallets, "A", null, Empty, 0).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Pallets, "A", Empty, null, 0).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Pallets, "A", Empty, Empty, -1).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Pallets, "A", new[] { w, w }, Empty, 0).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Pallets, "A", new[] { w }, new[] { new Window("w", "B") }, 0).Status,
                Is.EqualTo(Outcome.InvalidData));
            Assert.That(Evaluate(Pallets, "A", Empty, new[] { new Window("", "A") }, 0).Status,
                Is.EqualTo(Outcome.InvalidData));
            var invalid = Evaluate(Pallets, "A", new[] { w, new Window("x", null) }, Empty, 0);
            Assert.That(invalid.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(invalid.Access, Is.Null);
        }

        [Test]
        public void RejectsCombinedCountOverflowBeforeIndexing()
        {
            var result = Evaluate(Pallets, "A", new HugeStack(), new[] { new Window("1", "A") }, 0);
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(result.Access, Is.Null);
        }

        private sealed class HugeStack : IReadOnlyList<Window>
        {
            public int Count => int.MaxValue;
            public Window this[int index] => throw new InvalidOperationException();
            public IEnumerator<Window> GetEnumerator() => throw new InvalidOperationException();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
