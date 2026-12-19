using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BookRelayLiftTrips;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic masses in grams and cart slots.
    public sealed class B7406Tests
    {
        [Test]
        public void MaximalFifoGroupsAreRepeatableAndIndependentOfInput()
        {
            var queue = new[] { new Cart("z", 40), new Cart("A", 40), new Cart("a", 41), new Cart("b", 39) };
            var first = Plan(Feature.Pallets | Feature.Refrigeration, queue, 100, 2, 20);
            var second = Plan(Feature.Pallets, queue, 100, 2, 20);
            Assert.That(first.Status, Is.EqualTo(Verdict.Compatible));
            Assert.That(first.Blocked, Is.Null);
            Assert.That(queue.Select(c => c.Id), Is.EqualTo(new[] { "z", "A", "a", "b" }));
            Assert.That(second.Trips, Is.EqualTo(first.Trips));
            queue[0] = default;
            Assert.That(first.Trips.Count, Is.EqualTo(2));
            Assert.That(first.Trips[0].Select(c => c.Id), Is.EqualTo(new[] { "z", "A" }));
            Assert.That(first.Trips[1].Select(c => c.Id), Is.EqualTo(new[] { "a", "b" }));
        }

        [Test]
        public void SlotsAloneSplitWithSpareCapacity()
        {
            var queue = new[] { new Cart("x", 1), new Cart("y", 1), new Cart("z", 1) };
            var result = Plan(Feature.Pallets, queue, 100, 2, 20);
            Assert.That(result.Trips.Select(t => t.Count), Is.EqualTo(new[] { 2, 1 }));
        }

        [Test]
        public void OneGramOverSplitsWithoutSkippingTheNextCart()
        {
            var queue = new[] { new Cart("x", 40), new Cart("y", 41), new Cart("z", 39) };
            var result = Plan(Feature.Pallets, queue, 100, 3, 20);
            Assert.That(result.Trips.Select(t => t.Count), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(result.Trips.SelectMany(t => t), Is.EqualTo(queue));
        }

        [Test]
        public void FirstImpossibleCartCancelsEarlierGroups()
        {
            var queue = new[] { new Cart("x", 80), new Cart("z", 81), new Cart("a", 90) };
            var result = Plan(Feature.Pallets, queue, 100, 1, 20);
            Assert.That(result.Status, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Blocked, Is.EqualTo(queue[1]));
            Assert.That(result.Trips, Is.Null);
        }

        [Test]
        public void ExtremeMassesDoNotWrap()
        {
            var queue = new[] { new Cart("x", long.MaxValue - 1), new Cart("y", 1) };
            Assert.That(Plan(Feature.Pallets, queue, long.MaxValue, int.MaxValue, 1).Trips.Count, Is.EqualTo(2));
            Assert.That(Plan(Feature.Pallets, queue, 1, 1, long.MaxValue).Blocked, Is.EqualTo(queue[0]));
        }

        [Test]
        public void EmptyQueueNeedsNoTrips()
        {
            var result = Plan(Feature.Pallets, Array.Empty<Cart>(), 100, 1, 20);
            Assert.That(result.Trips, Is.Empty);
            Assert.That(result.Blocked, Is.Null);
        }

        [Test]
        public void CargoGatePrecedesPlanning()
        {
            CheckGate(null, Verdict.Unknown);
            CheckGate((Feature)9, Verdict.Unknown);
            CheckGate(Feature.None, Verdict.Incompatible);
            CheckGate(Feature.Refrigeration, Verdict.Incompatible);
        }

        private static void CheckGate(Feature? declared, Verdict expected)
        {
            var result = Plan(declared, null, 0, 0, 0);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Trips, Is.Null);
            Assert.That(result.Blocked, Is.Null);
        }

        [Test]
        public void InvalidLimitsAndMissingQueueThrow()
        {
            var queue = Array.Empty<Cart>();
            Assert.Throws<ArgumentNullException>(() => Plan(Feature.Pallets, null, 100, 1, 20));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Feature.Pallets, queue, 0, 1, 20));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Feature.Pallets, queue, 100, 0, 20));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Feature.Pallets, queue, 100, 1, 0));
        }

        [Test]
        public void InvalidCartDataTakesPriorityOverInfeasibility()
        {
            foreach (var id in new[] { null, "", " ", " x", "x" })
            {
                var queue = new[] { new Cart("x", 81), new Cart(id, 1) };
                Assert.Throws<ArgumentException>(() => Plan(Feature.Pallets, queue, 100, 1, 20));
            }
            foreach (long mass in new[] { 0L, long.MinValue })
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    Plan(Feature.Pallets, new[] { new Cart("x", mass) }, 100, 1, 20));
        }
    }
}
