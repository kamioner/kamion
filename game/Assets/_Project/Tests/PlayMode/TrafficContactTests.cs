using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class TrafficContactTests
    {
        // WORKING_VALUE: straight lane, approach speed, distances and step limits.
        const int Seed = 117;
        // Project fixed step (grok-zc-20): Apply and physics.Simulate use the same step.
        static float Dt => Time.fixedDeltaTime;
        Scene scene;

        sealed class Lane : TrafficBody.IAxis
        {
            public float Project(Vector2 p) => p.y;
            public Vector2 Point(float s) => Vector2.up * s;
        }

        Rigidbody Box(string name, float z, Vector3 size)
        {
            var obj = new GameObject(name);
            SceneManager.MoveGameObjectToScene(obj, scene);
            obj.transform.position = Vector3.forward * z;
            obj.AddComponent<BoxCollider>().size = size;
            var body = obj.AddComponent<Rigidbody>();
            body.useGravity = false;
            return body;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator TrailerContactRequiresSeparationAndClearGap()
        {
            scene = SceneManager.CreateScene(nameof(TrafficContactTests),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var physics = scene.GetPhysicsScene();
            var lane = new Lane();
            var player = new TrafficPlayer(lane, -30, 30, 3.5f, 6);
            var truck = TrafficProfiles.Truck;
            var rig = truck.Start(new TrafficTick(1, Dt), new TrafficTick.Agent(Seed, 0, 0),
                Vector2.zero, Vector2.up);
            float length = rig.Tail.Front.y - rig.Tail.Rear.y;
            float centre = rig.Tail.Rear.y + length / 2;
            var trailer = Box("Trailer", centre, new Vector3(truck.Width, truck.Height, length));
            trailer.isKinematic = true;
            var profile = TrafficProfiles.Car;
            var body = Box("Follower", rig.Tail.Rear.y - profile.Length / 2 - .05f,
                new Vector3(profile.Width, profile.Height, profile.Length));
            var car = new TrafficBody(body, profile, lane);
            var contact = body.gameObject.AddComponent<TrafficContact>();
            contact.Configure(trailer);
            int events = 0, tick = 0;
            contact.Started += other =>
            {
                Assert.AreEqual(trailer, other);
                events++;
            };

            void Step(float advance = 0)
            {
                var before = body.position;
                rig.Sample(Vector2.up * (trailer.position.z - centre), Vector2.up);
                contact.Apply(player, rig, car, (float)FollowingController.Cruise);
                if (advance != 0) trailer.MovePosition(trailer.position + Vector3.forward * advance);
                physics.Simulate(Dt);
                tick++;
                Assert.Less(Vector3.Distance(before, body.position), .15f, $"jump at {tick}");
            }

            void Impact(int expected)
            {
                body.linearVelocity = Vector3.forward * 3;
                for (int i = 0; i < 100 && contact.ActivePairs == 0; i++) Step();
                for (int i = 0; i < 8; i++)
                {
                    Step();
                    Assert.AreEqual(1, contact.ActivePairs);
                    Assert.IsTrue(contact.Blocked);
                    Assert.AreEqual(expected, events);
                }
                Debug.Log($"TrafficContactTests seed={Seed} tick={tick} held=8 events={events}");
            }

            Impact(1);
            for (int i = 0; i < 10; i++) Step(.05f);
            Assert.AreEqual(0, contact.ActivePairs);
            Assert.IsTrue(contact.Blocked);
            Assert.AreEqual(1, events);
            for (int i = 0; i < 50; i++) Step(.05f);
            Assert.IsFalse(contact.Blocked);
            Assert.Greater(body.linearVelocity.z, 0);
            // Force a second approach against the normal braking controller.
            for (int i = 0; i * Dt < 50 * FollowingController.Tick && contact.ActivePairs == 0; i++)
            {
                body.linearVelocity = Vector3.forward * 4;
                Step();
            }
            Assert.AreEqual(2, events);
            for (int i = 0; i < 8; i++) Step();
            Assert.AreEqual(1, contact.ActivePairs);
            Assert.AreEqual(2, events);
            Debug.Log($"TrafficContactTests seed={Seed} tick={tick} events={events} result=PASS");
            yield return null;
        }
    }
}
