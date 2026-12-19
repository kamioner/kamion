using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.EventHireBatch;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic pallet queue, masses in grams, places in pieces.
    public sealed class B9105Tests
    {
        private const Feature Pallets = Feature.Pallets;
        private static readonly Pallet A = new Pallet("a", 100);
        private static readonly Pallet B = new Pallet("b", 250);
        private static readonly Pallet C = new Pallet("c", 50);

        private static void Check(Pallet[] queue, long massLimit, int placesLimit,
            int count, long massG, StopReason reason, string[] loadedIds)
        {
            var plan = Plan(Pallets, massLimit, placesLimit, queue);
            Assert.AreEqual(Verdict.Compatible, plan.Status);
            Assert.IsTrue(plan.Load.HasValue);
            Assert.AreEqual(count, plan.Load.Value.Count);
            Assert.AreEqual(massG, plan.Load.Value.MassG);
            Assert.AreEqual(reason, plan.Load.Value.Reason);
            Assert.AreEqual(massLimit, plan.Load.Value.MassLimitG);
            Assert.AreEqual(placesLimit, plan.Load.Value.PlacesLimit);
            CollectionAssert.AreEqual(loadedIds, plan.Load.Value.LoadedIds);
        }

        [Test]
        public void TypicalExactResultPreservesQueueOrderAndInputs()
        {
            var queue = new[] { new Pallet("z", 100), B, new Pallet("m", 50) };
            var original = (Pallet[])queue.Clone();
            Check(queue, 400, 3, 3, 400, StopReason.EndOfQueue, new[] { "z", "b", "m" });
            Assert.AreEqual(original, queue);
        }

        [Test]
        public void HeavyPalletIsNotSkippedForLighterOneBehind()
        {
            // "b" (250 g) exceeds the remaining 150 g; "c" (50 g) would fit but must not be loaded.
            Check(new[] { A, B, C }, 150, 10, 1, 100, StopReason.MassLimit, new[] { "a" });
        }

        [Test]
        public void PlacesLimitStopsBeforeMassLimit()
        {
            Check(new[] { A, B, C }, long.MaxValue, 2, 2, 350, StopReason.PlacesLimit, new[] { "a", "b" });
        }

        [Test]
        public void PalletExceedingBothLimitsReportsMassLimit()
        {
            Check(new[] { A, new Pallet("heavy", 500), C }, 150, 1, 1, 100, StopReason.MassLimit, new[] { "a" });
        }

        [Test]
        public void ExactMassLimitFitsAndOverflowIsMassStop()
        {
            Check(new[] { new Pallet("max", long.MaxValue), A }, long.MaxValue,
                2, 1, long.MaxValue, StopReason.MassLimit, new[] { "max" });
        }

        [Test]
        public void EmptyQueueAndZeroLimits()
        {
            Check(Array.Empty<Pallet>(), 0, 0, 0, 0, StopReason.EndOfQueue, Array.Empty<string>());
            Check(new[] { A }, 0, 5, 0, 0, StopReason.MassLimit, Array.Empty<string>());
            Check(new[] { A }, 100, 0, 0, 0, StopReason.PlacesLimit, Array.Empty<string>());
        }

        [Test]
        public void DeterministicRepeatDoesNotMutateInput()
        {
            var queue = new[] { C, A, B };
            var first = Plan(Pallets, 400, 10, queue);
            var second = Plan(Pallets, 400, 10, queue);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Load.Value.Count, second.Load.Value.Count);
            Assert.AreEqual(first.Load.Value.MassG, second.Load.Value.MassG);
            Assert.AreEqual(first.Load.Value.Reason, second.Load.Value.Reason);
            CollectionAssert.AreEqual(first.Load.Value.LoadedIds, second.Load.Value.LoadedIds);
            CollectionAssert.AreEqual(new[] { C, A, B }, queue);
        }

        [Test]
        public void InvalidDataThrowsEvenAfterStop()
        {
            var empty = Array.Empty<Pallet>();
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, 1, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, -1, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 1, -1, empty));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 1, 1, new[] { new Pallet(null, 1) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 1, 1, new[] { new Pallet(" ", 1) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 1, 1, new[] { new Pallet(" a", 1) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 1, 1, new[] { A, new Pallet("a", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 1, 1, new[] { new Pallet("a", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 1, 1, new[] { new Pallet("a", -5) }));
            // The suffix after the stop is still validated.
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 1, 10, new[] { new Pallet("a", 500), new Pallet("a", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 1, 10, new[] { new Pallet("a", 500), new Pallet("b", 0) }));
        }

        [Test]
        public void AllThreeVerdictsReturnNoResultAndFitRunsBeforeValidation()
        {
            var unknown = Plan(null, -1, -1, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsFalse(unknown.Load.HasValue);
            var unsupported = Plan((Feature)128, -1, -1, null);
            Assert.AreEqual(Verdict.Unknown, unsupported.Status);
            Assert.IsFalse(unsupported.Load.HasValue);
            var incompatible = Plan(Feature.Refrigeration, -1, -1, null);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Status);
            Assert.IsFalse(incompatible.Load.HasValue);
            var compatible = Plan(Pallets | Feature.Refrigeration, 100, 1, new[] { A });
            Assert.AreEqual(Verdict.Compatible, compatible.Status);
            Assert.IsTrue(compatible.Load.HasValue);
        }
    }
}
