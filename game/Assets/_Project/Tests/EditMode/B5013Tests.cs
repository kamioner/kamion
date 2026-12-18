using System;
using NUnit.Framework;
using Game.Gameplay;
using R = Game.Gameplay.RinkExchange;

namespace Game.Tests.EditMode
{
    // All scenario identifiers are WORKING_VALUE.
    public class B5013Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly R.Request[] Empty = Array.Empty<R.Request>();
        static readonly R.Spare[] None = Array.Empty<R.Spare>();

        [Test]
        public void PicksLowestServiceableIdOnceInReportOrder()
        {
            var z = new R.Request("Z", "A");
            var a = new R.Request("A", "A");
            var b = new R.Request("B", "a");
            var result = R.Evaluate(Pallets | CargoFit.Feature.Refrigeration,
                new[] { z, z, b, a, z }, new[] {
                    new R.Spare("2", "A", true), new R.Spare("0", "A", false),
                    new R.Spare("1", "a", true), new R.Spare("10", "A", true)
                });
            Assert.AreEqual(R.Status.Complete, result.Status);
            Assert.AreEqual(3, result.Plan.Pickups.Count);
            Assert.AreEqual((z, "10"), result.Plan.Pickups[0]);
            Assert.AreEqual((b, "1"), result.Plan.Pickups[1]);
            Assert.AreEqual((a, "2"), result.Plan.Pickups[2]);
            Assert.AreEqual(0, result.Plan.Unfulfilled.Count);
        }

        [Test]
        public void ShortageKeepsOnlyActualPickupsAndUniqueMisses()
        {
            var first = new R.Request("Z", "A");
            var second = new R.Request("Y", "A");
            var third = new R.Request("A", "B");
            var result = R.Evaluate(Pallets, new[] { first, second, third, second },
                new[] { new R.Spare("X", "A", true), new R.Spare("Y", "B", false) });
            Assert.AreEqual(R.Status.Shortage, result.Status);
            Assert.AreEqual(1, result.Plan.Pickups.Count);
            Assert.AreEqual((first, "X"), result.Plan.Pickups[0]);
            Assert.AreEqual(2, result.Plan.Unfulfilled.Count);
            Assert.AreEqual(second, result.Plan.Unfulfilled[0]);
            Assert.AreEqual(third, result.Plan.Unfulfilled[1]);
        }

        [Test]
        public void EmptyStockCannotFulfilEvenOneRequest()
        {
            var result = R.Evaluate(Pallets, new[] { new R.Request("Z", "A") }, None);
            Assert.AreEqual(R.Status.Shortage, result.Status);
            Assert.AreEqual(0, result.Plan.Pickups.Count);
            Assert.AreEqual(1, result.Plan.Unfulfilled.Count);
        }

        [Test]
        public void EmptyBatchIsComplete()
        {
            var result = R.Evaluate(Pallets, Empty, None);
            Assert.AreEqual(R.Status.Complete, result.Status);
            Assert.AreEqual(0, result.Plan.Pickups.Count);
            Assert.AreEqual(0, result.Plan.Unfulfilled.Count);
        }

        static void Reject(CargoFit.Feature? declared, R.Request[] requests, R.Spare[] stock,
            R.Status expected = R.Status.InvalidData)
        {
            var result = R.Evaluate(declared, requests, stock);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Reject(null, null, null, R.Status.Unknown);
            Reject(Pallets | (CargoFit.Feature)8, Empty, None, R.Status.Unknown);
            Reject(CargoFit.Feature.None, null, null, R.Status.Incompatible);
            Reject(CargoFit.Feature.LooseBulk, Empty, None, R.Status.Incompatible);
        }

        [Test]
        public void ConflictingSerialInvalidatesEvenAnEarlierPickup()
        {
            Reject(Pallets, new[] { new R.Request("Z", "A"), new R.Request("Z", "a") },
                new[] { new R.Spare("1", "A", true) });
        }

        [Test]
        public void SpareIdsAreGlobalIncludingDamagedStock()
        {
            var spare = new R.Spare("X", "A", true);
            Reject(Pallets, Empty, new[] { spare, spare });
            Reject(Pallets, Empty, new[] { spare, new R.Spare("X", "B", false) });
        }

        [Test]
        public void MissingCollectionsAndBlankKeysAreInvalid()
        {
            Reject(Pallets, null, None);
            Reject(Pallets, Empty, null);
            Reject(Pallets, new[] { new R.Request(null, "A") }, None);
            Reject(Pallets, new[] { new R.Request("Z", " ") }, None);
            Reject(Pallets, Empty, new[] { new R.Spare("", "A", false) });
            Reject(Pallets, Empty, new[] { new R.Spare("X", null, true) });
        }

        [Test]
        public void RepeatedCallsPreserveInputsAndAssignments()
        {
            var requests = new[] { new R.Request("Z", "A"), new R.Request("A", "A") };
            var stock = new[] { new R.Spare("z", "A", true), new R.Spare("B", "A", true) };
            var first = R.Evaluate(Pallets, requests, stock);
            var second = R.Evaluate(Pallets, requests, stock);
            Assert.AreEqual("Z", requests[0].Serial);
            Assert.AreEqual("z", stock[0].Id);
            Assert.AreEqual("B", first.Plan.Pickups[0].SpareId);
            Assert.AreEqual(first.Plan.Pickups[0], second.Plan.Pickups[0]);
            Assert.AreEqual(first.Plan.Pickups[1], second.Plan.Pickups[1]);
        }
    }
}
