using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStageBibRun;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic bib ranges.
    public class B8906Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Entry[] Empty = Array.Empty<Entry>();

        [Test]
        public void MergesAdjacentSegmentsAcrossChangesInCoverage()
        {
            var result = Compare(Pallets,
                new[] { new Entry("o", 5, 7), new Entry("p", 8, 10) },
                new[] { new Entry("A", 1, 5), new Entry("a", 3, 5), new Entry("b", 4, 6) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { new Interval(7, 10) }, result.Plan.Missing);
            CollectionAssert.AreEqual(new[] { new Interval(1, 4) }, result.Plan.Excess);
            CollectionAssert.AreEqual(new[] { new Interval(3, 5) }, result.Plan.Multiple);
        }

        [Test]
        public void SharedEndpointCountsTwice()
        {
            var plan = Compare(Pallets, new[] { new Entry("o", 1, 9) },
                new[] { new Entry("x", 1, 4), new Entry("y", 4, 9) }).Plan;
            Assert.IsEmpty(plan.Missing);
            Assert.IsEmpty(plan.Excess);
            CollectionAssert.AreEqual(new[] { new Interval(4, 4) }, plan.Multiple);
        }

        [Test]
        public void HandlesMaximumWithoutExpanding()
        {
            var plan = Compare(Pallets, new[] { new Entry("o", 1, int.MaxValue) }, Empty).Plan;
            CollectionAssert.AreEqual(new[] { new Interval(1, int.MaxValue) }, plan.Missing);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var x = new Entry("x", 1, 3);
            Assert.Throws<ArgumentNullException>(() => Compare(Pallets, null, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, Empty, new Entry[] { null }));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { x, new Entry("y", 3, 4) }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, Empty, new[] { x, x }));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, Empty, new[] { new Entry(" ", 1, 2) }));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, new[] { new Entry("a", 0, 1) }, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Pallets, Empty, new[] { new Entry("b", 2, 1) }));
        }

        [Test]
        public void ChecksTransportBeforeReadingRanges()
        {
            var unknown = Compare(null, null, null);
            var rejected = Compare(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Plan);
        }

        [Test]
        public void RepeatsWithoutReordering()
        {
            var late = new Entry("z", 8, 9);
            var early = new Entry("a", 1, 2);
            var crates = new[] { late, early };
            var first = Compare(Pallets, Empty, crates).Plan;
            var second = Compare(Pallets, Empty, crates).Plan;
            CollectionAssert.AreEqual(new[] { early.Numbers, late.Numbers }, first.Excess);
            CollectionAssert.AreEqual(first.Excess, second.Excess);
            CollectionAssert.AreEqual(new[] { late, early }, crates);
        }
    }
}
