using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.HoneyDropOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet IDs and routes.
    public class B4112Tests
    {
        const CargoFit.Feature Fit = CargoFit.Feature.Pallets;

        [Test]
        public void AbaRequiresMovingOnlyB()
        {
            var row = new[] { new Pallet("1", "A"), new Pallet("2", "B"), new Pallet("3", "A") };
            var result = Check(Fit, row, new[] { "A", "B" });
            Assert.AreEqual(Status.MoveRequired, result.Status);
            Assert.AreEqual("A", result.StoreId);
            CollectionAssert.AreEqual(new[] { "2" }, result.BlockingIds);
        }

        [Test]
        public void SkipDeliveredPrefixAndStopAtLastPallet()
        {
            var row = new[] { new Pallet("d", "D"), new Pallet("a", "C"), new Pallet("1", "B"),
                new Pallet("Z", "A"), new Pallet("2", "B"), new Pallet("tail", "C") };
            var stops = new[] { "D", "B", "A", "C" };
            var copy = (Pallet[])row.Clone();
            var result = Check(Fit | CargoFit.Feature.Refrigeration, row, stops);
            Assert.AreEqual(Status.MoveRequired, result.Status);
            Assert.AreEqual("B", result.StoreId);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, result.BlockingIds);
            CollectionAssert.AreEqual(copy, row);
            CollectionAssert.AreEqual(new[] { "D", "B", "A", "C" }, stops);
        }

        [Test]
        public void ClearRouteUsesOrdinalIds()
        {
            var row = new[] { new Pallet("x", "A"), new Pallet("X", "A"), new Pallet("y", "a") };
            var result = Check(Fit, row, new[] { "A", "unused", "a" });
            Assert.AreEqual(Status.Clear, result.Status);
            Assert.IsNull(result.StoreId);
            Assert.AreEqual(0, result.BlockingIds.Count);
            Assert.AreEqual(Status.Clear, Check(Fit, Array.Empty<Pallet>(), Array.Empty<string>()).Status);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Check(null, null, null).Status);
            Assert.AreEqual(Status.Unknown, Check((CargoFit.Feature)(-1), null, null).Status);
            Assert.AreEqual(Status.Incompatible, Check(CargoFit.Feature.None, null, null).Status);
            Assert.AreEqual(Status.InvalidData, Check(Fit, null, null).Status);
        }

        [Test]
        public void RejectInvalidDefinitions()
        {
            var row = new[] { new Pallet("p", "A") };
            var stops = new[] { "A" };
            Assert.AreEqual(Status.InvalidData, Check(Fit, row, null).Status);
            Assert.AreEqual(Status.InvalidData, Check(Fit, null, stops).Status);
            Assert.AreEqual(Status.InvalidData, Check(Fit, row, new[] { "A", "A" }).Status);
            Assert.AreEqual(Status.InvalidData, Check(Fit, row, new[] { "A", " " }).Status);
            Assert.AreEqual(Status.InvalidData, Check(Fit, row, new[] { "B" }).Status);
            Assert.AreEqual(Status.InvalidData, Check(Fit, new[] { new Pallet("", "A") }, stops).Status);
            Assert.AreEqual(Status.InvalidData, Check(Fit, new[] { new Pallet("p", null) }, stops).Status);
        }

        [Test]
        public void DuplicateBeyondFirstBlockInvalidatesTrip()
        {
            var row = new[] { new Pallet("p", "B"), new Pallet("q", "A"), new Pallet("q", "B") };
            Assert.AreEqual(Status.InvalidData, Check(Fit, row, new[] { "A", "B" }).Status);
        }
    }
}
