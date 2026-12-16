using Game.World.Streaming;
using NUnit.Framework;
using Direction = Game.World.Streaming.PortalReserve.Direction;

namespace Game.Tests
{
    public class Wave29B818Tests
    {
        // WORKING_VALUE: straight rig, metres along X, seam at zero. Times are synthetic ms.
        [TestCase(false)]
        [TestCase(true)]
        public void StopAcrossSeam_ReplanThenClearLastAxle(bool returnToB)
        {
            var graph = new TileGraph(new TileGraphData { schema = TileGraph.Schema, tiles = new[]
            {
                new TileData { id = "A", xmin = -100, xmax = 0, ymin = -10, ymax = 10 },
                new TileData { id = "B", xmin = 0, xmax = 100, ymin = -10, ymax = 10 }
            } });
            var axles = new AxleResidency(graph);
            // Remove proximity and hysteresis so only axle contact keeps the other surface.
            var policy = new StreamingPolicy(graph, new StreamingSettings
            {
                maxSpeedMs = 0, marginM = 0, hysteresisM = 0, currentHysteresisM = 0
            }) { Axles = axles };
            policy.InitResident(1);
            var commands = new StreamCommand[2];
            var portal = new PortalReserve();
            var next = new RouteHorizon.Entry[1];
            var gps = new RouteHorizon(new[] { "B", "A" }, new[] { 10d });
            portal.Record("AB", Direction.Reverse, 0, PortalReserve.Event.Request, 0);

            void Sample(int front, Direction direction, string expected, string unload = "-")
            {
                var tractor = new[] { ((double)front, 0d), (front - 2d, 0d) };
                var trailer = new[] { (front - 6d, 0d), (front - 8d, 0d) };
                axles.Update(tractor, trailer);
                Assert.AreEqual(1, gps.Scan(0, 10, next));
                var visit = portal.Get("AB", direction, 0);
                string held = (axles.IsProtected(0) ? "A" : "") + (axles.IsProtected(1) ? "B" : "");
                int count = policy.Decide(front - 1, 0, 0, 0, commands);
                string released = count == 0 ? "-" : graph.Tiles[commands[0].tile].id;
                TestContext.WriteLine($"B818 return={returnToB} tractor={front},{front-2} trailer={front-6},{front-8} " +
                    $"gps={next[0].TileId} AB/0={direction}@{visit.RequestMs} IsProtected={held} unload={released}");
                Assert.AreEqual(direction == Direction.Reverse ? 0L : 30L, visit.RequestMs);
                Assert.AreEqual(expected, held);
                Assert.AreEqual(unload == "-" ? 0 : 1, count);
                if (count > 0) Assert.AreEqual(StreamOp.Unload, commands[0].op);
                Assert.AreEqual(unload, released);
            }

            Sample(10, Direction.Reverse, "B");
            policy.SetState(0, TileState.Ready); // A is ready before first contact.
            Sample(8, Direction.Reverse, "AB");
            Sample(4, Direction.Reverse, "AB");
            Assert.AreEqual("A", next[0].TileId);
            gps = new RouteHorizon(new[] { "B", "C" }, new[] { 10d });
            Sample(4, Direction.Reverse, "AB");
            Assert.AreEqual("C", next[0].TileId);

            if (returnToB)
            {
                portal.Record("AB", Direction.Forward, 0, PortalReserve.Event.Request, 30);
                Sample(5, Direction.Forward, "AB");
                Sample(8, Direction.Forward, "AB");
                Sample(9, Direction.Forward, "B", "A");
                Assert.AreEqual(0L, portal.Get("AB", Direction.Reverse, 0).RequestMs);
            }
            else
            {
                Sample(1, Direction.Reverse, "AB");
                Sample(0, Direction.Reverse, "AB");
                Sample(-1, Direction.Reverse, "A", "B");
            }
        }
    }
}
