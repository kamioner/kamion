using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class TrafficPoolTests
    {
        // WORKING_VALUE: synthetic straight, view ranges, timing and speeds.
        const int Seed = 120;
        sealed class Straight : TrafficBody.IAxis
        {
            public float Project(Vector2 p) => p.y;
            public Vector2 Point(float s) => new Vector2(0, s);
        }

        Scene scene;

        GameObject Create(string label)
        {
            var go = new GameObject(label);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        Camera View(string label, float yaw)
        {
            var view = Create(label).AddComponent<Camera>();
            view.enabled = false;
            view.transform.rotation = Quaternion.Euler(0, yaw, 0);
            view.farClipPlane = 50;
            return view;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene.IsValid()) yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator MirrorCapacityAndReuse()
        {
            scene = SceneManager.CreateScene(nameof(TrafficPoolTests),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            yield return null;
            var cab = View("Cab", 0);
            var mirror = View("Mirror", 180);
            var car = TrafficProfiles.Car;
            var go = Create("Car");
            go.AddComponent<BoxCollider>().size = new Vector3(car.Width, car.Height, car.Length);
            var body = go.AddComponent<Rigidbody>();
            body.useGravity = false;
            var pool = new TrafficPool(new[] { body }, car, new Straight(), 0, cab, mirror);
            var speed = new System.Random(Seed).Next(5, 15);
            Assert.IsFalse(pool.TrySpawn(20, speed, true, out _));
            Assert.IsFalse(pool.TrySpawn(-20, speed, true, out _));
            Assert.IsFalse(pool.TrySpawn(-50 - car.Length / 4, speed, true, out _));
            Assert.IsFalse(pool.TrySpawn(-100, speed, false, out _));
            Assert.AreEqual(0, pool.Count);
            Assert.IsTrue(pool.TrySpawn(-100, speed, true, out var slot));
            long before = pool.Refused;
            Assert.IsFalse(pool.TrySpawn(100, speed, true, out _));
            Assert.AreEqual(before + 1, pool.Refused);
            pool.AdvanceFar(slot, 1, speed);
            Assert.IsFalse(pool.TryEnterNear(slot, false));
            Assert.IsFalse(go.activeSelf);
            Assert.IsTrue(pool.TryEnterNear(slot, true));
            Assert.AreEqual(-100f + speed, slot.Driver.Station, 0.001f);
            Assert.AreEqual(Vector3.forward * speed, body.linearVelocity);
            scene.GetPhysicsScene().Simulate(0.02f);
            Assert.IsFalse(pool.TryLeaveNear(slot, false));
            Assert.IsTrue(pool.TryLeaveNear(slot, true));
            Assert.Greater(slot.Station, -100f + speed);
            Assert.AreEqual(speed, slot.Speed, 0.1f);
            Assert.IsTrue(pool.TryEnterNear(slot, true));
            mirror.transform.position = body.position + Vector3.forward * 10;
            Assert.IsFalse(pool.TryReturn(slot, true));
            mirror.transform.position = Vector3.zero;
            body.angularVelocity = Vector3.up;
            Assert.IsTrue(pool.TryReturn(slot, true));
            Assert.AreEqual(0, pool.Count);
            Assert.IsTrue(pool.TrySpawn(100, 0, true, out var reused));
            Assert.AreSame(slot, reused);
            Assert.IsTrue(pool.TryEnterNear(reused, true));
            Assert.AreEqual(Vector3.zero, body.linearVelocity);
            Assert.AreEqual(Vector3.zero, body.angularVelocity);
            Debug.Log($"TrafficPoolTests seed={Seed} full={before}->{pool.Refused} " +
                $"linear={body.linearVelocity} angular={body.angularVelocity} result=PASS");
        }
    }
}
