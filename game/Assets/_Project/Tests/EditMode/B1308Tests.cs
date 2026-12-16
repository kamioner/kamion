using System;
using System.Linq;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using Receipt = Game.Gameplay.FuelLedger.Receipt;

namespace Game.Tests.EditMode
{
    public sealed class B1308Tests
    {
        // WORKING_VALUE fixtures, without writing a company ledger.
        static Receipt Buy(int id, decimal litres, decimal price) => (Receipt)Activator.CreateInstance(
            typeof(Receipt), BindingFlags.Instance | BindingFlags.NonPublic, null,
            new object[] { new Guid(id, 0, 0, new byte[8]), Guid.NewGuid(), 0L, litres, price }, null);

        [Test]
        public void EmptyLedgerHasZeroDifference()
        {
            var result = FuelPriceVariance.Calculate(Array.Empty<Receipt>(), 5m);
            Assert.That(result.Rows, Is.Empty);
            Assert.That(result.TotalDifference, Is.EqualTo(0m));
        }

        [TestCase(5, 2)]
        [TestCase(6, 0)]
        public void ComparesHistoricalCostWithCurrentPrice(int price, int expected)
        {
            var purchase = Buy(1, 2m, 6m);
            var result = FuelPriceVariance.Calculate(new[] { purchase }, price);
            Assert.That(result.Rows.Single().Difference, Is.EqualTo((decimal)expected));
            Assert.That(result.TotalDifference, Is.EqualTo((decimal)expected));
            Assert.That(purchase.Cost, Is.EqualTo(12m));
        }

        [Test]
        public void KeepsTiedReceiptsInInputOrderAndSumsWithoutRounding()
        {
            var input = new[] { Buy(3, 2m, 6m), Buy(1, 1.25m, 4.99m), Buy(2, 1m, 5m) };
            var original = input.ToArray();
            var costs = input.Select(r => r.Cost).ToArray();

            var result = FuelPriceVariance.Calculate(input, 5m);

            Assert.That(input, Is.EqualTo(original));
            Assert.That(input.Select(r => r.Cost), Is.EqualTo(costs));
            Assert.That(result.Rows.Select(r => r.Receipt), Is.EqualTo(original));
            Assert.That(result.Rows.Select(r => r.Difference), Is.EqualTo(new[] { 2m, -0.0125m, 0m }));
            Assert.That(result.TotalDifference, Is.EqualTo(1.9875m));
        }
    }
}
