using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FossilTourLift;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses in grams and slot counts.
    public class B6106Tests
    {
        [Test]
        public void PreservesQueueAndResetsCartAllowanceEveryTrip()
        {
            var queue = new[] { new Pallet("z", 6), new Pallet("A", 3),
                new Pallet("a", 5), new Pallet("b", 1), new Pallet("c", 1), new Pallet("d", 1) };
            var original = (Pallet[])queue.Clone();
            for (int run = 0; run < 2; run++)
            {
                var response = Schedule(Feature.Pallets | Feature.Refrigeration, 10, 2, 2, queue);
                Assert.That(response.Status, Is.EqualTo(Verdict.Compatible));
                var plan = response.Result;
                Assert.That(plan.FirstImpossible, Is.Null);
                Assert.That(plan.Trips.Count, Is.EqualTo(4));
                Assert.That(plan.Trips[0], Is.EqualTo(new[] { original[0] }));
                Assert.That(plan.Trips[1], Is.EqualTo(new[] { original[1], original[2] }));
                Assert.That(plan.Trips[2], Is.EqualTo(new[] { original[3], original[4] }));
                Assert.That(plan.Trips[3], Is.EqualTo(new[] { original[5] }));
                Assert.That(queue, Is.EqualTo(original));
            }
        }

        [Test]
        public void EmptyQueueHasNoTrips()
        {
            var plan = Schedule(Feature.Pallets, 10, 2, 1, Array.Empty<Pallet>()).Result;
            Assert.That(plan.Trips, Is.Empty);
            Assert.That(plan.FirstImpossible, Is.Null);
        }

        [Test]
        public void StopsAtFirstImpossibleEvenWhenLaterPalletFits()
        {
            var q = new[] { new Pallet("Z", 8), new Pallet("Y", 9),
                new Pallet("B", 1), new Pallet("A", 12) };
            var plan = Schedule(Feature.Pallets, 10, 2, 3, q).Result;
            Assert.That(plan.Trips.Count, Is.EqualTo(1));
            Assert.That(plan.Trips[0], Is.EqualTo(new[] { q[0] }));
            Assert.That(plan.FirstImpossible, Is.EqualTo(q[1]));
        }

        [TestCase(10)]
        [TestCase(long.MaxValue)]
        public void CartLeavesNoPayload(long cartG)
        {
            var q = new[] { new Pallet("p", 1) };
            var plan = Schedule(Feature.Pallets, 10, cartG, 1, q).Result;
            Assert.That(plan.Trips, Is.Empty);
            Assert.That(plan.FirstImpossible, Is.EqualTo(q[0]));
        }

        [Test]
        public void SplitsBeforeMassSumWouldOverflow()
        {
            var q = new[] { new Pallet("x", long.MaxValue), new Pallet("y", 1) };
            var plan = Schedule(Feature.Pallets, long.MaxValue, 0, int.MaxValue, q).Result;
            Assert.That(plan.Trips.Count, Is.EqualTo(2));
            Assert.That(plan.FirstImpossible, Is.Null);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void GatePrecedesOperation(Feature? declared, Verdict expected)
        {
            var response = Schedule(declared, 0, 0, 0, null);
            Assert.That(response.Status, Is.EqualTo(expected));
            Assert.That(response.Result, Is.Null);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("x")]
        public void RejectsBadIdsEvenAfterBlock(string id)
        {
            var q = new[] { new Pallet("x", 11), new Pallet(id, 1) };
            Assert.Throws<ArgumentException>(() => Schedule(Feature.Pallets, 10, 0, 1, q));
        }

        [Test]
        public void RejectsMissingQueue()
        {
            Assert.Throws<ArgumentNullException>(() => Schedule(Feature.Pallets, 1, 0, 1, null));
        }

        [TestCase(0, 0, 1, 1)]
        [TestCase(1, -1, 1, 1)]
        [TestCase(1, 0, 0, 1)]
        [TestCase(1, 0, 1, 0)]
        [TestCase(1, 0, 1, -1)]
        public void RejectsInvalidRanges(long capacity, long cart, int slots, long mass)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Schedule(Feature.Pallets, capacity, cart, slots, new[] { new Pallet("p", mass) }));
        }
    }
}
