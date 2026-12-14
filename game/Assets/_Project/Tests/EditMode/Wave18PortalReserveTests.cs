using Game.World.Streaming;
using NUnit.Framework;
using static Game.World.Streaming.PortalReserve.Direction;
using static Game.World.Streaming.PortalReserve.Event;
using State = Game.World.Streaming.PortalReserve.State;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic portal IDs and timestamps on one clock in ms.
    public class Wave18PortalReserveTests
    {
        [Test]
        public void Loop_UsesEventTimesEvenWhenArrivalIsDeliveredFirst()
        {
            var trace = new PortalReserve();
            var ids = new[] { "Białystok", "S8", "Jeżewo", "DW671", "Tykocin", "Białystok", "S8" };
            long?[] ready = { 70, 300, 515, null, 880, 1090, null };
            long?[] expected = { 30, 0, -15, null, 20, 10, null };
            var states = new[] { State.Early, State.JustInTime, State.Late, State.MissingReady,
                State.Early, State.Early, State.MissingReady };

            for (int i = 0; i < ids.Length; i++)
            {
                trace.Record(ids[i], Forward, i, FrontAxleArrival, 200 * i + 100);
                if (ready[i].HasValue)
                    trace.Record(ids[i], Forward, i, CollisionReady, ready[i].Value);
                trace.Record(ids[i], Forward, i, Request, 200 * i);
            }

            for (int i = 0; i < ids.Length; i++)
            {
                var visit = trace.Get(ids[i], Forward, i);
                Assert.AreEqual(200 * i, visit.RequestMs);
                Assert.AreEqual(states[i], visit.Status, ids[i]);
                Assert.AreEqual(expected[i], visit.ReserveMs, ids[i]);
            }
        }

        [Test]
        public void PreviousLapAndReverseDirection_CannotSupplyMissingReady()
        {
            var trace = new PortalReserve();
            trace.Record("S8", Forward, 1, Request, 200);
            trace.Record("S8", Forward, 1, FrontAxleArrival, 300);
            trace.Record("S8", Forward, 6, Request, 1200);
            trace.Record("S8", Forward, 6, FrontAxleArrival, 1300);
            trace.Record("S8", Forward, 1, CollisionReady, 1250);
            trace.Record("S8", Reverse, 6, CollisionReady, 1260);
            trace.Record("DW671", Forward, 6, CollisionReady, 1270);

            Assert.AreEqual(-950, trace.Get("S8", Forward, 1).ReserveMs);
            Assert.AreEqual(State.MissingReady, trace.Get("S8", Forward, 6).Status);
            Assert.IsNull(trace.Get("S8", Forward, 6).ReserveMs);
            Assert.AreEqual(State.Incomplete, trace.Get("S8", Reverse, 6).Status);
            trace.Record("S8", Reverse, 6, Request, 1200);
            trace.Record("S8", Reverse, 6, FrontAxleArrival, 1260);
            Assert.AreEqual(State.JustInTime, trace.Get("S8", Reverse, 6).Status);
            Assert.AreEqual(State.MissingReady, trace.Get("S8", Forward, 6).Status);
        }

        [Test]
        public void ReplayedReady_PreservesFirstOccurrence()
        {
            var trace = new PortalReserve();
            trace.Record("S8", Forward, 0, Request, 0);
            trace.Record("S8", Forward, 0, FrontAxleArrival, 100);
            trace.Record("S8", Forward, 0, CollisionReady, 110);
            trace.Record("S8", Forward, 0, CollisionReady, 90);
            trace.Record("S8", Forward, 0, CollisionReady, 110);
            Assert.AreEqual(10, trace.Get("S8", Forward, 0).ReserveMs);
        }
    }
}
