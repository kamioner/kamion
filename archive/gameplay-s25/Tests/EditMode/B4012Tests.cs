using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.NewsprintReserve;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic requests, minutes since simulation start.
    public class B4012Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SmallerRequestFitsAfterOversizedOneAtSamePoint()
        {
            var input = new[]
            {
                new Request("small", "K", 3, 1441, 1441),
                new Request("large", "K", 6, 1439, 1440),
                new Request("early", "K", 5, 1438, 1439)
            };
            var result = Plan(Pallets, 9, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(2, result.Allocations.Count);
            Assert.AreEqual(input[2], result.Allocations[0]);
            Assert.AreEqual(input[0], result.Allocations[1]);
            Assert.AreEqual(1, result.Skipped.Count);
            Assert.AreEqual((input[1], Reason.InsufficientStock), result.Skipped[0]);
            Assert.AreEqual(1L, result.Remaining);
            Assert.AreEqual("small", input[0].Id);
            Assert.AreEqual("early", input[2].Id);
        }

        [Test]
        public void LateTakesPriorityAndTiesUseOrdinalId()
        {
            var late = new Request("L", "K", 8, 2, 1);
            var a = new Request("a", "K", 2, 0, 3);
            var z = new Request("Z", "K", 2, 3, 3);
            var result = Plan(Pallets, 2, new[] { a, late, z });
            Assert.AreEqual(z, result.Allocations[0]);
            Assert.AreEqual((late, Reason.Late), result.Skipped[0]);
            Assert.AreEqual((a, Reason.InsufficientStock), result.Skipped[1]);
            Assert.AreEqual(0L, result.Remaining);
        }

        [Test]
        public void DemandCanExceedLongMaxValue()
        {
            var first = new Request("A", "K", long.MaxValue, 0, 0);
            var last = new Request("B", "K", 1, long.MaxValue, long.MaxValue);
            var result = Plan(Pallets, long.MaxValue, new[] { last, first });
            Assert.AreEqual(first, result.Allocations[0]);
            Assert.AreEqual((last, Reason.InsufficientStock), result.Skipped[0]);
            Assert.AreEqual(0L, result.Remaining);
        }

        [Test]
        public void InvalidDataThrowsEvenWhenStockIsEmpty()
        {
            var r = new Request("A", "K", 1, 0, 0);
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, -1, new[] { r }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 0, new[] { r, r }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 0, new[] { new Request("", "K", 1, 0, 0) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 0, new[] { new Request("A", " ", 1, 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 0, new[] { new Request("A", "K", 0, 0, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 0, new[] { new Request("A", "K", 1, -1, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 0, new[] { new Request("A", "K", 1, 0, -1) }));
        }

        [Test]
        public void UnknownSkipsPlanning()
        {
            var result = Plan(null, 4, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.AreEqual(4L, result.Remaining);
            Assert.AreEqual(0, result.Allocations.Count);
            Assert.AreEqual(0, result.Skipped.Count);
        }

        [Test]
        public void IncompatibleSkipsPlanning()
        {
            var result = Plan(CargoFit.Feature.None, 4, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.AreEqual(4L, result.Remaining);
            Assert.AreEqual(0, result.Allocations.Count);
            Assert.AreEqual(0, result.Skipped.Count);
        }
    }
}
