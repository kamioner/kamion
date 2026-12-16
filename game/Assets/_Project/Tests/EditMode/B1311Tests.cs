using System;
using System.Reflection;
using Game.Gameplay;
using NUnit.Framework;
using Delivery = Game.Gameplay.DeliveryLedger.Delivery;

namespace Game.Tests.EditMode
{
    // All fixture amounts are WORKING_VALUE.
    public class B1311Tests
    {
        // The ledger constructor for individual rows is internal. Keep fixtures in memory.
        static Delivery Row(string route, decimal? amount) =>
            (Delivery)Activator.CreateInstance(typeof(Delivery),
                BindingFlags.Instance | BindingFlags.NonPublic, null,
                new object[] { Guid.NewGuid(), route, amount }, null);

        static void Check(decimal route, decimal company, decimal? share, params Delivery[] rows)
        {
            var before = (Delivery[])rows.Clone();
            var result = PayoutConcentration.Calculate(rows, "A");
            CollectionAssert.AreEqual(before, rows);
            Assert.AreEqual(route, result.RoutePayout);
            Assert.AreEqual(company, result.CompanyPayout);
            Assert.AreEqual(share, result.Share);
        }

        [Test] public void ThirtyPercent() =>
            Check(30m, 100m, 0.3m, Row("A", 30m), Row("B", 70m));

        [Test] public void Empty() => Check(0m, 0m, null);
        [Test] public void OpenOnly() => Check(0m, 0m, null, Row("A", null));
        [Test] public void ZeroPayment() => Check(0m, 0m, null, Row("A", 0m));
        [Test] public void OtherRouteOnly() => Check(0m, 70m, 0m, Row("B", 70m));

        [Test] public void SumsExactMatchesWithoutRounding() =>
            Check(1m, 3m, 1m / 3m, Row("A", null), Row("A", 0.15m),
                Row("a", 2m), Row("A", 0.85m));
    }
}
