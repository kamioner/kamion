using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Endpoint = Game.Gameplay.Traffic.TrafficPortal.Endpoint;

namespace Game.Tests
{
    public sealed class TrafficPortalTests
    {
        // WORKING_VALUE: synthetic seed, identifiers, dimensions, speed and origin.
        TrafficFixture scene;
        TrafficPortal portal;
        TrafficTick tick;
        bool westReady, eastReady;
        static readonly TrafficLane.Section Road = new TrafficLane.Section(7, 0);

        Endpoint End(int tile, long key = 21, int? level = 0, bool forward = true) =>
            new Endpoint(scene.Tiles[tile], new TrafficConnector.Port(0, 0, level, Road),
                key, forward, () => tile == 0 ? westReady : eastReady);

        [SetUp]
        public void Open()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.TilePair, 10321);
            westReady = eastReady = true;
            tick = new TrafficTick(1, 1);
            tick.Register(new TrafficTick.Agent(42, scene.Graph.GeomLength(0) - 1, 3));
            portal = new TrafficPortal(End(0), tick.Agents[0], 5);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Debug.Log($"TrafficPortalTests seed={scene.Seed} test={TestContext.CurrentContext.Test.Name} " +
                $"id={portal.Local.Id} s={portal.Local.S} tail={portal.TailMetres} result={TestContext.CurrentContext.Result.Outcome}");
            yield return scene.Close();
        }

        void Advance() => tick.Step(false, (agents, i) => agents[i].Speed, (agents, speeds, i) => speeds[i]);

        float LocalX()
        {
            Assert.IsTrue(TrafficLane.TrySample(portal.Current.Tile, 0, 0, (float)portal.Local.S, Road, out var pose));
            return scene.Root.transform.TransformPoint(pose.Point).x;
        }

        [Test]
        public void OriginShiftKeepsOneAgentAndReleasesTailAtRearCrossing()
        {
            var entries = new[] { End(1) };
            Assert.IsFalse(portal.Step(tick.Agents[0], entries));
            float before = LocalX();
            scene.Root.transform.position = Vector3.left * 500;
            Advance();
            Assert.IsTrue(portal.Step(tick.Agents[0], entries));
            Assert.AreSame(scene.Tiles[1], portal.Current.Tile);
            Assert.AreEqual(1, tick.Count);
            Assert.AreEqual(42, portal.Local.Id);
            Assert.AreEqual(3, portal.Local.Speed);
            Assert.AreEqual(tick.Agents[0].S - scene.Graph.GeomLength(0), portal.Local.S);
            // TransformPoint rounds the shifted coordinate to float. One ULP at 500 m is 2^(8-23) m.
            const float shiftedUlp = 1f / 32768f;
            Assert.AreEqual(before + 3, LocalX() + 500, shiftedUlp);
            Assert.AreSame(scene.Graph, portal.Tail.Value.Tile);
            Assert.AreEqual(3, portal.TailMetres);
            Advance();
            Assert.IsFalse(portal.Step(tick.Agents[0], entries));
            Assert.IsFalse(portal.Tail.HasValue);
            Assert.AreEqual(5, portal.Local.S);
        }

        [Test]
        public void ClosedUntilBothReadyAndExactlyOneCompatibleBoundary()
        {
            Advance();
            var agent = tick.Agents[0];
            var east = End(1);
            westReady = false;
            Assert.IsFalse(portal.Step(agent, new[] { east }));
            westReady = true;
            eastReady = false;
            Assert.IsFalse(portal.Step(agent, new[] { east }));
            eastReady = true;
            Assert.IsFalse(portal.Step(agent, new[] { east, End(1) }));
            var invalid = new[] { End(1, 22), End(1, level: null), End(1, level: 1), End(1, forward: false) };
            Assert.IsFalse(portal.Step(agent, invalid));
            Assert.AreSame(scene.Graph, portal.Current.Tile);
            Assert.AreEqual(agent.S, portal.Local.S);
            Assert.IsFalse(portal.Tail.HasValue);
            Assert.IsTrue(portal.Step(agent, new[] { invalid[0], east }));
            Assert.AreEqual(2, portal.Local.S);
        }
    }
}
