using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PetanqueLaneRelease;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fikcyjne ilości i minuty turnieju.
    public class B10410Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string, string, long)[] Needs = { ("A", "bule", 3L), ("A", "tasma", 2L) };

        [Test]
        public void PartialReceiptsKeepFirstMinuteAndOrdinalShortages()
        {
            var needs = new[] { ("a", "tasma", 2L), ("a", "Bule", 3L), ("A", "Bule", 3L), ("a", "grabie", 1L) };
            var result = Evaluate(Pallets, needs, new[] {
                new Delivery("Z", 1439, ("A", "Bule", 2), ("a", "grabie", 1)),
                new Delivery("B", 1441, ("A", "Bule", 2), ("a", "Bule", 2)),
                new Delivery("A", 1450, ("A", "Bule", 1))
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(2, result.Lanes.Count);
            Assert.AreEqual("A", result.Lanes[0].Lane);
            Assert.AreEqual(1441L, result.Lanes[0].ReadyMinute);
            Assert.IsEmpty(result.Lanes[0].Missing);
            Assert.AreEqual("a", result.Lanes[1].Lane);
            Assert.IsNull(result.Lanes[1].ReadyMinute);
            CollectionAssert.AreEqual(new[] { "Bule", "tasma" }, result.Lanes[1].Missing);
        }

        [Test]
        public void LastDeliveryCompletesBothCategories()
        {
            var first = new Delivery("Z", 3, ("A", "bule", 2), ("A", "tasma", 1));
            var before = Evaluate(Pallets, Needs, new[] { first }).Lanes[0];
            Assert.IsNull(before.ReadyMinute);
            CollectionAssert.AreEqual(new[] { "bule", "tasma" }, before.Missing);
            var last = new Delivery("A", 7, ("A", "tasma", 1), ("A", "bule", 1));
            var after = Evaluate(Pallets, Needs, new[] { first, last }).Lanes[0];
            Assert.AreEqual(7L, after.ReadyMinute);
            Assert.IsEmpty(after.Missing);
        }

        [Test]
        public void RepeatAtMinuteZeroPreservesInput()
        {
            var lines = new[] { ("A", "tasma", 2L), ("A", "bule", 1L) };
            var events = new[] { new Delivery("Z", 0, lines), new Delivery("A", 0, ("A", "bule", 2)) };
            var first = Evaluate(Pallets, Needs, events).Lanes[0];
            var second = Evaluate(Pallets, Needs, events).Lanes[0];
            Assert.AreEqual(0L, first.ReadyMinute);
            Assert.AreEqual(first.ReadyMinute, second.ReadyMinute);
            CollectionAssert.AreEqual(first.Missing, second.Missing);
            Assert.AreEqual("Z", events[0].Id);
            Assert.AreEqual(("A", "tasma", 2L), lines[0]);
            Assert.AreEqual(("A", "bule", 3L), Needs[0]);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Evaluate(null, null, null);
            var denied = Evaluate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Lanes);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, denied.Verdict);
            Assert.IsNull(denied.Lanes);
        }

        [Test]
        public void InvalidRequirementsAndEventsAreRejected()
        {
            var empty = Array.Empty<Delivery>();
            var valid = new Delivery("D", 1, ("A", "bule", 1));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { Needs[0], Needs[0] }, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { (" ", "x", 1L) }, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { ("A", "", 1L) }, empty));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, new[] { ("A", "x", -1L) }, empty));
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, Needs, null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Needs, new[] { valid, valid }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Needs, new[] { default(Delivery) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Needs, new[] { new Delivery("E", 0) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Needs, new[] { new Delivery("E", -1, ("A", "bule", 1)) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Needs, new[] { valid, new Delivery("E", 0, ("A", "bule", 1)) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Needs, new[] { new Delivery("E", 0, ("a", "bule", 1)) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Needs, new[] { new Delivery("E", 0, ("A", "inne", 1)) }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, Needs, new[] { new Delivery("E", 0, ("A", "bule", 0)) }));
        }

        [Test]
        public void SurplusAfterOpeningStillChecksOverflow()
        {
            var full = new Delivery("F", 0, ("A", "bule", long.MaxValue), ("A", "tasma", 2));
            var extra = new Delivery("E", 1, ("A", "bule", 1));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, Needs, new[] { full, extra }));
        }
    }
}
