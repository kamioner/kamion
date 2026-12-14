using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave19SceneryPressureTests
    {
        // WORKING_VALUE: synthetic metres, MB and milliseconds throughout this fixture.
        static StreamingPolicy Create(bool prioritize)
        {
            var graph = new TileGraph(new TileGraphData { schema = TileGraph.Schema, tiles = new[]
            {
                new TileData { id = "A", xmin = -20, xmax = 0, ymin = -5, ymax = 5, worldMemoryMB = 60,
                    neighbors = new[] { new NeighborData { id = "B", side = "E" } } },
                new TileData { id = "B", xmin = 0, xmax = 12, ymin = -5, ymax = 5, worldMemoryMB = 40,
                    neighbors = new[] { new NeighborData { id = "A", side = "W" }, new NeighborData { id = "D", side = "E" } } },
                new TileData { id = "D", xmin = 12, xmax = 24, ymin = -5, ymax = 5, worldMemoryMB = 50 }
            } });
            var p = new StreamingPolicy(graph, new StreamingSettings { memoryBudgetMB = 100,
                currentHysteresisM = 0, hysteresisM = 0, maxSpeedMs = 0, marginM = 10 });
            p.InitResident(0);
            p.Axles = new AxleResidency(graph);
            p.SetScenery(2, prioritize);
            return p;
        }

        [TestCase(false, 150, 0)]
        [TestCase(true, 100, 4)]
        public void Replay(bool prioritize, int expectedPeak, int expectedDelayedTicks)
        {
            var p = Create(prioritize);
            var reserve = new PortalReserve();
            const PortalReserve.Direction dir = PortalReserve.Direction.Forward;
            var commands = new StreamCommand[3];
            float peak = 0;
            int missing = 0, delayed = 0, loads = 0;
            var trace = new[] { (-2, -8), (5, -2), (11, -1), (11, -1), (11, 1), (11, 1), (11, 1) };
            for (int tick = 0; tick < trace.Length; tick++)
            {
                var (cab, trailer) = trace[tick];
                p.Axles.Update(new[] { ((double)cab, 0d) }, new[] { ((double)trailer, 0d) });
                if (tick == 1) reserve.Record("AB", dir, 1, PortalReserve.Event.FrontAxleArrival, tick * 100);
                int n = p.Decide(cab, 0, 0, 0, commands);
                peak = System.Math.Max(peak, p.ResidentMemoryMB());
                foreach (int tile in p.Axles.Protected)
                    if (p.StateOf(tile) != TileState.Ready) missing++;
                if (tick >= 1 && p.StateOf(2) == TileState.Unloaded) delayed++;
                for (int i = 0; i < n; i++)
                {
                    var c = commands[i];
                    bool load = c.op == StreamOp.Load;
                    if (load && c.tile == 2) loads++;
                    if (load && c.tile == 1)
                    {
                        reserve.Record("AB", dir, 1, PortalReserve.Event.Request, tick * 100);
                        reserve.Record("AB", dir, 1, PortalReserve.Event.CollisionReady, tick * 100 + 50);
                    }
                    p.SetState(c.tile, load ? TileState.Ready : TileState.Unloaded);
                }
            }
            var visit = reserve.Get("AB", dir, 1);
            TestContext.WriteLine($"peakMB={peak} delayedTicks={delayed} loadsD={loads} missing={missing} reserveMs={visit.ReserveMs}");
            Assert.AreEqual(expectedPeak, peak);
            Assert.AreEqual(expectedDelayedTicks, delayed);
            Assert.AreEqual(0, missing);
            Assert.AreEqual(50, visit.ReserveMs);
            Assert.AreEqual(1, loads);
            Assert.AreEqual(TileState.Ready, p.StateOf(2));
        }

        [Test]
        public void WantedSceneryMakesRoomForTrailerAndWaitsForUnload()
        {
            var p = Create(true);
            p.InitResident(1);
            p.SetState(0, TileState.Unloaded);
            p.SetState(2, TileState.Ready);
            p.Axles.Update(new[] { (11d, 0d) }, new[] { (-1d, 0d) });
            var commands = new StreamCommand[2];
            Assert.AreEqual(1, p.Decide(11, 0, 0, 0, commands));
            Assert.AreEqual(TileState.Unloading, p.StateOf(2));
            Assert.AreEqual(90, p.ResidentMemoryMB());
            Assert.AreEqual(0, p.Decide(11, 0, 0, 0, commands));
            p.SetState(2, TileState.Unloaded);
            Assert.AreEqual(1, p.Decide(11, 0, 0, 0, commands));
            Assert.AreEqual(TileState.Loading, p.StateOf(0));
            Assert.AreEqual(0, p.Decide(11, 0, 0, 0, commands));
        }
    }
}
