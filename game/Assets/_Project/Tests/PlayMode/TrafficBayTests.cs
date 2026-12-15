using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class TrafficBayTests
    {
        // WORKING_VALUE: synthetic approach, margin and shortfall in metres.
        const int Seed = 108;
        const double Margin = 1, Shortfall = 0.01;
        Scene scene;

        sealed class Lane : TrafficBody.IAxis
        {
            public float Project(Vector2 p) => p.y;
            public Vector2 Point(float station) => Vector2.up * station;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator MinimumAndDeparture()
        {
            scene = SceneManager.CreateScene(nameof(TrafficBayTests),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var profile = TrafficProfiles.Van;
            double length = profile.Length, width = profile.Width;
            var drivers = new FollowingController(FollowingController.Clearance, length, length);
            var first = drivers[0];
            var second = drivers[1];
            var requests = new[] { (second, width), (first, width) };
            var shortBay = new TrafficBay(length + Margin - Shortfall, width + Margin, Margin);
            first.WantsExit = second.WantsExit = true;
            Assert.IsNull(shortBay.Resolve(requests));
            Assert.IsNull(shortBay.Owner);

            var bay = new TrafficBay(length + Margin, width + Margin, Margin);
            first.WantsExit = second.WantsExit = true;
            Assert.AreSame(first, bay.Resolve(requests));
            Assert.AreSame(first, bay.Owner);
            Assert.IsFalse(second.WantsExit);
            Assert.IsFalse(bay.Cancel(second));
            Assert.IsTrue(bay.Cancel(first));
            Assert.IsNull(bay.Owner);
            Assert.IsFalse(first.WantsExit);

            System.Array.Reverse(requests);
            first.WantsExit = second.WantsExit = true;
            Assert.AreSame(first, bay.Resolve(requests));
            Assert.IsFalse(bay.Enter(second));
            Assert.IsTrue(bay.Enter(first));
            Assert.IsFalse(bay.Cancel(first));
            Assert.IsFalse(bay.Exit(second));
            second.WantsExit = true;
            Assert.IsNull(bay.Resolve(requests));
            Assert.AreSame(first, bay.Owner);
            Assert.IsFalse(second.WantsExit);

            // Only the through vehicle remains in the lane after diversion.
            var lane = new Lane();
            var obj = new GameObject($"Through {second.Id}");
            SceneManager.MoveGameObjectToScene(obj, scene);
            obj.transform.position = Vector3.forward * (float)new System.Random(Seed).NextDouble();
            var body = new TrafficBody(obj.AddComponent<Rigidbody>(), profile, lane);
            var column = new TrafficColumn(lane, body);
            float start = body.Station;
            var physics = scene.GetPhysicsScene();
            for (int i = 0; i < 10; i++)
            {
                column.Step(second.WantsExit);
                physics.Simulate((float)FollowingController.Tick);
            }
            body.Sample();
            Assert.Greater(body.Station, start);
            Assert.IsTrue(bay.Exit(first));
            Assert.IsNull(bay.Owner);
            Assert.IsFalse(bay.Exit(first));
            second.WantsExit = true;
            Assert.AreSame(second, bay.Resolve(requests));
            Assert.IsTrue(bay.Cancel(second));
            Debug.Log($"TrafficBayTests seed={Seed} short=rejected owner={first.Id} " +
                $"through={second.Id} deltaS={body.Station - start} exit=free cancel=free result=Passed");
            yield return null;
        }
    }
}
