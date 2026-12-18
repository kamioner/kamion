using System;
using Game.Gameplay;
using NUnit.Framework;
using Pipe = Game.Gameplay.PipeCradleSlots.Pipe;
using Slot = Game.Gameplay.PipeCradleSlots.Slot;
using static Game.Gameplay.PipeCradleSlots;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic diameters in mm.
    public sealed class B5403Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SmallestFitExcludesDamageAndPreservesLargerSpare()
        {
            var course = Assign(Pallets | CargoFit.Feature.Refrigeration,
                new[] { new Pipe("small", 20), new Pipe("large", 50) },
                new[] { new Slot("spare", 90), new Slot("broken", 50, true),
                        new Slot("exact", 20), new Slot("wide", 51) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, course.Verdict);
            Assert.IsTrue(course.Result.Complete);
            Assert.AreEqual(2, course.Result.SlotByPipe.Count);
            Assert.AreEqual("wide", course.Result.SlotByPipe["large"]);
            Assert.AreEqual("exact", course.Result.SlotByPipe["small"]);
        }

        [Test]
        public void LargestFirstAndOrdinalTiesWithShortage()
        {
            var plan = Assign(Pallets,
                new[] { new Pipe("tiny", 1), new Pipe("a", 9), new Pipe("Z", 9),
                        new Pipe("A", 9), new Pipe("huge", 11), new Pipe("b", 9) },
                new[] { new Slot("a", 10), new Slot("Z", 10), new Slot("x", 11, true) }).Result;
            Assert.IsFalse(plan.Complete);
            Assert.AreEqual(2, plan.SlotByPipe.Count);
            Assert.AreEqual("Z", plan.SlotByPipe["A"]);
            Assert.AreEqual("a", plan.SlotByPipe["Z"]);
            CollectionAssert.AreEqual(new[] { "huge", "a", "b", "tiny" }, plan.Unassigned);
        }

        [Test]
        public void EmptyAndExtremeDiameters()
        {
            Assert.IsTrue(Assign(Pallets, Array.Empty<Pipe>(), Array.Empty<Slot>()).Result.Complete);
            var pipes = new[] { new Pipe("max", int.MaxValue), new Pipe("min", 1) };
            var plan = Assign(Pallets, pipes, new[] { new Slot("only", int.MaxValue - 1) }).Result;
            CollectionAssert.AreEqual(new[] { "max" }, plan.Unassigned);
            Assert.AreEqual("only", plan.SlotByPipe["min"]);
            Assert.AreEqual(2, Assign(Pallets, pipes, Array.Empty<Slot>()).Result.Unassigned.Count);
            Assert.AreEqual("full", Assign(Pallets, pipes,
                new[] { new Slot("full", int.MaxValue) }).Result.SlotByPipe["max"]);
        }

        [Test]
        public void GatePrecedesInputValidation()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            var invalid = Assign((CargoFit.Feature)9, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Verdict);
            Assert.IsNull(invalid.Result);
            var blocked = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectsInvalidDefinitionsEvenForUnusedSlots()
        {
            var pipes = Array.Empty<Pipe>();
            var slots = Array.Empty<Slot>();
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, slots));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, pipes, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { default(Pipe) }, slots));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, pipes, new[] { new Slot(" ", 1) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Pipe(" p", 1) }, slots));
            Assert.Throws<ArgumentException>(() => Assign(Pallets,
                new[] { new Pipe("p", 1), new Pipe("p", 2) }, slots));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, pipes,
                new[] { new Slot("s", 1), new Slot("s", 2, true) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets,
                new[] { new Pipe("p", 0) }, slots));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, pipes,
                new[] { new Slot("s", int.MinValue, true) }));
        }

        [Test]
        public void RepeatAndReverseWithoutMutatingInputs()
        {
            var pipes = new[] { new Pipe("b", 2), new Pipe("a", 3) };
            var slots = new[] { new Slot("x", 3), new Slot("y", 4) };
            var first = Assign(Pallets, pipes, slots).Result;
            var repeat = Assign(Pallets, pipes, slots).Result;
            Assert.AreEqual("b", pipes[0].Id);
            Assert.AreEqual("x", slots[0].Id);
            Array.Reverse(pipes);
            Array.Reverse(slots);
            var reversed = Assign(Pallets, pipes, slots).Result;
            foreach (var plan in new[] { first, repeat, reversed })
            {
                Assert.AreEqual("x", plan.SlotByPipe["a"]);
                Assert.AreEqual("y", plan.SlotByPipe["b"]);
            }
        }
    }
}
