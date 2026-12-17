using System;
using Game.Gameplay;
using static Game.Gameplay.DockTransferWalk;
using F = Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2103Tests
    {
        [Test]
        public void RoutesAndDeclarations()
        {
            // WORKING_VALUE
            var graph = new Edge[] {
                new Edge("S","T",1,true), new Edge("S","P",1), new Edge("P","a",4),
                new Edge("a","T",1), new Edge("P","Z",1), new Edge("Z","B",2),
                new Edge("B","T",2), new Edge("Z","P",1)
            };
            var copy = (Edge[])graph.Clone();
            Check(null, "S", "T", graph, Status.Unknown);
            Check(F.None, "S", "T", graph, Status.Incompatible);
            Check(F.Pallets, "S", "T", graph, Status.Found, 6, "S","P","Z","B","T");
            for (int i = 0; i < graph.Length; i++)
                Assert.AreEqual(copy[i], graph[i]);
            Array.Reverse(copy);
            Check(F.Pallets, "S", "T", copy, Status.Found, 6, "S","P","Z","B","T");
            Check(F.Pallets, "T", "S", graph, Status.NoPath);
            Check(F.Pallets, "S", "S", graph, Status.Found, 0, "S");
            Check(F.Pallets, "S", "T", null, Status.InvalidInput);
            Check(F.Pallets, "S", "T", new[] { new Edge("S","T",0) }, Status.InvalidInput);
            Check(F.Pallets, "S", "T", new[] { new Edge(" ","T",-1) }, Status.InvalidInput);
            var huge = new[] { new Edge("S","X",long.MaxValue), new Edge("X","T",1) };
            Check(F.Pallets, "S", "T", huge, Status.Overflow);
            Check(F.Pallets, "S", "X", huge, Status.Found, long.MaxValue, "S","X");
            Check(F.Pallets, "S", "T", new[] { huge[0], huge[1], new Edge("S","T",3) },
                Status.Found, 3, "S","T");
        }

        static void Check(F? declared, string from, string to, Edge[] edges, Status expected,
            long? meters = null, params string[] nodes)
        {
            var result = Find(declared, from, to, edges);
            Assert.AreEqual(expected, result.State);
            Assert.AreEqual(meters, result.Meters);
            CollectionAssert.AreEqual(nodes, result.Nodes);
        }
    }
}
