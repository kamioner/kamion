using System.Collections;
using Game.Core.Navigation;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class TrafficScenarioTests
    {
        const int Seed = 10324; // WORKING_VALUE

        internal static string[] Traverse(RouteGraph graph, bool reverse)
        {
            var forward = new byte[8][];
            var backward = new byte[8][];
            for (int i = 0; i < forward.Length; i++)
            {
                forward[i] = new byte[2];
                if (i >= 4) backward[i] = new byte[1];
            }
            graph.BuildLaneIndex(forward, backward);
            int boundary = graph.EndNode(11);
            graph.NodeFlags[boundary] |= RouteGraph.FlagNodeBoundary;
            var start = graph.NodePos[boundary];
            var end = start + Vector2.up * 100; // WORKING_VALUE
            var north = new RouteGraph {
                Version = graph.Version, NodePos = new[] { start, end }, Min = start, Max = end,
                NodeFlags = new byte[] { RouteGraph.FlagNodeBoundary, 0 },
                EdgeFrom = new[] { 0 }, EdgeTo = new[] { 1 }, EdgeFlags = new byte[1],
                EdgeLength = new[] { Vector2.Distance(start, end) },
                EdgeStart = new[] { 0, 2 }, Points = new[] { start, end }
            };
            north.BuildLaneIndex(new[] { new byte[1] }, new[] { new byte[2] });
            north.BuildAdjacency();
            return TrafficScenario.Run(graph, north, Seed, reverse);
        }

        TrafficFixture scene;

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (scene != null) yield return scene.Close();
        }

        [UnityTest]
        public IEnumerator JamRoundaboutSeamBayReplay()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Roundabout, Seed);
            var first = Traverse(scene.Graph, false);
            Debug.Log("TrafficScenarioTests\n" + string.Join("\n", first));
            yield return scene.Close();
            scene = new TrafficFixture(TrafficFixture.Layout.Roundabout, Seed);
            var replay = Traverse(scene.Graph, true);
            CollectionAssert.AreEqual(first, replay);
            Debug.Log($"TrafficScenarioTests seed={Seed} replay=PASS events={replay.Length}");
        }
    }
}
