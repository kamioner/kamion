using System.Collections;
using Game.Core.Navigation;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class TrafficLaneTests
    {
        // WORKING_VALUE: synthetic scene seed, dimensions and heights in metres.
        const int Seed = 10305;
        readonly TrafficLane.Section road = new TrafficLane.Section(8, 3);
        TrafficFixture scene;
        RouteGraph graph;

        [SetUp]
        public void Open()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Straight, Seed);
            graph = scene.Graph;
            Debug.Log($"TrafficLaneTests seed={scene.Seed} test={TestContext.CurrentContext.Test.Name}");
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (scene != null) yield return scene.Close();
        }

        [Test]
        public void BothDirectionsKeepRightIncludingEndpoints()
        {
            for (int d = 0; d <= 1; d++)
            {
                int sign = d == 0 ? 1 : -1;
                for (int s = 0; s <= 400; s++)
                {
                    Assert.IsTrue(TrafficLane.TrySample(graph, d, 0, s, road, out var pose));
                    Assert.AreEqual(d == 0 ? s : 400 - s, pose.Point.x, 0.0001f);
                    Assert.AreEqual(3, pose.Point.y);
                    Assert.AreEqual(-2 * sign, pose.Point.z);
                    Assert.AreEqual(Vector3.right * sign, pose.Tangent);
                }
            }
        }

        [Test]
        public void UnknownGeometryBlocksSpawnAndConfirmedFallbackHasNoPassingLane()
        {
            Assert.IsFalse(TrafficLane.TrySample(graph, 0, 0, 0, default, out _));
            graph.BuildLaneIndex(null, null);
            Assert.IsFalse(TrafficLane.TrySample(graph, 1, 0, 0, default, out _));
            Assert.IsTrue(TrafficLane.TrySample(graph, 1, 0, 0, road, out var pose));
            Assert.AreEqual(1, pose.Count);
            Assert.AreEqual(0, pose.Mask);
            Assert.IsFalse(TrafficLane.TrySample(graph, 1, 1, 0, road, out _));
        }

        [Test]
        public void LanesAreNumberedFromTravelLeftAndMasksFollowDirection()
        {
            graph.BuildLaneIndex(new[] { new[] { RouteGraph.LaneLeft, RouteGraph.LaneThrough } },
                new[] { new[] { RouteGraph.LaneRight } });
            var section = new TrafficLane.Section(12, 0);
            Assert.IsTrue(TrafficLane.TrySample(graph, 0, 0, 0, section, out var left));
            Assert.IsTrue(TrafficLane.TrySample(graph, 0, 1, 0, section, out var right));
            Assert.IsTrue(TrafficLane.TrySample(graph, 1, 0, 0, section, out var back));
            Assert.AreEqual(0, left.Point.z);
            Assert.AreEqual(-4, right.Point.z);
            Assert.AreEqual(4, back.Point.z);
            Assert.AreEqual(RouteGraph.LaneLeft, left.Mask);
            Assert.AreEqual(RouteGraph.LaneThrough, right.Mask);
            Assert.AreEqual(RouteGraph.LaneRight, back.Mask);
            graph.EdgeFlags[0] = RouteGraph.FlagOneway;
            Assert.IsFalse(TrafficLane.TrySample(graph, 1, 0, 0, section, out _));
        }

        [Test]
        public void ReverseUsesDistanceFromExitAndOutgoingTangentAtBend()
        {
            graph.Points = new[] { Vector2.zero, new Vector2(10, 0), new Vector2(10, 30) };
            graph.PointS = new float[] { 0, 10, 40 };
            graph.EdgeStart[1] = 3;
            Assert.IsFalse(TrafficLane.TrySample(graph, 1, 10, 0, road, out _));
            Assert.IsTrue(TrafficLane.TrySample(graph, 1, 0, 10, road, out var before));
            Assert.AreEqual(new Vector3(8, 3, 20), before.Point);
            Assert.AreEqual(Vector3.back, before.Tangent);
            Assert.IsTrue(TrafficLane.TrySample(graph, 1, 0, 30, road, out var turn));
            Assert.AreEqual(Vector3.left, turn.Tangent);
            Assert.IsFalse(TrafficLane.TrySample(graph, 1, 0, 41, road, out _));
        }
    }
}
