using System;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.ChillSensorSpread;

namespace Game.Tests.EditMode
{
    public class B1706Tests
    {
        const F Cold = F.Refrigeration;

        [Test]
        public void QualificationPrecedesValidation()
        {
            foreach (var rows in new[]
            {
                new[] { new Reading("A", -2) },
                new[] { new Reading("A", -2), new Reading("A", 3) },
                new[] { new Reading("B", 3), new Reading("A", -2) },
                new[] { new Reading("z", 4), new Reading("b", -2), new Reading("A", -2), new Reading("Z", 4) }
            })
            {
                var unknown = Evaluate(null, 10, 5, rows);
                var incompatible = Evaluate(F.None, 10, 5, rows);
                Assert.AreEqual(Status.Unknown, unknown.State);
                Assert.AreEqual(Status.Incompatible, incompatible.State);
                Assert.IsNull(unknown.Value);
                Assert.IsNull(incompatible.Value);
            }
            Assert.AreEqual(Status.Unknown, Evaluate((F)128, -1, -1, null).State);
        }

        [Test]
        public void RejectsInvalidAndIncompleteSnapshots()
        {
            var a = new Reading("A", -2);
            var pair = new[] { a, new Reading("B", 3) };
            Assert.AreEqual(Status.InsufficientSensors, Evaluate(Cold, 0, 0, Array.Empty<Reading>()).State);
            var single = Evaluate(Cold, 10, 5, new[] { a });
            Assert.AreEqual(Status.InsufficientSensors, single.State);
            Assert.IsNull(single.Value);
            var duplicate = Evaluate(Cold, 10, 5, new[] { a, new Reading("A", 3) });
            Assert.AreEqual(Status.InvalidInput, duplicate.State);
            Assert.IsNull(duplicate.Value);
            Assert.AreEqual(Status.InvalidInput, Evaluate(Cold, -1, 0, pair).State);
            Assert.AreEqual(Status.InvalidInput, Evaluate(Cold, 0, -1, pair).State);
            Assert.AreEqual(Status.InvalidInput, Evaluate(Cold, 0, 0, null).State);
            foreach (string id in new[] { null, " " })
                Assert.AreEqual(Status.InvalidInput, Evaluate(Cold, 0, 0, new[] { new Reading(id, 1) }).State);
        }

        [Test]
        public void ExactToleranceIsAllowed()
        {
            var rows = new[] { new Reading("B", 3), new Reading("A", -2) };
            var result = Evaluate(Cold, 10, 5, rows);
            Assert.AreEqual(Status.Measured, result.State);
            var m = result.Value.Value;
            Assert.AreEqual("A", m.Coldest.Id);
            Assert.AreEqual("B", m.Warmest.Id);
            Assert.AreEqual(5L, m.SpreadTenthsC);
            Assert.AreEqual(0L, m.ExcessTenthsC);
            Assert.IsFalse(m.ExceedsTolerance);
        }

        [Test]
        public void BothTiesUseOrdinalIdsWithoutReordering()
        {
            var rows = new[] { new Reading("z", 4), new Reading("b", -2), new Reading("A", -2), new Reading("Z", 4) };
            var copy = (Reading[])rows.Clone();
            var result = Evaluate(Cold, 10, 5, rows);
            CollectionAssert.AreEqual(copy, rows);
            Array.Reverse(copy);
            Assert.AreEqual(result, Evaluate(Cold, 10, 5, copy));
            var m = result.Value.Value;
            Assert.AreEqual("A", m.Coldest.Id);
            Assert.AreEqual("Z", m.Warmest.Id);
            Assert.AreEqual(6L, m.SpreadTenthsC);
            Assert.AreEqual(1L, m.ExcessTenthsC);
            Assert.IsTrue(m.ExceedsTolerance);
        }

        [Test]
        public void EqualReadingsAndFullIntegerRange()
        {
            var equal = Evaluate(Cold, 0, 0, new[] { new Reading("a", 0), new Reading("A", 0) }).Value.Value;
            Assert.AreEqual("A", equal.Coldest.Id);
            Assert.AreEqual("A", equal.Warmest.Id);
            Assert.IsFalse(equal.ExceedsTolerance);
            var pair = new[] { new Reading("a", int.MinValue), new Reading("A", int.MaxValue) };
            var wide = Evaluate(Cold, 0, int.MaxValue, pair).Value.Value;
            Assert.AreEqual(4294967295L, wide.SpreadTenthsC);
            Assert.AreEqual(2147483648L, wide.ExcessTenthsC);
        }
    }
}
