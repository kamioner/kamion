using System.Collections;
using Game.Core.Navigation;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Port = Game.Gameplay.Traffic.TrafficConnector.Port;

namespace Game.Tests
{
    public sealed class TrafficConnectorTests
    {
        // WORKING_VALUE: synthetic seed, levels and dimensions in metres.
        TrafficFixture scene;
        static readonly Rect Space = new Rect(-30, -30, 60, 60);

        [SetUp]
        public void Open()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Junction, 10310);
            Debug.Log($"TrafficConnectorTests seed={scene.Seed} test={TestContext.CurrentContext.Test.Name}");
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (scene != null) yield return scene.Close();
        }

        // Directed edges: west in 0, east out 2, north out 4, south out 6.
        static Port At(int d, int lane = 0, int? level = 0) =>
            new Port(d, lane, level, new TrafficLane.Section(d < 2 ? 12 : 8, (level ?? 0) * 6));

        bool Connect(Port from, Port to, out TrafficConnector link) =>
            TrafficConnector.TryCreate(scene.Graph, from, to, 10, TrafficProfiles.Car, Space, out link);

        [Test]
        public void LeftOnlyCannotGoStraightOrRight()
        {
            Assert.IsTrue(Connect(At(0), At(4), out var left));
            Assert.AreEqual(RouteGraph.LaneLeft, left.Turn);
            Assert.IsFalse(Connect(At(0), At(2), out _));
            Assert.IsFalse(Connect(At(0), At(6), out _));
            Assert.IsTrue(Connect(At(0, 1), At(2), out _));
            Assert.IsTrue(Connect(At(0, 1), At(6), out _));
            Assert.IsFalse(Connect(At(0, 1), At(4), out _));
        }

        [Test]
        public void CrossingConflictsOnlyOnSameLevel()
        {
            Assert.IsTrue(Connect(At(0, 1), At(2), out var east));
            Assert.IsTrue(Connect(At(7), At(4), out var north));
            Assert.IsTrue(Connect(At(7, 0, 1), At(4, 0, 1), out var bridge));
            Assert.IsTrue(east.ConflictsWith(north));
            Assert.IsTrue(north.ConflictsWith(east));
            Assert.IsFalse(east.ConflictsWith(bridge));
            Assert.IsTrue(Connect(At(5), At(6), out var south));
            Assert.IsFalse(north.ConflictsWith(south));
        }

        [Test]
        public void RequireKnownCommonLevelAndLegalExit()
        {
            Assert.IsFalse(Connect(At(0, 0, null), At(4, 0, null), out _));
            Assert.IsFalse(Connect(At(0), At(4, 0, 1), out _));
            Assert.IsFalse(Connect(At(0), At(5), out _));
            var graph = scene.Graph;
            graph.RestrFrom = new[] { 0 };
            graph.RestrVia = new[] { 1 };
            graph.RestrTo = new[] { RouteGraph.EdgeOf(2) }; // only eastbound
            graph.RestrKind = new byte[] { 1 };
            Assert.IsFalse(Connect(At(0), At(4), out _));
            Assert.IsTrue(Connect(At(0, 1), At(2), out _));
        }

        [Test]
        public void ClearanceIncludesTrailerBehindPivot()
        {
            var tight = new Rect(-12, -30, 42, 60);
            bool Fits(TrafficProfiles.Profile profile, Rect space) =>
                TrafficConnector.TryCreate(scene.Graph, At(0), At(4), 10, profile, space, out _);
            Assert.IsTrue(Fits(TrafficProfiles.Car, tight));
            Assert.IsTrue(Fits(TrafficProfiles.Truck, Space));
            Assert.IsFalse(Fits(TrafficProfiles.Truck, tight));
        }
    }
}
