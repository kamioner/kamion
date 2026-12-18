using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GritSource;

namespace Game.Tests.EditMode
{
    public class B3403Tests
    {
        // WORKING_VALUE: all scenario quantities and times in this fixture.
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        static Depot Site(string id) => new Depot
        {
            Id = id, StockKg = 120, ReservedKg = 20,
            OpenMinute = 0, CloseMinute = 40, ToDepotMinutes = 2,
            ServiceMinutes = 5, ToBaseMinutes = 3
        };

        static void Expect((Status Status, string Id, long? EtaMinute) actual,
            Status status, string id = null, long? eta = null)
        {
            Assert.AreEqual(status, actual.Status);
            Assert.AreEqual(id, actual.Id);
            Assert.AreEqual(eta, actual.EtaMinute);
        }

        [Test]
        public void ExactFreeStockAndClosingTime()
        {
            var a = Site("A");
            a.OpenMinute = 20;
            a.CloseMinute = 25;
            Expect(Select(Bulk, 10, 100, new[] { a }), Status.Selected, "A", 28);
            a.CloseMinute--;
            Expect(Select(Bulk, 10, 100, new[] { a }), Status.NoSolution);
        }

        [Test]
        public void QueueMakesNearerDepotLose()
        {
            var near = Site("N");
            near.QueueMinutes = 6;
            var far = Site("F");
            far.ToDepotMinutes = 7;
            Expect(Select(Bulk, 10, 100, new[] { near, far }), Status.Selected, "F", 25);
        }

        [Test]
        public void ReturnLegAndOrdinalTieWithoutMutation()
        {
            var slow = Site("A");
            slow.ToBaseMinutes++;
            var sites = new[] { slow, Site("a"), Site("Z") };
            var before = (Depot[])sites.Clone();
            Expect(Select(Bulk | CargoFit.Feature.Pallets, 10, 100, sites), Status.Selected, "Z", 20);
            for (int i = 0; i < sites.Length; i++)
                Assert.AreEqual(before[i], sites[i]);
        }

        [Test]
        public void ReservationsPreventSplitPickup()
        {
            var a = Site("A");
            a.ReservedKg++;
            Expect(Select(Bulk, 10, 100, new[] { a, Site("B") }), Status.Selected, "B", 20);
            Expect(Select(Bulk, 10, 101, new[] { a, Site("B") }), Status.NoSolution);
            Expect(Select(Bulk, 10, 100, new Depot[0]), Status.NoSolution);
        }

        [Test]
        public void CannotStartAtClosingEvenForZeroService()
        {
            var a = Site("A");
            a.ServiceMinutes = 0;
            Expect(Select(Bulk, 38, 100, new[] { a }), Status.NoSolution);
        }

        [Test]
        public void CargoGatePrecedesPlanning()
        {
            Expect(Select(null, 0, 100, null), Status.Unknown);
            Expect(Select((CargoFit.Feature)8, 0, 100, null), Status.Unknown);
            Expect(Select(CargoFit.Feature.None, 0, 100, null), Status.Incompatible);
            Expect(Select(Bulk, 0, 100, null), Status.InvalidInput);
        }

        [Test]
        public void InvalidRequestsAndIds()
        {
            var a = Site("A");
            Expect(Select(Bulk, -1, 100, new[] { a }), Status.InvalidInput);
            Expect(Select(Bulk, 0, 0, new[] { a }), Status.InvalidInput);
            foreach (var id in new[] { null, " ", " A", "A" })
                Expect(Select(Bulk, 0, 100, new[] { a, Site(id) }), Status.InvalidInput);
        }

        [Test]
        public void InvalidStockWindowAndDuration()
        {
            var a = Site("A");
            a.ReservedKg = 121;
            Expect(Select(Bulk, 0, 100, new[] { a }), Status.InvalidInput);
            a = Site("A");
            a.OpenMinute = a.CloseMinute;
            Expect(Select(Bulk, 0, 100, new[] { a }), Status.InvalidInput);
            a = Site("A");
            a.QueueMinutes = -1;
            Expect(Select(Bulk, 0, 100, new[] { a }), Status.InvalidInput);
        }

        [Test]
        public void MaximumEtaAndOverflow()
        {
            var a = Site("A");
            a.ToBaseMinutes = long.MaxValue - 7;
            Expect(Select(Bulk, 0, 100, new[] { a }), Status.Selected, "A", long.MaxValue);
            a.ToBaseMinutes++;
            Expect(Select(Bulk, 0, 100, new[] { a }), Status.InvalidInput);
            Expect(Select(Bulk, long.MaxValue, 100, new[] { Site("B") }), Status.InvalidInput);
        }
    }
}
