using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    public class S24RouteHorizonTests
    {
        // WORKING_VALUE: synthetic IDs, road lengths, limits and local coordinates in metres.
        static readonly string[] Route = { "A", "B", "A", "C" };
        readonly RouteHorizon.Entry[] entries = new RouteHorizon.Entry[Route.Length];

        [Test]
        public void SecondAOnlyLeadsToCDespiteCloserB()
        {
            var cursor = new LapCursor(Route);
            Assert.IsTrue(cursor.TryEnter("A"));
            Assert.IsTrue(cursor.TryEnter("B"));
            Assert.IsTrue(cursor.TryEnter("A"));
            var positions = new System.Collections.Generic.Dictionary<string, double>
            {
                ["A"] = 0, ["B"] = 2, ["C"] = 15
            };
            Assert.Less(System.Math.Abs(positions["B"] - positions["A"]),
                        System.Math.Abs(positions["C"] - positions["A"]));

            var plan = new RouteHorizon(Route, new double[] { 10, 12, 30 });
            Assert.AreEqual(0, plan.Scan(cursor.VisitIndex, 29, entries));
            Assert.AreEqual(1, plan.Scan(cursor.VisitIndex, 30, entries));
            AssertEntry(0, "C", 3, 30);
        }

        [Test]
        public void RepeatedIdDoesNotStopAccumulation()
        {
            var plan = new RouteHorizon(Route, new double[] { 10, 12, 30 });
            Assert.AreEqual(2, plan.Scan(0, 51, entries));
            AssertEntry(0, "B", 1, 10);
            AssertEntry(1, "A", 2, 22);
            Assert.AreEqual(3, plan.Scan(0, 52, entries));
            AssertEntry(2, "C", 3, 52);
        }

        [Test]
        public void ZeroLengthLegsStopAtFinalVisit()
        {
            var plan = new RouteHorizon(Route, new double[] { 0, 0, 0 });
            Assert.AreEqual(3, plan.Scan(0, 0, entries));
            AssertEntry(0, "B", 1, 0);
            AssertEntry(1, "A", 2, 0);
            AssertEntry(2, "C", 3, 0);
            int afterEnd = plan.Scan(3, 0, entries);
            TestContext.WriteLine($"WORKING_VALUE C[3] limit=0 m, count={afterEnd}");
            Assert.AreEqual(0, afterEnd);
        }

        void AssertEntry(int slot, string id, int index, double meters)
        {
            var entry = entries[slot];
            TestContext.WriteLine($"WORKING_VALUE {entry.TileId}[{entry.VisitIndex}] {entry.DistanceMeters} m");
            Assert.AreEqual(id, entry.TileId);
            Assert.AreEqual(index, entry.VisitIndex);
            Assert.AreEqual(meters, entry.DistanceMeters);
        }
    }
}
