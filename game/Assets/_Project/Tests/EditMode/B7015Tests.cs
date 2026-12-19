using System;
using Game.Gameplay;
using NUnit.Framework;
using D = Game.Gameplay.DetourDeposit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample amounts are in grosze.
    public class B7015Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MixedBatchBalancesInInputOrder()
        {
            var items = new[] {
                new D.Item("z", 100, null), new D.Item("A", 200, 0),
                new D.Item("a", 300, 75), new D.Item("b", 400, 450)
            };
            var first = D.Settle(Pallets | CargoFit.Feature.Refrigeration, items);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            var result = first.Result;
            Assert.AreEqual(4, result.Lines.Count);
            Assert.AreEqual(1000L, result.DepositGrosze);
            Assert.AreEqual(425L, result.RefundGrosze);
            Assert.AreEqual(475L, result.DeductionGrosze);
            Assert.AreEqual(100L, result.HeldGrosze);
            Assert.AreEqual(50L, result.ExcessGrosze);
            Assert.AreEqual(result.DepositGrosze, result.RefundGrosze + result.DeductionGrosze + result.HeldGrosze);
            var repeat = D.Settle(Pallets, items).Result;
            string[] ids = { "z", "A", "a", "b" };
            for (int i = 0; i < items.Length; i++)
            {
                var line = result.Lines[i];
                Assert.AreEqual(ids[i], items[i].Id);
                Assert.AreEqual(items[i], line.Source);
                Assert.AreEqual(line, repeat.Lines[i]);
                Assert.AreEqual(items[i].DepositGrosze, line.RefundGrosze + line.DeductionGrosze + line.HeldGrosze);
                Assert.AreEqual(items[i].ApprovedDamageGrosze ?? 0L, line.DeductionGrosze + line.ExcessGrosze);
            }
            items[0] = default;
            Assert.AreEqual("z", result.Lines[0].Source.Id);
        }

        [Test]
        public void DecisionBoundaries()
        {
            CheckLine(null, 0, 0, 100, 0);
            CheckLine(0, 100, 0, 0, 0);
            CheckLine(99, 1, 99, 0, 0);
            CheckLine(100, 0, 100, 0, 0);
            CheckLine(long.MaxValue, 0, 100, 0, long.MaxValue - 100);
        }

        private static void CheckLine(long? damage, long refund, long deduction, long held, long excess)
        {
            var line = D.Settle(Pallets, new[] { new D.Item("x", 100, damage) }).Result.Lines[0];
            Assert.AreEqual(refund, line.RefundGrosze);
            Assert.AreEqual(deduction, line.DeductionGrosze);
            Assert.AreEqual(held, line.HeldGrosze);
            Assert.AreEqual(excess, line.ExcessGrosze);
        }

        [Test]
        public void CargoGate()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            CheckBlocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var attempt = D.Settle(declared, new[] { new D.Item("x", 1, 0) });
            Assert.AreEqual(expected, attempt.Status);
            Assert.IsNull(attempt.Result);
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => D.Settle(Pallets, null));
            foreach (string id in new string[] { null, "", " ", " x", "x " })
                Assert.Throws<ArgumentException>(() => D.Settle(Pallets, new[] { new D.Item(id, 1, null) }));
            Assert.Throws<ArgumentException>(() => D.Settle(Pallets, new[] { new D.Item("x", 1, 0), new D.Item("x", 2, null) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => D.Settle(Pallets, new[] { new D.Item("x", 0, null) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => D.Settle(Pallets, new[] { new D.Item("x", -1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => D.Settle(Pallets, new[] { new D.Item("x", 1, -1) }));
        }

        [Test]
        public void CheckedTotals()
        {
            var max = new D.Item("x", long.MaxValue, 0);
            var loss = new D.Item("y", 1, long.MaxValue);
            Assert.AreEqual(long.MaxValue, D.Settle(Pallets, new[] { max }).Result.RefundGrosze);
            Assert.Throws<OverflowException>(() => D.Settle(Pallets, new[] { max, loss }));
            Assert.Throws<OverflowException>(() => D.Settle(Pallets, new[] { loss, new D.Item("z", 1, 3) }));
            Assert.AreEqual(0L, D.Settle(Pallets, Array.Empty<D.Item>()).Result.DepositGrosze);
        }
    }
}
