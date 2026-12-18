using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LaneBallMix;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample masses in grams.
    public class B5702Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void NarrowRangeFirstAndLightestFitInOriginalOrder()
        {
            var people = new[] { new Reservation("wide", 3000, 6000),
                new Reservation("tight", 3000, 4000), new Reservation("last", 6000, 6000) };
            var balls = new[] { new Ball("heavy", 6000), new Ball("mid", 5000), new Ball("light", 4000) };
            var result = Assign(Pallets | CargoFit.Feature.Refrigeration, people, balls);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.Allocations.Count);
            Assert.AreEqual("mid", result.Allocations[0].BallId);
            Assert.AreEqual("light", result.Allocations[1].BallId);
            Assert.AreEqual("heavy", result.Allocations[2].BallId);
            CollectionAssert.AreEqual(result.Allocations, Assign(Pallets, people, balls).Allocations);
            Assert.AreEqual("wide", people[0].Id);
            Assert.AreEqual("heavy", balls[0].Id);
        }

        [Test]
        public void OrdinalTiesAndNoReuse()
        {
            var people = new[] { new Reservation("b", 1, 2), new Reservation("a", 1, 2),
                new Reservation("Z", 1, 2) };
            var rows = Assign(Pallets, people, new[] { new Ball("a", 1), new Ball("Z", 1) }).Allocations;
            Assert.AreEqual("b", rows[0].PersonId);
            Assert.IsNull(rows[0].BallId);
            Assert.AreEqual("a", rows[1].BallId);
            Assert.AreEqual("Z", rows[2].BallId);
        }

        [Test]
        public void OutsideRangeDoesNotConsumeBallAndMaximumDoesNotOverflow()
        {
            var people = new[] { new Reservation("miss", 2, 3), new Reservation("lower", 4, 5),
                new Reservation("max", int.MaxValue, int.MaxValue) };
            var rows = Assign(Pallets, people, new[] { new Ball("small", 1),
                new Ball("large", int.MaxValue), new Ball("middle", 4) }).Allocations;
            Assert.IsNull(rows[0].BallId);
            Assert.AreEqual("middle", rows[1].BallId);
            Assert.AreEqual("large", rows[2].BallId);
        }

        [Test]
        public void EmptyStockIsValid()
        {
            var rows = Assign(Pallets, new[] { new Reservation("p", 1, 2) }, Array.Empty<Ball>()).Allocations;
            Assert.AreEqual("p", rows[0].PersonId);
            Assert.IsNull(rows[0].BallId);
            Assert.IsEmpty(Assign(Pallets, Array.Empty<Reservation>(), Array.Empty<Ball>()).Allocations);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Assign(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Allocations);
            var blocked = Assign(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Allocations);
        }

        [Test]
        public void RejectsMissingAndDuplicateDefinitions()
        {
            var people = new[] { new Reservation("p", 1, 2) };
            var balls = new[] { new Ball("k", 2) };
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, null, balls));
            Assert.Throws<ArgumentNullException>(() => Assign(Pallets, people, null));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { new Reservation(null, 1, 2) }, balls));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { new Ball(" ", 1) }));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, new[] { people[0], people[0] }, balls));
            Assert.Throws<ArgumentException>(() => Assign(Pallets, people, new[] { balls[0], new Ball("k", 3) }));
        }

        [Test]
        public void RejectsInvalidMassAndBounds()
        {
            var balls = Array.Empty<Ball>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, new[] { new Reservation("p", 0, 1) }, balls));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, new[] { new Reservation("p", 2, 1) }, balls));
            Assert.Throws<ArgumentOutOfRangeException>(() => Assign(Pallets, Array.Empty<Reservation>(), new[] { new Ball("k", -1) }));
        }
    }
}
