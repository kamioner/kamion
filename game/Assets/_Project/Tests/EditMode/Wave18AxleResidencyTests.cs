using Game.World.Streaming;
using NUnit.Framework;

namespace Game.Tests
{
    public class Wave18AxleResidencyTests
    {
        // WORKING_VALUE: local cross-section of a seam at x=0, independent of world imports.
        static TileGraph Pair(string left = "A", string right = "B") =>
            new TileGraph(new TileGraphData { schema = TileGraph.Schema, tiles = new[]
            {
                new TileData { id = left, xmin = -100, xmax = 0, ymin = -100, ymax = 100 },
                new TileData { id = right, xmin = 0, xmax = 100, ymin = -100, ymax = 100 }
            } });

        static (double, double)[] Axles(params double[] xs) =>
            System.Array.ConvertAll(xs, x => (x, 0d));

        [Test]
        public void ForwardAndReverse_KeepBothUntilLastAxleLeaves()
        {
            var r = new AxleResidency(Pair());
            r.Update(Axles(-1, -3), Axles(-7, -9));
            CollectionAssert.AreEqual(new[] { 0 }, r.Protected);
            r.Update(Axles(8, 6), Axles(2, -1));
            CollectionAssert.AreEqual(new[] { 1 }, r.Tractor);
            CollectionAssert.AreEqual(new[] { 0, 1 }, r.Trailer);
            CollectionAssert.AreEqual(new[] { 0, 1 }, r.Protected);
            r.Update(Axles(10, 8), Axles(4, 1));
            CollectionAssert.AreEqual(new[] { 1 }, r.Protected);
            r.Update(Axles(1, -1), Axles(-5, -7));
            CollectionAssert.AreEqual(new[] { 0, 1 }, r.Tractor);
            CollectionAssert.AreEqual(new[] { 0 }, r.Trailer);
            CollectionAssert.AreEqual(new[] { 0, 1 }, r.Protected);
            r.Update(Axles(-1, -3), Axles(-7, -9));
            CollectionAssert.AreEqual(new[] { 0 }, r.Protected);
        }

        [Test]
        public void DetachingRestoresNormalPriority()
        {
            var r = new AxleResidency(Pair());
            r.Update(Axles(4), Axles(-2));
            Assert.IsTrue(r.IsProtected(0));
            r.Update(Axles(4));
            Assert.IsFalse(r.IsProtected(0));
            Assert.IsEmpty(r.Trailer);
            Assert.IsTrue(r.IsProtected(1));
        }

        [Test]
        public void ExactSeamIncludesBothTiles()
        {
            var graph = Pair();
            Assert.AreEqual(0, graph.TileAt(0, 0));
            var r = new AxleResidency(graph);
            r.Update(Axles(5), Axles(0));
            CollectionAssert.AreEqual(new[] { 0, 1 }, r.Trailer);
            CollectionAssert.AreEqual(new[] { 0, 1 }, r.Protected);
        }

        [Test]
        public void AxleOrderAndDuplicatesDoNotChangeSets()
        {
            var r = new AxleResidency(Pair());
            foreach (var xs in new[] { Axles(1, -1, 1), Axles(-1, 1) })
            {
                r.Update(xs, xs);
                CollectionAssert.AreEqual(new[] { 0, 1 }, r.Tractor);
                CollectionAssert.AreEqual(new[] { 0, 1 }, r.Trailer);
                CollectionAssert.AreEqual(new[] { 0, 1 }, r.Protected);
            }
        }

        [Test]
        public void LoopVisits_CompareCurrentWithAxleProtection()
        {
            // WORKING_VALUE: each visit samples a local pair, not geographic adjacency.
            var ids = new[] { "Białystok", "S8", "Jeżewo", "DW671", "Tykocin", "Białystok", "S8" };
            for (int i = 0; i < ids.Length; i++)
            {
                var graph = Pair(i == 0 ? "start" : ids[i - 1], ids[i]);
                var policy = new StreamingPolicy(graph, new StreamingSettings());
                var r = new AxleResidency(graph);
                var tractor = Axles(5);
                int current = policy.UpdateCurrent(tractor[0].Item1, tractor[0].Item2);
                r.Update(tractor, Axles(i == 0 ? 1 : -1));
                Assert.AreEqual(1, current);
                CollectionAssert.AreEqual(i == 0 ? new[] { 1 } : new[] { 0, 1 }, r.Protected);
                TestContext.WriteLine($"{i} {ids[i]} Current={graph.Tiles[current].id} Protected=" +
                    string.Join(",", System.Linq.Enumerable.Select(r.Protected, t => graph.Tiles[t].id)));
            }
        }
    }
}
