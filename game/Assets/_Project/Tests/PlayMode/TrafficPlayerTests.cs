using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class TrafficPlayerTests
    {
        // WORKING_VALUE: synthetic lane, hitch trajectory and timings.
        const int Seed = 115;
        // The project fixed step (TimeManager 0.01 s, DrivingLabBootstrap.Awake): Apply and
        // physics.Simulate must use the same step, not the lab model tick 0.02 s (grok-zc-20).
        static float Dt => Time.fixedDeltaTime;
        sealed class Lane : TrafficBody.IAxis
        {
            public float Project(Vector2 p) => p.y;
            public Vector2 Point(float s) => Vector2.up * s;
        }

        Scene scene;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator WaitForTrailerThenBrakeOnReverse()
        {
            scene = SceneManager.CreateScene(nameof(TrafficPlayerTests),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var physics = scene.GetPhysicsScene();
            var lane = new Lane();
            var player = new TrafficPlayer(lane, -20, 20, 3.5f, 8);
            var truck = TrafficProfiles.Truck;
            var rig = truck.Start(new TrafficTick(1, Dt), new TrafficTick.Agent(Seed, 0, 0), Vector2.zero, Vector2.right);
            var profile = TrafficProfiles.Car;
            var obj = new GameObject("Follower");
            SceneManager.MoveGameObjectToScene(obj, scene);
            obj.transform.position = Vector3.back * ((profile.Length + truck.Width) / 2 +
                (float)FollowingController.Clearance);
            obj.AddComponent<BoxCollider>().size = new Vector3(profile.Width, profile.Height, profile.Length);
            var car = new TrafficBody(obj.AddComponent<Rigidbody>(), profile, lane);
            var controller = new FollowingController(FollowingController.Clearance, profile.Length);

            // Shallow bend across the follower's lane, then straighten and back up.
            float bend = 0.2f + (float)new System.Random(Seed).NextDouble() * 0.1f;
            int tractorClear = -1, trailerClear = -1;
            float x = 0;
            TrafficPlayer.Occupancy Step(float dx)
            {
                x += dx;
                float angle = Mathf.Min(x, 6) * Mathf.PI / 3;
                var hitch = new Vector2(x, bend * (Mathf.Cos(angle) - 1));
                rig.Sample(hitch, new Vector2(1, -bend * Mathf.PI / 3 * Mathf.Sin(angle)));
                controller.Step(false);
                var hit = player.Apply(rig, car, (float)controller[0].Speed);
                physics.Simulate(Dt);
                return hit;
            }

            for (int tick = 0; tick < 200; tick++)
            {
                var hit = Step(0.08f);
                if (float.IsPositiveInfinity(hit.Tractor) && tractorClear < 0) tractorClear = tick;
                if (float.IsPositiveInfinity(hit.Trailer))
                {
                    trailerClear = tick;
                    break;
                }
                Assert.That(car.Speed, Is.LessThan(0.001f));
                if (tick == 60)
                {
                    var request = new TrafficConflict.Request(Seed, null, profile.Length) { FreeExit = 20 };
                    hit.LimitExit(request, -4);
                    Assert.That(request.FreeExit, Is.LessThan(profile.Length));
                    Assert.That(hit.Nearest, Is.EqualTo(hit.Trailer));
                }
            }
            Assert.That(tractorClear, Is.GreaterThanOrEqualTo(0));
            Assert.That(trailerClear, Is.GreaterThan(60));
            Assert.That(tractorClear, Is.LessThan(trailerClear));
            for (int i = 0; i < 20; i++) Step(0);
            Assert.That(car.Speed, Is.Positive);
            float before = car.Speed;
            var reverse = Step(-0.1f);
            Assert.That(reverse.Tractor, Is.EqualTo(float.PositiveInfinity));
            Assert.That(reverse.Trailer, Is.LessThan(float.PositiveInfinity));
            Assert.That(car.Speed, Is.LessThan(before));
            float after = car.Speed;
            for (int i = 0; i < 20; i++) Step(-0.08f);
            car.Sample();
            float gap = player.Project(rig, car.FrontStation).Nearest - car.FrontStation;
            Assert.That(gap, Is.InRange(0.01f, (float)FollowingController.Clearance));
            Assert.That(car.Speed, Is.LessThan(0.001f));
            Debug.Log($"TrafficPlayerTests seed={Seed} tractorClear={tractorClear} trailerClear={trailerClear} " +
                $"reverseSpeed={before:F3}->{after:F3} stopped={car.Speed:F3} gap={gap:F3} PASS");
            yield return null;
        }

        // grok-zc-20: Apply used to pass FollowingController.Tick (0.02 s) to car.Apply while the
        // session physics step is 0.01 s. A request below Acceleration * fixedDeltaTime exposes the
        // dt in the applied force: one fixed step must reach exactly the requested speed.
        [UnityTest]
        public IEnumerator ApplyUsesTheSessionFixedStep()
        {
            scene = SceneManager.CreateScene(nameof(TrafficPlayerTests),
                new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var physics = scene.GetPhysicsScene();
            var lane = new Lane();
            var player = new TrafficPlayer(lane, -20, 20, 3.5f, 8);
            var truck = TrafficProfiles.Truck;
            var rig = truck.Start(new TrafficTick(1, Dt), new TrafficTick.Agent(Seed, 0, 0),
                new Vector2(0, 100), Vector2.up); // parked far ahead: open road
            var profile = TrafficProfiles.Car;
            var obj = new GameObject("Follower");
            SceneManager.MoveGameObjectToScene(obj, scene);
            obj.transform.position = Vector3.back * 5.5f;
            obj.AddComponent<BoxCollider>().size = new Vector3(profile.Width, profile.Height, profile.Length);
            var body = obj.AddComponent<Rigidbody>();
            body.useGravity = false;
            var car = new TrafficBody(body, profile, lane);
            const float requested = 0.015f; // < Car.Acceleration * fixedDeltaTime = 0.03
            player.Apply(rig, car, requested);
            physics.Simulate(Time.fixedDeltaTime);
            Assert.That(car.Speed, Is.EqualTo(requested).Within(1e-4f),
                $"one fixed step reaches the requested speed only when Apply uses Time.fixedDeltaTime={Time.fixedDeltaTime} " +
                $"(with FollowingController.Tick={FollowingController.Tick} the speed would be halved)");
            Debug.Log($"TrafficPlayerTests ApplyUsesTheSessionFixedStep fixedDt={Time.fixedDeltaTime} " +
                $"tick={(float)FollowingController.Tick} requested={requested} speed={car.Speed:F4} PASS");
            yield return null;
        }
    }
}
