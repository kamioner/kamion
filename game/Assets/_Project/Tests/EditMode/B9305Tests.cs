using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RegattaOarRack;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional lengths in mm.
    public class B9305Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void LongestFirstUsesShortestFitAndKeepsSpareSlots()
        {
            var oars = new[] { new Item("S", 2500), new Item("X", 4000),
                new Item("M", 2800), new Item("L", 3200) };
            var slots = new[] { new Item("b", 3300), new Item("c", 3000),
                new Item("a", 3300), new Item("d", 2499) };
            var result = Assign(Pallets | CargoFit.Feature.Refrigeration, oars, slots);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { ("L", "a"), ("M", "c"), ("S", "b") }, result.Result.Assignments);
            Assert.AreEqual(new[] { "X" }, result.Result.Unassigned);
            Assert.IsFalse(result.Result.Complete);
        }

        [Test]
        public void EqualOarsCompeteForOneExactSlot()
        {
            var plan = Assign(Pallets, new[] { new Item("a", 3000), new Item("Z", 3000) },
                new[] { new Item("G", 3000) }).Result;
            Assert.AreEqual(new[] { ("Z", "G") }, plan.Assignments);
            Assert.AreEqual(new[] { "a" }, plan.Unassigned);
        }

        [Test]
        public void MissingOrUnsupportedDeclarationStopsBeforeValidation()
        {
            var missing = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, missing.Status);
            Assert.IsNull(missing.Result);
            var unknown = Assign((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void InvalidManifestIsRejected()
        {
            var empty = Array.Empty<Item>();
            var duplicate = new[] { new Item("A", 1), new Item("A", 2) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, duplicate, empty));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, empty, duplicate));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { default(Item) }, empty));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, empty, new[] { new Item(" ", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, new[] { new Item("A", 0) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, empty, new[] { new Item("G", int.MinValue) }));
        }

        [Test]
        public void NoSlotsReportsEveryOarInOrder()
        {
            var empty = Array.Empty<Item>();
            var plan = Assign(Pallets, new[] { new Item("S", 1), new Item("L", int.MaxValue) }, empty).Result;
            Assert.AreEqual(0, plan.Assignments.Count);
            Assert.AreEqual(new[] { "L", "S" }, plan.Unassigned);
            Assert.IsTrue(Assign(Pallets, empty, empty).Result.Complete);
        }

        [Test]
        public void RepeatableAcrossPermutationsWithoutChangingInput()
        {
            var oars = new[] { new Item("B", 1), new Item("A", int.MaxValue) };
            var slots = new[] { new Item("Z", int.MaxValue), new Item("a", int.MaxValue) };
            var originalOars = (Item[])oars.Clone();
            var originalSlots = (Item[])slots.Clone();
            var plan = Assign(Pallets, oars, slots).Result;
            Assert.AreEqual(originalOars, oars);
            Assert.AreEqual(originalSlots, slots);
            Assert.AreEqual(new[] { ("A", "Z"), ("B", "a") }, plan.Assignments);
            Assert.IsTrue(plan.Complete);
            Assert.AreEqual(plan.Assignments, Assign(Pallets, oars, slots).Result.Assignments);
            Array.Reverse(oars);
            Array.Reverse(slots);
            Assert.AreEqual(plan.Assignments, Assign(Pallets, oars, slots).Result.Assignments);
        }
    }
}
