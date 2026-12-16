using System.Collections;
using System.Collections.Generic;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Port = Game.Gameplay.Traffic.TrafficConnector.Port;
using Request = Game.Gameplay.Traffic.TrafficConflict.Request;
using Result = Game.Gameplay.Traffic.TrafficConflict.Result;

namespace Game.Tests
{
    public sealed class TrafficConflictTests
    {
        // WORKING_VALUE: fixture seed, levels, dimensions and snapshot positions in metres.
        const float Boundary = 10;
        static readonly float Length = TrafficProfiles.Car.Length;
        TrafficFixture scene;
        TrafficConnector east, north;

        sealed class Axis : TrafficBody.IAxis
        {
            public float Project(Vector2 p) => p.x;
            public Vector2 Point(float s) => Vector2.right * s;
        }

        [SetUp]
        public void Open()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Junction, 10311);
            Debug.Log($"TrafficConflictTests seed={scene.Seed} test={TestContext.CurrentContext.Test.Name}");
            east = Connect(0, 1, 2);
            north = Connect(7, 0, 4);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (scene != null) yield return scene.Close();
        }

        TrafficConnector Connect(int from, int lane, int to, int level = 0)
        {
            Port At(int d, int index) => new Port(d, index, level,
                new TrafficLane.Section(d < 2 ? 12 : 8, level * 6));
            Assert.IsTrue(TrafficConnector.TryCreate(scene.Graph, At(from, lane), At(to, 0),
                Boundary, TrafficProfiles.Car, new Rect(-30, -30, 60, 60), out var path));
            return path;
        }

        Rigidbody Place(float x)
        {
            var obj = new GameObject("Car");
            obj.transform.SetParent(scene.Root.transform);
            obj.transform.SetPositionAndRotation(Vector3.right * x, Quaternion.Euler(0, 90, 0));
            return obj.AddComponent<Rigidbody>();
        }

        [Test]
        public void BlockedExitThenCrossingWaitsForRear()
        {
            var axis = new Axis();
            var car = Place(-Boundary - Length / 2);
            var blocker = Place(Boundary + Length);
            var body = new TrafficBody(car, TrafficProfiles.Car, axis);
            var column = new TrafficColumn(axis, body, new TrafficBody(blocker, TrafficProfiles.Car, axis));
            var junction = new TrafficConflict(east, north);
            var a = new Request(2, east, Length);
            var b = new Request(1, north, Length) { WaitingSince = 1 };
            var batch = new List<Request> { b, a };

            void Snapshot()
            {
                column.Step(true);
                a.FreeExit = body.FrontStation + column[0].Gap - Boundary;
                junction.Resolve(batch);
                Debug.Log($"TrafficConflictTests gap={a.FreeExit} east={a.Decision} north={b.Decision} active={junction.Active}");
            }

            Snapshot();
            Assert.AreEqual(Result.ExitBlocked, a.Decision);
            Assert.AreEqual(Result.ExitBlocked, b.Decision);
            Assert.AreEqual(0, junction.Active);

            blocker.position = Vector3.right * (Boundary + 3 * Length);
            b.FreeExit = Length;
            Snapshot();
            Assert.AreEqual(Result.Granted, a.Decision);
            Assert.AreEqual(Result.Occupied, b.Decision);
            batch.Remove(a);
            car.position = Vector3.right * Boundary;
            body.Sample();
            Assert.Greater(body.FrontStation, Boundary);
            Assert.IsFalse(junction.Release(a.Id, axis.Project(body.Footprint.Rear) - Boundary));
            Assert.IsFalse(junction.Release(a.Id, 0));
            junction.Resolve(batch);
            Assert.AreEqual(Result.Occupied, b.Decision);
            car.position = Vector3.right * (Boundary + Length);
            body.Sample();
            Assert.IsTrue(junction.Release(a.Id, axis.Project(body.Footprint.Rear) - Boundary));
            junction.Resolve(batch);
            Assert.AreEqual(Result.Granted, b.Decision);
            Assert.AreEqual(1, junction.Active);
            Debug.Log($"TrafficConflictTests tail clear north={b.Decision}");
        }

        [Test]
        public void DeniedPathDoesNotLockCentreAndBridgeCanRunConcurrently()
        {
            var bridge = Connect(7, 0, 4, 1);
            var junction = new TrafficConflict(east, north, bridge);
            var a = new Request(1, east, Length) { FreeExit = float.NaN };
            var b = new Request(2, north, Length) { FreeExit = Length };
            var c = new Request(3, bridge, Length) { FreeExit = Length };
            junction.Resolve(new List<Request> { c, b, a });
            Assert.AreEqual(Result.ExitBlocked, a.Decision);
            Assert.AreEqual(Result.Granted, b.Decision);
            Assert.AreEqual(Result.Granted, c.Decision);
            Assert.AreEqual(2, junction.Active);
        }

        [Test]
        public void EqualWaitUsesStableIdAndProtectsSharedExit()
        {
            var left = Connect(0, 0, 4);
            var junction = new TrafficConflict(left, north);
            var a = new Request(2, left, Length) { FreeExit = Length };
            var b = new Request(1, north, Length) { FreeExit = Length };
            junction.Resolve(new List<Request> { a, b });
            Assert.AreEqual(Result.Granted, b.Decision);
            Assert.AreEqual(Result.Occupied, a.Decision);
            Assert.IsFalse(junction.Release(a.Id, Length));
            Assert.AreEqual(1, junction.Active);
        }
    }
}
