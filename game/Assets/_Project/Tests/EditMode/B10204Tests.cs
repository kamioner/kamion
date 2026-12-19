using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcheryFaceLotOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional formats, scoring codes, IDs and quantities.
    public class B10204Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesCurrentStockThenOrdinalIdInRegistrationOrder()
        {
            var lots = new[] { ("a","F","P",6), ("Z","F","P",6), ("B","F","P",9),
                ("C","G","P",4), ("D","F","Q",4), ("E","F","P",3) };
            var requests = new[] { ("S9","F","P",4), ("S1","F","P",2),
                ("S8","F","P",10), ("S2","G","Q",1), ("S3","F","P",3) };
            var answer = Allocate(Pallets, lots, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, answer.Status);
            Assert.AreEqual(new[] { ("S9","Z"), ("S1","Z"), ("S3","E") }, answer.Order.Issued);
            Assert.AreEqual(new[] { "S8", "S2" }, answer.Order.Unfulfilled);
        }

        [Test]
        public void FailedRequestLeavesBothLotsIntact()
        {
            var order = Allocate(Pallets, new[] { ("A","F","P",3), ("B","F","P",2) },
                new[] { ("Z","F","P",5), ("A","F","P",3), ("B","F","P",2) }).Order;
            Assert.AreEqual(new[] { "Z" }, order.Unfulfilled);
            Assert.AreEqual(new[] { ("A","A"), ("B","B") }, order.Issued);
        }

        [Test]
        public void RejectsInvalidRowsAndCollections()
        {
            var rows = new[] { ("A","F","P",1) };
            var duplicate = new[] { rows[0], rows[0] };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, rows));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, rows, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, duplicate, rows));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, rows, duplicate));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { (" ","F","P",1) }, rows));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, rows, new[] { ("S","","P",1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, rows, new[] { ("S","F"," ",1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { ("A","F","P",-1) }, rows));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, rows, new[] { ("S","F","P",0) }));
        }

        [Test]
        public void ChecksVehicleBeforeReadingRows()
        {
            var unknown = Allocate(null, null, null);
            var missing = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Order);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsNull(missing.Order);
        }

        [Test]
        public void RepeatsWithoutMutatingInputsOrSummingLargeStocks()
        {
            var lots = new[] { ("B","F","P",int.MaxValue), ("A","F","P",int.MaxValue) };
            var requests = new[] { ("S","F","P",int.MaxValue), ("T","F","P",int.MaxValue) };
            var beforeLots = lots.Clone();
            var beforeRequests = requests.Clone();
            var first = Allocate(Pallets, lots, requests).Order;
            var second = Allocate(Pallets, lots, requests).Order;
            Assert.AreEqual(new[] { ("S","A"), ("T","B") }, first.Issued);
            Assert.IsEmpty(first.Unfulfilled);
            Assert.AreEqual(first.Issued, second.Issued);
            Assert.AreEqual(first.Unfulfilled, second.Unfulfilled);
            Assert.AreEqual(beforeLots, lots);
            Assert.AreEqual(beforeRequests, requests);
        }
    }
}
