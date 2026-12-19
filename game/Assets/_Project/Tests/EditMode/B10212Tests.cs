using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ArcherySpareArrows;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional warehouse data, continuous simulation minutes.
    public class B10212Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Warehouse Depot(string id) => new Warehouse
        {
            Id = id, Spines = new[] { 400, 500 },
            OpenMinute = 1440, CloseMinute = 1445, IssueMinutes = 5,
            OutboundMinutes = 8, ReturnMinutes = 10,
            OutboundMm = 3000000, ReturnMm = 4000000
        };

        [Test]
        public void ShortestRoundTripWaitsOverMidnightAndMeetsBothLimits()
        {
            var fast = Depot("fast");
            fast.OpenMinute = 1430;
            fast.OutboundMm = 1000000;
            fast.ReturnMm = 7000000;
            var result = Plan(Pallets, 500, 1430, 1455, new[] { fast, Depot("short") });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.OnTime, result.Status);
            var trip = result.Best.Value;
            Assert.AreEqual("short", trip.WarehouseId);
            Assert.AreEqual(7000000L, trip.DistanceMm);
            Assert.AreEqual(1438L, trip.ArrivalMinute);
            Assert.AreEqual(1440L, trip.IssueStartMinute);
            Assert.AreEqual(1445L, trip.DepartureMinute);
            Assert.AreEqual(1455L, trip.ReturnMinute);
        }

        [Test]
        public void OpeningOneMinuteLaterMissesDeadlineDespiteStock()
        {
            var w = Depot("late");
            w.OpenMinute++;
            w.CloseMinute++;
            var result = Plan(Pallets, 500, 1430, 1455, new[] { w });
            Assert.AreEqual(Outcome.TooLate, result.Status);
            Assert.IsNull(result.Best);
        }

        [Test]
        public void IssueMustFitAndCannotStartAtClosing()
        {
            var w = Depot("closed");
            w.IssueMinutes++;
            Assert.AreEqual(Outcome.TooLate, Plan(Pallets, 500, 1430, 1500, new[] { w }).Status);
            w.IssueMinutes = 0;
            w.OutboundMinutes = 15;
            Assert.AreEqual(Outcome.TooLate, Plan(Pallets, 500, 1430, 1500, new[] { w }).Status);
        }

        [Test]
        public void MissingSpineIsNotLateness()
        {
            var result = Plan(Pallets, 600, 1430, 1431, new[] { Depot("a") });
            Assert.AreEqual(Outcome.NoStock, result.Status);
            Assert.IsNull(result.Best);
            Assert.AreEqual(Outcome.NoStock, Plan(Pallets, 500, 0, 1, Array.Empty<Warehouse>()).Status);
        }

        [Test]
        public void ReturnThenOrdinalIdBreakTiesWithoutReordering()
        {
            var slow = Depot("A");
            slow.ReturnMinutes++;
            var items = new[] { slow, Depot("a"), Depot("Z") };
            var first = Plan(Pallets, 500, 1430, 1500, items);
            Assert.AreEqual("Z", first.Best.Value.WarehouseId);
            Assert.AreEqual(first, Plan(Pallets, 500, 1430, 1500, items));
            Assert.AreEqual(first, Plan(Pallets, 500, 1430, 1500, new[] { items[2], slow, items[1] }));
            Assert.AreSame(slow, items[0]);
            Assert.AreEqual("a", items[1].Id);
            CollectionAssert.AreEqual(new[] { 400, 500 }, items[2].Spines);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Plan(null, 0, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Best);
            var missing = Plan(CargoFit.Feature.None, 0, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.IsNull(missing.Status);
            Assert.IsNull(missing.Best);
        }

        [Test]
        public void RejectsMalformedInputsEvenAfterValidTrip()
        {
            var w = Depot("a");
            var list = new[] { Depot("a"), w };
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, 500, 0, 1, null));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 500, 1430, 1500, list));
            w.Id = " ";
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 500, 1430, 1500, list));
            w.Id = "b";
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 0, 0, 1, list));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 500, 2, 1, list));
            w.CloseMinute = w.OpenMinute;
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 500, 1430, 1500, list));
            w.CloseMinute++;
            w.Spines = new[] { 500, -1 };
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, 500, 1430, 1500, list));
            w.Spines = null;
            Assert.Throws<ArgumentException>(() => Plan(Pallets, 500, 1430, 1500, list));
        }

        [Test]
        public void RejectsOverflowOnEitherTotal()
        {
            var w = Depot("x");
            Assert.Throws<OverflowException>(() => Plan(Pallets, 500, long.MaxValue, long.MaxValue, new[] { w }));
            w.ReturnMinutes = long.MaxValue;
            Assert.Throws<OverflowException>(() => Plan(Pallets, 500, 0, 1500, new[] { w }));
            w.ReturnMinutes = 10;
            w.ReturnMm = long.MaxValue;
            Assert.Throws<OverflowException>(() => Plan(Pallets, 500, 0, 1500, new[] { w }));
        }
    }
}
