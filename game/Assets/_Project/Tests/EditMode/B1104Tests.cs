using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B1104Tests
    {
        // WORKING_VALUE: synthetic distances, consumption and price.
        static ApproachVariance Trip(double? km) => ApproachVariance.Calculate(10, km, 20, 5m);

        [Test]
        public void OppositeDifferencesCancelWithoutHidingMissingDelivery()
        {
            var missing = Guid.NewGuid();
            var totals = new ApproachCostTotals(new Dictionary<Guid, ApproachVariance>
            {
                { Guid.NewGuid(), Trip(14) },
                { Guid.NewGuid(), Trip(6) },
                { missing, Trip(null) }
            });

            Assert.AreEqual(4m, totals.OverrunsPln);
            Assert.AreEqual(4m, totals.SavingsPln);
            Assert.AreEqual(0m, totals.BalancePln);
            CollectionAssert.AreEqual(new[] { missing }, totals.MissingDeliveryIds);
        }

        [Test]
        public void EmptyAndIncompleteMapsHaveUnknownBalance()
        {
            var trips = new Dictionary<Guid, ApproachVariance>();
            Assert.IsNull(new ApproachCostTotals(trips).BalancePln);
            trips.Add(Guid.NewGuid(), Trip(null));
            var totals = new ApproachCostTotals(trips);
            Assert.IsNull(totals.BalancePln);
            CollectionAssert.AreEquivalent(trips.Keys, totals.MissingDeliveryIds);
        }

        [Test]
        public void EqualCostsGiveKnownZeroAndOverrunsAccumulate()
        {
            var trips = new Dictionary<Guid, ApproachVariance> { { Guid.NewGuid(), Trip(10) } };
            Assert.AreEqual(0m, new ApproachCostTotals(trips).BalancePln);
            trips.Add(Guid.NewGuid(), Trip(14));
            Assert.AreEqual(4m, new ApproachCostTotals(trips).BalancePln);
            trips.Add(Guid.NewGuid(), Trip(12));
            Assert.AreEqual(6m, new ApproachCostTotals(trips).BalancePln);
        }

        [Test]
        public void SavingsReduceBalanceEvenWithIncompleteDelivery()
        {
            var totals = new ApproachCostTotals(new Dictionary<Guid, ApproachVariance>
            {
                { Guid.NewGuid(), Trip(6) },
                { Guid.NewGuid(), Trip(null) }
            });
            Assert.AreEqual(0m, totals.OverrunsPln);
            Assert.AreEqual(4m, totals.SavingsPln);
            Assert.AreEqual(-4m, totals.BalancePln);
        }
    }
}
