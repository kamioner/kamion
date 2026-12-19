using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailExpoRamp;

namespace Game.Tests.EditMode
{
    public class B8507Tests
    {
        // WORKING_VALUE fictional crate IDs and capacities.
        const CargoFit.Feature P = CargoFit.Feature.Pallets;

        [Test]
        public void BufferedTargetFreesTheOnlySlot()
        {
            var stacks = new[] { new[] { "A", "B" }, new[] { "C", "D" } };
            var result = Evaluate(P, stacks, new[] { "B", "A", "D", "C" }, 1);
            Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Operation.Value.Peak, Is.EqualTo(1));
            Assert.That(result.Operation.Value.FirstOverflowStep, Is.Null);
        }

        [Test]
        public void FirstOverflowPrecedesPeak()
        {
            var stacks = new[] { new[] { "A", "B", "C", "D" }, new[] { "E", "F" } };
            var order = new[] { "B", "F", "D", "A", "C", "E" };
            var result = Evaluate(P, stacks, order, 1).Operation.Value;
            Assert.That(result.FirstOverflowStep, Is.EqualTo(2));
            Assert.That(result.Peak, Is.EqualTo(3));
        }

        [Test]
        public void DirectAssemblyUsesNoSlots()
        {
            var stacks = new[] { new[] { "x", "X" } };
            var result = Evaluate(P | CargoFit.Feature.LooseBulk, stacks, stacks[0], 0);
            Assert.That(result.Operation.Value.Peak, Is.Zero);
            Assert.That(result.Operation.Value.FirstOverflowStep, Is.Null);
        }

        [Test]
        public void RepeatLeavesManifestIntact()
        {
            var stacks = new[] { new[] { "B", "A" } };
            var order = new[] { "A", "B" };
            var first = Evaluate(P, stacks, order, 0);
            Assert.That(first.Operation.Value.FirstOverflowStep, Is.EqualTo(1));
            Assert.That(Evaluate(P, stacks, order, 0), Is.EqualTo(first));
            Assert.That(stacks[0], Is.EqualTo(new[] { "B", "A" }));
            Assert.That(order, Is.EqualTo(new[] { "A", "B" }));
        }

        [Test]
        public void GatePrecedesManifestValidation()
        {
            var unknown = Evaluate(null, null, null, -1);
            var invalid = Evaluate((CargoFit.Feature)8, null, null, -1);
            var denied = Evaluate(CargoFit.Feature.Refrigeration, null, null, -1);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Operation, Is.Null);
            Assert.That(invalid.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(invalid.Operation, Is.Null);
            Assert.That(denied.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(denied.Operation, Is.Null);
        }

        [Test]
        public void InvalidManifestEvenAfterOverflow()
        {
            var stacks = new[] { new[] { "A", "B" } };
            var order = new[] { "B", "A" };
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(P, stacks, order, -1));
            Assert.Throws<ArgumentNullException>(() => Evaluate(P, null, order, 0));
            Assert.Throws<ArgumentNullException>(() => Evaluate(P, stacks, null, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(P, new string[][] { null }, order, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(P, new[] { new[] { "A" }, new[] { "A" } }, order, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(P, new[] { new[] { " ", "A" } }, order, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(P, stacks, new[] { "B", "B" }, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(P, stacks, new[] { "B", "Z" }, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(P, stacks, new[] { "B" }, 0));
            Assert.Throws<ArgumentException>(() => Evaluate(P, stacks, new[] { "B", "A", "Z" }, 0));
        }

        [Test]
        public void EmptyManifestAtMaximumCapacity()
        {
            var result = Evaluate(P, Array.Empty<string[]>(), Array.Empty<string>(), int.MaxValue);
            Assert.That(result.Operation.Value.Peak, Is.Zero);
            Assert.That(result.Operation.Value.FirstOverflowStep, Is.Null);
        }
    }
}
