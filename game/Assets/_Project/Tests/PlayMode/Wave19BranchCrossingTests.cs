using System.Collections.Generic;
using Game.Gameplay;
using Game.UI.Navigation;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic metres, axle positions and simulation seconds throughout.
    public class Wave19BranchCrossingTests
    {
        GameObject host;
        NavigationService nav;
        BranchCrossing crossing;
        Collider entry, exit, village, road;
        List<BranchDemand.Request> released;

        Collider Box(float x, float width)
        {
            var box = host.AddComponent<BoxCollider>();
            box.center = new Vector3(x, width > 1 ? -.5f : .5f, 0);
            box.size = new Vector3(width, 1, 10);
            return box;
        }

        static TileData Tile(string id, int x) =>
            new TileData { id = id, xmin = x, xmax = x + 100, ymin = -5, ymax = 5 };

        [SetUp]
        public void Setup()
        {
            host = new GameObject("B-417");
            nav = host.AddComponent<NavigationService>();
            nav.regionId = "A";
            var follower = host.AddComponent<NavStreamFollower>();
            follower.nav = nav;
            follower.autoTrip = false;
            follower.vehicle = host.transform;
            entry = Box(0, 1);
            exit = Box(100, 1);
            village = Box(50, 100);
            road = Box(150, 100);
            crossing = host.AddComponent<BranchCrossing>();
            crossing.Init(new TileGraph(new TileGraphData
            {
                schema = TileGraph.Schema,
                tiles = new[] { Tile("A", -100), Tile("V", 0), Tile("B", 100) },
                portals = new[]
                {
                    new PortalData { from = "A", to = "V", x = 0 },
                    new PortalData { from = "V", to = "B", x = 100 }
                }
            }), follower);
            released = new List<BranchDemand.Request>();
            crossing.Released += released.Add;
        }

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(host);

        void Step(double t, double front, double rear) =>
            crossing.Sample(t, new[] { (front, 0d), (front - 2, 0d) }, new[] { (rear, 0d) });

        BranchDemand.Request Cross(int portal, Collider gate, Collider floor, int x, int t)
        {
            var request = crossing.Approach(portal, gate);
            Step(t, x - 1, x - 9);
            Assert.IsTrue(gate.enabled);
            Assert.IsTrue(crossing.Loaded(request, floor, t + 1));
            Step(t + 1, x - 1, x - 9);
            Assert.IsTrue(gate.enabled);
            Step(t + 2, x - 1, x - 9);
            Assert.IsFalse(gate.enabled);
            Step(t + 3, x + 8, x);
            Assert.IsNull(crossing.LastAxleAt);
            Assert.IsEmpty(released);
            Step(t + 4, x + 9, x + 1);
            Assert.IsTrue(gate.enabled);
            Assert.AreEqual(t + 1, crossing.CollisionReadyAt);
            Assert.AreEqual(t + 2, crossing.OpenedAt);
            Assert.AreEqual(t + 4, crossing.LastAxleAt);
            Debug.Log($"B-417 portal={portal} ready={crossing.CollisionReadyAt} open={crossing.OpenedAt} clear={crossing.LastAxleAt}");
            return request;
        }

        [Test]
        public void TwoPortalsWithoutTrip()
        {
            var first = Cross(0, entry, village, 0, 0);
            Assert.AreEqual("V", crossing.Current);
            nav.regionId = "V"; // Simulate the follower's map refresh without importing a region.
            Cross(1, exit, road, 100, 10);
            CollectionAssert.AreEqual(new[] { first }, released);
            Assert.AreEqual("B", crossing.Current);
            Assert.IsNull(nav.Trip);
        }

        [Test]
        public void MissingVillageLeavesCorridorAndRetryAvailable()
        {
            var request = crossing.Approach(0, entry);
            Assert.IsFalse(crossing.Loaded(request, null, 1));
            Assert.IsTrue(entry.enabled);
            Assert.IsTrue(road.enabled);
            Assert.AreEqual("A", crossing.Current);
            var retry = crossing.Approach(0, entry);
            Assert.IsFalse(crossing.Loaded(request, village, 2));
            Assert.IsTrue(crossing.Loaded(retry, village, 3));
        }

        [Test]
        public void CancelReturnKeepsVillageAndRejectsLateLoad()
        {
            var first = Cross(0, entry, village, 0, 0);
            nav.regionId = "V";
            var second = crossing.Approach(1, exit);
            crossing.Cancel();
            CollectionAssert.AreEqual(new[] { second }, released);
            Assert.IsFalse(released.Contains(first));
            Assert.IsFalse(crossing.Loaded(second, road, 6));
            Assert.IsTrue(exit.enabled);
        }

        [Test]
        public void ReverseAfterCancelWaitsForSeamToClear()
        {
            var request = crossing.Approach(0, entry);
            crossing.Loaded(request, village, 1);
            Step(2, -1, -9);
            Step(3, 5, -3);
            crossing.Cancel();
            Step(4, 0, -8);
            Assert.IsEmpty(released);
            Assert.IsFalse(entry.enabled);
            Step(5, -1, -9);
            Assert.IsTrue(entry.enabled);
            CollectionAssert.AreEqual(new[] { request }, released);
        }

        [Test]
        public void LostCollisionBeforeOpeningClosesOnlyEntry()
        {
            var request = crossing.Approach(0, entry);
            crossing.Loaded(request, village, 1);
            village.enabled = false;
            Step(2, -1, -9);
            Assert.IsTrue(entry.enabled);
            Assert.IsNull(crossing.OpenedAt);
            CollectionAssert.AreEqual(new[] { request }, released);
        }
    }
}
