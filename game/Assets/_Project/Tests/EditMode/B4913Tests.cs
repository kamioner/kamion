using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetRescue;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B4913Tests
    {
        static Warehouse Offer(string id = "A", long meters = 500) => new Warehouse
        {
            Id = id, BatchId = "P", StockPieces = 3, ExtraMeters = meters,
            OpenMinute = 1440, CloseMinute = 1445,
            OutboundMinutes = 4, PickingMinutes = 5, ReturnMinutes = 7
        };

        static (Status Outcome, Plan? Trip) Run(params Warehouse[] rows) =>
            Choose(F.Pallets, "P", 3, 1430, 1452, rows);

        static void Reject(Status expected, (Status Outcome, Plan? Trip) actual)
        {
            Assert.AreEqual(expected, actual.Outcome);
            Assert.AreEqual(false, actual.Trip.HasValue);
        }

        [Test]
        public void ClosedNearerWarehouseAndExactBoundaries()
        {
            var near = Offer("B", 1);
            near.OpenMinute = 1400;
            near.CloseMinute = 1434;
            near.PickingMinutes = 0;
            var result = Run(near, Offer());
            Assert.AreEqual(Status.Planned, result.Outcome);
            var trip = result.Trip.Value;
            Assert.AreEqual("A", trip.WarehouseId);
            Assert.AreEqual(500L, trip.ExtraMeters);
            Assert.AreEqual(1434L, trip.Arrival);
            Assert.AreEqual(1440L, trip.PickingStart);
            Assert.AreEqual(1445L, trip.PickingEnd);
            Assert.AreEqual(1452L, trip.ReturnAt);
        }

        [Test]
        public void DistanceThenReturnThenOrdinalWithoutMutation()
        {
            var fast = Offer("Z");
            fast.ReturnMinutes = 6;
            var other = fast;
            other.Id = "a";
            var far = Offer("B", 501);
            far.ReturnMinutes = 0;
            var rows = new[] { other, Offer(), far, fast };
            var snapshot = (Warehouse[])rows.Clone();
            var first = Run(rows).Trip.Value;
            Assert.AreEqual("Z", first.WarehouseId);
            Assert.AreEqual(first, Run(rows).Trip.Value);
            Assert.AreEqual(first, Run(fast, far, Offer(), other).Trip.Value);
            for (int i = 0; i < rows.Length; i++) Assert.AreEqual(snapshot[i], rows[i]);
        }

        [Test]
        public void StockMustCoverOneBatchAtOneWarehouse()
        {
            var wrong = Offer();
            wrong.BatchId = "p";
            var low = Offer("B");
            low.StockPieces = 2;
            var second = low;
            second.Id = "C";
            Reject(Status.NoStock, Run());
            Reject(Status.NoStock, Run(wrong, low, second));
        }

        [Test]
        public void StockExistsButPickingOrReturnIsLate()
        {
            var w = Offer();
            w.CloseMinute--;
            Reject(Status.TooLate, Run(w));
            w = Offer();
            w.ReturnMinutes++;
            Reject(Status.TooLate, Run(w));
            w = Offer();
            w.OutboundMinutes = 11;
            Reject(Status.TooLate, Run(w));
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Reject(Status.Unknown, Choose(null, null, 0, 0, 0, null));
            Reject(Status.Unknown, Choose((F)8, "P", 3, 1430, 1452, new[] { Offer() }));
            Reject(Status.Incompatible, Choose(F.None, null, 0, 0, 0, null));
            Assert.AreEqual(Status.Planned, Choose(F.Pallets | F.Refrigeration,
                "P", 3, 1430, 1452, new[] { Offer() }).Outcome);
        }

        [Test]
        public void InvalidRequest()
        {
            var rows = new[] { Offer() };
            Reject(Status.InvalidData, Run(null));
            Reject(Status.InvalidData, Choose(F.Pallets, " ", 3, 0, 1, rows));
            Reject(Status.InvalidData, Choose(F.Pallets, "P", 0, 0, 1, rows));
            Reject(Status.InvalidData, Choose(F.Pallets, "P", 3, -1, 1, rows));
            Reject(Status.InvalidData, Choose(F.Pallets, "P", 3, 2, 1, rows));
        }

        [Test]
        public void InvalidDefinitionsEvenAfterValidCandidate()
        {
            Reject(Status.InvalidData, Run(Offer(), Offer()));
            Reject(Status.InvalidData, Run(Offer(null)));
            var w = Offer("B");
            w.BatchId = " ";
            Reject(Status.InvalidData, Run(Offer(), w));
            w = Offer();
            w.OpenMinute = w.CloseMinute;
            Reject(Status.InvalidData, Run(w));
            w = Offer();
            w.StockPieces = -1;
            Reject(Status.InvalidData, Run(w));
            Reject(Status.InvalidData, Run(Offer("B", -1)));
            w = Offer();
            w.PickingMinutes = -1;
            Reject(Status.InvalidData, Run(w));
        }

        [Test]
        public void OverflowInEachLeg()
        {
            var w = Offer();
            w.OutboundMinutes = long.MaxValue;
            Reject(Status.InvalidData, Run(w));
            w = Offer();
            w.PickingMinutes = long.MaxValue;
            Reject(Status.InvalidData, Run(w));
            w = Offer();
            w.ReturnMinutes = long.MaxValue;
            Reject(Status.InvalidData, Run(w));
        }
    }
}
