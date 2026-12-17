using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CrateReceiptReplay;

namespace Game.Tests.EditMode
{
    public class B1911Tests
    {
        // WORKING_VALUE
        private static Result Replay(Receipt[] data, long limit = 100)
        {
            return Evaluate(CargoFit.Feature.Pallets, data, 0, 10, limit,
                new Dictionary<string, long> { { "X", 20 }, { "Y", 30 } });
        }

        [Test]
        public void GatePrecedesCalculation()
        {
            Assert.AreEqual(CargoFit.Verdict.Unknown, Evaluate(null, null, 0, 10, 100, null).Status);
            var blocked = Evaluate(CargoFit.Feature.None, null, 0, 10, 100, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsEmpty(blocked.Totals);
            Assert.AreEqual(0, blocked.Grosze);
        }

        [Test]
        public void CopiesAndLateConflictAreIndependentOfOrder()
        {
            var rows = new[] { ("X", 1L), ("Y", 2L), ("X", 2L) };
            var first = new Receipt("A", "7", 0, rows);
            var copy = new Receipt("A", "7", 1, ("Y", 2), ("X", 3));
            var other = new Receipt("B", "7", 2, ("X", 4));
            var conflict = new Receipt("A", "7", 9, ("X", 4), ("Y", 1));
            var before = Replay(new[] { first, copy, other }, 9);
            Assert.AreEqual(CargoFit.Verdict.Compatible, before.Status);
            Assert.AreEqual(2, before.Accepted);
            Assert.IsEmpty(before.Conflicts);
            CollectionAssert.AreEqual(new[] { ("X", 7L), ("Y", 2L) }, before.Totals);
            Assert.AreEqual(200, before.Grosze);

            var data = new[] { first, copy, other, conflict };
            foreach (var order in new[] { data, new[] { conflict, other, copy, first } })
            {
                var after = Replay(order, 4);
                Assert.AreEqual(1, after.Accepted);
                CollectionAssert.AreEqual(new[] { ("A", "7") }, after.Conflicts);
                CollectionAssert.AreEqual(new[] { ("X", 4L) }, after.Totals);
                Assert.AreEqual(80, after.Grosze);
            }
            Assert.AreEqual(("Y", 2L), rows[1]);
            Assert.Throws<ArgumentOutOfRangeException>(() => Replay(data, 3));
        }

        [Test]
        public void WindowAndOrdinalIssuer()
        {
            var data = new[] {
                new Receipt("A", "7", 0, ("X", 1)),
                new Receipt("a", "7", 0, ("X", 1)),
                new Receipt("A", "7", 10, ("X", 3))
            };
            Assert.AreEqual(2, Replay(data).Accepted);
        }

        [Test]
        public void InvalidRowsAndOverflow()
        {
            Assert.Throws<ArgumentException>(() => Replay(new[] { new Receipt("A", "7", 0, ("X", 0)) }));
            Assert.Throws<ArgumentException>(() => Replay(new[] { new Receipt("A", "7", 0, ("x", 1)) }));
            Assert.Throws<OverflowException>(() => Replay(new[] {
                new Receipt("A", "7", 0, ("X", long.MaxValue), ("X", 1)) }));
            Assert.Throws<OverflowException>(() => Replay(new[] {
                new Receipt("A", "7", 0, ("X", long.MaxValue)) }, long.MaxValue));
        }
    }
}
