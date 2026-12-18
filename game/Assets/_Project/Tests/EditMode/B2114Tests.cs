using System;
using System.Collections.Generic;
using NUnit.Framework;
using static Game.Gameplay.DockTransferRepack;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE
    public class B2114Tests
    {
        static Dictionary<string, long> Limits() =>
            new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase) { ["X"] = 10, ["Y"] = 4 };

        [Test]
        public void GatesBeforeReadingInputs()
        {
            var unknown = Evaluate(null, null, null);
            var incompatible = Evaluate(F.None, null, null);
            Assert.AreEqual(V.Unknown, unknown.Status);
            Assert.AreEqual(V.Incompatible, incompatible.Status);
            Assert.IsNull(unknown.NewPallets);
            Assert.IsNull(incompatible.NewPallets);
            Assert.IsEmpty(unknown.Rows);
            Assert.IsEmpty(incompatible.Rows);
        }

        [Test]
        public void PoolsBeforeDivisionAndOrdersByOrdinalPair()
        {
            var input = new Carrier[]
            {
                new Carrier("a", "X", 1, true), new Carrier("A", "Y", 7, true),
                new Carrier("A", "X", 8, true), new Carrier("A", "X", 12, true),
                new Carrier("A", "Z", 50, false)
            };
            var limits = Limits();
            var plan = Evaluate(F.Pallets, input, limits);
            Assert.AreEqual(V.Compatible, plan.Status);
            Assert.AreEqual(5L, plan.NewPallets);
            Assert.AreEqual(3, plan.Rows.Count);
            CheckRow(plan.Rows[0], "A", "X", 2, 0);
            CheckRow(plan.Rows[1], "A", "Y", 1, 3);
            CheckRow(plan.Rows[2], "a", "X", 0, 1);
            Assert.AreEqual("a", input[0].Destination);
            Assert.AreEqual(2, limits.Count);
            Array.Reverse(input);
            CollectionAssert.AreEqual(plan.Rows, Evaluate(F.Pallets, input, limits).Rows);
        }

        static void CheckRow(Row row, string destination, string kind, long full, long partialCount)
        {
            Assert.AreEqual(destination, row.Destination);
            Assert.AreEqual(kind, row.Kind);
            Assert.AreEqual(full, row.FullPallets);
            Assert.AreEqual(partialCount, row.LastPartialCartons);
        }

        [Test]
        public void IntactAndEmptyNeedNoPallets()
        {
            var input = new[] { new Carrier("A", "Z", 1, false), new Carrier("A", "X", 0, true) };
            Assert.AreEqual(0L, Evaluate(F.Pallets, input, Limits()).NewPallets);
        }

        [TestCase("A", "Z")]
        [TestCase("A", "x")]
        [TestCase(" ", "X")]
        public void RejectsMissingKindCapacityOrBlankDestination(string destination, string kind)
        {
            var input = new[] { new Carrier(destination, kind, 1, true) };
            Assert.Throws<ArgumentException>(() => Evaluate(F.Pallets, input, Limits()));
        }

        [Test]
        public void RejectsInvalidData()
        {
            var limits = Limits();
            Assert.Throws<ArgumentNullException>(() => Evaluate(F.Pallets, null, limits));
            var input = new[] { new Carrier("A", "X", -1, true) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(F.Pallets, input, limits));
            limits["X"] = 0;
            input[0] = new Carrier("A", "X", 1, true);
            Assert.Throws<ArgumentException>(() => Evaluate(F.Pallets, input, limits));
        }

        [Test]
        public void ChecksBothCartonAndPalletSums()
        {
            var limits = Limits();
            limits["X"] = 1;
            var max = new Carrier("A", "X", long.MaxValue, true);
            Assert.AreEqual(long.MaxValue, Evaluate(F.Pallets, new[] { max }, limits).NewPallets);
            foreach (string destination in new[] { "A", "a" })
            {
                var input = new[] { max, new Carrier(destination, "X", 1, true) };
                Assert.Throws<OverflowException>(() => Evaluate(F.Pallets, input, limits));
            }
        }
    }
}
