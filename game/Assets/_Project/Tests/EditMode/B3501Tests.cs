using System;
using Game.Gameplay;
using static Game.Gameplay.QuarrySieveYield;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B3501Tests
    {
        // WORKING_VALUE
        const CargoFit.Feature bulk = CargoFit.Feature.LooseBulk;
        readonly (string, decimal, long)[] sample =
        {
            ("D", 8m, 7), ("A", 1.99m, 3), ("C", 7.99m, 6), ("B", 2m, 4), ("E", 9m, 5)
        };

        [Test]
        public void Boundaries()
        {
            Assert.AreEqual((Outcome.Covered, 10L, 3L, 12L, 0L),
                Calculate(bulk, 2, 8, 10, sample));
        }

        [Test]
        public void Surplus()
        {
            Assert.AreEqual((Outcome.Covered, 10L, 3L, 12L, 0L),
                Calculate(bulk, 2, 8, 9, sample));
        }

        [Test]
        public void Shortfall()
        {
            Assert.AreEqual((Outcome.Insufficient, 10L, 3L, 12L, 4L),
                Calculate(bulk, 2, 8, 14, sample));
        }

        [Test]
        public void Empty()
        {
            Assert.AreEqual((Outcome.Insufficient, 0L, 0L, 0L, 4L),
                Calculate(bulk, 2, 8, 4, Array.Empty<(string, decimal, long)>()));
        }

        [Test]
        public void MissingDeclaration()
        {
            Assert.AreEqual((Outcome.Unknown, 0L, 0L, 0L, 0L),
                Calculate(null, 2, 8, 10, null));
        }

        [Test]
        public void NoBulk()
        {
            Assert.AreEqual((Outcome.Incompatible, 0L, 0L, 0L, 0L),
                Calculate(CargoFit.Feature.None, 2, 8, 10, null));
        }

        [Test]
        public void MissingSample()
        {
            Assert.AreEqual((Outcome.InvalidInput, 0L, 0L, 0L, 0L),
                Calculate(bulk, 2, 8, 10, null));
        }

        [Test]
        public void EmptyRange()
        {
            Assert.AreEqual((Outcome.InvalidInput, 0L, 0L, 0L, 0L),
                Calculate(bulk, 2, 2, 10, sample));
        }

        [Test]
        public void Reversed()
        {
            Assert.AreEqual((Outcome.InvalidInput, 0L, 0L, 0L, 0L),
                Calculate(bulk, 8, 2, 10, sample));
        }

        [Test]
        public void NegativeLower()
        {
            Assert.AreEqual((Outcome.InvalidInput, 0L, 0L, 0L, 0L),
                Calculate(bulk, -1, 8, 10, sample));
        }

        [Test]
        public void NegativeTarget()
        {
            Assert.AreEqual((Outcome.InvalidInput, 0L, 0L, 0L, 0L),
                Calculate(bulk, 2, 8, -1, sample));
        }

        [Test]
        public void BlankId()
        {
            Assert.AreEqual((Outcome.InvalidInput, 0L, 0L, 0L, 0L),
                Calculate(bulk, 2, 8, 10, new[] { (" ", 2m, 1L) }));
        }

        [Test]
        public void NegativeDiameter()
        {
            Assert.AreEqual((Outcome.InvalidInput, 0L, 0L, 0L, 0L),
                Calculate(bulk, 2, 8, 10, new[] { ("A", -1m, 1L) }));
        }

        [Test]
        public void NegativeMass()
        {
            Assert.AreEqual((Outcome.InvalidInput, 0L, 0L, 0L, 0L),
                Calculate(bulk, 2, 8, 10, new[] { ("A", 2m, -1L) }));
        }

        [Test]
        public void Overflow()
        {
            Assert.AreEqual((Outcome.InvalidInput, 0L, 0L, 0L, 0L),
                Calculate(bulk, 2, 8, 10, new[] { ("A", 2m, long.MaxValue), ("B", 8m, 1L) }));
        }

        [Test]
        public void MaxMass()
        {
            Assert.AreEqual((Outcome.Covered, long.MaxValue, 0L, 0L, 0L),
                Calculate(bulk, 2, 8, 0, new[] { ("A", 2m, long.MaxValue) }));
        }

        [Test]
        public void PreservesSample()
        {
            var copy = sample.Clone();
            Calculate(bulk, 2, 8, 10, sample);
            Assert.AreEqual(copy, sample);
        }
    }
}
