using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    public sealed class TrafficRetireTests
    {
        // WORKING_VALUE: synthetic approach geometry, speed and revisions.
        const int Seed = 122;
        sealed class Approach : TrafficBody.IAxis
        {
            public float Project(Vector2 p) => p.y;
            public Vector2 Point(float s) => Vector2.up * s;
        }

        [Test]
        public void UnloadDuringEntryAndReplayOldCallbacks()
        {
            var scene = SceneManager.CreateScene(nameof(TrafficRetireTests),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            try
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var view = new GameObject("Cab");
                SceneManager.MoveGameObjectToScene(go, scene);
                SceneManager.MoveGameObjectToScene(view, scene);
                var camera = view.AddComponent<Camera>();
                camera.enabled = false;
                camera.farClipPlane = 50;
                var car = TrafficProfiles.Car;
                go.transform.localScale = new Vector3(car.Width, car.Height, car.Length);
                var body = go.AddComponent<Rigidbody>();
                body.useGravity = false;
                var contact = go.AddComponent<TrafficContact>();
                var pool = new TrafficPool(new[] { body }, car, new Approach(), 0, camera);
                float speed = new System.Random(Seed).Next(4, 8);
                Assert.IsFalse(pool.TrySpawn(20, speed, true, out var slot));
                camera.transform.rotation = Quaternion.Euler(0, 180, 0);
                Assert.IsTrue(pool.TrySpawn(20, speed, true, out slot));
                Assert.IsTrue(pool.TryEnterNear(slot, true));
                camera.transform.rotation = Quaternion.identity;

                var tile = new TrafficRetire();
                int detached = 0;
                var bay = new TrafficBay(car.Length, car.Width, 0);
                var driver = new FollowingController(FollowingController.Clearance, car.Length)[0];
                var requests = new[] { (driver, (double)car.Width) };
                var old = tile.Attach(1, () => detached++, bay);
                Assert.IsTrue(tile.TryRoute(old, slot, true));
                driver.WantsExit = true;
                Assert.AreSame(driver, bay.Resolve(requests));
                var physics = scene.GetPhysicsScene();
                const float dt = (float)FollowingController.Tick;
                physics.Simulate(dt);
                Assert.IsTrue(tile.Unload(old));
                Assert.IsNull(bay.Owner);
                Assert.IsFalse(driver.WantsExit);
                Assert.IsFalse(tile.TryRoute(old, slot, true));
                Assert.IsFalse(tile.Step(old, pool, slot, contact, true, dt));
                physics.Simulate(dt);
                Assert.IsTrue(go.activeInHierarchy);
                Assert.Less(slot.Driver.Speed, speed);
                Assert.Greater(body.position.z, 20);

                var changed = tile.Attach(2, () => detached++);
                Assert.IsFalse(tile.TryRoute(changed, slot, true));
                Assert.IsTrue(tile.Unload(changed));
                var fresh = tile.Attach(1, () => detached++, bay);
                Assert.IsFalse(tile.TryRoute(fresh, slot, false));
                Assert.IsTrue(tile.TryRoute(fresh, slot, true));
                driver.WantsExit = true;
                Assert.AreSame(driver, bay.Resolve(requests));
                camera.transform.rotation = Quaternion.Euler(0, 180, 0);
                Assert.IsFalse(tile.Unload(old));
                Assert.IsFalse(tile.Step(old, pool, slot, contact, true, dt));
                Assert.AreEqual(2, detached);
                Assert.AreSame(driver, bay.Owner);
                Assert.IsTrue(go.activeInHierarchy);
                Assert.IsTrue(tile.Unload(fresh));
                Assert.IsFalse(tile.Step(fresh, pool, slot, contact, false, dt));
                Assert.IsTrue(tile.Step(fresh, pool, slot, contact, true, dt));
                Assert.AreEqual(0, pool.Count);
                Debug.Log($"TrafficRetireTests seed={Seed} detached={detached} pool={pool.Count} PASS");
            }
            finally
            {
                SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
