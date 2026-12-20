using System;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.FlaxOilScale;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic measurements in grams.
    public class B6904Tests
    {
        const Feature Pallets = Feature.Pallets;

        [TestCase(1000, 0, 0, false)]
        [TestCase(990, 10, 10, false)]
        [TestCase(1010, 10, -10, false)]
        [TestCase(989, 10, 11, true)]
        [TestCase(1011, 10, -11, true)]
        [TestCase(999, 10, 1, false)]
        public void SignedDifference(int mass, int tolerance, int difference, bool exceeded)
        {
            var crates = new[] { new Crate("b", 30), new Crate("B", 20) };
            var trip = Weigh(Pallets | Feature.Refrigeration, 3050, 2000, crates, mass, tolerance);
            Assert.AreEqual(Verdict.Compatible, trip.Status);
            var reading = trip.Result.Value;
            Assert.AreEqual(1000L, reading.NetG);
            Assert.AreEqual((long)difference, reading.DifferenceG);
            Assert.AreEqual(exceeded, reading.ExceedsTolerance);
        }

        [Test]
        public void NoReadingWithoutPalletFit()
        {
            void CheckBlocked(Feature? features, Verdict expected)
            {
                var trip = Weigh(features, 2, 1, Array.Empty<Crate>(), 1, 0);
                Assert.AreEqual(expected, trip.Status);
                Assert.IsFalse(trip.Result.HasValue);
            }

            CheckBlocked(null, Verdict.Unknown);
            CheckBlocked((Feature)8, Verdict.Unknown);
            CheckBlocked(Feature.None, Verdict.Incompatible);
            CheckBlocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        [Test]
        public void Boundaries()
        {
            var zero = Weigh(Pallets, 5, 2, new[] { new Crate("a", 3) }, long.MaxValue, long.MaxValue).Result.Value;
            Assert.AreEqual(0L, zero.NetG);
            Assert.AreEqual(-long.MaxValue, zero.DifferenceG);
            Assert.IsFalse(zero.ExceedsTolerance);
            var full = Weigh(Pallets, long.MaxValue, 0, Array.Empty<Crate>(), 0, 0).Result.Value;
            Assert.AreEqual(long.MaxValue, full.DifferenceG);
            Assert.IsTrue(full.ExceedsTolerance);
        }

        [Test]
        public void InvalidMeasurements()
        {
            var empty = Array.Empty<Crate>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Weigh(Pallets, -1, 0, empty, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Weigh(Pallets, 1, -1, empty, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Weigh(Pallets, 1, 2, empty, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Weigh(Pallets, 1, 0, empty, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Weigh(Pallets, 1, 0, empty, 0, -1));
            Assert.Throws<ArgumentException>(() => Weigh(Pallets, 5, 2, new[] { new Crate("a", 4) }, 0, 0));
        }

        [Test]
        public void InvalidCrates()
        {
            void Run(params Crate[] crates) => Weigh(Pallets, long.MaxValue, 0, crates, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Run(null));
            Assert.Throws<ArgumentException>(() => Run(default(Crate)));
            Assert.Throws<ArgumentException>(() => Run(new Crate(" ", 1)));
            Assert.Throws<ArgumentException>(() => Run(new Crate("x", 1), new Crate("x", 2)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Run(new Crate("x", -1)));
            Assert.Throws<OverflowException>(() => Run(new Crate("x", long.MaxValue), new Crate("y", 1)));
        }

        [Test]
        public void RepeatPreservesInput()
        {
            var crates = new[] { new Crate("z", 1), new Crate("a", 2) };
            var copy = (Crate[])crates.Clone();
            var first = Weigh(Pallets, 10, 1, crates, 5, 0);
            Assert.AreEqual(first, Weigh(Pallets, 10, 1, crates, 5, 0));
            Assert.AreEqual(copy[0], crates[0]);
            Assert.AreEqual(copy[1], crates[1]);
        }
    }
}
