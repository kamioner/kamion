using System;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1206Tests
    {
        // WORKING_VALUE. The receipt constructor is internal to Game.Gameplay.
        static FuelLedger.Receipt Purchase(decimal litres) =>
            (FuelLedger.Receipt)Activator.CreateInstance(typeof(FuelLedger.Receipt),
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { Guid.NewGuid(), Guid.NewGuid(), 0L, litres, 2m }, null);

        [Test]
        public void ReturnsFirstCrossingInInputOrderEvenWithEqualTimes()
        {
            var receipts = new[] { Purchase(2), Purchase(3), Purchase(1), Purchase(4) };
            var result = RefuelBudgetLimit.FindFirstExcess(receipts, 10m);
            Assert.That(result.HasValue, Is.True);
            Assert.That(result.Value.ReceiptId, Is.EqualTo(receipts[2].ReceiptId));
            Assert.That(result.Value.ExcessPln, Is.EqualTo(2m));
        }

        [Test]
        public void NoAlarmAtLimitOrWithoutPurchases()
        {
            Assert.That(RefuelBudgetLimit.FindFirstExcess(new[] { Purchase(2), Purchase(3) }, 10m), Is.Null);
            Assert.That(RefuelBudgetLimit.FindFirstExcess(Array.Empty<FuelLedger.Receipt>(), 0m), Is.Null);
        }

        [Test]
        public void ZeroLimitReportsFirstGrosz()
        {
            var first = Purchase(0.005m);
            var result = RefuelBudgetLimit.FindFirstExcess(new[] { first }, 0m);
            Assert.That(result.Value.ReceiptId, Is.EqualTo(first.ReceiptId));
            Assert.That(result.Value.ExcessPln, Is.EqualTo(0.01m));
        }

        [Test]
        public void RejectsNegativeLimitEvenWithoutPurchases()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RefuelBudgetLimit.FindFirstExcess(Array.Empty<FuelLedger.Receipt>(), -0.01m));
        }
    }
}
